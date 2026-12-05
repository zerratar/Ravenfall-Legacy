using System.Collections.Generic;
using RavenNest.Combat;
using UnityEngine;

/// <summary>
///     Bonds carried out where the fight runs (docs/bonds-design.md): two named pieces of gear that wake an extra power
///     when both are worn (RavenNest.Combat.Bonds has the pairs and their numbers; PlayerController.UpdateEquipmentEffect
///     says which are awake, in EquipmentStats.Bonds). Hellfire Bastion (the Hellhorn Mace and the Spiked Bulwark): the
///     wielder's thorns set the attacker on fire, and an enemy whose blow lands may freeze in fear. A bond waking shows
///     its name over the character and a thread of light between the two pieces (with Weapon effects, off in potato mode).
///     Eclipse (Dawnbrand and Duskbrand) is carried out in CombatLegendary, with the swords' own powers.
/// </summary>
public static class CombatBonds
{
    /// <summary>How often each bond's parts have fired this session (to see them at work in tests, as CombatLegendary.Counts).</summary>
    public static readonly Dictionary<string, int> Counts = new Dictionary<string, int>();

    private static void Count(string what) => Counts[what] = Counts.TryGetValue(what, out var n) ? n + 1 : 1;

    // when each character's gear was first worked out: a bond that is on as it arrives is no moment to show
    private static readonly Dictionary<PlayerController, float> firstSeen = new Dictionary<PlayerController, float>();
    private const float ArrivalSeconds = 8f;

    // the Eclipse bond's count of blows, per fighter (CombatLegendary carries the blows out)
    private static readonly Dictionary<PlayerController, EclipseState> eclipses = new Dictionary<PlayerController, EclipseState>();

