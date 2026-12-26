using System;
using System.Collections;
using System.Collections.Generic;
using RavenNest.Models;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

/// <summary>
/// The birthday party (docs/easter-eggs.md): the walking cake of the Ravenfall videos stands before the town hall on the
/// streamer's own birthday, with their name on it, and on the owner's with his in everybody's game (a streamer born the
/// same day gets their own). It has a round more for every birthday the account has seen, seven at most, and then only
/// gets a little bigger. It toots its horn now and then, and when a few players stand near it they blow out the candles;
/// the last one always comes back. No reward, and nothing in chat: a surprise, and a birthday is personal.
/// </summary>
/// <remarks>
/// On the root of Resources/EasterEggs/BirthdayCake with <see cref="BirthdayCake"/>; <see cref="SillySurprises"/> asks
/// <see cref="Refresh"/> every two seconds, so it follows the Silly surprises setting and the test day.
/// </remarks>
public sealed class BirthdayParty : MonoBehaviour
{
    public const string PrefabResource = "EasterEggs/BirthdayCake";

    /// <summary>The owner's: the day, the name and the year of the account's first birthday.</summary>
    public const string OwnerDay = "10-08", OwnerName = "Zerratar";
    public const int OwnerFirstYear = 2020;

    /// <summary>Where it can stand, from the town hall in the hall's own turn (metres): the middle of the square first.</summary>
    private static readonly Vector3[] Spots =
    {
        new Vector3(0f, 0f, -12.4f), new Vector3(8.5f, 0f, -11f), new Vector3(-8.5f, 0f, -11f), new Vector3(0f, 0f, -18f),
        new Vector3(12f, 0f, -17f), new Vector3(-12f, 0f, -17f), new Vector3(0f, 0f, -25f), new Vector3(27f, 0f, -6f), new Vector3(-27f, 0f, -6f),
    };

    [Tooltip("The font of the name on the cake and over it.")]
    public TMP_FontAsset Font;
    [Tooltip("The owner's name as it is in the videos.")]
    public Texture2D OwnerBand;

    public static BirthdayParty Instance { get; private set; }

    /// <summary>Whose cake it is, and the how-manieth.</summary>
    public string Name { get; private set; }
    public int Year => cake ? cake.Year : 0;

    private static float nextTry;

    private BirthdayCake cake;
    private RenderTexture band;
    private TextMeshPro label;
    private Vector3 hallAt;
    private float hallTurn, nextToot, nextWish, nextLook;
    private bool wishing, tooted;

    /// <summary>Whose cake stands there on a day: the streamer's own first, else the owner's. Year 0: nobody's.</summary>
    public static (int Year, string Name) Today(SessionSettings settings, DateTime day)
    {
        var mine = settings != null ? BirthdayCalendar.PartyToday(settings.BirthdayCakeDay, settings.BirthdayCakeFirstYear, day) : 0;
        if (mine > 0) return (mine, settings.BirthdayCakeName);
        return (BirthdayCalendar.PartyToday(OwnerDay, OwnerFirstYear, day), OwnerName);
    }

    /// <summary>Puts the cake there, changes it or takes it away, as the day and the setting have it.</summary>
    public static void Refresh(bool on, DateTime day)
    {
        var game = GameManager.Instance;
        var (year, name) = on && game ? Today(game.SessionSettings, day) : (0, null);
        if (Instance && (year != Instance.Year || name != Instance.Name || Instance.HallMoved()))
        {
            Destroy(Instance.gameObject);
            Instance = null;
            return; // the next look puts the new one, when the ground of the old one is free again
        }
        if (Instance || year == 0 || Time.unscaledTime < nextTry) return;

        var prefab = UnityEngine.Resources.Load<GameObject>(PrefabResource);
        var hall = FindAnyObjectByType<TownHallManager>();
        if (!prefab || !hall || !hall.ActiveHall) return;
        var party = Instantiate(prefab).GetComponent<BirthdayParty>();
        if (party.Begin(hall, year, name)) Instance = party;
        else
        {
            nextTry = Time.unscaledTime + 60f; // the streamer has built on every spot: look again in a while
            Destroy(party.gameObject);
        }
    }

    private bool Begin(TownHallManager hall, int year, string name)
    {
        Name = name;
        cake = GetComponent<BirthdayCake>();
        cake.Year = year;
        // the name has the lowest band in the fifth year (one band) and from the seventh (HAPPY, BIRTHDAY and the name)
        if ((year == 5 || year >= BirthdayCake.MaxRounds) && !string.IsNullOrWhiteSpace(name))
        {
            var texture = name == OwnerName && OwnerBand ? (Texture)OwnerBand : band = NameBand(name, Font);
            if (texture) cake.Bands = new[] { texture };
        }
        cake.Build();

        hallAt = hall.HallPosition;
        hallTurn = hall.HallRotation;
        var turn = Quaternion.Euler(0f, hallTurn, 0f);
        var found = false;
        foreach (var spot in Spots)
        {
            if (!Free(hallAt + turn * spot, cake.Radius + 0.5f, cake.Height, out var ground)) continue;
            transform.SetPositionAndRotation(ground, turn * Quaternion.Euler(0f, 180f, 0f));
            found = true;
            break;
        }
        if (!found) return false;

        // players walk round it
        var block = gameObject.AddComponent<NavMeshObstacle>();
        block.shape = NavMeshObstacleShape.Capsule;
        block.radius = cake.Radius / transform.localScale.x;
        block.height = cake.Height / transform.localScale.y;
        block.center = Vector3.up * (block.height * 0.5f);
        block.carving = true;

        MakeLabel();
        nextToot = Time.time + 3f;
        nextWish = Time.time + 20f;
        return true;
    }

