using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
///     Ravenfall > Photoshoot: sets up and takes real in-game pictures (see <see cref="Photoshoot"/> and
///     docs/photoshoot.md). Works in play mode, with the game loaded.
/// </summary>
public sealed class PhotoshootWindow : EditorWindow
{
    private static readonly Color Dim = new Color(0.62f, 0.62f, 0.62f);

    private static readonly (string label, int w, int h, string folder, string ext)[] Formats =
    {
        ("Quest card 512 x 512", 512, 512, "Assets/World/Quests/Resources/QuestUI", ".png"),
        ("What's New 1792 x 864", 1792, 864, "Assets/World/WhatsNew/Resources/WhatsNew", ".jpg"),
        ("Website wide 1600 x 900", 1600, 900, "tools/photoshoot/out", ".jpg"),
        ("Custom", 0, 0, "tools/photoshoot/out", ".png"),
    };

    [SerializeField] private string shotName = "new-shot";

    private VisualElement body, castList, notInPlay;
    private Label status;
    private Image preview;
    private Button startButton, endButton, takeButton;
    private Texture2D lastPicture;

    [MenuItem("Ravenfall/Photoshoot")]
    public static void Open()
    {
        var w = GetWindow<PhotoshootWindow>("Photoshoot");
        w.minSize = new Vector2(440, 600);
        w.Show();
    }

    private void OnEnable()
    {
        Photoshoot.Changed += Refresh;
        EditorApplication.playModeStateChanged += OnPlayMode;
        EditorApplication.update += Watch;
    }

    private void OnDisable()
    {
        Photoshoot.Changed -= Refresh;
        EditorApplication.playModeStateChanged -= OnPlayMode;
        EditorApplication.update -= Watch;
        if (lastPicture) DestroyImmediate(lastPicture);
    }

    private void OnPlayMode(PlayModeStateChange _) => Refresh();

    // a stand-in moved or turned in the Scene view keeps its new spot
    private void Watch()
    {
        foreach (var a in Photoshoot.Cast)
        {
            if (!a.Root || !a.Root.transform.hasChanged) continue;
            a.Root.transform.hasChanged = false;
            Photoshoot.ReadBack(a);
        }
    }

    // ---------------------------------------------------------------- building blocks

    private static Label Header(string text)
    {
        var l = new Label(text);
        l.style.unityFontStyleAndWeight = FontStyle.Bold;
        l.style.fontSize = 13;
        l.style.marginTop = 12; l.style.marginBottom = 4;
        return l;
    }

    private static Label Note(string text)
    {
        var l = new Label(text);
        l.style.whiteSpace = WhiteSpace.Normal;
        l.style.color = Dim;
        l.style.marginBottom = 4;
        return l;
    }

    private static VisualElement Row()
    {
        var r = new VisualElement();
        r.style.flexDirection = FlexDirection.Row;
        r.style.alignItems = Align.Center;
        r.style.flexWrap = Wrap.Wrap;
        r.style.marginBottom = 2;
        return r;
    }

    private static Button Btn(string text, Action click, float width = -1, string tooltip = null)
    {
        var b = new Button(click) { text = text, tooltip = tooltip };
        if (width > 0) b.style.width = width;
        b.style.height = 22;
        return b;
    }

    private static Slider Slide(string label, float min, float max, float value, Action<float> set, string tooltip = null)
    {
        var s = new Slider(label, min, max) { value = value, showInputField = true, tooltip = tooltip };
        s.RegisterValueChangedCallback(e => { set(e.newValue); Photoshoot.Apply(); });
        return s;
    }

    private static Toggle Check(string label, bool value, Action<bool> set, string tooltip = null)
    {
        var t = new Toggle(label) { value = value, tooltip = tooltip };
        t.RegisterValueChangedCallback(e => { set(e.newValue); Photoshoot.Apply(); });
        return t;
    }

    // ---------------------------------------------------------------- the window

