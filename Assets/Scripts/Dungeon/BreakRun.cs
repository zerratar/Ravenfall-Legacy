using System;
using System.Collections.Generic;
using RavenNest.Combat;
using UnityEngine;

/// <summary>
///     A break (a raid from v0.9.8, docs/tower-worlds-proposal.md sections 5, 14 and 17): a gate's guardian and a horde of
///     its floor's monsters out on an island. The raid's event runs around it (announce, !raid, auto join, the timer,
///     rewards); this is what came out and what it does while it stands:
///     <list type="bullet">
///         <item>its monsters go for anyone on the island, raiders or not, a couple on a player at most;</item>
///         <item>every <see cref="StageSeconds"/> it stands it grows: the guardian strikes harder and faster, more of the
///         horde comes out; at the second stage a second horde breaks out on another island;</item>
///         <item>the village's bonus is off while it stands (<see cref="VillageBonusLost"/>).</item>
///     </list>
///     While nobody is outside the tower (the whole stream climbing) it does no havoc: it does not grow and the
///     village keeps its bonus (<see cref="Calm"/>, the owner 2026-12-02). Climbing together is never punished.
///     The monsters are copies of the floor's own (a <see cref="Kit"/> taken from the floor's layout scene), at the
///     break's level, with the tower's numbers and the guardian's moves (BossKit).
/// </summary>
public sealed class BreakRun
{
    /// <summary>How long a break stands before it grows a stage.</summary>
    public const float StageSeconds = 5f * 60f;

    /// <summary>At this stage it spreads to a second island.</summary>
    public const int SpreadStage = 2;

    /// <summary>The horde round the guardian when it comes out, and how many more each stage brings.</summary>
    public const int HordeSize = 10;
    public const int HordePerStage = 4;
    public const int SpreadHorde = 8;

    /// <summary>How far the horde sees a player, and how many go for one player at once.</summary>
    public const float NoticeMeters = 12f;
    public const int NoticeCap = 2;

    /// <summary>A stage's guardian: its swings this much faster and its blows this much harder, again each stage.</summary>
    public const double StageInterval = 0.9;
    public const double StagePower = 1.15;

    /// <summary>A break is open somewhere: the village's bonus is off (VillageManager).</summary>
    public static bool VillageBonusLost => current != null && current.guardian && !current.guardian.Stats.IsDead && !current.Calm;

    /// <summary>Nobody is outside the tower: the break does no havoc (no growth, the village keeps its bonus).</summary>
    public bool Calm { get; private set; }

    private static BreakRun current;

    /// <summary>
    ///     The models a break copies its monsters from: the floor's guardian and monsters, taken from its layout
    ///     scene into the main world (asleep under a hidden holder), so a break does not need the scene to stay.
    /// </summary>
    public sealed class Kit
    {
        public GateDefinition Gate;
        public GameObject Holder;

        /// <summary>The portal the break comes out of (the gate's own, or one opened for it); closes with the kit.</summary>
        public GatePortal Portal;

        /// <summary>
        ///     The floor's guardian and monsters copied from a loaded gate place. Null when the place has no
        ///     templates for them.
        /// </summary>
        public static Kit From(TowerFloor floor, GateDefinition gate)
        {
            if (!floor || gate?.Part == null) return null;
            var holder = new GameObject("Break Kit");
            holder.SetActive(false);
            var models = new List<string>();
            if (gate.Part.Boss != null) models.Add(gate.Part.Boss.Model);
            foreach (var e in gate.Part.Enemies) models.Add(e.Model);
            if (floor.CopyTemplates(holder.transform, models) == 0)
            {
                UnityEngine.Object.Destroy(holder);
                return null;
            }
            return new Kit { Gate = gate, Holder = holder };
        }

        public EnemyController Make(string model, Vector3 at, Quaternion rotation, float scale, Transform parent)
        {
            if (!Holder) return null;
            foreach (Transform child in Holder.transform)
            {
                var template = child.GetComponent<EnemyController>();
                if (!template || !template.Definition || template.Definition.Definition == null || template.Definition.Definition.Id != model) continue;
                var go = UnityEngine.Object.Instantiate(child.gameObject, at, rotation, parent);
                go.name = child.name;
                go.transform.localScale = child.localScale * scale;
                go.SetActive(true);
                var enemy = go.GetComponent<EnemyController>();
                enemy.MergeWhenCrowded = true;
                return enemy;
            }
            return null;
        }

