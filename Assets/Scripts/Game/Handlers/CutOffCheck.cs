using UnityEngine;
using UnityEngine.AI;

/// <summary>
///     Notices a player standing on a patch of walkable ground joined to nothing, and finds the proper ground beside it.
///     The places have such patches on top of their doorways and ledges (the Ice Vault has 18, some 3.5 m up): a player
///     set down on one had monsters in reach or a boss as target, so the "no way to anything" rescue never came, and
///     stood up there for the rest of the part (Admiral_Ner on Discord, 2026-12-20, floor 2 part 7).
/// </summary>
public sealed class CutOffCheck
{
    private const float Every = 2.5f;
    // a place found good is good for this long: most players stand and fight, and need no new look every time
    private const float GoodFor = 30f;

    private static readonly float[] Rings = { 1.5f, 3f, 4.5f, 6f, 9f };
    private static NavMeshPath path;

    private float next, goodUntil;
    private Vector3 last, goodAt;

    /// <summary>
    ///     True when the player has stood still since the last look and has no way to <paramref name="arrival"/> or to
    ///     <paramref name="target"/>; <paramref name="ground"/> is the nearest ground that has one, or the arrival.
    /// </summary>
    public bool IsCutOff(PlayerController player, Vector3 arrival, Vector3? target, out Vector3 ground)
    {
        ground = arrival;
        var now = Time.time;
        if (now < next) return false;
        // each player's looks fall at their own time, not all in one frame
        next = now + Every + Random.value * 0.5f;

        var at = player.Position;
        var stood = (at - last).sqrMagnitude < 0.25f;
        last = at;
        if (!stood) return false;
        if (now < goodUntil && (at - goodAt).sqrMagnitude < 0.25f) return false;

        var mask = NavMeshHelper.AreaMaskAt(at);
        if (NavMesh.SamplePosition(at, out var on, 1f, mask)
            && (Joined(on.position, arrival, mask) || (target.HasValue && Joined(on.position, target.Value, mask))))
        {
            goodAt = at;
            goodUntil = now + GoodFor;
            return false;
        }

        // nothing to measure against (the place's navmesh is on its way in or out)
        if (!NavMesh.SamplePosition(arrival, out _, 3f, mask)) return false;

        foreach (var ring in Rings)
        {
            for (var i = 0; i < 8; i++)
            {
                var angle = i * Mathf.PI / 4f;
                var probe = at + new Vector3(Mathf.Cos(angle) * ring, 0f, Mathf.Sin(angle) * ring);
                // the ground is at the target's height, or the arrival's
                if (target.HasValue && Ground(probe, target.Value.y, arrival, mask, out ground)) return true;
                if (Ground(probe, arrival.y, arrival, mask, out ground)) return true;
            }
        }

        ground = arrival;
        return true;
    }

    private static bool Ground(Vector3 probe, float height, Vector3 arrival, int mask, out Vector3 ground)
    {
        probe.y = height;
        ground = arrival;
        if (!NavMesh.SamplePosition(probe, out var hit, 1.2f, mask) || !Joined(hit.position, arrival, mask)) return false;
        ground = hit.position;
        return true;
    }

    private static bool Joined(Vector3 from, Vector3 to, int mask)
    {
        path ??= new NavMeshPath();
        if (!NavMesh.SamplePosition(to, out var end, 3f, mask)) return false;
        return NavMesh.CalculatePath(from, end.position, mask, path) && path.status == NavMeshPathStatus.PathComplete;
    }
}
