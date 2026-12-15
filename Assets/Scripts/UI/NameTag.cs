using SqlParser;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// after the ferry's LateUpdate rocks it on the waves (and before NameTagManager lays the tags out), so a tag aboard
// follows the deck where it is drawn
[DefaultExecutionOrder(50)]
public class NameTag : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private TextMeshProUGUI clanName;
    [SerializeField] private Image logo;

    // the title the player wears (!title), on a line of its own between the name and the clan, made from the clan line
    private TextMeshProUGUI titleLabel;
    private Vector2 nameHome, clanHome; // the lines' places without a title
    private bool homesKnown;
    private int titleVersion = -1;
    private PlayerController titleOwner;
    private static readonly Color TitleColor = new Color(1f, 0.78f, 0.36f);

    private bool hasInitialized;
    private bool nameTagSet;
    private GameManager gameManager;
    private float originalFontSize;
    //private Transform targetCamera;
    private bool oldCensor;
    private string lastSetClanName;
    private float oldScale = 1f;

    public float YMinDistance = 0.45f;
    public float YOffset = 2.75f;
    public float Scale = 1f;

    public Transform TargetTransform;
    public PlayerController TargetPlayer;
    public Sprite RaiderLogo;
    public NameTagManager Manager { get; set; }
    public bool HasTargetPlayer;

    private bool isVisible = true;
    private Vector3 offset;
    private Transform _transform;

    // faded out by NameTagManager while it would cover a tag nearer the camera
    private CanvasGroup group;
    internal float Alpha = 1f;

    // folded to the name alone by NameTagManager while a crowd leaves no room for the clan and title lines
    private bool compact;
    internal bool Compact => compact;

    // a camera close to the character (playing by hand on Ravebridge) shrinks the tag,
    // so it does not fill the screen (a fifth right up close); from NearCamera out it keeps its size
    private const float NearCamera = 18f;
    private const float NearestScale = 0.2f;
    private Vector3 homeScale;

    private void Awake()
    {
        this._transform = transform;
        homeScale = _transform.localScale;
    }

    void Start()
    {
        if (!label) label = GetComponentInChildren<TextMeshProUGUI>();
        if (!logo) logo = GetComponentInChildren<Image>();
        gameManager = FindAnyObjectByType<GameManager>();
        originalFontSize = label.fontSize;

        // if graphics are disabled, main camera does not exist.

        if (!GraphicsToggler.GraphicsEnabled)
            return;

        //if (Camera.main)
        //    targetCamera = Camera.main.transform;
    }

    private void OnBecameInvisible()
    {
        isVisible = false;
    }

    private void OnBecameVisible()
    {
        isVisible = true;
    }

    // Update is called once per frame
    void LateUpdate()
    {
        if (!GraphicsToggler.GraphicsEnabled)
            return;

        if (!isVisible || !HasTargetPlayer || !Init())
        {
            return;
        }

        //if (!targetCamera)
        //{
        //    var mainCamera = Camera.main;
        //    if (!mainCamera)
        //        return;

        //    targetCamera = mainCamera.transform;
        //}

        //+ (Vector3.up * TargetTransform.localScale.y * YOffset * Scale)
        //+ (Vector3.up * YMinDistance * Scale);

        //this.transform.rotation = GameCamera.Rotation;
        // aboard a ferry or a boat the player is carried after their own Update kept Position: where they are now, or
        // the tag trails the deck by a frame and jumps about the more, the faster the boat goes
        var player = TargetPlayer.transform;
        var at = player.parent ? player.position : TargetPlayer.Position;
        _transform.SetPositionAndRotation(at + this.offset, GameCamera.Rotation); //targetCamera.rotation);
        var cam = Camera.main;
        var near = cam ? Mathf.Clamp(Vector3.Distance(cam.transform.position, _transform.position) / NearCamera, NearestScale, 1f) : 1f;
        _transform.localScale = homeScale * near;
        oldCensor = gameManager.LogoCensor;
        if (titleVersion != QuestTitles.Version || titleOwner != TargetPlayer) UpdateTitle();
        UpdateRecovery();
    }

    // ---- "Recovering 23" over a player knocked out in a tower boss fight -----------------------------------------

    // a line above the name, made from the name line (its font, size and outline), and a small ring beside it that
    // empties as the recovery runs out (the owner, 2026-11-26: the streamer could not tell when they would be back)
    private TextMeshProUGUI recoveryLabel;
    private Image recoveryRing, recoveryRingBack;
    private int recoverySeconds = -1;
    private static Sprite ringSprite;
    private static readonly Color RecoveryColor = new Color(0.82f, 0.88f, 1f);

    private void UpdateRecovery()
    {
        var handler = TargetPlayer.towerHandler;
        var left = handler != null && handler.InTower && handler.SatOut ? handler.RecoverSecondsLeft : 0f;
        if (left <= 0f)
        {
            if (recoveryLabel && recoveryLabel.gameObject.activeSelf)
            {
                recoveryLabel.gameObject.SetActive(false);
                recoveryRing.gameObject.SetActive(false);
                recoveryRingBack.gameObject.SetActive(false);
            }
            recoverySeconds = -1;
            return;
        }
        if (!recoveryLabel && !MakeRecovery()) return;
        var seconds = Mathf.CeilToInt(left);
        if (seconds != recoverySeconds || !recoveryLabel.gameObject.activeSelf)
        {
            recoverySeconds = seconds;
            recoveryLabel.gameObject.SetActive(true);
            recoveryRing.gameObject.SetActive(true);
            recoveryRingBack.gameObject.SetActive(true);
            recoveryLabel.text = string.Format(Localization.UI_TOWER_RECOVERING_COUNT, seconds);
            PlaceRecovery();
        }
        var total = Mathf.Max(1f, (float)RavenNest.Combat.TowerRecovery.Seconds);
        recoveryRing.fillAmount = Mathf.Clamp01(left / total);
    }

    private bool MakeRecovery()
    {
        if (!label) return false;
        var go = Instantiate(label.gameObject, label.transform.parent);
        go.name = "Recovering";
        recoveryLabel = go.GetComponent<TextMeshProUGUI>();
        recoveryLabel.color = RecoveryColor;
        recoveryLabel.fontStyle = FontStyles.Bold;
        recoveryLabel.fontSize = label.fontSize;
        recoveryLabel.alignment = TextAlignmentOptions.Center;
        // the emptied part dark, so the ring holds on snow as the words do with their outline
        recoveryRingBack = MakeRing("Recovering Ring Back", new Color(0.05f, 0.07f, 0.12f, 0.6f), false);
        recoveryRing = MakeRing("Recovering Ring", RecoveryColor, true);
        return true;
    }

    private Image MakeRing(string name, Color color, bool filled)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(label.transform.parent, false);
        go.layer = label.gameObject.layer;
        var image = go.AddComponent<Image>();
        image.sprite = Ring();
        image.color = color;
        image.raycastTarget = false;
        if (filled)
        {
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Radial360;
            image.fillOrigin = (int)Image.Origin360.Top;
            image.fillClockwise = false;
        }
        return image;
    }

    // above the name line (or the title over it), the ring to the left of the words
    private void PlaceRecovery()
    {
        var t = recoveryLabel.rectTransform;
        t.anchoredPosition = label.rectTransform.anchoredPosition;
        label.ForceMeshUpdate();
        recoveryLabel.ForceMeshUpdate();
        var lineHeight = Top(recoveryLabel) - Bottom(recoveryLabel);
        var step = Top(label) + lineHeight * 0.15f - Bottom(recoveryLabel);
        t.anchoredPosition += Vector2.up * step;
        recoveryLabel.ForceMeshUpdate();
        var bounds = recoveryLabel.textBounds;
        var scale = t.localScale.x;
        var size = lineHeight * 1.05f;
        var middle = t.localPosition + new Vector3(bounds.min.x * scale - size * 0.75f, bounds.center.y * scale, 0f);
        foreach (var ring in new[] { recoveryRingBack, recoveryRing })
        {
            var r = ring.rectTransform;
            r.anchorMin = r.anchorMax = t.anchorMin;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(size, size);
            r.localPosition = middle;
            r.localRotation = Quaternion.identity;
            r.localScale = Vector3.one;
        }
    }

    // a ring, once for every tag: a soft-edged band a fifth of its width
    private static Sprite Ring()
    {
        if (ringSprite) return ringSprite;
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        var pixels = new Color32[size * size];
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var u = (x + 0.5f) / size * 2f - 1f;
            var v = (y + 0.5f) / size * 2f - 1f;
            var r = Mathf.Sqrt(u * u + v * v);
            var a = Mathf.Clamp01((1f - r) * size * 0.5f) * Mathf.Clamp01((r - 0.6f) * size * 0.5f);
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        ringSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        ringSprite.hideFlags = HideFlags.DontSave;
        return ringSprite;
    }

    /// <summary>
    /// Shows or hides the worn title, between the name and the clan. The line is a copy of the clan line, put where the
    /// clan was; the name and the title then move up together by a line, as close over the clan as the name sits over
    /// it, so the tag's foot stays where it always was, clear of the head. (Above the name, placed by the lines'
    /// centres, the title stood further off than the clan, as the name's font is the larger.)
    /// </summary>
    private void UpdateTitle()
    {
        titleVersion = QuestTitles.Version;
        titleOwner = TargetPlayer;
        if (!TargetPlayer || !clanName || !label) return;
        if (!homesKnown)
        {
            nameHome = label.rectTransform.anchoredPosition;
            clanHome = clanName.rectTransform.anchoredPosition;
            homesKnown = true;
        }

        var text = QuestTitles.TextFor(TargetPlayer.Id);
        label.rectTransform.anchoredPosition = nameHome;
        if (string.IsNullOrEmpty(text))
        {
            if (titleLabel) titleLabel.gameObject.SetActive(false);
            return;
        }

        if (!titleLabel)
        {
            var go = Instantiate(clanName.gameObject, clanName.transform.parent);
            go.name = "Title";
            titleLabel = go.GetComponent<TextMeshProUGUI>();
            titleLabel.color = TitleColor;
            titleLabel.fontStyle = FontStyles.Italic;
        }

        titleLabel.text = text;
        titleLabel.gameObject.SetActive(true);
        titleLabel.rectTransform.anchoredPosition = clanHome;

        // the gap is measured on the text itself: the space from the name's bottom to the line under it, kept the
        // same between the title and the clan
        label.ForceMeshUpdate();
        titleLabel.ForceMeshUpdate();
        var nameBottom = Bottom(label);
        var titleTop = Top(titleLabel);
        var lineHeight = titleTop - Bottom(titleLabel);
        var gap = nameBottom - titleTop; // below zero: a line's box starts a little above the bottom of the one before
        // without a clan the title simply takes the clan's empty place
        var step = string.IsNullOrEmpty(clanName.text) ? Vector2.zero : Vector2.up * (lineHeight + gap);
        titleLabel.rectTransform.anchoredPosition = clanHome + step;
        label.rectTransform.anchoredPosition = nameHome + step;
    }

    private static float Top(TextMeshProUGUI text) => text.rectTransform.localPosition.y + text.textBounds.max.y * text.rectTransform.localScale.y;
    private static float Bottom(TextMeshProUGUI text) => text.rectTransform.localPosition.y + text.textBounds.min.y * text.rectTransform.localScale.y;

    /// <summary>Whether the tag has a clan or title line it could fold away.</summary>
    internal bool HasExtraLines =>
        (clanName && clanName.gameObject.activeSelf && !string.IsNullOrEmpty(clanName.text))
        || (titleLabel && titleLabel.gameObject.activeSelf && !string.IsNullOrEmpty(titleLabel.text));

    /// <summary>
    /// Folds the tag to the name alone (the clan and title lines hidden, the name where it is) or opens it again. A
    /// title made while folded is copied from the hidden clan line, so it starts hidden too.
    /// </summary>
    internal void SetCompact(bool value)
    {
        if (compact == value) return;
        compact = value;
        if (clanName) clanName.enabled = !value;
        if (titleLabel) titleLabel.enabled = !value;
    }

    /// <summary>
    /// Where the tag's text is on screen, the name with its clan and title lines (or the name alone). False while it
    /// has no text yet or is behind the camera. Folded lines still count unless <paramref name="nameOnly"/>.
    /// </summary>
    internal bool TryGetScreenRect(Camera camera, out Rect rect, bool nameOnly = false)
    {
        rect = default;
        var any = false;
        float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
        void Add(TextMeshProUGUI text)
        {
            if (!text || !text.gameObject.activeSelf || string.IsNullOrEmpty(text.text)) return;
            var b = text.textBounds;
            if (b.size.x <= 0f) return;
            var t = text.rectTransform;
            var a = camera.WorldToScreenPoint(t.TransformPoint(b.min));
            var c = camera.WorldToScreenPoint(t.TransformPoint(b.max));
            if (a.z <= 0f || c.z <= 0f) return;
            xMin = Mathf.Min(xMin, a.x, c.x); xMax = Mathf.Max(xMax, a.x, c.x);
            yMin = Mathf.Min(yMin, a.y, c.y); yMax = Mathf.Max(yMax, a.y, c.y);
            any = true;
        }
        Add(label);
        if (!nameOnly)
        {
            Add(clanName);
            Add(titleLabel);
        }
        if (recoveryLabel && recoveryLabel.gameObject.activeSelf) Add(recoveryLabel);
        if (!any) return false;
        rect = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        return true;
    }

    /// <summary>Eases the tag toward shown (1) or hidden (0); a fifth of a second either way.</summary>
    internal void FadeTo(float target, float deltaTime)
    {
        if (Alpha == target && group) return;
        if (!group)
        {
            group = GetComponent<CanvasGroup>();
            if (!group) group = gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        Alpha = Mathf.MoveTowards(Alpha, target, deltaTime * 5f);
        group.alpha = Alpha;
    }

    private bool Init()
    {
        if (hasInitialized)
        {
            return true;
        }
        _transform = this.transform;
        if (!nameTagSet || oldScale != Scale || string.IsNullOrEmpty(label.text))
        {
            SetupNameTagLabel();
            return false;
        }

        Refresh();

        hasInitialized = true;
        return true;
    }

    public void Refresh()
    {
        //this.transform.SetParent(TargetTransform, true);
        //this.transform.localPosition = this.offset;
        //this.transform.rotation = GameCamera.Rotation;

        if (!TargetPlayer)
        {
            return;
        }

        if (clanName && TargetPlayer.clanHandler.InClan && lastSetClanName != TargetPlayer.clanHandler.ClanInfo.Name)
        {
            clanName.text = "<" + TargetPlayer.clanHandler.ClanInfo.Name + ">";
            lastSetClanName = TargetPlayer.clanHandler.ClanInfo.Name;
            titleVersion = -1; // the title's place depends on a clan line under it
        }
        else if (!TargetPlayer.clanHandler.InClan && !string.IsNullOrEmpty(lastSetClanName))
        {
            clanName.text = "";
            lastSetClanName = "";
            titleVersion = -1;
        }
        if (TargetPlayer.Raider != null && (RaiderLogo == null || !logo.gameObject.activeSelf || oldCensor != gameManager.LogoCensor))
        {
            SetupRaiderTag();
        }
        else if (!RaiderLogo && logo && logo.gameObject.activeSelf)
        {
            logo.gameObject.SetActive(false);
        }
    }

    private void SetupNameTagLabel()
    {
        nameTagSet = true;
        var collider = TargetTransform.GetComponent<CapsuleCollider>();
        if (collider)
            YOffset = collider.height;

        this.offset = (Vector3.up * TargetTransform.localScale.y * YOffset * Scale) + (Vector3.up * YMinDistance * Scale);

        if (TargetPlayer)
        {
            label.color = GetColorFromHex(TargetPlayer.PlayerNameHexColor);
            label.text = TargetPlayer.PlayerName;

        }
        else
        {
            label.text = TargetTransform.name;
        }

        if (Scale != oldScale)
        {
            label.fontSize = originalFontSize * Scale;
            oldScale = Scale;
        }
    }

    private void SetupRaiderTag()
    {
        RaiderLogo = Manager.LogoManager.GetLogo(TargetPlayer.Raider.RaiderUserId);
        if (logo && RaiderLogo)
        {
            logo.gameObject.SetActive(true);
            logo.sprite = RaiderLogo;
        }
    }

    public static Color GetColorFromHex(string hex)
    {
        if (ColorUtility.TryParseHtmlString(hex, out var color))
        {
            var c = color;

            if (c.r <= 0.15f && c.g <= 0.15f && c.b <= 0.15f)
            {
                return new Color(0.15f, 0.15f, 0.15f);
            }

            return c;
        }
        return Color.white;
    }
}
