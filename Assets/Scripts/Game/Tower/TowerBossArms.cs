using System.Collections.Generic;
using RavenNest.Combat;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
///     A boss's helpers from below (<see cref="TowerBoss.Arms"/>; Captain Fathom's kraken, tower floor 8): instead of a
///     spit, arms rise out of the sand round the ring and come down across it. Each has its line on the ground first,
///     filling from the edge in as the blow nears; the first goes for the one a spit would go for, the others for anyone
///     else who stands somewhere else. The tower's own fight (TowerManager.UpdateKit) and <see cref="BossKit"/> both run it.
/// </summary>
public sealed class TowerBossArms
{
    /// <summary>Seconds from the lines on the ground to the blow: time enough to see the arms stand up first.</summary>
    public const float Warning = 2.3f;
    /// <summary>Half the width an arm hits on.</summary>
    public const float HalfWidth = 1.9f;
    // how far past the one it goes for an arm reaches, and how long it is at least and at most
    private const float Past = 4f, Shortest = 12f, Longest = 32f;

    private struct Line
    {
        public Vector3 From, To;
        public GameObject Mark;
        public Material Material;
        public TowerBossArm Arm;
    }

    private readonly List<Line> lines = new List<Line>();
    private float landAt = -1f, startedAt;

    /// <summary>The arms are up and have not come down yet.</summary>
    public bool Active => landAt >= 0f;
    public float LandAt => landAt;

    /// <summary>The arms rise: <paramref name="count"/> of them, the first for <paramref name="target"/>.</summary>
    public void Begin(EnemyController boss, TowerFloor floor, int count, PlayerController target, IEnumerable<PlayerController> group)
    {
        Clear();
        startedAt = Time.time;
        landAt = Time.time + Warning;
        var centre = boss.transform.position;
        var angles = new List<float> { Angle(target.Position - centre) };
        // the others go for people on other sides of the boss, or for the emptiest side when everybody is on one
        var rest = new List<PlayerController>();
        foreach (var p in group) if (p && p != target && !p.isDestroyed && !p.Stats.IsDead) rest.Add(p);
        var spots = new List<Vector3> { target.Position };
        while (angles.Count < count)
        {
            var found = false;
            for (var tries = 0; tries < 8 && rest.Count > 0 && !found; tries++)
            {
                var p = rest[Random.Range(0, rest.Count)];
                var a = Angle(p.Position - centre);
                if (!Apart(angles, a, 40f)) continue;
                angles.Add(a);
                spots.Add(p.Position);
                found = true;
            }
            if (found) continue;
            var free = angles[0] + 360f / count * angles.Count + Random.Range(-18f, 18f);
            angles.Add(free);
            spots.Add(centre + Quaternion.Euler(0f, free, 0f) * Vector3.forward * 3f);
        }

        var sea = SettingsApplier.BossEffects && floor ? floor.GetComponentInChildren<TowerSea>() : null;
        for (var i = 0; i < count; i++)
        {
            var outward = Quaternion.Euler(0f, angles[i], 0f) * Vector3.forward;
            var spot = spots[i];
            // out of the sand where the ring ends (or as far out as an arm is long)
            var reach = Longest - Past;
            var edge = spot + outward * reach;
            if (NavMesh.SamplePosition(spot, out var on, 2.5f, NavMesh.AllAreas) && NavMesh.Raycast(on.position, on.position + outward * reach, out var hit, NavMesh.AllAreas)) edge = hit.position + outward * 0.6f;
            if (Flat(edge - spot) < Shortest - Past) edge = spot + outward * (Shortest - Past);
            edge.y = spot.y;
            var to = spot - outward * Past;
            var line = new Line { From = edge, To = to };
            line.Mark = TowerBossFx.TelegraphLine(edge, to, HalfWidth * 2f, TowerBossFx.SlamColor, out line.Material);
            if (sea && sea.Arm && sea.ArmMaterial) line.Arm = TowerBossArm.Rise(sea.Arm, sea.ArmMaterial, edge, to, Warning, i);
            lines.Add(line);
        }
    }

    /// <summary>One frame: true on the one the arms land (who is hit is the caller's: <see cref="Hits"/>).</summary>
    public bool Update()
    {
        if (landAt < 0f) return false;
        var k = (Time.time - startedAt) / Warning;
        foreach (var l in lines) TowerBossFx.Fill(l.Material, k);
        if (Time.time < landAt) return false;
        landAt = -1f;
        foreach (var l in lines)
        {
            TowerBossFx.Land(l.Mark, l.Material, 0.25f);
            TowerBossFx.ArmImpact(l.From, l.To, HalfWidth);
        }
        return true;
    }

    /// <summary>Whether someone at <paramref name="at"/> is under an arm, and where on its line.</summary>
    public bool Hits(Vector3 at, out Vector3 middle)
    {
        foreach (var l in lines)
        {
            var along = l.To - l.From;
            along.y = 0f;
            var d = at - l.From;
            d.y = 0f;
            var t = Mathf.Clamp01(Vector3.Dot(d, along) / Mathf.Max(0.01f, along.sqrMagnitude));
            middle = l.From + along * t;
            if (Flat(at - middle) <= HalfWidth) return true;
        }
        middle = at;
        return false;
    }

    /// <summary>The fight is over, or the arms were called off: the lines go and the arms sink back.</summary>
    public void Clear()
    {
        if (landAt >= 0f)
        {
            foreach (var l in lines)
            {
                TowerBossFx.Remove(l.Mark, l.Material);
                if (l.Arm) l.Arm.Sink();
            }
        }
        lines.Clear();
        landAt = -1f;
    }

    private static float Angle(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
    private static float Flat(Vector3 d) => new Vector2(d.x, d.z).magnitude;

    private static bool Apart(List<float> angles, float a, float least)
    {
        foreach (var other in angles) if (Mathf.Abs(Mathf.DeltaAngle(other, a)) < least) return false;
        return true;
    }
}