    private bool HallMoved()
    {
        var hall = FindAnyObjectByType<TownHallManager>();
        return hall && ((hall.HallPosition - hallAt).sqrMagnitude > 0.01f || Mathf.Abs(Mathf.DeltaAngle(hall.HallRotation, hallTurn)) > 0.5f);
    }

    /// <summary>Whether so much ground is free: flat, walked on all round, and nothing standing on it but people.</summary>
    private static bool Free(Vector3 at, float radius, float height, out Vector3 ground)
    {
        ground = at;
        if (!Ground(at, out ground)) return false;
        for (var i = 0; i < 12; ++i)
        {
            var rim = ground + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * radius;
            if (!Ground(rim, out var foot) || Mathf.Abs(foot.y - ground.y) > 0.45f) return false;
            if (!NavMesh.SamplePosition(foot, out _, 0.6f, NavMesh.AllAreas)) return false;
        }
        var half = new Vector3(radius * 0.8f, height * 0.5f, radius * 0.8f);
        foreach (var c in Physics.OverlapBox(ground + Vector3.up * (half.y + 0.6f), half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
            if (!Alive(c)) return false;
        return true;
    }

    private static bool Alive(Component c)
        => c.GetComponentInParent<PlayerController>() || c.GetComponentInParent<EnemyController>() || c.GetComponentInParent<NavMeshAgent>();

    private static bool Ground(Vector3 at, out Vector3 ground)
    {
        ground = at;
        var best = float.MinValue;
        foreach (var hit in Physics.RaycastAll(at + Vector3.up * 5f, Vector3.down, 9f, ~0, QueryTriggerInteraction.Ignore))
            if (hit.point.y > best && !Alive(hit.collider)) { best = hit.point.y; ground = hit.point; }
        return best > float.MinValue;
    }

    private void OnDisable() => wishing = false; // a scene cut short never ends by itself

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (band) Destroy(band);
    }

    private void Update()
    {
        if (Time.time < nextLook) return;
        nextLook = Time.time + 1f;
        var game = GameManager.Instance;
        // as loud as the streamer has the horns
        if (cake.Audio && game && game.Raid && game.Raid.Notifications) cake.Audio.volume = game.Raid.Notifications.volume;
        if (Time.time >= nextToot)
        {
            cake.Toot(tooted ? 0.3f : 1f); // here it is! And after that a small hopeful one now and then
            tooted = true;
            nextToot = Time.time + UnityEngine.Random.Range(600f, 900f);
        }
        if (!wishing && Time.time >= nextWish)
        {
            var guests = Guests(game);
            if (guests.Count >= 3) StartCoroutine(Wish(guests));
            else nextWish = Time.time + 5f;
        }
    }

    /// <summary>The players standing by the cake.</summary>
    private List<PlayerController> Guests(GameManager game)
    {
        var guests = new List<PlayerController>();
        if (!game || game.Players == null) return guests;
        var reach = cake.Radius + 9f;
        foreach (var p in game.Players.GetAllPlayers())
            if (p && !p.isDestroyed && (p.transform.position - transform.position).sqrMagnitude < reach * reach) guests.Add(p);
        return guests;
    }

    /// <summary>They wish it a happy birthday and blow, the last candle comes back, and a minute later all burn again.</summary>
    private IEnumerator Wish(List<PlayerController> guests)
    {
        wishing = true;
        for (var i = 0; i < guests.Count && i < 5; ++i)
        {
            if (guests[i]) SillySurprises.Say(guests[i].transform, Localization.UI_FLOAT_HAPPY_BIRTHDAY, SillySurprises.FindColor, 1.8f);
            yield return new WaitForSeconds(0.45f);
        }
        yield return new WaitForSeconds(0.8f);
        cake.BlowOut();
        yield return new WaitForSeconds(4f);
        foreach (var p in guests) if (p) { SillySurprises.Say(p.transform, Localization.UI_FLOAT_HOORAY, SillySurprises.FindColor, 1.6f); break; }
        yield return new WaitForSeconds(55f);
        cake.Light();
        nextWish = Time.time + UnityEngine.Random.Range(480f, 720f);
        wishing = false;
    }

    /// <summary>The scene with the candles now, whoever is near (for testing).</summary>
    public void WishNow()
    {
        if (!wishing) StartCoroutine(Wish(Guests(GameManager.Instance)));
    }

    // ---- The name ----------------------------------------------------------------------------------------------

    /// <summary>Whose it is and its level over the candles: it levels by waiting, one a day.</summary>
    private void MakeLabel()
    {
        var go = new GameObject("Label");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * ((cake.Height + 1.35f) / transform.localScale.y);
        label = go.AddComponent<TextMeshPro>();
        if (Font) label.font = Font;
        label.alignment = TextAlignmentOptions.Bottom;
        label.rectTransform.pivot = new Vector2(0.5f, 0f);
        label.rectTransform.sizeDelta = new Vector2(14f, 2f);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.fontSize = 6f;
        label.color = Color.white;
        label.fontMaterial.EnableKeyword("OUTLINE_ON");
        label.outlineColor = new Color32(70, 18, 48, 255);
        label.outlineWidth = 0.1f; // this font has wide edges: more, and the letters drown in them
        label.fontMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, 0.08f);
        label.extraPadding = true;
        label.lineSpacing = -25f;
        label.richText = true;
        label.text = string.Format(Localization.UI_BIRTHDAY_CAKE, Plain(Name)) + "\n<size=75%><color=#ffd76a>" + string.Format(Localization.UI_BIRTHDAY_CAKE_LEVEL, Year * 365) + "</color></size>";
    }

