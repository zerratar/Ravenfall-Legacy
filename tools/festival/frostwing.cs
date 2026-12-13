// frostwing.cs (edit mode, unity command eval_file; never in play mode): makes the winter festival's Legendary event pet,
// Frostwing (damage, ice, bite; docs/event-cosmetics-and-pets-design.md, "Winter festival 2026"), from Malbers' Unka the
// Dragon (Poly Art), recolored ice blue and white with a faint frost glow. Writes Assets/Resources/Pets/Christmas/
// Frostwing.prefab with its materials and its own animator controller (Frostwing.controller).
//   unity command eval_file --file "<repo>\tools\festival\frostwing.cs" --timeout 60
// Unka's prefab is a Malbers one: only its look is copied (the skinned meshes, the bones, the LOD group and the root's
// Animator with its avatar); its scripts, colliders, rigidbodies and the eyes' blink animator are left out. The new
// controller holds only the clips PetClipPlayer looks for by name (Assets/Scripts/Game/Pets/PetClipPlayer.cs): "UIdle 01"
// (idle), "URun" (move), "UAttack Bite Front" (attack: a bite is its first choice), "UAttack FireBall" (for a bolt or a
// breath, picked only when the pet fires bolts), "UGetHit Front Left 2", "UDeath Left" and "USleep Idle".
// The colors: the Poly Art shader (Malbers' Color4x3 shader graph) paints 12 color slots and has no emission, so the
// White dragon's slots are turned to ice (greys to white and pale blue, the warm accents to ice blues, the mouth to a
// cold mauve), and the glow is a second material on the same mesh: the spirit shader (Ravenfall/Spirit) with its body
// off, a soft pale rim of light round the outline. Without that shader the dragon has no glow (the answer says so).
// The prefab: a root at scale one (a pet item keeps its prefab's scale; the game grows it 1.12x and 1.25x at the later
// stages) with the dragon under it, posed on the first frame of its idle, scaled to stand about 0.9 m tall with its
// feet on the origin, facing +z like the other pets.
// FALLBACK: when Unka's prefab or clips are missing or anything about it fails, the Dragon Spark of the cute series
// (Assets/Resources/Pets/Cute/Dragon Spark.prefab) is used instead: its texture run through the same ice ramp, with the
// ramp as a faint emission (URP Lit), at the same size. The answer starts with which one was made.
// Rerun to rebuild (the prefab and materials keep their GUIDs; the controller is made again).
const string Dir = "Assets/Resources/Pets/Christmas/";
const string Unka = "Assets/Malbers Animations/Dragons/4 - Unka the Dragon/";
const string Spark = "Assets/Resources/Pets/Cute/Dragon Spark.prefab";
const float Height = 0.9f;
if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "not in play mode";
var log = new System.Text.StringBuilder();
var inv = System.Globalization.CultureInfo.InvariantCulture;

UnityEngine.Color Hex(string h) { UnityEngine.ColorUtility.TryParseHtmlString(h, out var c); return c; }

// a material written next to the prefab: updated in place when it is there already, so its GUID stays
UnityEngine.Material Keep(string name, UnityEngine.Material from)
{
    var path = Dir + name + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m)
    {
        m.shader = from.shader;
        m.CopyPropertiesFromMaterial(from);
        m.shaderKeywords = from.shaderKeywords;
        UnityEditor.EditorUtility.SetDirty(m);
        return m;
    }
    m = new UnityEngine.Material(from) { name = name };
    UnityEditor.AssetDatabase.CreateAsset(m, path);
    return m;
}

