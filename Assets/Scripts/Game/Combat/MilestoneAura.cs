using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     Milestone auras (the balance review of 2026-12-01, Luan's idea: "something that makes you stand out a bit on the
///     screen"): a ring of light at a character's feet from its highest combat skill. Bronze from 250, silver from 500,
///     gold from 750, and at 999 one that slowly runs through the colors, a little wider. The ring is the gate
///     portal's ground ring (Ravenfall/GatePortal, its mode 2: two thin circles and turning marks), small and faint.
///     Refreshed every few seconds like the Legendary glow; it has a setting (Graphics, "Milestone auras", on by
///     default) and is off in potato mode and with graphics off.
/// </summary>
public static class MilestoneAura
{
    /// <summary>The levels (in any one combat skill) each aura is for.</summary>
    public static readonly int[] Levels = { 250, 500, 750, 999 };

    private static readonly Color[] Colors =
    {
        new Color(0.86f, 0.52f, 0.25f), // bronze
        new Color(0.78f, 0.86f, 0.95f), // silver
        new Color(1f, 0.8f, 0.3f),      // gold
        Color.white,                    // 999: its own, through the colors
    };

    private const float RefreshSeconds = 3f;
    private static float refreshTimer;
    private static readonly Dictionary<PlayerController, Ring> rings = new Dictionary<PlayerController, Ring>();

    private sealed class Ring
    {
        public GameObject Object;
        public Material Material;
        public int Tier;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        rings.Clear();
        refreshTimer = 0f;
    }

    /// <summary>The setting on, not in potato mode, with graphics on.</summary>
    public static bool Enabled
    {
        get
        {
            var game = GameManager.Instance;
            return SettingsApplier.MilestoneAuras && GraphicsToggler.GraphicsEnabled && !(game && game.PotatoMode);
        }
    }

    /// <summary>The aura a level earns: 0 for none, 1 bronze, 2 silver, 3 gold, 4 the 999 one.</summary>
    public static int TierOf(int highestCombatLevel)
    {
        var tier = 0;
        for (var i = 0; i < Levels.Length; i++) if (highestCombatLevel >= Levels[i]) tier = i + 1;
        return tier;
    }

    /// <summary>A character's highest combat skill (what its aura is for).</summary>
    public static int HighestCombatLevel(PlayerController player)
    {
        var s = player ? player.Stats : null;
        if (s == null) return 0;
        return Mathf.Max(Mathf.Max(s.Attack.Level, s.Defense.Level, s.Strength.Level, s.Health.Level),
            Mathf.Max(s.Ranged.Level, s.Magic.Level, s.Healing.Level, s.Slayer.Level));
    }

    /// <summary>Once a frame (GameManager): every few seconds each player's aura is what its levels say; the 999 one turns its color every frame.</summary>
    public static void Update(float deltaTime)
    {
        // the 999 aura runs through the colors, slowly
        foreach (var ring in rings.Values)
        {
            if (ring.Tier != Levels.Length || !ring.Material) continue;
            var c = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.05f, 1f), 0.45f, 1f);
            ring.Material.SetColor("_Color", c);
        }

        refreshTimer += deltaTime;
        if (refreshTimer < RefreshSeconds) return;
        refreshTimer = 0f;
        var game = GameManager.Instance;
        if (!game || game.Players == null) return;
        var on = Enabled;
        var seen = new HashSet<PlayerController>();
        foreach (var player in game.Players.GetAllPlayers())
        {
            if (!player) continue;
            seen.Add(player);
            Refresh(player, on ? TierOf(HighestCombatLevel(player)) : 0);
        }
        // the rings of players who left go with them (they are their children); forget them
        if (rings.Count > seen.Count)
        {
            var gone = new List<PlayerController>();
            foreach (var p in rings.Keys) if (!p || !seen.Contains(p)) gone.Add(p);
            foreach (var p in gone)
            {
                if (rings[p].Object) Object.Destroy(rings[p].Object);
                if (rings[p].Material) Object.Destroy(rings[p].Material);
                rings.Remove(p);
            }
        }
    }

    private static void Refresh(PlayerController player, int tier)
    {
        rings.TryGetValue(player, out var ring);
        if (tier <= 0)
        {
            if (ring != null && ring.Object) ring.Object.SetActive(false);
            return;
        }

        if (ring == null || !ring.Object)
        {
            var template = Resources.Load<Material>("GatePortal");
            if (!template || !template.shader || !template.shader.isSupported) return;
            var go = new GameObject("Milestone Aura");
            go.transform.SetParent(player.transform, false);
            go.transform.localPosition = Vector3.up * 0.07f;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.layer = player.gameObject.layer;
            go.AddComponent<MeshFilter>().sharedMesh = Quad;
            var renderer = go.AddComponent<MeshRenderer>();
            var material = new Material(template) { name = "Milestone Aura", hideFlags = HideFlags.DontSave };
            material.SetFloat("_Mode", 2f);
            material.SetFloat("_Seed", Random.Range(0f, 90f));
            material.SetFloat("_Fade", 1f);
            material.SetFloat("_Broken", 0f);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            rings[player] = ring = new Ring { Object = go, Material = material, Tier = 0 };
        }

        if (!ring.Object.activeSelf) ring.Object.SetActive(true);
        if (ring.Tier == tier) return;
        ring.Tier = tier;
        // a little wider with each one, and brighter at the top
        var size = 1.5f + 0.15f * tier;
        ring.Object.transform.localScale = new Vector3(size, size, 1f);
        ring.Material.SetColor("_Color", Colors[tier - 1]);
        ring.Material.SetFloat("_Bright", tier == Levels.Length ? 0.6f : 0.3f + 0.07f * tier);
    }

    private static Mesh quad;

    private static Mesh Quad
    {
        get
        {
            if (quad) return quad;
            quad = new Mesh { name = "Milestone Aura Quad", hideFlags = HideFlags.DontSave };
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            quad.RecalculateNormals();
            quad.RecalculateBounds();
            return quad;
        }
    }
}