    /// <summary>The Eclipse bond's state for a player (its blows since the last eclipse and the afterglow).</summary>
    public static EclipseState EclipseStateOf(PlayerController player)
    {
        if (eclipses.TryGetValue(player, out var s)) return s;
        if (eclipses.Count > 256)
        {
            var gone = new List<PlayerController>();
            foreach (var p in eclipses.Keys) if (!p || p.isDestroyed || p.Removed) gone.Add(p);
            foreach (var p in gone) eclipses.Remove(p);
        }
        return eclipses[player] = new EclipseState();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Hook()
    {
        Counts.Clear();
        firstSeen.Clear();
        eclipses.Clear();
        CombatRules.PlayerStruck = OnStruck;
    }

    /// <summary>The rank of an awake bond with this power, 0 when it sleeps.</summary>
    public static int Rank(PlayerController player, BondPower power)
    {
        var awake = player && player.EquipmentStats != null ? player.EquipmentStats.Bonds : null;
        if (awake == null) return 0;
        foreach (var b in awake) if (b.Info.Power == power) return b.Rank;
        return 0;
    }

    /// <summary>
    ///     What the awake bonds add to a skill's experience, as a share (the Honest Edge: Woodcutting; PlayerProgression
    ///     multiplies with it).
    /// </summary>
    public static double ExpBonus(PlayerController player, RavenNest.Models.Skill skill)
    {
        if (skill != RavenNest.Models.Skill.Woodcutting) return 0;
        var rank = Rank(player, BondPower.HonestEdge);
        return rank > 0 ? Bonds.Values(BondPower.HonestEdge, rank).WoodcuttingExp : 0;
    }

    private static bool IsBoss(IAttackable target)
    {
        if (target is EnemyController e && e && (e.IsRaidBoss || e.IsDungeonBoss)) return true;
        var sheet = CombatRules.Sheet(target);
        return sheet != null && sheet.IsBoss;
    }

    public static Color ColorOf(BondInfo bond) => ColorUtility.TryParseHtmlString(bond.Color, out var c) ? c : new Color(1f, 0.48f, 0.16f);

    // a blow landed on a player (CombatRules.Resolve): what its awake bonds answer with
    private static void OnStruck(IAttackable attacker, IAttackable defender, AttackStyle style, AttackResult result)
    {
        if (!CombatRules.Enabled || result == null || !(defender is PlayerController player) || !player) return;
        if (player.EquipmentStats?.Bonds == null || player.EquipmentStats.Bonds.Count == 0) return;
        if (!(attacker is EnemyController enemy) || !enemy || enemy.Stats == null || enemy.Stats.IsDead) return;

        var bastion = Rank(player, BondPower.HellfireBastion);
        if (bastion <= 0) return;
        var v = Bonds.Values(BondPower.HellfireBastion, bastion);

        // the thorns burn: fire on the attacker for a share of what the thorns did
        var burn = Bonds.Burn(v, result.Reflected);
        if (burn > 0)
        {
            Count("bastion-burn");
            CombatEffects.Burn(player, enemy, burn, (float)v.BurnSeconds);
        }

        // and the enemy that struck may freeze in fear (bosses shrug it off)
        if (result.Hit && Bonds.Feared(v, IsBoss(enemy), Random.value) && CombatEffects.CrowdControl(player, enemy, StatusEffectKind.Stun, (float)v.FearSeconds))
        {
            Count("bastion-fear");
            CombatPaths.Word(enemy, Localization.UI_FLOAT_FEARED, new Color(1f, 0.45f, 0.25f));
            CombatPaths.Ring(enemy.Position, 1.4f, new Color(1f, 0.4f, 0.12f), 0.5f);
        }
    }

    // ---- a bond wakes ---------------------------------------------------------------------------------------------

    /// <summary>
    ///     The awake bonds changed (PlayerController.UpdateEquipmentEffect): one that was asleep before says its name over
    ///     the character, with a thread of light between its two pieces.
    /// </summary>
    public static void Changed(PlayerController player, List<EquipmentStats.WornBond> before, List<EquipmentStats.WornBond> now)
    {
        if (!player) return;
        if (!firstSeen.TryGetValue(player, out var seen))
        {
            if (firstSeen.Count > 512)
            {
                var gone = new List<PlayerController>();
                foreach (var p in firstSeen.Keys) if (!p || p.isDestroyed || p.Removed) gone.Add(p);
                foreach (var p in gone) firstSeen.Remove(p);
            }
            firstSeen[player] = seen = Time.time;
        }
        if (now == null || now.Count == 0 || !CombatRules.Enabled) return;
        foreach (var bond in now)
        {
            var was = false;
            if (before != null) foreach (var b in before) if (b.Info == bond.Info) was = true;
            if (was) continue;
            Count("woke:" + bond.Info.Key);
            // (not while the character is still being dressed on arrival: that is no moment)
            if (Time.time - seen < ArrivalSeconds) continue;
            var color = ColorOf(bond.Info);
            CombatPaths.Word(player, string.Format(Localization.UI_FLOAT_BOND, bond.Info.Name), color);
            Thread(player, bond.Info, color);
        }
    }

    // a thread of light between the two pieces for a moment (the main hand and the off-hand or shield; else a ring)
    private static void Thread(PlayerController player, BondInfo bond, Color color)
    {
        var game = GameManager.Instance;
        if (game && game.PotatoMode) return;
        Transform first = null, second = null;
        var equipment = player.Equipment;
        if (equipment != null)
        {
            foreach (var item in equipment.EquippedItems)
            {
                if (!item) continue;
                if (item.ItemId == bond.First) first = item.transform;
                else if (item.ItemId == bond.Second) second = item.transform;
            }
        }
        if (!first || !second)
        {
            CombatPaths.Ring(player.Position, 1.6f, color, 0.8f);
            return;
        }
        var go = new GameObject("Bond Thread");
        var thread = go.AddComponent<BondThread>();
        thread.Begin(first, second, color);
        CombatPaths.Ring(player.Position, 1.6f, color, 0.8f);
    }

    /// <summary>The thread of light: a wavering line between two transforms that fades over a second and a half.</summary>
    private sealed class BondThread : MonoBehaviour
    {
        private const float Seconds = 1.6f;
        private const int Points = 12;
        private static Material material;
        private Transform a, b;
        private LineRenderer line;
        private Color color;
        private float born;

        public void Begin(Transform from, Transform to, Color c)
        {
            a = from;
            b = to;
            color = c;
            born = Time.time;
            line = gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = Points;
            line.alignment = LineAlignment.View;
            line.widthMultiplier = 0.045f;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            if (!material)
            {
                var template = Resources.Load<Material>("HeroTrail");
                material = template ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default"));
                material.name = "Bond Thread";
                material.hideFlags = HideFlags.DontSave;
            }
            line.sharedMaterial = material;
            LateUpdate();
        }

        private void LateUpdate()
        {
            var t = (Time.time - born) / Seconds;
            if (t >= 1f || !a || !b)
            {
                Destroy(gameObject);
                return;
            }
            var from = a.position;
            var to = b.position;
            var across = Vector3.Cross((to - from).normalized, Vector3.up);
            for (var i = 0; i < Points; i++)
            {
                var k = i / (float)(Points - 1);
                // it bows a little and wavers, still at both ends
                var wave = Mathf.Sin(k * Mathf.PI);
                var offset = Vector3.up * wave * 0.12f + across * (Mathf.Sin(k * 9f + Time.time * 14f) * 0.04f * wave);
                line.SetPosition(i, Vector3.Lerp(from, to, k) + offset);
            }
            var fade = t < 0.15f ? t / 0.15f : 1f - (t - 0.15f) / 0.85f;
            var c = Color.Lerp(color, Color.white, 0.35f) * Mathf.Clamp01(fade);
            c.a = Mathf.Clamp01(fade);
            line.startColor = line.endColor = c;
        }
    }
}