// a color of the dragon turned to ice: greys and whites from a deep blue to near white by their brightness, the warm
// or colored accents to ice blues, a dark red (the mouth) to a cold mauve
UnityEngine.Color Ice(UnityEngine.Color c)
{
    UnityEngine.Color.RGBToHSV(c, out var h, out var s, out var v);
    UnityEngine.Color o;
    if ((h < 0.05f || h > 0.93f) && s > 0.35f && v < 0.6f) o = UnityEngine.Color.Lerp(Hex("#3A2846"), Hex("#7A5A8C"), v / 0.6f);
    else if (s < 0.22f) o = UnityEngine.Color.Lerp(Hex("#22406A"), Hex("#F2F9FF"), UnityEngine.Mathf.Clamp01((v - 0.08f) / 0.85f));
    else o = UnityEngine.Color.Lerp(Hex("#1F5E9E"), Hex("#A6DCF8"), UnityEngine.Mathf.Clamp01((v - 0.15f) / 0.85f));
    o.a = c.a;
    return o;
}

// the frost glow: the spirit shader as a second material, a rim of pale light and nothing in the middle
UnityEngine.Material Glow()
{
    var shader = UnityEngine.Shader.Find("Ravenfall/Spirit");
    if (!shader) { log.Append("NO Ravenfall/Spirit shader: no frost glow\n"); return null; }
    var m = Keep("Mat_FrostwingGlow", new UnityEngine.Material(shader));
    m.SetColor("_Color", Hex("#BFE8FF"));
    m.SetFloat("_Bright", 0.45f);
    m.SetFloat("_Fade", 0.6f);
    m.SetFloat("_Body", 0f);
    // the fade toward the feet is for spirits standing in water: off (measured from far below, over a short height)
    m.SetFloat("_FootY", -100000f);
    m.SetFloat("_Height", 0.01f);
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
}

void Strip(UnityEngine.GameObject go, UnityEngine.Animator keep)
{
    foreach (var c in go.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true)) if (c) UnityEngine.Object.DestroyImmediate(c);
    foreach (var c in go.GetComponentsInChildren<UnityEngine.Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
    foreach (var c in go.GetComponentsInChildren<UnityEngine.Rigidbody>(true)) UnityEngine.Object.DestroyImmediate(c);
    foreach (var c in go.GetComponentsInChildren<UnityEngine.AudioSource>(true)) UnityEngine.Object.DestroyImmediate(c);
    foreach (var c in go.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true)) UnityEngine.Object.DestroyImmediate(c);
    foreach (var c in go.GetComponentsInChildren<UnityEngine.Animator>(true)) if (c != keep) UnityEngine.Object.DestroyImmediate(c);
}

// the model under a new root: posed, measured on its skinned vertices, scaled to the height, feet on the origin
string Save(UnityEngine.GameObject model, string how)
{
    var root = new UnityEngine.GameObject("Frostwing");
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, model.scene);
    try
    {
        model.transform.SetParent(root.transform, false);
        model.transform.localPosition = UnityEngine.Vector3.zero;
        model.transform.localRotation = UnityEngine.Quaternion.identity;
        model.transform.localScale = UnityEngine.Vector3.one;
        UnityEngine.Vector3 min = new UnityEngine.Vector3(float.MaxValue, float.MaxValue, float.MaxValue), max = -min;
        var baked = new UnityEngine.Mesh();
        var vertices = new System.Collections.Generic.List<UnityEngine.Vector3>();
        foreach (var r in model.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true))
        {
            if (!r.sharedMesh) continue;
            r.BakeMesh(baked, true);
            baked.GetVertices(vertices);
            var toWorld = UnityEngine.Matrix4x4.TRS(r.transform.position, r.transform.rotation, UnityEngine.Vector3.one);
            foreach (var v in vertices) { var p = toWorld.MultiplyPoint3x4(v); min = UnityEngine.Vector3.Min(min, p); max = UnityEngine.Vector3.Max(max, p); }
        }
        foreach (var f in model.GetComponentsInChildren<UnityEngine.MeshFilter>(true))
        {
            if (!f.sharedMesh) continue;
            var m = f.transform.localToWorldMatrix;
            foreach (var v in f.sharedMesh.vertices) { var p = m.MultiplyPoint3x4(v); min = UnityEngine.Vector3.Min(min, p); max = UnityEngine.Vector3.Max(max, p); }
        }
        UnityEngine.Object.DestroyImmediate(baked);
        var height = max.y - min.y;
        if (!(height > 0.001f)) return how + ": NOTHING TO MEASURE";
        var scale = Height / height;
        model.transform.localScale = UnityEngine.Vector3.one * scale;
        model.transform.localPosition = new UnityEngine.Vector3(0f, -min.y * scale, 0f);
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, Dir + "Frostwing.prefab");
        var size = (max - min) * scale;
        return how + ": " + size.x.ToString("0.00", inv) + " x " + size.y.ToString("0.00", inv) + " x " + size.z.ToString("0.00", inv) + " m (x, y, z), model scale " + scale.ToString("0.0000", inv);
    }
    finally
    {
        // back out of the root, so the prefab contents close as they were opened
        model.transform.SetParent(null, false);
        UnityEngine.Object.DestroyImmediate(root);
    }
}

