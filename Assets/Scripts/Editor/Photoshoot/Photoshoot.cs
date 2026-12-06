using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
///     The photoshoot: real in-game pictures for quests, What's New pages and the website, in place of generated art.
///     It runs on top of the game in play mode, as the ocean, clouds, fog, light and weather only exist while the game
///     runs. Everything it adds lives in a scene of its own ("Photoshoot", made at runtime and never saved), so the
///     open scenes are not changed.
/// </summary>
/// <remarks>
///     <para>The cast are stand-ins: copies of characters in the game (players with their gear, pets, enemies) with
///     everything but their looks taken off, so nothing moves them and the game does not know they are there. Each
///     holds one frame of an animation.</para>
///     <para>The game camera is borrowed the way cutscenes borrow it (GameCamera.StartCinematic) and posed by hand,
///     usually from the Scene view. A picture is the real game view (ScreenCapture), cropped to the picture's shape
///     and scaled down from a bigger render: rendering the camera into a texture by hand draws the water wrong.</para>
///     <para>Shots are small files in tools/photoshoot/shots (camera, cast, light, look), so a picture can be taken
///     again when a model or the light changes. See docs/photoshoot.md.</para>
/// </remarks>
public static class Photoshoot
{
    public const string SceneName = "Photoshoot";
    public const string ShotFolder = "tools/photoshoot/shots";

    [Serializable]
    public sealed class Look
    {
        public int width = 512, height = 512;
        public string output = "tools/photoshoot/out/picture.png";
        [Range(0f, 1f)] public float timeOfDay = 0.3f;
        public bool holdTime = true;
        public string weather = "Clear";
        public bool pauseWorld;
        public bool hideGameCharacters = true;
        public float fov = 35f;
        public bool depthOfField = true;
        public float aperture = 5.6f;
        public float focalLength = 60f;
        public int focusOn;
        public float vignette = 0.22f;
        public float exposure;
        public float contrast = 6f;
        public float saturation = 8f;
        public float bloom = -1f;
        public bool tiltShift;
        /// <summary>Used-up trees, rocks and plants near the cast stand again when the shot is set up.</summary>
        public bool regrow = true;
    }

    [Serializable]
    public sealed class ActorData
    {
        public string kind;
        public string source;
        public Vector3 position;
        public float yaw;
        public string clip;
        public float time;
        /// <summary>What a player holds when copied: empty for as it is, or pickaxe, rod, hammer, hatchet, rake, shovel.</summary>
        public string held = "";
        public bool hidePet;
        public bool hideAura;
        /// <summary>The game's level-up glow around them, held on.</summary>
        public bool levelUp;
    }

    [Serializable]
    public sealed class Shot
    {
        public string name;
        public string place;
        public Vector3 cameraPosition;
        public Vector3 cameraRotation;
        public Look look = new Look();
        public List<ActorData> cast = new List<ActorData>();
    }

    public sealed class Actor
    {
        public ActorData Data = new ActorData();
        public GameObject Root;
        public Animator Animator;
        public AnimationClip[] Clips = new AnimationClip[0];
        public List<GameObject> Pets = new List<GameObject>();
        public List<GameObject> Auras = new List<GameObject>();
        public GameObject Glow;
        public string Label => Data.source + (Data.kind == "player" ? "" : " (" + Data.kind + ")");
    }

    public static readonly List<Actor> Cast = new List<Actor>();
    public static Look Now = new Look();
    public static Vector3 CameraPosition;
    public static Quaternion CameraRotation = Quaternion.identity;
    public static string Place = "";
    public static event Action Changed;

    private static Scene scene;
    private static GameObject set;
    private static Transform castRoot;
    private static Volume volume;
    private static DepthOfField dof;
    private static Vignette vignette;
    private static ColorAdjustments color;
    private static Bloom bloom;
    private static Canvas guide;
    private static RectTransform[] bars = new RectTransform[4];
    private static readonly List<UnityEngine.Object> copies = new List<UnityEngine.Object>();
    private static readonly List<Renderer> hidden = new List<Renderer>();
    private static readonly List<Light> hiddenLights = new List<Light>();
    private static readonly List<Canvas> hiddenCanvases = new List<Canvas>();
    private static readonly List<UnityEngine.UIElements.UIDocument> hiddenDocs = new List<UnityEngine.UIElements.UIDocument>();
    private static GameCamera gameCamera;
    private static Camera cam;
    private static float oldFov;
    private static bool oldPost;
    private static float oldTimeScale = 1f;
    private static bool oldTiltShift;
    private static bool hooked;

    public static bool Active => set;

    private static void Raise() => Changed?.Invoke();

    // ---------------------------------------------------------------- start and end