    public void CreateGUI()
    {
        var root = rootVisualElement;
        root.style.paddingLeft = 8; root.style.paddingRight = 8; root.style.paddingTop = 6; root.style.paddingBottom = 6;

        var top = Row();
        startButton = Btn("Start photoshoot", Start);
        startButton.style.flexGrow = 1; startButton.style.height = 28; startButton.style.unityFontStyleAndWeight = FontStyle.Bold;
        endButton = Btn("End", () => Photoshoot.End(), 70);
        endButton.style.height = 28;
        top.Add(startButton); top.Add(endButton);
        root.Add(top);

        status = Note("");
        root.Add(status);

        notInPlay = Note("The photoshoot works on the running game: enter play mode (muted), let the game load and sign in, go where the picture should be taken, then start. The HUD hides, the camera is yours, and copies of characters can be posed. Nothing is saved into the open scenes.");
        root.Add(notInPlay);

        var scroll = new ScrollView();
        scroll.style.flexGrow = 1;
        root.Add(scroll);
        body = new VisualElement();
        scroll.Add(body);
        Refresh();
    }

    private void Start()
    {
        var why = Photoshoot.Begin();
        status.text = why ?? "";
        Refresh();
    }

    private void Refresh()
    {
        if (body == null) return;
        var active = Photoshoot.Active;
        startButton.SetEnabled(EditorApplication.isPlaying && !active);
        endButton.SetEnabled(active);
        notInPlay.style.display = active ? DisplayStyle.None : DisplayStyle.Flex;
        body.Clear();
        if (!active)
        {
            body.Add(Header("Shots"));
            body.Add(Note("A saved shot can be set up again here once the game runs (the same characters must be in the game)."));
            AddShotRows(body);
            return;
        }
        BuildPicture(body);
        BuildCamera(body);
        BuildCast(body);
        BuildLook(body);
        body.Add(Header("Shots"));
        body.Add(Note("A shot keeps the camera, the cast and the look in " + Photoshoot.ShotFolder + ", so the picture can be taken again later."));
        AddShotRows(body);
    }

    private void BuildPicture(VisualElement parent)
    {
        var now = Photoshoot.Now;
        parent.Add(Header("Picture"));
        var current = Array.FindIndex(Formats, f => f.w == now.width && f.h == now.height);
        if (current < 0) current = Formats.Length - 1;
        var format = new PopupField<string>("Format", Formats.Select(f => f.label).ToList(), current);
        format.RegisterValueChangedCallback(e =>
        {
            var f = Formats.First(x => x.label == e.newValue);
            if (f.w > 0) { now.width = f.w; now.height = f.h; }
            var file = Path.GetFileNameWithoutExtension(now.output);
            now.output = f.folder + "/" + (string.IsNullOrEmpty(file) ? "picture" : file) + f.ext;
            Refresh();
        });
        parent.Add(format);
        var size = Row();
        var w = new IntegerField("Size") { value = now.width }; w.style.flexGrow = 1;
        var h = new IntegerField { value = now.height }; h.style.width = 70;
        w.RegisterValueChangedCallback(e => now.width = Mathf.Clamp(e.newValue, 16, 4096));
        h.RegisterValueChangedCallback(e => now.height = Mathf.Clamp(e.newValue, 16, 4096));
        size.Add(w); size.Add(h);
        parent.Add(size);
        var outRow = Row();
        var output = new TextField("Save to") { value = now.output }; output.style.flexGrow = 1;
        output.RegisterValueChangedCallback(e => now.output = e.newValue);
        outRow.Add(output);
        outRow.Add(Btn("...", () =>
        {
            var p = EditorUtility.SaveFilePanel("Save the picture to", Path.GetDirectoryName(Path.GetFullPath(now.output)), Path.GetFileName(now.output), Path.GetExtension(now.output).TrimStart('.'));
            if (string.IsNullOrEmpty(p)) return;
            var project = Path.GetFullPath(".").Replace('\\', '/') + "/";
            p = p.Replace('\\', '/');
            now.output = p.StartsWith(project) ? p.Substring(project.Length) : p;
            Refresh();
        }, 30));
        parent.Add(outRow);
        parent.Add(Note("The game view shows the picture's frame (dark outside). Pictures over a file the game uses replace it: keep the old one in git until the new one is liked."));
        var takeRow = Row();
        takeButton = Btn("Take picture", Take);
        takeButton.style.flexGrow = 1; takeButton.style.height = 30; takeButton.style.unityFontStyleAndWeight = FontStyle.Bold;
        takeRow.Add(takeButton);
        takeRow.Add(Check("Frame guide", Photoshoot.ShowGuide, v => Photoshoot.ShowGuide = v));
        parent.Add(takeRow);
        preview = new Image { scaleMode = ScaleMode.ScaleToFit, image = lastPicture };
        preview.style.height = lastPicture ? 180 : 0;
        preview.style.marginTop = 4;
        parent.Add(preview);
    }