        public void Destroy()
        {
            if (Holder) UnityEngine.Object.Destroy(Holder);
            Holder = null;
            if (Portal) Portal.Close();
            Portal = null;
        }
    }

    private readonly Kit kit;
    private readonly RaidManager raid;
    private readonly GameObject root;
    private readonly List<EnemyController> horde = new List<EnemyController>();
    private EnemyController guardian;
    private BossKit moves;
    private float started;
    private float nextLook;
    private float nextCalmCheck;
    // how long it stood with someone outside the tower: what it grows by
    private float stoodSeconds;
    private double pressure = -1;

    public GateDefinition Gate => kit.Gate;
    public IslandController Island { get; private set; }
    public IslandController SpreadIsland { get; private set; }
    public int Stage { get; private set; }
    public EnemyController Guardian => guardian;
    public string Name { get; }

    public int GuardianLevel => guardian ? guardian.Stats.CombatLevel : 0;

    public float Seconds => Time.time - started;

    private BreakRun(RaidManager raid, Kit kit)
    {
        this.raid = raid;
        this.kit = kit;
        root = new GameObject("Break");
        Name = NameOf(kit.Gate);
    }

    /// <summary>"A C-rank break: Jarl Rimebeard".</summary>
    public static string NameOf(GateDefinition gate) =>
        string.Format(gate.Red ? Localization.UI_BREAK_NAME_RED : Localization.UI_BREAK_NAME, gate.RankName, gate.Part?.Boss?.Name ?? "");

