using System.Collections.Generic;
using RavenNest.Combat;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
///     The Emperor's move (<see cref="TowerBoss.Shades"/>; Solarius, tower floor 9): instead of a spit he pulls the sun
///     down on the ring. Patches of shade show on the ground first; whoever is in one when it lands is not touched, the
///     others are burned. The fighters run for the nearest by themselves (TowerManager.UpdateKit and <see cref="BossKit"/>
///     send them), but for the one who holds him, and now and then one is too slow.
/// </summary>
public sealed class TowerBossShades
{
    /// <summary>Seconds from the first shade on the ground to the sun.</summary>
    public const float Warning = 3.4f;
    public const float Radius = 3.1f;
    // how far from the boss the shades may lie
    private const float Nearest = 6.5f, Farthest = 15f;

    private static readonly Color ShadeColor = new Color(0.22f, 0.30f, 0.95f, 1f);
    private static readonly Color SunColor = new Color(1f, 0.70f, 0.15f, 1f);

    private readonly List<Vector3> shades = new List<Vector3>();
    private readonly List<(GameObject mark, Material material)> marks = new List<(GameObject, Material)>();
    private GameObject sunMark;
    private Material sunMaterial;
    private Vector3 centre;
    private float landAt = -1f, startedAt;

    /// <summary>The sun is on its way down.</summary>
    public bool Active => landAt >= 0f;
    public float LandAt => landAt;

    /// <summary>He raises his hand: <paramref name="count"/> shades fall round the ring.</summary>
    public void Begin(EnemyController boss, TowerFloor floor, int count)
    {
        Clear();
        startedAt = Time.time;
        landAt = Time.time + Warning;
        centre = boss.transform.position;
        var noon = floor ? floor.GetComponentInChildren<TowerNoon>() : null;
        // behind the pillars of the ring, where there are any
        if (noon)
        {
            var near = new List<Vector3>();
            foreach (var t in noon.Shades) if (t && Flat(t.position - centre) < Farthest + 4f) near.Add(t.position);
            while (near.Count > 0 && shades.Count < count)
            {
                var i = Random.Range(0, near.Count);
                TryAdd(near[i]);
                near.RemoveAt(i);
            }
        }
        // and anywhere round the boss for the rest, spread out
        var turn = Random.Range(0f, 360f);
        for (var tries = 0; tries < 60 && shades.Count < count; tries++)
        {
            var a = Quaternion.Euler(0f, turn + tries * 137.5f, 0f) * Vector3.forward;
            TryAdd(centre + a * Random.Range(Nearest, tries < 30 ? 10.5f : Farthest));
        }
        // no room at all (a corridor): the one safe place is anywhere but in front of him
        if (shades.Count == 0) shades.Add(centre - boss.transform.forward * 4f);

        foreach (var s in shades)
        {
            var mark = TowerBossFx.Telegraph(s, Radius, ShadeColor, out var material);
            marks.Add((mark, material));
        }
        sunMark = TowerBossFx.Telegraph(centre, Farthest + 3f, SunColor, out sunMaterial);
        if (noon && SettingsApplier.BossEffects) noon.Strike(centre, Warning);
    }

    private void TryAdd(Vector3 at)
    {
        if (!NavMesh.SamplePosition(at, out var on, 2.5f, NavMesh.AllAreas) || Mathf.Abs(on.position.y - centre.y) > 2.5f) return;
        if (Flat(on.position - centre) < Nearest * 0.8f) return;
        foreach (var other in shades) if (Flat(other - on.position) < Radius * 2.1f) return;
        // one that can be run to straight away
        if (NavMesh.Raycast(centre, on.position, out _, NavMesh.AllAreas) && shades.Count > 1) return;
        shades.Add(on.position);
    }

    /// <summary>One frame: true on the one the sun lands (who is hit is the caller's: <see cref="Safe"/>).</summary>
    public bool Update()
    {
        if (landAt < 0f) return false;
        var k = (Time.time - startedAt) / Warning;
        // the shades are full from the start: they are where to stand, the light around them fills up
        foreach (var m in marks) TowerBossFx.Fill(m.material, 1f);
        TowerBossFx.Fill(sunMaterial, k);
        if (Time.time < landAt) return false;
        landAt = -1f;
        foreach (var m in marks) TowerBossFx.Land(m.mark, m.material, 0.5f);
        marks.Clear();
        TowerBossFx.Land(sunMark, sunMaterial, 0.35f);
        TowerBossFx.SlamImpact(centre, Farthest * 0.7f, new Color(1f, 0.86f, 0.5f, 0.8f));
        return true;
    }

    /// <summary>Whether someone at <paramref name="at"/> stands in a shade.</summary>
    public bool Safe(Vector3 at)
    {
        foreach (var s in shades) if (Flat(at - s) <= Radius + 0.35f) return true;
        return false;
    }

    /// <summary>
    ///     Where in the nearest shade someone at <paramref name="at"/> should stand: a little into it on their own side, so
    ///     a crowd fills the shade instead of piling up in its middle.
    /// </summary>
    public Vector3 ShelterFor(Vector3 at)
    {
        var best = shades.Count > 0 ? shades[0] : centre;
        foreach (var s in shades) if (Flat(at - s) < Flat(at - best)) best = s;
        var to = at - best;
        to.y = 0f;
        return best + (to.sqrMagnitude > 0.01f ? to.normalized : Vector3.forward) * Mathf.Min(to.magnitude, Random.Range(0.4f, Radius - 0.9f));
    }

    /// <summary>
    ///     Off with everybody: all but the one who holds him (<paramref name="holding"/>) run for the nearest shade; now and
    ///     then one does not see it coming (<see cref="TowerBoss.ShadeMissed"/>).
    /// </summary>
    public void Send(IEnumerable<PlayerController> group, PlayerController holding)
    {
        foreach (var p in group)
        {
            if (!p || p.isDestroyed || p.Stats.IsDead || p == holding || Random.value < TowerBoss.ShadeMissed) continue;
            p.TakeShelter(ShelterFor(p.Position), landAt + 0.15f);
        }
    }

    /// <summary>The sun has landed: whoever is still out in it is burned, but for the one who holds him (he shades them himself).</summary>
    public void Burn(EnemyController boss, List<PlayerController> group, double share)
    {
        var holding = boss.TargetPlayer;
        foreach (var p in group)
        {
            if (!p || p.isDestroyed || p.Stats.IsDead || p == holding || Safe(p.Position)) continue;
            if (Substitutions.TryEscape(p, p.Position, 1f, group)) continue;
            var damage = Mathf.Max(1, (int)(GameMath.CalculateMeleeDamage(boss, p) * (float)share));
            damage = Mathf.Max(1, (int)TowerPressure.AreaBlow(damage, p.Stats.Health.MaxValue / p.SyncHealthScale, share));
            p.TakeDamage(boss, damage);
        }
    }

    /// <summary>The fight is over: the marks go.</summary>
    public void Clear()
    {
        foreach (var m in marks) TowerBossFx.Remove(m.mark, m.material);
        marks.Clear();
        if (landAt >= 0f) TowerBossFx.Remove(sunMark, sunMaterial);
        shades.Clear();
        landAt = -1f;
    }

    private static float Flat(Vector3 d) => new Vector2(d.x, d.z).magnitude;
}