    private void Take()
    {
        takeButton.SetEnabled(false);
        Photoshoot.Take((path, picture) =>
        {
            if (lastPicture) DestroyImmediate(lastPicture);
            lastPicture = picture;
            status.text = path != null ? "Saved " + path : "The picture could not be taken.";
            Refresh();
            Focus();
        });
    }

    private void BuildCamera(VisualElement parent)
    {
        var now = Photoshoot.Now;
        parent.Add(Header("Camera"));
        parent.Add(Note("Fly the Scene view to the shot (right mouse and WASD, F on a stand-in), then copy it to the game camera."));
        var r = Row();
        var a = Btn("Camera from Scene view", Photoshoot.CameraFromSceneView); a.style.flexGrow = 1;
        var b = Btn("Scene view from camera", Photoshoot.SceneViewFromCamera); b.style.flexGrow = 1;
        var c = Btn("Frame the cast", Photoshoot.FrameCast, 110);
        r.Add(a); r.Add(b); r.Add(c);
        parent.Add(r);
        parent.Add(Slide("Field of view", 10f, 75f, now.fov, v => now.fov = v, "Lower is more zoomed in, with flatter depth, like a long lens."));
        var place = Photoshoot.WhereIs(Photoshoot.CameraPosition);
        parent.Add(Note("Place: " + (string.IsNullOrEmpty(place) ? "(open water)" : place)));
    }

    private void BuildCast(VisualElement parent)
    {
        parent.Add(Header("Cast"));
        parent.Add(Note("Stand-ins are copies of characters in the game, as they look now (gear, weapon in hand, pet). Move and turn them in the Scene view with the usual tools."));
        var sources = Photoshoot.Sources();
        var add = Row();
        if (sources.Count > 0)
        {
            var labels = sources.Select(s => s.kind == "player" ? s.name : s.name + " (enemy)").ToList();
            var pick = new PopupField<string>(labels, 0); pick.style.flexGrow = 1;
            add.Add(pick);
            add.Add(Btn("Add", () =>
            {
                var s = sources[labels.IndexOf(pick.value)];
                Photoshoot.Add(s.kind, s.name, null, s.go);
            }, 60));
            add.Add(Btn("Where they stand", () =>
            {
                var s = sources[labels.IndexOf(pick.value)];
                Photoshoot.Add(s.kind, s.name, null, s.go, true);
            }, 120, "In the character's own spot, facing and frame: a woodcutter stays at its tree"));
        }
        add.Add(Btn("Add selected", AddSelected, 100, "A character picked in the Hierarchy or Scene view"));
        parent.Add(add);

        castList = new VisualElement();
        parent.Add(castList);
        for (var i = 0; i < Photoshoot.Cast.Count; i++) castList.Add(ActorPanel(Photoshoot.Cast[i], i));
    }

    private void AddSelected()
    {
        var go = Selection.activeGameObject;
        if (!go) return;
        var p = go.GetComponentInParent<PlayerController>();
        if (p) { Photoshoot.Add("player", p.Name, null, p.gameObject); return; }
        var e = go.GetComponentInParent<EnemyController>();
        if (e) { Photoshoot.Add("enemy", e.gameObject.name.Replace("(Clone)", "").Trim(), null, e.gameObject); return; }
        status.text = "Pick a player or an enemy.";
    }