// ---- Unka --------------------------------------------------------------------------------------------------------------
string FromUnka()
{
    var prefabPath = Unka + "Model/Unka Poly Art.prefab";
    if (!UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(prefabPath)) return "no " + prefabPath;
    // the clips, by their names in the FBX files
    var wanted = new[] { ("Unka Idle", "UIdle 01"), ("Unka Run", "URun"), ("Unka Attack", "UAttack Bite Front"), ("Unka Attack", "UAttack FireBall"),
        ("Unka GetHit", "UGetHit Front Left 2"), ("Unka Death", "UDeath Left"), ("Unka Sleep", "USleep Idle") };
    var clips = new System.Collections.Generic.List<UnityEngine.AnimationClip>();
    foreach (var (file, name) in wanted)
    {
        UnityEngine.AnimationClip found = null;
        foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(Unka + "Animations/" + file + ".FBX"))
            if (o is UnityEngine.AnimationClip c && c.name == name) found = c;
        if (!found) return "no clip " + name + " in " + file + ".FBX";
        clips.Add(found);
    }

    var contents = UnityEditor.PrefabUtility.LoadPrefabContents(prefabPath);
    try
    {
        var animator = contents.GetComponent<UnityEngine.Animator>();
        if (!animator) return "Unka's root has no Animator";
        Strip(contents, animator);

        // the controller: one state per clip, idle first (the default state)
        var controllerPath = Dir + "Frostwing.controller";
        UnityEditor.AssetDatabase.DeleteAsset(controllerPath);
        var controller = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        foreach (var c in clips) controller.AddMotion(c);
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        // posed as it stands idle (what the icon shows, and what the height is measured on)
        clips[0].SampleAnimation(contents, 0f);

        // the colors: the White dragon's slots turned to ice
        UnityEngine.Material source = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(Unka + "Materials/Poly Art/Unka Poly Art White.mat");
        var first = contents.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>(true);
        if (!source && first) source = first.sharedMaterial;
        if (!source) return "no material to start from";
        var body = Keep("Mat_Frostwing", source);
        var slots = 0;
        for (var i = 1; i <= 12; i++)
        {
            var p = "_Color" + i;
            if (!body.HasProperty(p)) continue;
            body.SetColor(p, Ice(body.GetColor(p)));
            slots++;
        }
        if (slots == 0) return "the material has no _Color1-12 slots (" + body.shader.name + ")";
        UnityEditor.EditorUtility.SetDirty(body);
        var glow = Glow();
        foreach (var r in contents.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true))
        {
            // the glow is drawn over the whole mesh: only on meshes of one part (a second material draws the last part)
            var mats = new UnityEngine.Material[r.sharedMesh && r.sharedMesh.subMeshCount > 1 ? r.sharedMesh.subMeshCount : 1];
            for (var i = 0; i < mats.Length; i++) mats[i] = body;
            if (glow && mats.Length == 1 && r.name != "Eyes") mats = new[] { body, glow };
            r.sharedMaterials = mats;
        }
        return Save(contents, "Unka the Dragon (" + slots + " color slots, " + clips.Count + " clips" + (glow ? ", frost rim" : "") + ")");
    }
    finally
    {
        UnityEditor.PrefabUtility.UnloadPrefabContents(contents);
    }
}