    /// <summary>Starts the photoshoot on the game as it is now; null when it started, or why it could not.</summary>
    public static string Begin()
    {
        if (Active) return null;
        if (!EditorApplication.isPlaying) return "The photoshoot works in play mode: the game's light, sea and weather only exist while it runs.";
        var game = UnityEngine.Object.FindAnyObjectByType<GameManager>();
        if (!game || !game.IsLoaded) return "Wait for the game to load first.";
        gameCamera = UnityEngine.Object.FindAnyObjectByType<GameCamera>();
        cam = Camera.main;
        if (!gameCamera || !cam) return "No game camera found.";
        if (!gameCamera.StartCinematic()) return "The camera is busy (a raid, dungeon, the arena or the free camera). Try again after it.";

        scene = SceneManager.GetSceneByName(SceneName);
        if (!scene.IsValid()) scene = SceneManager.CreateScene(SceneName);
        set = new GameObject("Photoshoot");
        SceneManager.MoveGameObjectToScene(set, scene);
        castRoot = new GameObject("Cast").transform;
        castRoot.SetParent(set.transform, false);

        CameraPosition = cam.transform.position;
        CameraRotation = cam.transform.rotation;
        oldFov = cam.fieldOfView;
        Now.fov = Mathf.Round(cam.fieldOfView);
        var data = cam.GetUniversalAdditionalCameraData();
        oldPost = data && data.renderPostProcessing;
        if (data) data.renderPostProcessing = true;
        oldTimeScale = Time.timeScale;
        oldTiltShift = TiltShift.Enabled;
        Place = WhereIs(CameraPosition);

        MakeVolume();
        MakeGuide();
        HideHud(true);
        if (!hooked) { RenderPipelineManager.beginCameraRendering += BeforeRender; hooked = true; }
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += OnPlayMode;
        Apply();
        Raise();
        return null;
    }

    /// <summary>Ends the photoshoot: the cast and everything else it added go, and the game gets its camera back.</summary>
    public static void End()
    {
        EditorApplication.update -= Tick;
        EditorApplication.playModeStateChanged -= OnPlayMode;
        if (hooked) { RenderPipelineManager.beginCameraRendering -= BeforeRender; hooked = false; }
        capture = null;
        if (EditorApplication.isPlaying)
        {
            ShowGameCharacters();
            HideHud(false);
            Time.timeScale = oldTimeScale <= 0f ? 1f : oldTimeScale;
            TiltShift.Enabled = oldTiltShift;
            var cycle = UnityEngine.Object.FindAnyObjectByType<DayNightCycle>();
            if (cycle) SetTime(cycle, cycle.TotalTime, 0f);
            if (cam)
            {
                cam.fieldOfView = oldFov > 1f ? oldFov : cam.fieldOfView;
                var data = cam.GetUniversalAdditionalCameraData();
                if (data) data.renderPostProcessing = oldPost;
            }
            if (gameCamera) gameCamera.StopCinematic((IslandController)null);
            if (set) UnityEngine.Object.Destroy(set);
            if (scene.IsValid() && scene.isLoaded && SceneManager.sceneCount > 1) SceneManager.UnloadSceneAsync(scene);
        }
        foreach (var c in copies) if (c) UnityEngine.Object.DestroyImmediate(c);
        copies.Clear();
        hidden.Clear(); hiddenCanvases.Clear(); hiddenDocs.Clear();
        Cast.Clear();
        set = null; castRoot = null; volume = null; guide = null; scene = default;
        Raise();
    }

    // DayNightCycle.SetTimeOfDay is internal to the game's assembly
    private static readonly System.Reflection.MethodInfo SetTimeOfDay = typeof(DayNightCycle).GetMethod("SetTimeOfDay", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
    private static void SetTime(DayNightCycle cycle, float totalTime, float freeze) => SetTimeOfDay?.Invoke(cycle, new object[] { totalTime, freeze });

    private static void OnPlayMode(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.ExitingPlayMode) End();
    }

    private static void Tick()
    {
        if (!Active) { if (EditorApplication.isPlaying) End(); return; }
        if (cam) cam.fieldOfView = Now.fov;
        UpdateGuide();
        UpdateFocus();
        StepCapture();
    }

    // the camera holds the pose right before it draws, whatever else moved it this frame
    private static void BeforeRender(ScriptableRenderContext context, Camera camera)
    {
        if (!Active || camera != cam) return;
        camera.transform.SetPositionAndRotation(CameraPosition, CameraRotation);
        camera.fieldOfView = Now.fov;
    }

    // ---------------------------------------------------------------- the look

    /// <summary>Puts the look (light, weather, time, post effects) on the game as <see cref="Now"/> says.</summary>
    public static void Apply()
    {
        if (!Active) return;
        var cycle = UnityEngine.Object.FindAnyObjectByType<DayNightCycle>();
        if (cycle)
        {
            if (Now.holdTime) SetTime(cycle, Mathf.Repeat(Now.timeOfDay, 1f) * cycle.CycleLength, 1e7f);
            else SetTime(cycle, cycle.TotalTime, 0f);
        }
        Time.timeScale = Now.pauseWorld ? 0f : (oldTimeScale <= 0f ? 1f : oldTimeScale);
        TiltShift.Enabled = Now.tiltShift;
        if (Now.hideGameCharacters) HideGameCharacters(); else ShowGameCharacters();

        if (dof)
        {
            dof.active = Now.depthOfField;
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.aperture.Override(Mathf.Clamp(Now.aperture, 1f, 32f));
            dof.focalLength.Override(Mathf.Clamp(Now.focalLength, 1f, 300f));
        }
        if (vignette) { vignette.active = Now.vignette > 0f; vignette.intensity.Override(Mathf.Clamp01(Now.vignette)); vignette.smoothness.Override(0.45f); }
        if (color)
        {
            color.postExposure.Override(Now.exposure);
            color.contrast.Override(Mathf.Clamp(Now.contrast, -100f, 100f));
            color.saturation.Override(Mathf.Clamp(Now.saturation, -100f, 100f));
        }
        if (bloom) { bloom.active = Now.bloom >= 0f; if (Now.bloom >= 0f) bloom.intensity.Override(Now.bloom); }
        UpdateFocus();
    }