    private VisualElement ActorPanel(Photoshoot.Actor a, int index)
    {
        var box = new VisualElement();
        box.style.borderTopWidth = 1; box.style.borderTopColor = new Color(0.3f, 0.3f, 0.3f);
        box.style.paddingTop = 4; box.style.marginTop = 4;
        var head = Row();
        var name = new Label((index + 1) + ". " + a.Label);
        name.style.unityFontStyleAndWeight = FontStyle.Bold; name.style.flexGrow = 1;
        head.Add(name);
        head.Add(Btn("Select", () => { Selection.activeGameObject = a.Root; SceneView.lastActiveSceneView?.FrameSelected(); }, 60));
        head.Add(Btn("Ground", () => { a.Data.position = Photoshoot.Ground(a.Data.position); Photoshoot.Pose(a); }, 60, "Stand on the ground under it"));
        head.Add(Btn("Face camera", () =>
        {
            var d = Photoshoot.CameraPosition - a.Data.position; d.y = 0;
            if (d.sqrMagnitude > 0.001f) a.Data.yaw = Quaternion.LookRotation(d).eulerAngles.y;
            Photoshoot.Pose(a); Refresh();
        }, 90));
        head.Add(Btn("X", () => Photoshoot.Remove(a), 26, "Remove"));
        box.Add(head);

        if (a.Clips.Length > 0)
        {
            var names = a.Clips.Select(c => c.name).ToList();
            var at = Mathf.Max(0, names.IndexOf(a.Data.clip));
            var clipRow = Row();
            var clip = new PopupField<string>("Animation", names, at); clip.style.flexGrow = 1;
            clip.RegisterValueChangedCallback(e => { a.Data.clip = e.newValue; Photoshoot.Pose(a); });
            clipRow.Add(clip);
            clipRow.Add(Btn("<", () => { a.Data.clip = names[(names.IndexOf(a.Data.clip) - 1 + names.Count) % names.Count]; Photoshoot.Pose(a); Refresh(); }, 24));
            clipRow.Add(Btn(">", () => { a.Data.clip = names[(names.IndexOf(a.Data.clip) + 1) % names.Count]; Photoshoot.Pose(a); Refresh(); }, 24));
            box.Add(clipRow);
            var time = new Slider("Moment", 0f, 1f) { value = a.Data.time, showInputField = true };
            time.RegisterValueChangedCallback(e => { a.Data.time = e.newValue; Photoshoot.Pose(a); });
            box.Add(time);
        }
        var yaw = new Slider("Turn", 0f, 360f) { value = Mathf.Repeat(a.Data.yaw, 360f), showInputField = true };
        yaw.RegisterValueChangedCallback(e => { a.Data.yaw = e.newValue; Photoshoot.Pose(a); });
        box.Add(yaw);
        var focus = new Toggle("Focus here") { value = Photoshoot.Now.focusOn == index, tooltip = "Depth of field keeps this one sharp" };
        focus.RegisterValueChangedCallback(e => { if (e.newValue) { Photoshoot.Now.focusOn = index; Photoshoot.Apply(); Refresh(); } });
        box.Add(focus);

        var dress = Row();
        if (a.Data.kind == "player")
        {
            var tools = Photoshoot.Tools.Select(t => t == "" ? "as it is" : t).ToList();
            var held = new PopupField<string>("In hand", tools, Mathf.Max(0, Array.IndexOf(Photoshoot.Tools, a.Data.held ?? "")))
            { tooltip = "Gives the character a tool before copying it again" };
            held.style.minWidth = 220;
            held.RegisterValueChangedCallback(e => { a.Data.held = e.newValue == "as it is" ? "" : e.newValue; Photoshoot.Recopy(a); Refresh(); });
            dress.Add(held);
        }
        if (a.Pets.Count > 0) dress.Add(DressCheck("Pet", !a.Data.hidePet, v => a.Data.hidePet = !v, a));
        if (a.Auras.Count > 0) dress.Add(DressCheck("Aura", !a.Data.hideAura, v => a.Data.hideAura = !v, a));
        if (a.Data.kind == "player") dress.Add(DressCheck("Level-up glow", a.Data.levelUp, v => a.Data.levelUp = v, a));
        if (dress.childCount > 0) box.Add(dress);
        return box;
    }

    private static Toggle DressCheck(string label, bool value, Action<bool> set, Photoshoot.Actor a)
    {
        // the text after the box, so a row of them stays short
        var t = new Toggle { text = label, value = value };
        t.style.marginLeft = 12;
        t.RegisterValueChangedCallback(e => { set(e.newValue); Photoshoot.Dress(a); });
        return t;
    }