// ---- the fallback: the Dragon Spark ------------------------------------------------------------------------------------
// a texture's pixels (a blit into a readable copy)
UnityEngine.Color32[] Pixels(UnityEngine.Texture texture, out int w, out int h)
{
    w = texture.width; h = texture.height;
    var rt = UnityEngine.RenderTexture.GetTemporary(w, h, 0, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB);
    UnityEngine.Graphics.Blit(texture, rt);
    var was = UnityEngine.RenderTexture.active;
    UnityEngine.RenderTexture.active = rt;
    var copy = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.RGBA32, false);
    copy.ReadPixels(new UnityEngine.Rect(0, 0, w, h), 0, 0);
    copy.Apply();
    UnityEngine.RenderTexture.active = was;
    UnityEngine.RenderTexture.ReleaseTemporary(rt);
    var px = copy.GetPixels32();
    UnityEngine.Object.DestroyImmediate(copy);
    return px;
}

string FromSpark()
{
    if (!UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Spark)) return "no " + Spark;
    var contents = UnityEditor.PrefabUtility.LoadPrefabContents(Spark);
    try
    {
        var animator = contents.GetComponentInChildren<UnityEngine.Animator>(true);
        Strip(contents, animator);
        var r = contents.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>(true);
        if (!r || !r.sharedMaterial) return "the Dragon Spark has no skinned mesh";
        var source = r.sharedMaterial;
        var texture = source.HasProperty("_BaseMap") ? source.GetTexture("_BaseMap") : source.mainTexture;
        var body = Keep("Mat_Frostwing", source);
        if (texture)
        {
            var px = Pixels(texture, out var w, out var h);
            // by brightness: deep ice blue, pale blue, near white
            for (var i = 0; i < px.Length; i++)
            {
                var p = px[i];
                var lum = UnityEngine.Mathf.Clamp01(((0.299f * p.r + 0.587f * p.g + 0.114f * p.b) / 255f - 0.08f) / 0.75f);
                var c = lum < 0.5f ? UnityEngine.Color.Lerp(Hex("#1F4E86"), Hex("#8FCBF0"), lum * 2f) : UnityEngine.Color.Lerp(Hex("#8FCBF0"), Hex("#F4FAFF"), (lum - 0.5f) * 2f);
                px[i] = new UnityEngine.Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), p.a);
            }
            var t = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.RGBA32, false);
            t.SetPixels32(px);
            t.Apply();
            var path = Dir + "Frostwing Albedo.png";
            System.IO.File.WriteAllBytes(path, UnityEngine.ImageConversion.EncodeToPNG(t));
            UnityEngine.Object.DestroyImmediate(t);
            UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
            var ice = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(path);
            body.SetTexture("_BaseMap", ice);
            body.SetTexture("_MainTex", ice);
            body.SetTexture("_EmissionMap", ice);
        }
        body.SetColor("_BaseColor", UnityEngine.Color.white);
        body.SetColor("_EmissionColor", Hex("#9FD8FF") * 0.3f);
        body.EnableKeyword("_EMISSION");
        body.globalIlluminationFlags = UnityEngine.MaterialGlobalIlluminationFlags.None;
        UnityEditor.EditorUtility.SetDirty(body);
        foreach (var s in contents.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true))
        {
            var mats = s.sharedMaterials;
            for (var i = 0; i < mats.Length; i++) mats[i] = body;
            s.sharedMaterials = mats;
        }
        return Save(contents, "FALLBACK Dragon Spark");
    }
    finally
    {
        UnityEditor.PrefabUtility.UnloadPrefabContents(contents);
    }
}

string made = null;
try
{
    made = FromUnka();
    if (!made.StartsWith("Unka the Dragon") || made.Contains("NOTHING TO MEASURE")) { log.Append("Unka not used: " + made + "\n"); made = null; }
}
catch (System.Exception e) { log.Append("Unka failed: " + e.Message + "\n"); made = null; }
if (made == null) made = FromSpark();
UnityEditor.AssetDatabase.SaveAssets();
return made + "\n" + log;
