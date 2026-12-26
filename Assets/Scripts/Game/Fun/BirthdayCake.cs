using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The birthday cake: a pile of cake rounds on a silver stand with four feet, a face and a party horn. It gets one
/// round more every year (seven at most, after that it only gets a little bigger). It knows nothing about the game:
/// whoever shows it sets <see cref="Year"/> and calls <see cref="Build"/>. Goes on the root of the prefab made from
/// BirthdayCake.fbx (BirthdayCakePrefab in the Editor folder makes it).
/// </summary>
/// <remarks>
/// It walks when it is moved: the feet follow the ground it has covered. Nothing here allocates per frame, and nothing
/// moves while no camera sees it.
/// </remarks>
public sealed class BirthdayCake : MonoBehaviour
{
    public const int MaxRounds = 7;
    /// <summary>How wide and how high each round of the model is, from the bottom.</summary>
    private static readonly float[] Wide = { 1.7f, 1.48f, 1.27f, 1.08f, 0.9f, 0.73f, 0.57f }, High = { 1.15f, 1.0f, 0.88f, 0.8f, 0.68f, 0.58f, 0.5f };
    private const int FaceRound = 4;
    private const float StandHeight = 0.83f, Stride = 0.95f;

    [Tooltip("Which party this is: 1 the first year, 2 the second, ... One round for each, seven at most.")]
    [Min(1)] public int Year = 1;

    [Tooltip("After the seventh year it grows by this much a year instead.")]
    public float GrowthAfterSeven = 0.08f;

    [Tooltip("It stops growing here, however old the party gets.")]
    public float MaxScale = 1.6f;

    [Tooltip("The words round the lowest rounds, from the bottom. Used as far as there are rounds below the face (none before the fifth year). An empty one keeps the word of the model.")]
    public Texture2D[] Banners = Array.Empty<Texture2D>();

    /// <summary>The same, drawn in the game (a streamer's name): these go before <see cref="Banners"/>.</summary>
    [NonSerialized] public Texture[] Bands;

    [Tooltip("0 stiff, 1 a jelly.")]
    [Range(0f, 1.5f)] public float Sway = 0.5f;

    [Tooltip("Optional sounds.")]
    public AudioSource Audio;
    public AudioClip Horn, CandlesOut, CandlesOn;

    /// <summary>How many rounds it has this year.</summary>
    public int Rounds => Mathf.Clamp(Year, 1, MaxRounds);

    /// <summary>How high it is, in metres, without the candles.</summary>
    public float Height { get; private set; }

    /// <summary>How far from its middle the stand reaches: keep that much ground free.</summary>
    public float Radius { get; private set; }

    /// <summary>Whether the candles burn (all but the last one, which always comes back).</summary>
    public bool Lit { get; private set; } = true;

    private sealed class Foot { public Transform Hip, Shin; public float Phase; public bool Front; }

    private readonly Transform[] tiers = new Transform[MaxRounds], flames = new Transform[MaxRounds], banners = new Transform[3];
    private readonly List<Foot> feet = new List<Foot>();
    private readonly Transform[] pupils = new Transform[2], brows = new Transform[2];
    private readonly Vector3[] pupilHome = new Vector3[2];
    private readonly GameObject[] white = new GameObject[2], shut = new GameObject[2];
    private Transform stand, pile, face, tube, roll, lastFlame;
    private Vector3 rollHome, lastPosition;
    private MaterialPropertyBlock block;
    private Renderer eye;
    private bool found, walkedBefore;
    private float standScale = 1f, travel, pace, clock, blinkAt = 2f, lookAt = 1f, lookX, lookY, lookXNow, lookYNow, tootStart = -100f, tootStrength, outSince = -100f, onSince = -100f;

    private void Awake() => Build();

    private void OnEnable() => walkedBefore = false;

    private void Update()
    {
        if (eye && !eye.isVisible && !AnyVisible()) { walkedBefore = false; return; }
        Tick(Time.deltaTime);
    }

