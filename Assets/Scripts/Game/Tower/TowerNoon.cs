using System;
using UnityEngine;

/// <summary>
///     The sky over a place on the tower's floor 9 (the Everlasting Noon): the golden sun that hangs on its chains, and the
///     evening that comes once the emperor who chained it has fallen (<see cref="SetEvening"/>): the sun lets go and sinks,
///     the light turns warm and low, the lamps come on. In the emperor's fight it also comes down on the ring
///     (<see cref="Strike"/>, see <see cref="TowerBossShades"/>).
///     It also tells the floor's shader whom the camera follows (<c>_NoonLook</c>): temples, arches and trees between the
///     two open in a round hole, as tree tops do elsewhere (<see cref="TowerCanopyFade"/>, the same setting).
/// </summary>
/// <remarks>Runs in the editor too, so a place can be looked at (and captured) with its sun on its chains.</remarks>
[ExecuteAlways]
public sealed class TowerNoon : MonoBehaviour
{
    /// <summary>The sun; its own place on the scene is where it hangs.</summary>
    public Transform Sun;
    public Vector3 SunAt;
    /// <summary>The chains, each at its anchor, modelled straight along their own forward, <see cref="ChainLength"/> long.</summary>
    public Transform[] Chains = Array.Empty<Transform>();
    public float ChainLength = 40f;
    /// <summary>How far from the sun's middle the chains take hold.</summary>
    public float SunRadius = 6f;

    /// <summary>The lamps: dim at noon, bright in the evening.</summary>
    public Light[] Lamps = Array.Empty<Light>();
    [Range(0f, 1f)] public float LampsAtNoon = 0.35f;

    /// <summary>Where the emperor's shades can fall: behind these the sun does not reach (the ring's pillars).</summary>
    public Transform[] Shades = Array.Empty<Transform>();

    /// <summary>Off in potato mode: the steam over the baths.</summary>
    public GameObject[] Extras = Array.Empty<GameObject>();

    [Header("Evening")]
    public Color EveningZenith = new Color(0.20f, 0.18f, 0.42f);
    public Color EveningHorizon = new Color(0.98f, 0.55f, 0.36f);
    public Color EveningSky = new Color(0.52f, 0.40f, 0.60f);
    public Color EveningEquator = new Color(0.52f, 0.36f, 0.38f);
    public Color EveningGround = new Color(0.30f, 0.22f, 0.24f);
    public Color EveningSun = new Color(1f, 0.62f, 0.34f);
    public float EveningSunIntensity = 1.0f;
    public Vector3 EveningSunAngles = new Vector3(17f, 62f, 0f);
    /// <summary>Seconds the first evening in a thousand years takes to come.</summary>
    public float Dusk = 14f;

    /// <summary>The camera's reach round the place.</summary>
    public float CameraRadius = 260f;

    private static readonly int CalmId = Shader.PropertyToID("_NoonCalm");
    private static readonly int EveningId = Shader.PropertyToID("_NoonEvening");
    private static readonly int LookId = Shader.PropertyToID("_NoonLook");

    private static TowerNoon near;
    private TowerPlace place;
    private TowerSky sky;
    private Color zenith, horizon, skyAmbient, equator, ground, fog, sunColor;
    private float sunIntensity, evening, skyShown = -1f;
    private Vector3 sunAngles;
    private float[] lampAt;
    private bool known, asked, wantEvening;
    private OrbitCamera orbit;
    private Vector3 look, strikeAt;
    private float open, strikeStart = -1f, strikeLands;

    /// <summary>0 at noon, 1 in the evening.</summary>
    public float Evening => evening;

    /// <summary>The emperor has fallen (or a new climb begins): the evening comes slowly, unless <paramref name="now"/>.</summary>
    public void SetEvening(bool on, bool now = false)
    {
        wantEvening = on;
        if (!now) return;
        evening = on ? 1f : 0f;
        if (Application.isPlaying) ApplyEvening();
    }

    /// <summary>The sun comes down over <paramref name="at"/>, blazes there <paramref name="seconds"/> from now, and goes back up.</summary>
    public void Strike(Vector3 at, float seconds)
    {
        if (!Sun) return;
        strikeAt = at + Vector3.up * (SunRadius * 1.7f + 9f);
        strikeStart = Time.time;
        strikeLands = Time.time + seconds;
    }

    private void OnEnable() => Know();

    private void OnDisable()
    {
        if (near != this) return;
        near = null;
        open = 0f;
        Shader.SetGlobalVector(LookId, Vector4.zero);
        Shader.SetGlobalFloat(EveningId, 0f);
    }

