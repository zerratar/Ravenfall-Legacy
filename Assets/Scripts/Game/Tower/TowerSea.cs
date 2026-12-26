using System;
using UnityEngine;

/// <summary>
///     The sea over a place on the tower's floor 8 (the Sunken Fleet): a whale and schools of fish on slow rounds, the
///     whale's shadow on the ground (the camera looks down, so the shadow is what a stream sees of it), and the bubbles.
///     It also tells the floor's shader whom the camera follows (<c>_SeaLook</c>): kelp, houses and hulls between the two
///     open in a round hole, as tree tops do elsewhere (<see cref="TowerCanopyFade"/>, the same setting).
///     In potato mode the swimmers, the bubbles, the surface's net of light and the sand's ripples are off
///     (<c>_SeaCalm</c>, read by Ravenfall/Tower Sea).
/// </summary>
/// <remarks>Runs in the editor too, so a place can be looked at (and captured) with its shadow and light in it.</remarks>
[ExecuteAlways]
public sealed class TowerSea : MonoBehaviour
{
    /// <summary>One swimmer (or a whole school in one mesh) on an oval round the place.</summary>
    [Serializable]
    public sealed class Swimmer
    {
        public Transform Body;
        /// <summary>The oval's middle, on the place's own coordinates; y is how high it swims.</summary>
        public Vector3 Middle;
        public Vector2 Radii = new Vector2(60f, 40f);
        /// <summary>Seconds a round takes; negative swims it the other way.</summary>
        public float Seconds = 90f;
        /// <summary>Where on the round it starts, 0 to 1.</summary>
        [Range(0f, 1f)] public float Start;
        /// <summary>How far it rises and sinks on the way (m).</summary>
        public float Bob = 1.5f;
        /// <summary>Drifts upright instead of swimming nose first, and pulses: a jellyfish.</summary>
        public bool Drifts;
    }

    public Swimmer[] Swimmers = Array.Empty<Swimmer>();

    /// <summary>The first swimmer throws the big soft shadow: its length on the ground (m), 0 for none.</summary>
    public float ShadowLength = 26f;
    [Range(0f, 1f)] public float ShadowStrength = 0.75f;

    /// <summary>Off in potato mode: the bubbles, the shafts of light, the surface.</summary>
    public GameObject[] Extras = Array.Empty<GameObject>();

    /// <summary>The kraken's arm, laid out straight, and what it is drawn with (<see cref="TowerBossArms"/>): only where it helps the boss.</summary>
    public Mesh Arm;
    public Material ArmMaterial;

    /// <summary>The camera's reach round the place inside which the swimmers move.</summary>
    public float CameraRadius = 260f;

    private static readonly int CalmId = Shader.PropertyToID("_SeaCalm");
    private static readonly int WhaleId = Shader.PropertyToID("_SeaWhale");
    private static readonly int WhaleSizeId = Shader.PropertyToID("_SeaWhaleSize");
    private static readonly int LookId = Shader.PropertyToID("_SeaLook");

    // several places of the floor can be loaded at once: the shadow is of the one the camera is at
    private static TowerSea casting;
    private bool shown = true;
    private OrbitCamera orbit;
    private Vector3 look;
    private float open;

    private void OnDisable()
    {
        if (casting != this) return;
        casting = null;
        open = 0f;
        Shader.SetGlobalVector(LookId, Vector4.zero);
        Shader.SetGlobalVector(WhaleSizeId, Vector4.zero);
    }

    private void LateUpdate()
    {
        var game = Application.isPlaying ? GameManager.Instance : null;
        var calm = game && game.PotatoMode;
        if (shown == calm) Show(!calm);

        if (Application.isPlaying)
        {
            var cam = Camera.main;
            if (!cam || (cam.transform.position - transform.position).sqrMagnitude > CameraRadius * CameraRadius)
            {
                if (casting == this) OnDisable();
                return;
            }
        }
        Shader.SetGlobalFloat(CalmId, calm ? 1f : 0f);
        if (calm)
        {
            if (casting == this) OnDisable();
            return;
        }
        Pose(Application.isPlaying ? Time.time : 0f);
        if (Application.isPlaying) Look();
    }

    /// <summary>Whom the camera follows, for the hole in what stands before them; it glides from one player to the next.</summary>
    private void Look()
    {
        var cam = Camera.main;
        if (!orbit || !orbit.isActiveAndEnabled) orbit = cam ? cam.GetComponent<OrbitCamera>() : null;
        var target = orbit && orbit.isActiveAndEnabled ? orbit.TargetTransform : null;
        var on = target && SettingsApplier.TreeFade;
        if (on)
        {
            var at = target.position + Vector3.up;
            look = open <= 0f || (at - look).sqrMagnitude > 900f ? at : Vector3.Lerp(look, at, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }
        open = Mathf.MoveTowards(open, on ? 1f : 0f, Time.deltaTime * 2.5f);
        Shader.SetGlobalVector(LookId, new Vector4(look.x, look.y, look.z, open));
    }

    /// <summary>Puts every swimmer where it is at <paramref name="time"/>.</summary>
    public void Pose(float time)
    {
        for (var i = 0; i < Swimmers.Length; i++)
        {
            var s = Swimmers[i];
            if (s == null || !s.Body || Mathf.Approximately(s.Seconds, 0f)) continue;
            var a = (time / s.Seconds + s.Start) * Mathf.PI * 2f;
            var at = s.Middle + new Vector3(Mathf.Sin(a) * s.Radii.x, Mathf.Sin(a * 3f) * s.Bob, Mathf.Cos(a) * s.Radii.y);
            var turn = Mathf.Sign(s.Seconds);
            var heading = new Vector3(Mathf.Cos(a) * s.Radii.x * turn, Mathf.Cos(a * 3f) * 3f * s.Bob * turn, -Mathf.Sin(a) * s.Radii.y * turn).normalized;
            if (s.Drifts)
            {
                var beat = Mathf.Sin(time * 1.5f + s.Start * 40f);
                s.Body.SetLocalPositionAndRotation(at + new Vector3(0f, beat * 0.12f, 0f), Quaternion.Euler(4f * Mathf.Sin(a * 2f), s.Start * 360f + a * 20f, 5f * Mathf.Cos(a * 3f)));
                s.Body.localScale = new Vector3(1f + beat * 0.06f, 1f - beat * 0.07f, 1f + beat * 0.06f);
                continue;
            }
            // leaning into the turn
            s.Body.SetLocalPositionAndRotation(at, Quaternion.LookRotation(heading) * Quaternion.Euler(0f, 0f, -8f * turn));
            if (i != 0 || ShadowLength <= 0f) continue;
            casting = this;
            var ground = transform.TransformPoint(at);
            var flat = transform.TransformDirection(heading);
            flat.y = 0f;
            flat.Normalize();
            Shader.SetGlobalVector(WhaleId, new Vector4(ground.x, ground.z, flat.x, flat.z));
            Shader.SetGlobalVector(WhaleSizeId, new Vector4(ShadowLength, ShadowStrength, 0f, 0f));
        }
    }

    private void Show(bool on)
    {
        shown = on;
        foreach (var s in Swimmers) if (s != null && s.Body) s.Body.gameObject.SetActive(on);
        foreach (var e in Extras) if (e) e.SetActive(on);
    }
}