    /// <summary>Piles up this year's rounds. Call it again after changing <see cref="Year"/> or <see cref="Banners"/>.</summary>
    public void Build()
    {
        Find();
        var rounds = Rounds;
        var first = MaxRounds - rounds; // the smallest rounds are always on top; every year puts a bigger one under them
        for (var i = 0; i < MaxRounds; ++i)
        {
            tiers[i].SetParent(i <= first ? pile : tiers[i - 1], false);
            tiers[i].localPosition = i <= first ? Vector3.zero : Vector3.up * High[i - 1];
            tiers[i].gameObject.SetActive(i >= first);
        }

        standScale = Wide[first] / Wide[0];
        stand.localScale = Vector3.one * standScale;
        pile.localPosition = Vector3.up * (StandHeight * standScale);
        Height = StandHeight * standScale;
        for (var i = first; i < MaxRounds; ++i) Height += High[i];

        var on = Mathf.Max(FaceRound - 1, first);
        face.SetParent(tiers[on], false);
        face.localScale = Vector3.one * (Wide[on] / Wide[FaceRound - 1]);

        var scale = Mathf.Min(MaxScale, 1f + GrowthAfterSeven * Mathf.Max(0, Year - MaxRounds));
        transform.localScale = Vector3.one * scale;
        Height *= scale;
        Radius = 2.02f * standScale * scale;

        block ??= new MaterialPropertyBlock();
        for (var i = 0; i < banners.Length; ++i)
        {
            var at = i - first; // 0 the lowest round
            Texture texture = at >= 0 && Banners != null && at < Banners.Length ? Banners[at] : null;
            if (at >= 0 && Bands != null && at < Bands.Length && Bands[at]) texture = Bands[at];
            var renderer = banners[i].GetComponent<Renderer>();
            // the fifth year has room for one word only, and HAPPY alone reads as if something fell off: HOORAY!
            if (!texture && rounds == 5 && at == 0) texture = banners[0].GetComponent<Renderer>().sharedMaterial.GetTexture("_BaseMap");
            if (!texture) { renderer.SetPropertyBlock(null); continue; }
            block.SetTexture("_BaseMap", texture);
            renderer.SetPropertyBlock(block);
        }
    }

    /// <summary>The party horn: 1 like a ship, 0.3 a small hopeful one.</summary>
    public void Toot(float strength = 1f)
    {
        tootStart = clock;
        tootStrength = Mathf.Clamp01(strength);
        if (Audio && Horn) Audio.PlayOneShot(Horn, Mathf.Lerp(0.3f, 1f, tootStrength));
    }

    /// <summary>Somebody blows at the candles. They all go out, from the bottom up. A second later the last one is back.</summary>
    public void BlowOut()
    {
        if (!Lit) return;
        Lit = false;
        outSince = clock;
        if (Audio && CandlesOut) Audio.PlayOneShot(CandlesOut);
    }

    /// <summary>All the candles burn again.</summary>
    public void Light()
    {
        if (Lit) return;
        Lit = true;
        onSince = clock;
        if (Audio && CandlesOn) Audio.PlayOneShot(CandlesOn);
    }

    /// <summary>Moves it on by so many seconds (Update does this; a test can do it by hand).</summary>
    public void Tick(float dt)
    {
        clock += dt;
        Walk(dt);
        Pile();
        Face(dt);
        Candles();
    }

