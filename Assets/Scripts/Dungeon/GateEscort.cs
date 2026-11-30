using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     The lost villager of an escort gate (docs/tower-worlds-proposal.md section 16): a person of the gate floor's town
///     who walks out with the group, a few steps behind it. Monsters near them go for them (GateRun picks them,
///     EnemyController.SetEscortTarget), the players go for those monsters first (DungeonHandler), and they get a breath
///     back while nothing is on them. Brought out alive (the guardian falls with them standing), the group gets the
///     rescue's extra rolls; if they fall, the gate goes on without it.
///     The look is a player model with a random appearance, every script of it taken off before it wakes, so only
///     its animator and its navmesh agent run (the world tower's statue is cast the same way).
/// </summary>
public sealed class GateEscort : MonoBehaviour
{
    /// <summary>A monster's blow takes this share of their health (a red gate's a little more).</summary>
    public const float BlowShare = 2.5f;
    public const float RedBlowShare = 3.5f;

    /// <summary>Health a second back while no monster is on them.</summary>
    public const float Recovery = 1f;

    /// <summary>At most this many monsters go for them at once.</summary>
    public const int MaxOnThem = 2;

    /// <summary>How far monsters see them.</summary>
    public const float NoticeMeters = 12f;

    private const float FollowBehind = 2.5f;
    private const float WalkSpeed = 3.2f;

    private static readonly string[] Names = { "Mira", "Tobin", "Elsa", "Brann", "Pip", "Hollis", "Wren", "Odo", "Greta", "Fennick" };

    public string PersonName { get; private set; } = "";

    /// <summary>Their health in percent, 0 when they fell.</summary>
    public float Health { get; private set; } = 100f;

    public bool Alive => Health > 0f;

    public bool Red;

    private UnityEngine.AI.NavMeshAgent agent;
    private readonly List<Animator> animators = new List<Animator>();
    private float lastHit = -10f;
    private float nextStep;
    private bool moving;

    /// <summary>
    ///     A lost villager at <paramref name="spot"/>, or null when the player model could not be made (the gate is a
    ///     plain boss gate then).
    /// </summary>
    public static GateEscort Make(GameManager game, Vector3 spot, Transform parent)
    {
        if (!game || game.Players == null) return null;
        var holder = new GameObject("Lost villager (asleep)");
        holder.SetActive(false);
        try
        {
            var field = typeof(PlayerManager).GetField("playerControllerPrefab", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var prefab = field != null ? field.GetValue(game.Players) as GameObject : null;
            if (!prefab) return null;
            var copy = Instantiate(prefab, holder.transform);
            copy.name = "Lost Villager";
            if (!copy.GetComponentInChildren<SyntyPlayerAppearance>(true)) return null;

            // every script but the look goes before it wakes: it must never register as a player or run a
            // player's code. The look (and its mesh combiner) stays: it colours the skin, eyes and hair and merges
            // the parts once it is awake, as on a player
            for (var pass = 0; pass < 4; pass++)
            {
                var left = 0;
                foreach (var b in copy.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (!b || b is SyntyPlayerAppearance || b is MTAssets.SkinnedMeshCombiner) continue;
                    left++;
                    DestroyImmediate(b);
                }
                if (left == 0) break;
            }
            foreach (var c in copy.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var r in copy.GetComponentsInChildren<Rigidbody>(true)) r.isKinematic = true;

            if (UnityEngine.AI.NavMesh.SamplePosition(spot, out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas)) spot = hit.position;
            // awake now, where they stand
            copy.transform.SetParent(parent, false);
            copy.transform.SetPositionAndRotation(spot, Quaternion.identity);
            var look = copy.GetComponentInChildren<SyntyPlayerAppearance>(true);
            look.SetAppearance(RavenNest.SDK.BotPlayerGenerator.GenerateRandomSyntyAppearance(), () => Dress(game, look), false);

            var escort = copy.AddComponent<GateEscort>();
            escort.PersonName = Names[Random.Range(0, Names.Length)];
            // now and then the old dungeon's namesake, lost in a gate this time
            if (Random.value < 0.05f) escort.PersonName = "Luna";
            return escort;
        }
        catch (System.Exception exc)
        {
            Shinobytes.Debug.LogWarning("Gate: the lost villager could not be made: " + exc.Message);
            return null;
        }
        finally
        {
            if (holder) Destroy(holder);
        }
    }

    // plain clothes of a few kinds (nothing a villager would not wear), put on the way a player's items are
    private static readonly string[][] Outfits =
    {
        new[] { "Footpad Tunic", "Scout Trousers" },
        new[] { "Cutpurse Tunic", "Hunter Trousers" },
        new[] { "Apprentice Robe", "Apprentice Robe Skirt" },
        new[] { "Prowler Tunic", "Tracker Trousers" },
    };

    private static void Dress(GameManager game, SyntyPlayerAppearance look)
    {
        if (!look || !game || game.Items == null) return;
        var outfit = Outfits[Random.Range(0, Outfits.Length)];
        var male = look.Gender == RavenNest.Models.Gender.Male;
        foreach (var name in outfit)
        {
            try
            {
                RavenNest.Models.Item item = null;
                foreach (var i in game.Items.GetItems()) if (i.Name == name) { item = i; break; }
                if (item == null) continue;
                var controller = game.Items.Create(item, male);
                if (!controller) continue;
                controller.transform.SetParent(look.transform, false);
                look.Equip(controller);
                if (controller && controller.transform.parent != look.transform)
                    controller.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            catch (System.Exception exc)
            {
                Shinobytes.Debug.LogWarning("Gate: the lost villager's " + name + ": " + exc.Message);
            }
        }
        if (look.useMeshCombiner) look.Optimize(null, false);
    }

    private void Awake()
    {
        agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        GetComponentsInChildren(true, animators);
    }

    private void Start()
    {
        if (agent)
        {
            agent.enabled = true;
            agent.speed = WalkSpeed;
            agent.stoppingDistance = 1f;
            if (UnityEngine.AI.NavMesh.SamplePosition(transform.position, out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas)) agent.Warp(hit.position);
        }
    }

    /// <summary>A monster's blow: true when it was the one that felled them.</summary>
    public bool TakeBlow()
    {
        if (!Alive) return false;
        lastHit = Time.time;
        Health = Mathf.Max(0f, Health - (Red ? RedBlowShare : BlowShare));
        if (Alive) return false;
        Fall();
        return true;
    }

    private void Fall()
    {
        if (agent && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
        foreach (var a in animators)
        {
            if (!a) continue;
            a.SetBool("Moving", false);
            a.SetBool("Dead", true);
            a.SetTrigger("Died");
        }
    }

    /// <summary>A few steps behind <paramref name="group"/> (the group's middle), toward where it came from.</summary>
    public void Follow(Vector3 group)
    {
        if (!Alive || !agent || !agent.enabled || !agent.isOnNavMesh || Time.time < nextStep) return;
        nextStep = Time.time + 0.5f;
        var away = transform.position - group;
        away.y = 0f;
        var want = away.sqrMagnitude > 0.01f ? group + away.normalized * FollowBehind : group;
        if ((want - transform.position).sqrMagnitude < 2f) return;
        agent.SetDestination(want);
    }

    private void Update()
    {
        if (!Alive) return;
        if (Time.time - lastHit > 3f) Health = Mathf.Min(100f, Health + Recovery * Time.deltaTime);
        var walking = agent && agent.enabled && agent.velocity.sqrMagnitude > 0.05f;
        if (walking == moving) return;
        moving = walking;
        foreach (var a in animators) if (a) a.SetBool("Moving", walking);
    }
}
