using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     The ground under a pet. A plain raycast took the first thing it hit, and 13 cosmetic pets (the Halloween monster
///     pets, the octopuses) carry a solid capsule: the ray landed on the pet's own head, the pet stepped up onto it, and
///     again, until its top passed the ray's start and it dropped to the floor to climb again (Admiral_Ner's "pets dance
///     party" on Discord, 2026-12-19). Pets, players, enemies and anything with a rigidbody (projectiles) are not ground.
/// </summary>
public static class PetGround
{
    public const int Layers = 25556799;   // what the navmesh is baked from: the ground people walk on

    private static readonly RaycastHit[] hits = new RaycastHit[16];
    private static readonly Dictionary<Collider, bool> isGround = new Dictionary<Collider, bool>();

    /// <summary>The highest walkable surface below <paramref name="from"/> within <paramref name="length"/> metres.</summary>
    public static bool Find(Vector3 from, float length, out float y)
    {
        var count = Physics.RaycastNonAlloc(from, Vector3.down, hits, length, Layers, QueryTriggerInteraction.Ignore);
        var best = float.MaxValue;
        y = 0f;
        for (var i = 0; i < count; i++)
        {
            var hit = hits[i];
            if (hit.distance >= best || !IsGround(hit.collider)) continue;
            best = hit.distance;
            y = hit.point.y;
        }
        return best < float.MaxValue;
    }

    private static bool IsGround(Collider c)
    {
        if (!c) return false;
        if (isGround.TryGetValue(c, out var ground)) return ground;
        ground = !c.attachedRigidbody
            && !c.GetComponentInParent<PetController>(true)
            && !c.GetComponentInParent<BattlePetController>(true)
            && !c.GetComponentInParent<PlayerController>(true)
            && !c.GetComponentInParent<EnemyController>(true);
        if (isGround.Count > 4096) isGround.Clear();
        isGround[c] = ground;
        return ground;
    }
}
