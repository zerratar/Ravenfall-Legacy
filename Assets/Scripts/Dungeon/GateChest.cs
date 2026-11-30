using UnityEngine;

/// <summary>
///     A chest in a vault gate (docs/tower-worlds-proposal.md section 16): it stands on one of the place's empty monster
///     spots, and a player of the gate who stands at it for <see cref="OpenSeconds"/> opens it (nobody types anything:
///     players walk to the chests of the rooms they have reached, DungeonHandler). The Mangrove treasure chest's look,
///     its lid swinging back as it opens. The vault's chests opened decide its extra reward rolls (GateRun).
/// </summary>
public sealed class GateChest : MonoBehaviour
{
    /// <summary>How close a player stands to open it.</summary>
    public const float Reach = 2.2f;

    /// <summary>How long a player stands at it before it opens.</summary>
    public const float OpenSeconds = 2f;

    private const float LidOpen = -110f;

    /// <summary>The room of the gate's route it stands in, or -1 in an open place.</summary>
    public int Zone { get; private set; } = -1;

    public bool Opened { get; private set; }

    private Transform lid;
    private float work;
    private float lidSwing;

    public Vector3 Position => transform.position;

    /// <summary>A chest at <paramref name="spot"/>, or null when its look is missing.</summary>
    public static GateChest Make(Vector3 spot, int zone, Transform parent)
    {
        var prefab = Resources.Load<GameObject>("Mangrove/Treasure Chest");
        if (!prefab) return null;
        if (UnityEngine.AI.NavMesh.SamplePosition(spot, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas)) spot = hit.position;
        var go = Instantiate(prefab, spot, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), parent);
        go.name = "Gate Chest";
        var chest = go.AddComponent<GateChest>();
        chest.Zone = zone;
        foreach (var t in go.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("SM_Prop_Chest_Lid")) chest.lid = t;
        // nothing walks into it or stops a click on the ground near it
        foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
        return chest;
    }

    /// <summary>A player stands at it for a moment: true the moment it opens.</summary>
    public bool Work(PlayerController player, float seconds)
    {
        if (Opened || !player) return false;
        work += seconds;
        if (work < OpenSeconds) return false;
        Opened = true;
        GameSounds.Play(SoundKind.CoinPickup, Position, 0.7f, 0f, player);
        CombatPaths.Word(player, Localization.UI_GATE_CHEST_OPENED, new Color(1f, 0.85f, 0.35f));
        return true;
    }

    private void Update()
    {
        if (!Opened || !lid || lidSwing >= 1f) return;
        lidSwing = Mathf.MoveTowards(lidSwing, 1f, Time.deltaTime * 1.5f);
        lid.localRotation = Quaternion.Euler(Mathf.SmoothStep(0f, LidOpen, lidSwing), 0f, 0f);
    }
}