    private void LateUpdate()
    {
        var cam = Camera.main;
        if (!cam || !label) return;
        var t = label.transform;
        var away = Vector3.Distance(cam.transform.position, t.position);
        var show = away < 90f;
        if (label.enabled != show) label.enabled = show;
        if (!show) return;
        t.rotation = cam.transform.rotation;
        t.localScale = Vector3.one * (Mathf.Clamp(away / 22f, 0.7f, 2.2f) / transform.localScale.x);
    }

    private static string Plain(string name) => (name ?? string.Empty).Replace("<", "").Replace(">", "");

    /// <summary>
    /// A name in icing for the band round the cake, like the model's own words: pink letters with a thin dark and a thick
    /// white edge, as large as they fit. The font is one with fallbacks, so any script a name can have works.
    /// </summary>
    public static RenderTexture NameBand(string name, TMP_FontAsset font)
    {
        const int w = 2048, h = 512;
        const float across = 1900f, high = 320f; // room for the letters; the edges come on top
        var go = new GameObject("Name Band") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var text = go.AddComponent<TextMeshPro>();
            if (font) text.font = font;
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 100f;
            text.color = Color.white;
            text.text = name.Trim().ToUpperInvariant();
            text.ForceMeshUpdate(true, true);
            var size = text.textBounds;
            if (size.size.x < 0.01f || size.size.y < 0.01f) return null;
            var scale = Mathf.Min(across / size.size.x, high / size.size.y);
            var stretch = new Vector3(scale, Mathf.Min(high / size.size.y, scale * 1.7f), scale); // a long name gets taller letters

            var target = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Birthday name", useMipMap = true, autoGenerateMips = false, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            target.Create();
            var draw = new CommandBuffer { name = "Birthday name" };
            draw.SetRenderTarget(target);
            draw.ClearRenderTarget(false, true, new Color(1f, 1f, 1f, 0f));
            draw.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(0f, w, 0f, h, -100f, 100f));
            draw.SetGlobalVector("_ScreenParams", new Vector4(w, h, 1f + 1f / w, 1f + 1f / h));

            var parts = new List<(Mesh Mesh, Material Material)> { (text.mesh, text.fontSharedMaterial) };
            foreach (var sub in go.GetComponentsInChildren<TMP_SubMesh>()) if (sub.mesh && sub.sharedMaterial) parts.Add((sub.mesh, sub.sharedMaterial));
            void Letters(Color color, float edge, int copies)
            {
                var look = new MaterialPropertyBlock();
                look.SetColor("_FaceColor", color);
                for (var i = 0; i < copies; ++i)
                {
                    var a = i * Mathf.PI * 2f / copies;
                    var at = new Vector3(w * 0.5f + Mathf.Cos(a) * edge - size.center.x * scale, h * 0.5f + Mathf.Sin(a) * edge - size.center.y * stretch.y, 0f);
                    foreach (var part in parts) draw.DrawMesh(part.Mesh, Matrix4x4.TRS(at, Quaternion.identity, stretch), part.Material, 0, 0, look);
                }
            }
            Letters(Color.white, 38f, 32);
            Letters(Color.white, 22f, 20);
            Letters(new Color32(0xD4, 0x2A, 0x72, 255), 11f, 16);
            Letters(new Color32(0xFF, 0x4F, 0x97, 255), 0f, 1);
            draw.GenerateMips(target);
            Graphics.ExecuteCommandBuffer(draw);
            draw.Release();
            return target;
        }
        finally
        {
            if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
        }
    }
}