    /// <summary>
    ///     The break comes out at <paramref name="spot"/> on <paramref name="island"/>: its guardian and its horde. Null
    ///     when the guardian's model is not in the kit.
    /// </summary>
    public static BreakRun Open(RaidManager raid, Kit kit, IslandController island, Vector3 spot, int expected)
    {
        var run = new BreakRun(raid, kit) { Island = island };
        var part = kit.Gate.Part;
        run.guardian = kit.Make(part.Boss.Model, spot, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f), part.Boss.Scale, run.root.transform);
        if (!run.guardian)
        {
            run.Close();
            return null;
        }
        run.guardian.Island = island;
        run.guardian.KeepIsland = true;
        run.guardian.StandsGuard = true;
        run.guardian.AutomaticRespawn = false;
        run.guardian.MergeDamage = true;
        run.guardian.TowerMonster = true;
        var movement = run.guardian.GetComponent<EnemyMovementController>();
        if (movement) movement.KeepBody = true;
        run.Rescale(Mathf.Max(1, expected));
        run.SpawnHorde(island, spot, HordeSize);
        run.started = Time.time;
        current = run;
        return run;
    }

    /// <summary>
    ///     The guardian's numbers for the raiders there are: raiders come in over a raid (auto join first, the rest
    ///     as they type), so it grows with them, keeping the share of its health it had. Never smaller once a fight
    ///     is on.
    /// </summary>
    public void Rescale(int raiders)
    {
        if (!guardian || guardian.Stats == null || guardian.Stats.IsDead) return;
        var p = TowerPressure.Of(Mathf.Max(1, raiders), 1.0);
        if (Math.Abs(p - pressure) < 0.02) return;
        var hurt = pressure > 0 && guardian.Stats.Health.CurrentValue < guardian.Stats.Health.MaxValue;
        if (hurt && p < pressure) return;
        var share = guardian.Stats.Health.MaxValue > 0 ? guardian.Stats.Health.CurrentValue / (double)guardian.Stats.Health.MaxValue : 1;
        pressure = p;
        guardian.ApplyRuntimeDefinition(Tower.Boss(Gate.Part, p), Gate.Part.Boss.Name, 0f);
        // the stages it grew keep: fresh numbers would have dropped them
        for (var i = 0; i < Stage; i++) guardian.Enrage(StageInterval, StagePower);
        if (hurt) guardian.Stats.Health.CurrentValue = Math.Max(1, (int)Math.Round(guardian.Stats.Health.MaxValue * share));
    }

    private void SpawnHorde(IslandController island, Vector3 around, int count)
    {
        var part = Gate.Part;
        if (part.Enemies.Length == 0) return;
        var p = TowerPressure.Of(Mathf.Max(1, raid.Raiders.Count), 1.0);
        var mask = NavMeshHelper.AreaMaskAt(around);
        var hasCentre = UnityEngine.AI.NavMesh.SamplePosition(around, out var centre, 6f, mask);
        var path = new UnityEngine.AI.NavMeshPath();
        for (var i = 0; i < count; i++)
        {
            var kind = part.Enemies[(horde.Count + i) % part.Enemies.Length];
            var at = hasCentre ? centre.position : around;
            // somewhere round it players can walk to: the nearest navmesh alone stood them on rock tops and scraps
            // joined to nothing, out of reach (wcorbee's break on Discord, 2026-12-18)
            for (var tryAt = 0; tryAt < 6; tryAt++)
            {
                var angle = (i + 0.5f) / count * Mathf.PI * 2f + UnityEngine.Random.Range(-0.3f, 0.3f) + tryAt * 0.9f;
                var radius = UnityEngine.Random.Range(5f, 11f) * (1f - tryAt * 0.12f);
                var want = around + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                if (!UnityEngine.AI.NavMesh.SamplePosition(want, out var hit, 6f, mask)) continue;
                if (hasCentre && (!UnityEngine.AI.NavMesh.CalculatePath(centre.position, hit.position, mask, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete)) continue;
                at = hit.position;
                break;
            }
            var enemy = kit.Make(kind.Model, at, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f), kind.Scale > 0 ? kind.Scale : 1f, root.transform);
            if (!enemy) continue;
            enemy.Island = island;
            enemy.KeepIsland = true;
            enemy.AutomaticRespawn = false;
            enemy.TowerMonster = true;
            enemy.ApplyRuntimeDefinition(Tower.Enemy(part, kind, p), kind.Name, 0f);
            horde.Add(enemy);
        }
    }

    /// <summary>One frame: its growth, its spread, its monsters going for players, the guardian's moves.</summary>
    public void Update()
    {
        if (!guardian || guardian.Stats.IsDead) return;

        if (Time.time >= nextCalmCheck)
        {
            nextCalmCheck = Time.time + 1f;
            Calm = NobodyOutside();
        }
        if (!Calm) stoodSeconds += Time.deltaTime;

        // a stage every few minutes it stands with someone outside the tower
        var stage = Mathf.FloorToInt(stoodSeconds / StageSeconds);
        if (stage > Stage)
        {
            Stage = stage;
            guardian.Enrage(StageInterval, StagePower);
            SpawnHorde(Island, guardian.transform.position, HordePerStage);
            if (Stage == SpreadStage) Spread();
            else Announce(Localization.MSG_BREAK_GROWS, Gate.Part.Boss.Name, Stage + 1);
        }

        if (Time.time >= nextLook)
        {
            nextLook = Time.time + 0.5f;
            Notice();
        }

        // the guardian's moves once raiders fight it
        if (moves == null && guardian.InCombat) moves = new BossKit(guardian, Gate.Part, null, Fighters, AnnounceFight);
        moves?.Update();
    }

    // a second horde on another island the raid could be on
    private void Spread()
    {
        var islands = GameManager.Instance ? GameManager.Instance.Islands.All : null;
        var choices = new List<IslandController>();
        if (islands != null)
            foreach (var i in islands)
                if (i && i != Island && !i.EventOnly && !i.Locked && i.SpawnPositionTransform) choices.Add(i);
        if (choices.Count == 0) return;
        SpreadIsland = choices[UnityEngine.Random.Range(0, choices.Count)];
        SpawnHorde(SpreadIsland, SpreadIsland.SpawnPosition, SpreadHorde);
        Announce(Localization.MSG_BREAK_SPREADS, Gate.Part.Boss.Name, SpreadIsland.Identifier);
    }

    // idle monsters of the break go for players near them on their island (raiders or not), a couple on one at most
    private void Notice()
    {
        var game = GameManager.Instance;
        if (!game || game.Players == null) return;
        var on = new Dictionary<PlayerController, int>();
        foreach (var e in horde)
            if (e && e.Stats != null && !e.Stats.IsDead && e.InCombat && e.TargetPlayer)
            {
                on.TryGetValue(e.TargetPlayer, out var n);
                on[e.TargetPlayer] = n + 1;
            }

        var players = game.Players.GetAllPlayers();
        foreach (var e in horde)
        {
            if (!e || e.Stats == null || e.Stats.IsDead || e.InCombat || !e.gameObject.activeInHierarchy) continue;
            PlayerController seen = null;
            var nearest = NoticeMeters * NoticeMeters;
            foreach (var p in players)
            {
                if (!p || p.isDestroyed || p.Stats.IsDead || p.Island != e.Island || p.HeldForEvents && !p.raidHandler.InRaid) continue;
                on.TryGetValue(p, out var n);
                if (n >= NoticeCap) continue;
                var d = (p.Position - e.transform.position).sqrMagnitude;
                if (d < nearest) { nearest = d; seen = p; }
            }
            if (!seen) continue;
            e.Notice(seen);
            on.TryGetValue(seen, out var c);
            on[seen] = c + 1;
        }

        // the guardian goes for the nearest raider when none fights it
        if (!guardian.InCombat)
        {
            PlayerController raider = null;
            var nearest = 20f * 20f;
            foreach (var p in raid.Raiders)
            {
                if (!p || p.Stats.IsDead) continue;
                var d = (p.Position - guardian.transform.position).sqrMagnitude;
                if (d < nearest) { nearest = d; raider = p; }
            }
            if (raider) guardian.Notice(raider);
        }
    }

    private List<PlayerController> Fighters()
    {
        var list = new List<PlayerController>();
        foreach (var p in raid.Raiders) if (p && !p.isDestroyed && !p.Stats.IsDead) list.Add(p);
        return list;
    }

    /// <summary>Whom a raider goes for: a monster of the horde on them or near, then the guardian.</summary>
    public EnemyController NextTarget(PlayerController player)
    {
        if (!player) return null;
        EnemyController best = null;
        var nearest = 8f * 8f;
        foreach (var e in horde)
        {
            if (!e || e.Stats == null || e.Stats.IsDead || e.Island != player.Island) continue;
            var d = (e.transform.position - player.Position).sqrMagnitude;
            if (e.TargetPlayer == player) d *= 0.25f;
            if (d < nearest) { nearest = d; best = e; }
        }
        if (best) return best;
        return guardian && !guardian.Stats.IsDead ? guardian : null;
    }

    public int HordeLeft()
    {
        var n = 0;
        foreach (var e in horde) if (e && e.Stats != null && !e.Stats.IsDead) n++;
        return n;
    }

    // every player (not the dev test bots) is in the tower, or there is nobody at all
    private static bool NobodyOutside()
    {
        var game = GameManager.Instance;
        if (!game || game.Players == null) return false;
        foreach (var p in game.Players.GetAllPlayers())
            if (p && !p.IsBot && !p.Climbing) return false;
        return true;
    }

    /// <summary>The break is over (won, timed out, stopped): everything that came out goes.</summary>
    public void Close()
    {
        moves?.End();
        moves = null;
        if (root) UnityEngine.Object.Destroy(root, guardian && guardian.Stats != null && guardian.Stats.IsDead ? 4f : 0f);
        kit?.Destroy();
        if (current == this) current = null;
    }

    // the boss's calls for help and its rage go with the tower bosses' switch too
    private static void AnnounceFight(string message, object[] args)
    {
        var game = GameManager.Instance;
        if (game && !game.HasMessageFilter("TowerFight")) Announce(message, args);
    }

    private static void Announce(string message, params object[] args)
    {
        var game = GameManager.Instance;
        if (!game || game.RavenBot == null || game.HasMessageFilter("RaidResult")) return;
        var texts = new object[args.Length];
        for (var i = 0; i < args.Length; i++) texts[i] = args[i]?.ToString() ?? "";
        game.RavenBot.Announce(message, texts);
    }
}