    private void Know()
    {
        if (known || !Application.isPlaying) return;
        place = GetComponent<TowerPlace>();
        sky = GetComponent<TowerSky>();
        if (!place) return;
        known = true;
        skyAmbient = place.SkyAmbient; equator = place.EquatorAmbient; ground = place.GroundAmbient; fog = place.FogColor;
        sunColor = place.SunColor; sunIntensity = place.SunIntensity; sunAngles = place.SunAngles;
        if (sky) { zenith = sky.Zenith; horizon = sky.Horizon; }
        lampAt = new float[Lamps.Length];
        for (var i = 0; i < Lamps.Length; i++) if (Lamps[i]) lampAt[i] = Lamps[i].intensity;
        ApplyEvening();
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying)
        {
            Pose();
            return;
        }
        Know();
        var tower = TowerManager.Instance;
        if (tower && known)
        {
            // how it is for this stream; the first look at a place shows it as it already is
            if (!asked) SetEvening(tower.EveningCame, true);
            else wantEvening = tower.EveningCame;
            asked = true;
        }
        var was = evening;
        evening = Mathf.MoveTowards(evening, wantEvening ? 1f : 0f, Time.deltaTime / Mathf.Max(0.1f, Dusk));
        if (!Mathf.Approximately(was, evening)) ApplyEvening();

        var cam = Camera.main;
        if (!cam || (cam.transform.position - transform.position).sqrMagnitude > CameraRadius * CameraRadius)
        {
            if (near == this) OnDisable();
            return;
        }
        near = this;
        var calm = GameManager.Instance && GameManager.Instance.PotatoMode;
        Shader.SetGlobalFloat(CalmId, calm ? 1f : 0f);
        foreach (var e in Extras) if (e && e.activeSelf == calm) e.SetActive(!calm);
        Shader.SetGlobalFloat(EveningId, evening);
        MoveSun();
        Look(cam);
    }

    /// <summary>The sun where it hangs, its chains on it.</summary>
    public void Pose() => Hang(SunAt, 1f);

    private void MoveSun()
    {
        if (!Sun) return;
        var t = Time.time;
        var home = transform.TransformPoint(SunAt) + Vector3.up * (0.7f * Mathf.Sin(t * 0.4f));
        var at = home;
        if (strikeStart >= 0f)
        {
            // slowly at first, then all at once; a moment over the ring, and up again
            if (t < strikeLands) at = Vector3.Lerp(home, strikeAt, Mathf.Pow(Mathf.InverseLerp(strikeStart, strikeLands, t), 2.2f));
            else if (t < strikeLands + 0.7f) at = strikeAt;
            else
            {
                var back = Mathf.SmoothStep(0f, 1f, (t - strikeLands - 0.7f) / 2.2f);
                at = Vector3.Lerp(strikeAt, home, back);
                if (back >= 1f) strikeStart = -1f;
            }
        }
        // let go of: it drops behind the clouds in the west
        if (evening > 0f) at += new Vector3(-150f, -95f, 60f) * Mathf.SmoothStep(0f, 1f, evening);
        var up = evening < 0.98f;
        if (Sun.gameObject.activeSelf != up) Sun.gameObject.SetActive(up);
        Hang(transform.InverseTransformPoint(at), Mathf.Clamp01(1f - evening * 5f));
        Sun.rotation = Quaternion.Euler(0f, t * 5f, 0f);
    }

    /// <summary>The sun at <paramref name="at"/> (the place's own coordinates), and every chain from its anchor to it.</summary>
    private void Hang(Vector3 at, float hold)
    {
        if (!Sun) return;
        Sun.localPosition = at;
        foreach (var c in Chains)
        {
            if (!c) continue;
            var show = hold > 0.02f;
            if (c.gameObject.activeSelf != show) c.gameObject.SetActive(show);
            var to = transform.TransformPoint(at) - c.position;
            var length = Mathf.Max(1f, to.magnitude - SunRadius) * hold;
            c.rotation = Quaternion.LookRotation(to);
            c.localScale = new Vector3(1f, 1f, length / ChainLength);
        }
    }

    private void ApplyEvening()
    {
        if (!known) return;
        var e = Mathf.SmoothStep(0f, 1f, evening);
        place.SkyAmbient = Color.Lerp(skyAmbient, EveningSky, e);
        place.EquatorAmbient = Color.Lerp(equator, EveningEquator, e);
        place.GroundAmbient = Color.Lerp(ground, EveningGround, e);
        place.FogColor = Color.Lerp(fog, EveningHorizon, e);
        place.SunColor = Color.Lerp(sunColor, EveningSun, e);
        place.SunIntensity = Mathf.Lerp(sunIntensity, EveningSunIntensity, e);
        place.SunAngles = Vector3.Lerp(sunAngles, EveningSunAngles, e);
        for (var i = 0; i < Lamps.Length; i++) if (Lamps[i]) Lamps[i].intensity = lampAt[i] * Mathf.Lerp(LampsAtNoon, 1.6f, e);
        // the dome's colours are in its mesh: a few steps on the way are enough
        if (!sky || Mathf.Abs(skyShown - e) < 0.04f && e > 0f && e < 1f) return;
        skyShown = e;
        sky.Zenith = Color.Lerp(zenith, EveningZenith, e);
        sky.Horizon = Color.Lerp(horizon, EveningHorizon, e);
        sky.Recolor();
    }

    /// <summary>Whom the camera follows, for the hole in what stands before them; it glides from one player to the next.</summary>
    private void Look(Camera cam)
    {
        if (!orbit || !orbit.isActiveAndEnabled) orbit = cam.GetComponent<OrbitCamera>();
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
}
