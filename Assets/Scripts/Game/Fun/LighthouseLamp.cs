using UnityEngine;

/// <summary>
/// The lamp of Madgarou's Lantern, the lighthouse on Home's coast (a tribute to Madgarou, 2026-12-03: "who has kept the
/// light on for us since 2020"). It lights at dusk and goes out in the morning, the beam turning slowly over the sea.
/// No light in potato mode or with graphics off. Made by tools/easter-eggs/world-gags.cs.
/// </summary>
public sealed class LighthouseLamp : MonoBehaviour
{
    [Tooltip("What turns: holds the beam.")]
    public Transform Turner;
    [Tooltip("The lights and the glowing glass, on while lit.")]
    public GameObject[] Lit = new GameObject[0];
    [Tooltip("Degrees a second.")]
    public float TurnSpeed = 24f;
    [Tooltip("Lit when the daylight (0 at night, 1 at noon) is under this.")]
    public float LightBelow = 0.35f;

    private DayNightCycle cycle;
    private bool? on;
    private float nextLook;

    private void Update()
    {
        if (Time.unscaledTime >= nextLook)
        {
            nextLook = Time.unscaledTime + 1f;
            if (!cycle) cycle = FindAnyObjectByType<DayNightCycle>();
            var game = GameManager.Instance;
            var dark = cycle ? cycle.Daylight < LightBelow : false;
            Set(dark && GraphicsToggler.GraphicsEnabled && !(game && game.PotatoMode));
        }
        if (on == true && Turner) Turner.Rotate(0f, TurnSpeed * Time.deltaTime, 0f, Space.World);
    }

    private void Set(bool lit)
    {
        if (on == lit) return;
        on = lit;
        foreach (var go in Lit) if (go) go.SetActive(lit);
    }
}