    /// <summary>Brings the weather in at once (it is not part of <see cref="Apply"/>, as a front takes a while).</summary>
    public static void BringWeather()
    {
        if (!Active || string.IsNullOrEmpty(Now.weather)) return;
        if (!Enum.TryParse<Weather.Kind>(Now.weather, out var kind)) return;
        Weather.Bring(kind, 0.05f);
        for (var i = 0; i < 4; i++) Weather.Tick(0.05f);
    }

    private static void MakeVolume()
    {
        var go = new GameObject("Look");
        go.transform.SetParent(set.transform, false);
        volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 500f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = "Photoshoot look";
        copies.Add(profile);
        dof = profile.Add<DepthOfField>(true);
        vignette = profile.Add<Vignette>(true);
        color = profile.Add<ColorAdjustments>(true);
        bloom = profile.Add<Bloom>(false);
        volume.sharedProfile = profile;
        // the camera only sees volumes on its own layers
        var data = cam.GetUniversalAdditionalCameraData();
        var mask = data ? (int)data.volumeLayerMask : 1;
        for (var l = 0; l < 32; l++) if ((mask & (1 << l)) != 0) { go.layer = l; break; }
    }

    private static void UpdateFocus()
    {
        if (!dof || !cam) return;
        var a = Now.focusOn >= 0 && Now.focusOn < Cast.Count ? Cast[Now.focusOn] : Cast.FirstOrDefault();
        var point = a != null && a.Root ? FocusPoint(a) : CameraPosition + CameraRotation * Vector3.forward * 10f;
        dof.focusDistance.Override(Mathf.Max(0.3f, Vector3.Dot(point - CameraPosition, CameraRotation * Vector3.forward)));
    }

    private static Vector3 FocusPoint(Actor a)
    {
        if (a.Animator && a.Animator.isHuman)
        {
            var head = a.Animator.GetBoneTransform(HumanBodyBones.Head);
            if (head) return head.position;
        }
        var b = Bounds(a.Root);
        return b.center + Vector3.up * b.extents.y * 0.5f;
    }