    private void Walk(float dt)
    {
        var position = transform.position;
        var moved = walkedBefore ? new Vector2(position.x - lastPosition.x, position.z - lastPosition.z).magnitude : 0f;
        lastPosition = position;
        walkedBefore = true;
        if (moved > 5f) moved = 0f; // it was put somewhere else, it did not walk there
        var size = standScale * transform.lossyScale.y;
        travel += moved / Mathf.Max(0.01f, size);
        pace = Mathf.MoveTowards(pace, dt > 0f && moved / dt > 0.05f ? 1f : 0f, dt * 5f);
        var step = travel / Stride * Mathf.PI;
        foreach (var foot in feet)
        {
            var phase = step + foot.Phase;
            var lift = Mathf.Max(0f, Mathf.Cos(phase)) * pace;
            foot.Hip.localRotation = Quaternion.Euler(-Mathf.Sin(phase) * 24f * pace - lift * 8f, 0f, 0f);
            foot.Shin.localRotation = Quaternion.Euler(lift * 30f, 0f, 0f);
        }
        stand.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(step)) * 0.05f * pace * standScale);
    }

    private void Pile()
    {
        var bob = stand.localPosition.y;
        pile.localPosition = Vector3.up * (StandHeight * standScale + bob);
        var toot = TootNow();
        var first = MaxRounds - Rounds;
        for (var i = first; i < MaxRounds; ++i)
        {
            var late = (i - first) * 0.42f;
            var amount = Sway * (0.55f + 1.1f * pace);
            var side = Mathf.Sin(clock * 1.7f - late) * amount * 1.1f + Mathf.Sin(travel / Stride * Mathf.PI - late) * pace * 1.3f;
            var forward = Mathf.Sin(clock * 1.13f - late * 0.8f) * amount * 0.7f - toot * 1.6f;
            tiers[i].localRotation = Quaternion.Euler(forward, 0f, side);
        }
    }

    private float TootNow()
    {
        var length = 0.35f + 1.25f * tootStrength;
        var t = clock - tootStart;
        if (t < 0f || t > length + 0.25f) return 0f;
        return tootStrength * Mathf.SmoothStep(0f, 1f, t / 0.12f) * (1f - Mathf.SmoothStep(0f, 1f, (t - length) / 0.25f));
    }

    private void Face(float dt)
    {
        if (clock > blinkAt + 0.14f) blinkAt = clock + 1.8f + Mathf.PerlinNoise(clock, 3.7f) * 4f;
        if (clock > lookAt)
        {
            lookAt = clock + 0.9f + Mathf.PerlinNoise(clock, 8.1f) * 2.5f;
            lookX = Mathf.PerlinNoise(clock * 3.1f, 1.3f) * 2f - 1f;
            lookY = Mathf.PerlinNoise(clock * 2.3f, 5.9f) * 1.2f - 0.7f;
        }
        lookXNow = Mathf.MoveTowards(lookXNow, lookX, dt * 8f);
        lookYNow = Mathf.MoveTowards(lookYNow, lookY, dt * 8f);
        var open = clock < blinkAt;
        for (var i = 0; i < 2; ++i)
        {
            if (white[i].activeSelf != open) white[i].SetActive(open);
            if (pupils[i].gameObject.activeSelf != open) pupils[i].gameObject.SetActive(open);
            if (shut[i].activeSelf == open) shut[i].SetActive(!open);
            pupils[i].localPosition = pupilHome[i] + new Vector3(lookXNow * 0.08f, lookYNow * 0.08f, 0f);
            // hopeful when it waits for the candles, cheerful otherwise
            brows[i].localRotation = Quaternion.Euler(0f, brows[i].localEulerAngles.y, (i == 0 ? 1f : -1f) * (Lit ? 8f : 26f));
        }

        var toot = TootNow();
        tube.gameObject.SetActive(toot > 0.02f);
        tube.localScale = new Vector3(1f, 1f, Mathf.Max(0.05f, toot * 1.5f));
        roll.localPosition = rollHome + Vector3.forward * (toot * 1.5f);
        roll.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, toot);
    }

    private void Candles()
    {
        var first = MaxRounds - Rounds;
        for (var i = first; i < MaxRounds; ++i)
        {
            var since = clock - (Lit ? onSince : outSince) - (i - first) * 0.12f;
            var burn = Lit ? Mathf.SmoothStep(0f, 1f, since / 0.25f) : 1f - Mathf.SmoothStep(0f, 1f, since / 0.2f);
            Burn(flames[i], burn);
        }
        // the last one goes out with the others, and is back a second later
        var gone = clock - outSince - (MaxRounds - first) * 0.12f;
        lastFlame.localScale = Vector3.one * Mathf.Max(0.001f, Lit ? 1f : gone < 0f ? 1f : gone < 1.1f ? 0f : Mathf.SmoothStep(0f, 1.25f, (gone - 1.1f) / 0.3f));
    }

    private static void Burn(Transform ring, float burn)
    {
        var on = burn > 0.01f;
        if (ring.gameObject.activeSelf != on) ring.gameObject.SetActive(on);
    }

    private bool AnyVisible()
    {
        for (var i = MaxRounds - Rounds; i < MaxRounds; ++i) if (tierRenderers[i].isVisible) return true;
        return false;
    }

    private readonly Renderer[] tierRenderers = new Renderer[MaxRounds];

    private void Find()
    {
        if (found) return;
        var all = new Dictionary<string, Transform>();
        foreach (var t in GetComponentsInChildren<Transform>(true)) all[t.name] = t;
        stand = all["Stand"];
        pile = all["Tiers"];
        face = all["Face"];
        tube = all["HornTube"];
        roll = all["HornRoll"];
        rollHome = roll.localPosition;
        lastFlame = all["Flame_Last"];
        for (var i = 0; i < MaxRounds; ++i)
        {
            tiers[i] = all["Tier_" + (i + 1)];
            flames[i] = all["Flames_" + (i + 1)];
            tierRenderers[i] = tiers[i].GetComponent<Renderer>();
        }
        for (var i = 0; i < 3; ++i) banners[i] = all["Banner_" + (i + 1)];
        for (var i = 0; i < 2; ++i)
        {
            var side = i == 0 ? "_Left" : "_Right";
            pupils[i] = all["Pupil" + side];
            pupilHome[i] = pupils[i].localPosition;
            brows[i] = all["Brow" + side];
            white[i] = all["EyeWhite" + side].gameObject;
            shut[i] = all["EyeShut" + side].gameObject;
            all["EyeIcing" + side].gameObject.SetActive(false); // the icing over its eyes, for one that sleeps
        }
        eye = white[0].GetComponent<Renderer>();
        foreach (var name in new[] { "FrontLeft", "FrontRight", "BackLeft", "BackRight" })
            feet.Add(new Foot { Hip = all["Hip_" + name], Shin = all["Shin_" + name], Front = name[0] == 'F', Phase = name == "FrontLeft" || name == "BackRight" ? 0f : Mathf.PI });
        found = true;
    }
}