    private void BuildLook(VisualElement parent)
    {
        var now = Photoshoot.Now;
        parent.Add(Header("Light and look"));
        parent.Add(Slide("Time of day", 0f, 1f, now.timeOfDay, v => now.timeOfDay = v, "0 is dawn, 0.25 midday, 0.5 dusk, 0.75 midnight"));
        parent.Add(Check("Hold the time", now.holdTime, v => now.holdTime = v));
        var weatherRow = Row();
        var kinds = Enum.GetNames(typeof(Weather.Kind)).ToList();
        var weather = new PopupField<string>("Weather", kinds, Mathf.Max(0, kinds.IndexOf(now.weather))); weather.style.flexGrow = 1;
        weather.RegisterValueChangedCallback(e => { now.weather = e.newValue; Photoshoot.BringWeather(); });
        weatherRow.Add(weather);
        weatherRow.Add(Btn("Bring", Photoshoot.BringWeather, 60));
        parent.Add(weatherRow);
        parent.Add(Check("Pause the world", now.pauseWorld, v => now.pauseWorld = v, "Stops time: particles, water and wandering enemies hold still"));
        parent.Add(Check("Hide the game's characters", now.hideGameCharacters, v => now.hideGameCharacters = v, "Only the stand-ins are seen"));
        var regrowRow = Row();
        var regrow = Check("Regrow by the cast", now.regrow, v => now.regrow = v, "Used-up trees, rocks and plants near the stand-ins stand again when a shot is set up");
        regrow.style.flexGrow = 1;
        regrowRow.Add(regrow);
        regrowRow.Add(Btn("Regrow now", () => status.text = "Regrew " + Photoshoot.Regrow() + " near the cast.", 90));
        parent.Add(regrowRow);
        parent.Add(Check("Depth of field", now.depthOfField, v => now.depthOfField = v));
        parent.Add(Slide("Aperture", 1f, 22f, now.aperture, v => now.aperture = v, "Lower blurs the background more"));
        parent.Add(Slide("Focal length", 10f, 200f, now.focalLength, v => now.focalLength = v, "Higher blurs more"));
        parent.Add(Slide("Vignette", 0f, 0.6f, now.vignette, v => now.vignette = v));
        parent.Add(Slide("Exposure", -2f, 2f, now.exposure, v => now.exposure = v));
        parent.Add(Slide("Contrast", -30f, 40f, now.contrast, v => now.contrast = v));
        parent.Add(Slide("Saturation", -40f, 40f, now.saturation, v => now.saturation = v));
        parent.Add(Slide("Bloom (-1 = game's)", -1f, 3f, now.bloom, v => now.bloom = v));
        parent.Add(Check("Tilt shift", now.tiltShift, v => now.tiltShift = v));
    }

    private void AddShotRows(VisualElement parent)
    {
        var saveRow = Row();
        var name = new TextField("Shot name") { value = shotName }; name.style.flexGrow = 1;
        name.RegisterValueChangedCallback(e => shotName = e.newValue);
        saveRow.Add(name);
        var save = Btn("Save shot", () => { status.text = "Saved " + Photoshoot.SaveShot(shotName.Trim()); Refresh(); }, 80);
        save.SetEnabled(Photoshoot.Active);
        saveRow.Add(save);
        parent.Add(saveRow);
        foreach (var s in Photoshoot.Shots())
        {
            var r = Row();
            var l = new Label(s); l.style.flexGrow = 1;
            r.Add(l);
            var load = Btn("Set up", () => { shotName = s; status.text = Photoshoot.LoadShot(s) ?? "Set up " + s; Refresh(); }, 70);
            var retake = Btn("Retake", () =>
            {
                shotName = s;
                var why = Photoshoot.LoadShot(s);
                if (why != null) { status.text = why; Refresh(); return; }
                // a couple of frames for the weather and the poses to settle first
                var wait = 30;
                void Later() { if (--wait > 0) return; EditorApplication.update -= Later; Take(); }
                EditorApplication.update += Later;
            }, 70);
            load.SetEnabled(EditorApplication.isPlaying); retake.SetEnabled(EditorApplication.isPlaying);
            r.Add(load); r.Add(retake);
            parent.Add(r);
        }
    }
}