    private static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position + Vector3.up, Vector3.one);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // ---------------------------------------------------------------- the frame guide

    private static void MakeGuide()
    {
        var go = new GameObject("Frame guide");
        go.transform.SetParent(set.transform, false);
        guide = go.AddComponent<Canvas>();
        guide.renderMode = RenderMode.ScreenSpaceOverlay;
        guide.sortingOrder = 32000;
        for (var i = 0; i < 4; i++)
        {
            var bar = new GameObject("Bar " + i, typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(go.transform, false);
            bar.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            bar.GetComponent<Image>().raycastTarget = false;
            bars[i] = (RectTransform)bar.transform;
            bars[i].offsetMin = bars[i].offsetMax = Vector2.zero;
        }
    }

    /// <summary>The part of the game view the picture keeps, in 0..1 of the view: the middle, in the picture's shape.</summary>
    public static Rect Crop(float viewWidth, float viewHeight)
    {
        var want = Now.width / (float)Mathf.Max(1, Now.height);
        var have = viewWidth / Mathf.Max(1f, viewHeight);
        if (have > want) { var w = want / have; return new Rect((1f - w) * 0.5f, 0f, w, 1f); }
        var h = have / want;
        return new Rect(0f, (1f - h) * 0.5f, 1f, h);
    }

    private static void UpdateGuide()
    {
        if (!guide || !cam) return;
        guide.enabled = capture == null && ShowGuide;
        var c = Crop(cam.pixelWidth, cam.pixelHeight);
        Set(bars[0], new Vector2(0, 0), new Vector2(c.xMin, 1));
        Set(bars[1], new Vector2(c.xMax, 0), new Vector2(1, 1));
        Set(bars[2], new Vector2(c.xMin, 0), new Vector2(c.xMax, c.yMin));
        Set(bars[3], new Vector2(c.xMin, c.yMax), new Vector2(c.xMax, 1));
        static void Set(RectTransform r, Vector2 min, Vector2 max) { if (r) { r.anchorMin = min; r.anchorMax = max; } }
    }

    public static bool ShowGuide = true;

    // ---------------------------------------------------------------- HUD and the game's own characters

    private static void HideHud(bool hide)
    {
        if (hide)
        {
            foreach (var d in UnityEngine.Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsSortMode.None))
                if (d.rootVisualElement != null && d.rootVisualElement.style.display != UnityEngine.UIElements.DisplayStyle.None)
                { d.rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None; hiddenDocs.Add(d); }
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c != guide && c.isRootCanvas && c.enabled && c.gameObject.scene != scene) { c.enabled = false; hiddenCanvases.Add(c); }
            return;
        }
        foreach (var d in hiddenDocs) if (d && d.rootVisualElement != null) d.rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
        foreach (var c in hiddenCanvases) if (c) c.enabled = true;
        hiddenDocs.Clear(); hiddenCanvases.Clear();
    }

    private static void HideGameCharacters()
    {
        var roots = new List<GameObject>();
        roots.AddRange(UnityEngine.Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None).Select(p => p.gameObject));
        roots.AddRange(UnityEngine.Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None).Select(e => e.gameObject));
        foreach (var g in roots)
        {
            if (!g || g.scene == scene) continue;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
                if (!r.forceRenderingOff) { r.forceRenderingOff = true; hidden.Add(r); }
            foreach (var c in g.GetComponentsInChildren<Canvas>(true))
                if (c.enabled) { c.enabled = false; hiddenCanvases.Add(c); }
            // their lights too (a glowing pet, a torch): a hidden character must not light the shot
            foreach (var l in g.GetComponentsInChildren<Light>(true))
                if (l.enabled) { l.enabled = false; hiddenLights.Add(l); }
        }
    }

    private static void ShowGameCharacters()
    {
        foreach (var r in hidden) if (r) r.forceRenderingOff = false;
        hidden.Clear();
        foreach (var l in hiddenLights) if (l) l.enabled = true;
        hiddenLights.Clear();
    }

    // ---------------------------------------------------------------- the cast

    /// <summary>The characters that can be copied into the shot: players by name, then enemies near the camera.</summary>
    public static List<(string kind, string name, GameObject go)> Sources(float enemyRange = 80f)
    {
        var list = new List<(string, string, GameObject)>();
        var game = UnityEngine.Object.FindAnyObjectByType<GameManager>();
        if (game && game.Players != null)
            foreach (var p in game.Players.GetAllPlayers().Where(p => p && !p.isDestroyed).OrderBy(p => p.Name))
                list.Add(("player", p.Name, p.gameObject));
        var near = Mark();
        var seen = new HashSet<string>();
        foreach (var e in UnityEngine.Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None)
                     .Where(e => e && e.gameObject.activeInHierarchy && e.gameObject.scene != scene)
                     .OrderBy(e => (e.transform.position - near).sqrMagnitude))
        {
            if ((e.transform.position - near).magnitude > enemyRange) break;
            var n = CleanName(e.gameObject.name);
            if (seen.Add(n)) list.Add(("enemy", n, e.gameObject));
        }
        return list;
    }

    private static string CleanName(string n) => n.Replace("(Clone)", "").Trim();

    /// <summary>The ground in the middle of the camera's view, where a new stand-in goes.</summary>
    public static Vector3 Mark()
    {
        var ray = new Ray(CameraPosition, CameraRotation * Vector3.forward);
        foreach (var h in Physics.RaycastAll(ray, 400f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            if (!IsCharacter(h.collider)) return h.point;
        return CameraPosition + CameraRotation * Vector3.forward * 12f;
    }

    private static bool IsCharacter(Collider c) => c.GetComponentInParent<PlayerController>() || c.GetComponentInParent<EnemyController>();

    /// <summary>The ground under <paramref name="p"/> (any collider that is not a character), or p itself.</summary>
    public static Vector3 Ground(Vector3 p)
    {
        foreach (var h in Physics.RaycastAll(p + Vector3.up * 30f, Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            if (!IsCharacter(h.collider)) return h.point;
        return p;
    }

    /// <summary>Copies a character into the shot; null and the reason when it cannot.</summary>
    public static Actor Add(string kind, string source, Vector3? at = null, GameObject from = null, bool whereTheyStand = false, string held = null)
    {
        if (!Active) return null;
        if (!from) from = Find(kind, source, at);
        if (!from) { Debug.LogWarning("Photoshoot: no " + kind + " called " + source + " in the game now."); return null; }
        var a = new Actor { Data = { kind = kind, source = source, held = held ?? "" } };
        // the tool goes into the character's hand before the copy is made (the game swaps it back on its next task)
        if (!string.IsNullOrEmpty(held) && from.GetComponent<PlayerController>() is PlayerController holder) Hold(holder, held);
        var pos = at ?? Ground(Mark() + CameraRotation * Vector3.right * (Cast.Count % 2 == 0 ? 1f : -1f) * 1.2f * ((Cast.Count + 1) / 2));
        a.Root = StandIn(from, pos, a);
        a.Data.position = pos;
        a.Data.yaw = YawFacing(pos, CameraPosition);
        if (whereTheyStand)
        {
            // in the character's own spot and facing, so a woodcutter stays at its tree, a fisher at the water
            a.Data.position = pos = from.transform.position;
            a.Data.yaw = from.transform.eulerAngles.y;
            a.Root.transform.position = pos;
        }
        a.Root.transform.rotation = Quaternion.Euler(0f, a.Data.yaw, 0f);
        a.Animator = a.Root.GetComponentInChildren<Animator>(true);
        if (a.Animator) a.Animator.enabled = false;
        // a model under the root that drifted while its character ran (root motion) goes back onto the root
        if (a.Animator && a.Animator.transform != a.Root.transform)
            a.Animator.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        a.Clips = a.Animator && a.Animator.runtimeAnimatorController
            ? a.Animator.runtimeAnimatorController.animationClips.Where(c => c).GroupBy(c => c.name).Select(g => g.First()).OrderBy(c => c.name).ToArray()
            : new AnimationClip[0];
        // the stand-in starts in the frame its character is in now (fighting, chopping, casting), else an idle
        var (clipNow, timeNow) = Playing(from);
        var start = a.Clips.FirstOrDefault(c => c.name == clipNow)
            ?? a.Clips.FirstOrDefault(c => c.name == "Idle")
            ?? a.Clips.FirstOrDefault(c => c.name.EndsWith("Idle", StringComparison.OrdinalIgnoreCase))
            ?? a.Clips.FirstOrDefault();
        a.Data.clip = start ? start.name : null;
        a.Data.time = start && start.name == clipNow ? timeNow : 0.3f;
        Cast.Add(a);
        Pose(a);
        Raise();
        return a;
    }

    /// <summary>The tools a player can be given for a shot, as the window lists them ("" is as it is).</summary>
    public static readonly string[] Tools = { "", "pickaxe", "rod", "hammer", "hatchet", "rake", "shovel" };

    private static void Hold(PlayerController p, string tool)
    {
        var e = p ? p.Equipment : null;
        if (!e) return;
        switch (tool)
        {
            case "pickaxe": e.ShowPickAxe(); break;
            case "rod": e.ShowFishingRod(); break;
            case "hammer": e.ShowHammer(); break;
            case "hatchet": e.ShowHatchet(); break;
            case "rake": e.ShowRake(); break;
            case "shovel": e.ShowShovel(); break;
        }
    }

    /// <summary>Copies the character again (a new tool in hand), keeping its spot, pose and dressing.</summary>
    public static Actor Recopy(Actor a)
    {
        var index = Cast.IndexOf(a);
        if (index < 0) return a;
        var data = JsonUtility.FromJson<ActorData>(JsonUtility.ToJson(a.Data));
        Remove(a);
        var n = Add(data.kind, data.source, data.position, null, false, data.held);
        if (n == null) return null;
        n.Data = data;
        Cast.Remove(n);
        Cast.Insert(Mathf.Min(index, Cast.Count), n);
        Dress(n);
        Pose(n);
        Raise();
        return n;
    }

    /// <summary>Pet, aura and level-up glow as the actor's data says.</summary>
    public static void Dress(Actor a)
    {
        if (a == null || !a.Root) return;
        foreach (var p in a.Pets) if (p) p.SetActive(!a.Data.hidePet);
        foreach (var r in a.Auras) if (r) r.SetActive(!a.Data.hideAura);
        if (a.Data.levelUp && !a.Glow) a.Glow = Glow(a);
        if (!a.Data.levelUp && a.Glow) { UnityEngine.Object.Destroy(a.Glow); a.Glow = null; }
    }

    // the game's level-up effect, made to loop and with its bright middle toned down so the one leveling shows through
    private static GameObject Glow(Actor a)
    {
        var handler = UnityEngine.Object.FindObjectsByType<EffectHandler>(FindObjectsSortMode.None).FirstOrDefault(h => h.gameObject.scene != scene);
        var field = typeof(EffectHandler).GetField("LevelUpPrefab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var prefab = handler && field != null ? field.GetValue(handler) as GameObject : null;
        if (!prefab) { Debug.LogWarning("Photoshoot: the level-up effect was not found."); return null; }
        var fx = UnityEngine.Object.Instantiate(prefab, a.Root.transform);
        fx.name = "Level-up glow";
        fx.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        fx.SetActive(true);
        foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            if (ps.name == "Central_blur")
            {
                var colour = main.startColor;
                Color Soft(Color c) { c.a = 0.42f; return c; }
                colour.color = Soft(colour.color); colour.colorMin = Soft(colour.colorMin); colour.colorMax = Soft(colour.colorMax);
                main.startColor = colour;
            }
            ps.Clear();
            ps.Play();
        }
        return fx;
    }

    /// <summary>Used-up trees, rocks and plants within <paramref name="radius"/> of the cast stand again. Their
    /// renderer can also be behind (a stump drawn for one that stands), so each is switched off and on.</summary>
    public static int Regrow(float radius = 6f)
    {
        if (Cast.Count == 0) return 0;
        var spots = Cast.Select(c => new Vector2(c.Data.position.x, c.Data.position.z)).ToList();
        var n = 0;
        foreach (var field in UnityEngine.Object.FindObjectsByType<ResourceField>(FindObjectsSortMode.None))
            for (var k = 0; k < field.Count; k++)
            {
                var p = field.Instances[k].position;
                var at = new Vector2(p.x, p.z);
                if (!spots.Any(s => Vector2.Distance(s, at) < radius)) continue;
                field.SetDepleted(k, true);
                field.SetDepleted(k, false);
                n++;
            }
        return n;
    }

    /// <summary>The clip the character's animator is playing most of now, and how far through it (0..1).</summary>
    private static (string clip, float time) Playing(GameObject go)
    {
        var anim = go ? go.GetComponentInChildren<Animator>() : null;
        if (!anim || !anim.isActiveAndEnabled || !anim.runtimeAnimatorController) return (null, 0f);
        var best = (clip: (string)null, time: 0f, weight: 0f);
        for (var layer = 0; layer < anim.layerCount; layer++)
        {
            var lw = layer == 0 ? 1f : anim.GetLayerWeight(layer);
            var state = anim.GetCurrentAnimatorStateInfo(layer);
            foreach (var info in anim.GetCurrentAnimatorClipInfo(layer))
                if (info.clip && info.weight * lw > best.weight)
                    best = (info.clip.name, Mathf.Repeat(state.normalizedTime, 1f), info.weight * lw);
        }
        return (best.clip, best.time);
    }

    private static float YawFacing(Vector3 from, Vector3 to)
    {
        var d = to - from; d.y = 0f;
        return d.sqrMagnitude < 0.001f ? 0f : Quaternion.LookRotation(d).eulerAngles.y;
    }

    private static GameObject Find(string kind, string source, Vector3? near)
    {
        if (kind == "player")
        {
            var game = UnityEngine.Object.FindAnyObjectByType<GameManager>();
            var p = game?.Players?.GetAllPlayers().FirstOrDefault(x => x && string.Equals(x.Name, source, StringComparison.OrdinalIgnoreCase));
            return p ? p.gameObject : null;
        }
        var at = near ?? Mark();
        return UnityEngine.Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None)
            .Where(e => e && e.gameObject.activeInHierarchy && e.gameObject.scene != scene && CleanName(e.gameObject.name) == source)
            .OrderBy(e => (e.transform.position - at).sqrMagnitude).Select(e => e.gameObject).FirstOrDefault();
    }

    /// <summary>
    ///     A copy of <paramref name="source"/> that only keeps its looks: made under a parent that is switched off, so
    ///     none of its scripts ever wake, and stripped of every script, collider, agent, sound and camera before it is
    ///     switched on. Meshes and materials the game made at runtime are copied too, so the original changing its gear
    ///     cannot take them away.
    /// </summary>
    private static GameObject StandIn(GameObject source, Vector3 position, Actor into)
    {
        var holder = new GameObject("(making)");
        holder.SetActive(false);
        SceneManager.MoveGameObjectToScene(holder, scene);
        var copy = UnityEngine.Object.Instantiate(source, position, Quaternion.identity, holder.transform);
        copy.name = CleanName(source.name);
        copy.transform.localScale = source.transform.lossyScale;
        foreach (var t in copy.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        foreach (var c in copy.GetComponentsInChildren<Canvas>(true)) c.gameObject.SetActive(false);
        // pets and the milestone aura are known by their scripts and name, before the scripts go
        into.Pets = copy.GetComponentsInChildren<PetController>(true).Select(p => p.gameObject)
            .Concat(copy.GetComponentsInChildren<BattlePetController>(true).Select(p => p.gameObject))
            .Where(g => g != copy).Distinct().ToList();
        into.Auras = copy.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Milestone Aura").Select(t => t.gameObject).ToList();
        Strip(copy);
        foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
        {
            r.forceRenderingOff = false;
            var mats = r.sharedMaterials;
            var changed = false;
            for (var i = 0; i < mats.Length; i++)
                if (mats[i] && !EditorUtility.IsPersistent(mats[i])) { mats[i] = new Material(mats[i]); copies.Add(mats[i]); changed = true; }
            if (changed) r.sharedMaterials = mats;
            if (r is SkinnedMeshRenderer s && s.sharedMesh && !EditorUtility.IsPersistent(s.sharedMesh)) { s.sharedMesh = UnityEngine.Object.Instantiate(s.sharedMesh); copies.Add(s.sharedMesh); }
        }
        foreach (var f in copy.GetComponentsInChildren<MeshFilter>(true))
            if (f.sharedMesh && !EditorUtility.IsPersistent(f.sharedMesh)) { f.sharedMesh = UnityEngine.Object.Instantiate(f.sharedMesh); copies.Add(f.sharedMesh); }
        copy.transform.SetParent(castRoot, true);
        UnityEngine.Object.Destroy(holder);
        return copy;
    }

    private static bool Keep(Component c) =>
        c is Transform || c is Renderer || c is MeshFilter || c is Animator || c is ParticleSystem || c is LODGroup || c is Cloth || c is Light;

    private static void Strip(GameObject root)
    {
        for (var pass = 0; pass < 8; pass++)
        {
            var removed = false;
            foreach (var c in root.GetComponentsInChildren<Component>(true))
            {
                if (!c || Keep(c) || Required(c)) continue;
                UnityEngine.Object.DestroyImmediate(c);
                removed = true;
            }
            if (!removed) break;
        }
    }

    // another component on the same object needs this one ([RequireComponent]): it goes first
    private static bool Required(Component c)
    {
        var t = c.GetType();
        foreach (var o in c.GetComponents<Component>())
        {
            if (!o || o == c) continue;
            foreach (RequireComponent r in o.GetType().GetCustomAttributes(typeof(RequireComponent), true))
                if ((r.m_Type0 != null && r.m_Type0.IsAssignableFrom(t)) || (r.m_Type1 != null && r.m_Type1.IsAssignableFrom(t)) || (r.m_Type2 != null && r.m_Type2.IsAssignableFrom(t)))
                    return true;
        }
        return false;
    }

    public static void Remove(Actor a)
    {
        if (a.Root) UnityEngine.Object.Destroy(a.Root);
        Cast.Remove(a);
        Raise();
    }

    /// <summary>The stand-in at its spot, turned and holding its frame.</summary>
    public static void Pose(Actor a)
    {
        if (a == null || !a.Root) return;
        a.Root.transform.SetPositionAndRotation(a.Data.position, Quaternion.Euler(0f, a.Data.yaw, 0f));
        var clip = a.Clips.FirstOrDefault(c => c.name == a.Data.clip);
        if (clip && a.Animator)
        {
            // a clip that moves the root (generic rigs, root motion) would carry the stand-in off its spot: the frame
            // is sampled, then the animator's object goes back where it was
            var t = a.Animator.transform;
            var lp = t.localPosition; var lr = t.localRotation;
            clip.SampleAnimation(a.Animator.gameObject, clip.length * Mathf.Clamp01(a.Data.time));
            t.localPosition = lp; t.localRotation = lr;
            if (t == a.Root.transform) a.Root.transform.SetPositionAndRotation(a.Data.position, Quaternion.Euler(0f, a.Data.yaw, 0f));
        }
        UpdateFocus();
    }

    /// <summary>The stand-in was moved by hand (Scene view): its spot and turn are read back.</summary>
    public static void ReadBack(Actor a)
    {
        if (a == null || !a.Root) return;
        a.Data.position = a.Root.transform.position;
        a.Data.yaw = a.Root.transform.eulerAngles.y;
    }

    // ---------------------------------------------------------------- the camera

    public static void CameraFromSceneView()
    {
        var sv = SceneView.lastActiveSceneView;
        if (!sv || !sv.camera) return;
        CameraPosition = sv.camera.transform.position;
        CameraRotation = sv.camera.transform.rotation;
        Place = WhereIs(CameraPosition);
        UpdateFocus();
        Raise();
    }

    public static void SceneViewFromCamera()
    {
        var sv = SceneView.lastActiveSceneView;
        if (!sv) return;
        sv.cameraSettings.fieldOfView = Now.fov;
        var pivotDistance = 8f;
        sv.LookAt(CameraPosition + CameraRotation * Vector3.forward * pivotDistance, CameraRotation, pivotDistance, false, true);
    }

    /// <summary>Puts the camera in front of the cast, all of them in view.</summary>
    public static void FrameCast()
    {
        if (Cast.Count == 0) return;
        var b = Bounds(Cast[0].Root);
        foreach (var a in Cast) if (a.Root) b.Encapsulate(Bounds(a.Root));
        // from the side the camera looks from now, at about eye level (5 to 20 degrees down)
        var forward = CameraRotation * Vector3.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        forward = Quaternion.AngleAxis(Mathf.Clamp(Vector3.Angle(CameraRotation * Vector3.forward, forward.normalized), 5f, 20f), Vector3.Cross(Vector3.up, forward.normalized)) * forward.normalized;
        var radius = b.extents.magnitude;
        var fovRad = Now.fov * Mathf.Deg2Rad;
        var aspect = Now.width / (float)Mathf.Max(1, Now.height);
        var fit = Mathf.Min(fovRad, 2f * Mathf.Atan(Mathf.Tan(fovRad * 0.5f) * aspect));
        var distance = radius / Mathf.Sin(fit * 0.5f) * 0.9f;
        CameraPosition = b.center - forward * distance;
        CameraRotation = Quaternion.LookRotation(b.center - CameraPosition);
        UpdateFocus();
        Raise();
    }

    public static string WhereIs(Vector3 p)
    {
        var game = UnityEngine.Object.FindAnyObjectByType<GameManager>();
        var island = game && game.Islands ? game.Islands.FindIsland(p) : null;
        return island ? island.Identifier : (p.z < -3000f ? "Tower" : "");
    }

    // ---------------------------------------------------------------- taking the picture

    private sealed class Capture { public int Step; public int Wait; public string Temp; public int Super; public Rect Crop; public string Output; public Action<string, Texture2D> Done; public double Started; }
    private static Capture capture;
    public static bool Taking => capture != null;

    /// <summary>
    ///     Takes the picture: the frame guide goes for a moment, the game view is captured bigger than the picture, then
    ///     cropped to its shape and scaled down into <see cref="Look.output"/> (png or jpg by the name). <paramref name="done"/>
    ///     gets the path (null when it failed) and the picture.
    /// </summary>
    public static void Take(Action<string, Texture2D> done = null)
    {
        if (!Active || capture != null || !cam) { done?.Invoke(null, null); return; }
        var crop = Crop(cam.pixelWidth, cam.pixelHeight);
        var cropHeight = Mathf.Max(1f, crop.height * cam.pixelHeight);
        var super = Mathf.Clamp(Mathf.CeilToInt(Now.height * 1.5f / cropHeight), 1, 4);
        var temp = Path.GetFullPath("Temp/photoshoot-capture.png");
        if (File.Exists(temp)) File.Delete(temp);
        capture = new Capture { Step = 0, Wait = 3, Temp = temp, Super = super, Crop = crop, Output = Now.output, Done = done, Started = EditorApplication.timeSinceStartup };
        UpdateGuide();
        EditorApplication.ExecuteMenuItem("Window/General/Game");
    }

    private static void StepCapture()
    {
        var c = capture;
        if (c == null) return;
        if (EditorApplication.timeSinceStartup - c.Started > 20.0) { capture = null; Debug.LogWarning("Photoshoot: the capture did not come back."); c.Done?.Invoke(null, null); return; }
        if (c.Step == 0)
        {
            if (--c.Wait > 0) return;
            ScreenCapture.CaptureScreenshot(c.Temp, c.Super);
            c.Step = 1;
            return;
        }
        if (!File.Exists(c.Temp)) return;
        byte[] bytes;
        try { bytes = File.ReadAllBytes(c.Temp); } catch (IOException) { return; }
        if (bytes.Length < 64) return;
        capture = null;
        var full = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!full.LoadImage(bytes)) { UnityEngine.Object.DestroyImmediate(full); c.Done?.Invoke(null, null); return; }
        var picture = CropAndScale(full, c.Crop, Now.width, Now.height);
        UnityEngine.Object.DestroyImmediate(full);
        var path = c.Output;
        var dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        var ext = Path.GetExtension(path).ToLowerInvariant();
        File.WriteAllBytes(path, ext == ".jpg" || ext == ".jpeg" ? picture.EncodeToJPG(92) : picture.EncodeToPNG());
        if (path.Replace('\\', '/').StartsWith("Assets/")) AssetDatabase.ImportAsset(path);
        Debug.Log("Photoshoot: " + path + " (" + Now.width + "x" + Now.height + ", from a " + bytes.Length / 1024 + " KB capture at " + c.Super + "x)");
        c.Done?.Invoke(path, picture);
    }

    // area averaging: each picture pixel is the mean of the capture pixels it covers
    private static Texture2D CropAndScale(Texture2D src, Rect crop, int width, int height)
    {
        var sw = src.width; var sh = src.height;
        var px = src.GetPixels32();
        var x0 = crop.xMin * sw; var y0 = crop.yMin * sh;
        var cw = crop.width * sw; var ch = crop.height * sh;
        var outPx = new Color32[width * height];
        var fx = cw / width; var fy = ch / height;
        for (var y = 0; y < height; y++)
        {
            var sy0 = y0 + y * fy; var sy1 = sy0 + fy;
            var iy0 = Mathf.Clamp((int)sy0, 0, sh - 1); var iy1 = Mathf.Clamp(Mathf.CeilToInt(sy1) - 1, iy0, sh - 1);
            for (var x = 0; x < width; x++)
            {
                var sx0 = x0 + x * fx; var sx1 = sx0 + fx;
                var ix0 = Mathf.Clamp((int)sx0, 0, sw - 1); var ix1 = Mathf.Clamp(Mathf.CeilToInt(sx1) - 1, ix0, sw - 1);
                float r = 0, g = 0, b = 0, wsum = 0;
                for (var iy = iy0; iy <= iy1; iy++)
                {
                    var wy = Mathf.Min(iy + 1, sy1) - Mathf.Max(iy, sy0);
                    if (wy <= 0) continue;
                    var row = iy * sw;
                    for (var ix = ix0; ix <= ix1; ix++)
                    {
                        var wx = Mathf.Min(ix + 1, sx1) - Mathf.Max(ix, sx0);
                        if (wx <= 0) continue;
                        var w = wx * wy;
                        var p = px[row + ix];
                        r += p.r * w; g += p.g * w; b += p.b * w; wsum += w;
                    }
                }
                if (wsum <= 0) wsum = 1;
                outPx[y * width + x] = new Color32((byte)Mathf.Clamp(Mathf.RoundToInt(r / wsum), 0, 255), (byte)Mathf.Clamp(Mathf.RoundToInt(g / wsum), 0, 255), (byte)Mathf.Clamp(Mathf.RoundToInt(b / wsum), 0, 255), 255);
            }
        }
        var t = new Texture2D(width, height, TextureFormat.RGBA32, false);
        t.SetPixels32(outPx);
        t.Apply();
        return t;
    }

    // ---------------------------------------------------------------- shots

    public static IEnumerable<string> Shots() =>
        Directory.Exists(ShotFolder) ? Directory.GetFiles(ShotFolder, "*.json").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n) : Enumerable.Empty<string>();

    public static string SaveShot(string name)
    {
        foreach (var a in Cast) ReadBack(a);
        var shot = new Shot
        {
            name = name,
            place = WhereIs(CameraPosition),
            cameraPosition = CameraPosition,
            cameraRotation = CameraRotation.eulerAngles,
            look = JsonUtility.FromJson<Look>(JsonUtility.ToJson(Now)),
            cast = Cast.Select(a => JsonUtility.FromJson<ActorData>(JsonUtility.ToJson(a.Data))).ToList(),
        };
        Directory.CreateDirectory(ShotFolder);
        var path = Path.Combine(ShotFolder, name + ".json");
        File.WriteAllText(path, JsonUtility.ToJson(shot, true));
        return path;
    }

    /// <summary>Sets a saved shot up again: look, camera and cast. What could not be found is in the returned text.</summary>
    public static string LoadShot(string name)
    {
        var path = Path.Combine(ShotFolder, name + ".json");
        if (!File.Exists(path)) return "No shot " + name;
        var shot = JsonUtility.FromJson<Shot>(File.ReadAllText(path));
        if (!Active) { var why = Begin(); if (why != null) return why; }
        foreach (var a in Cast.ToList()) Remove(a);
        Now = shot.look ?? new Look();
        Place = shot.place ?? "";
        CameraPosition = shot.cameraPosition;
        CameraRotation = Quaternion.Euler(shot.cameraRotation);
        var missing = new List<string>();
        foreach (var d in shot.cast)
        {
            var a = Add(d.kind, d.source, d.position, null, false, d.held);
            if (a == null) { missing.Add(d.source); continue; }
            a.Data = d;
            Dress(a);
            Pose(a);
        }
        if (Now.regrow) Regrow();
        Apply();
        BringWeather();
        Raise();
        return missing.Count == 0 ? null : "Not in the game now: " + string.Join(", ", missing);
    }
}
