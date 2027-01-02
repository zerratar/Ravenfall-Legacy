// Eddie's prefabs (the "dolphin" pet, a dolphin in a spacesuit that grows with it): step two of tools/pets/dolphin-suit.py,
// which models the suit's parts and paints the textures. Run that first, then with the editor open:
//
//     unity command eval_file --file tools/pets/dolphin-prefabs.cs
//     (wait for %TEMP%/dolphin-prefabs.txt to end with "done")
//
// Makes Dolphin_Calf, Dolphin_Cadet and Dolphin_Commander in Assets/Resources/Pets/Animals (not in git, like the other
// animals) from the pack's dolphin: its own model and clips, the painted suit, and the helmet, chest box and jetpack as
// plain meshes on its bones. No scene is touched.
var pack = "Assets/Low Poly Animated Animals/- Prefabs/Animals/Dolphin.prefab";
var outFolder = "Assets/Resources/Pets/Animals/";
var report = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "dolphin-prefabs.txt");
var data = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText("tools/pets/dolphin-suit.json"));
var log = new System.Text.StringBuilder();
var index = 0;
System.IO.File.WriteAllText(report, "started\n");
const float Hover = 0.18f; // how far its tail stays off the ground, in the model's own size

UnityEngine.Vector3 V(Newtonsoft.Json.Linq.JToken t) => new UnityEngine.Vector3((float)t[0], (float)t[1], (float)t[2]);

T Keep<T>(T asset, string path) where T : UnityEngine.Object
{
    if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path)) UnityEditor.AssetDatabase.DeleteAsset(path);
    UnityEditor.AssetDatabase.CreateAsset(asset, path);
    return UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
}

UnityEngine.Material Lit(string name, UnityEngine.Texture map, float smoothness)
{
    var m = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")) { name = name, enableInstancing = true };
    m.SetTexture("_BaseMap", map);
    m.SetFloat("_Smoothness", smoothness);
    return m;
}

// Blender's mesh space to Unity's: whichever turn and flip of the axes puts the dolphin's first vertices on its own here
UnityEngine.Matrix4x4 Mapping(UnityEngine.Mesh mesh)
{
    var low = V(data["low"]); var high = V(data["high"]);
    var k = mesh.bounds.size.magnitude / (high - low).magnitude;
    var verts = mesh.vertices;
    var best = UnityEngine.Matrix4x4.identity; var bestScore = float.MaxValue;
    var orders = new[] { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } };
    foreach (var o in orders)
        for (var s = 0; s < 8; ++s)
        {
            var m = UnityEngine.Matrix4x4.zero; m[3, 3] = 1;
            for (var a = 0; a < 3; ++a) m[a, o[a]] = ((s >> a) & 1) == 0 ? k : -k;
            var score = 0f;
            foreach (var c in data["check"])
            {
                var p = m.MultiplyPoint3x4(V(c)); var near = float.MaxValue;
                foreach (var v in verts) near = UnityEngine.Mathf.Min(near, (v - p).sqrMagnitude);
                score += UnityEngine.Mathf.Sqrt(near);
            }
            if (score < bestScore) { bestScore = score; best = m; }
        }
    log.AppendLine("mapping off by " + (bestScore / k).ToString("0.00000") + ", scale " + k + ", flip " + (best.determinant < 0));
    return best;
}

void Build(Newtonsoft.Json.Linq.JToken stage)
{
    var name = (string)stage["name"];
    var texPath = outFolder + name + ".png";
    UnityEditor.AssetDatabase.ImportAsset(texPath);
    var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texPath);
    importer.textureType = UnityEditor.TextureImporterType.Default; importer.maxTextureSize = 1024; importer.SaveAndReimport();
    var body = Keep(Lit(name, UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texPath), 0.25f), outFolder + name + ".mat");

    var colors = (Newtonsoft.Json.Linq.JArray)stage["palette"];
    var palette = new UnityEngine.Texture2D(colors.Count, 1, UnityEngine.TextureFormat.RGBA32, false) { filterMode = UnityEngine.FilterMode.Point, wrapMode = UnityEngine.TextureWrapMode.Clamp, name = name + "_Palette" };
    for (var i = 0; i < colors.Count; ++i) palette.SetPixel(i, 0, new UnityEngine.Color32((byte)colors[i][0], (byte)colors[i][1], (byte)colors[i][2], 255));
    palette.Apply();
    palette = Keep(palette, outFolder + name + "_Palette.asset");
    var gear = Keep(Lit(name + "_Gear", palette, 0.4f), outFolder + name + "_Gear.mat");

    var tint = stage["glass"];
    var glass = Lit(name + "_Glass", null, 0.92f);
    glass.SetColor("_BaseColor", new UnityEngine.Color32((byte)tint[0], (byte)tint[1], (byte)tint[2], 42));
    glass.SetFloat("_Surface", 1); glass.SetFloat("_Blend", 0); glass.SetFloat("_ZWrite", 0);
    glass.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); glass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    glass.SetFloat("_SrcBlendAlpha", 1); glass.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    glass.SetOverrideTag("RenderType", "Transparent");
    glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
    glass.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    glass = Keep(glass, outFolder + name + "_Glass.mat");

    var source = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(pack);
    var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
    try
    {
        var root = new UnityEngine.GameObject(name);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
        var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(source, scene);
        UnityEditor.PrefabUtility.UnpackPrefabInstance(go, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
        go.name = "Model";
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = UnityEngine.Vector3.zero; go.transform.localRotation = UnityEngine.Quaternion.identity; go.transform.localScale = UnityEngine.Vector3.one;
        go.SetActive(true); go.tag = "Untagged";

        foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)) { UnityEditor.GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject); t.gameObject.layer = 0; }
        foreach (var c in go.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true)) if (c) UnityEngine.Object.DestroyImmediate(c);
        foreach (var c in go.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true)) UnityEngine.Object.DestroyImmediate(c);
        foreach (var c in go.GetComponentsInChildren<UnityEngine.Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        foreach (var c in go.GetComponentsInChildren<UnityEngine.Rigidbody>(true)) UnityEngine.Object.DestroyImmediate(c);
        foreach (var c in go.GetComponentsInChildren<UnityEngine.AudioSource>(true)) UnityEngine.Object.DestroyImmediate(c);

        var smr = go.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>(true);
        smr.sharedMaterials = new[] { body };
        var mesh = smr.sharedMesh;
        var map = Mapping(mesh);
        var binds = mesh.bindposes;
        foreach (var part in data["parts"])
        {
            var partName = (string)part["name"];
            var worn = false; foreach (var p in stage["parts"]) worn |= (string)p == partName;
            if (!worn) continue;
            var bone = System.Array.FindIndex(smr.bones, b => b && b.name == (string)part["bone"]);
            if (bone < 0) { log.AppendLine("MISSING bone " + part["bone"]); continue; }

            // one mesh per part for all three stages (the colors are in the palette), in the bone's own space
            var meshPath = outFolder + "Dolphin_" + partName + ".asset";
            var made = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(meshPath);
            if (index == 1 || !made)
            {
                var vs = (Newtonsoft.Json.Linq.JArray)part["vertices"]; var ts = (Newtonsoft.Json.Linq.JArray)part["triangles"]; var cs = (Newtonsoft.Json.Linq.JArray)part["color"];
                var to = binds[bone] * map;
                var flat = partName != "glass"; // the glass is smooth, the rest has the pack's hard edges
                var verts = new System.Collections.Generic.List<UnityEngine.Vector3>(); var uvs = new System.Collections.Generic.List<UnityEngine.Vector2>(); var tris = new System.Collections.Generic.List<int>();
                UnityEngine.Vector3 At(int i) => to.MultiplyPoint3x4(new UnityEngine.Vector3((float)vs[i * 3], (float)vs[i * 3 + 1], (float)vs[i * 3 + 2]));
                if (!flat) for (var i = 0; i < cs.Count; ++i) { verts.Add(At(i)); uvs.Add(UnityEngine.Vector2.zero); }
                for (var t = 0; t < ts.Count; t += 3)
                {
                    var order = map.determinant < 0 ? new[] { 0, 2, 1 } : new[] { 0, 1, 2 };
                    foreach (var o in order)
                    {
                        var i = (int)ts[t + o];
                        if (!flat) { tris.Add(i); continue; }
                        tris.Add(verts.Count); verts.Add(At(i)); uvs.Add(new UnityEngine.Vector2(((int)cs[i] + 0.5f) / colors.Count, 0.5f));
                    }
                }
                made = new UnityEngine.Mesh { name = "Dolphin_" + partName };
                made.SetVertices(verts); made.SetUVs(0, uvs); made.SetTriangles(tris, 0);
                made.RecalculateNormals(); made.RecalculateBounds();
                made = Keep(made, meshPath);
            }
            var child = new UnityEngine.GameObject(partName, typeof(UnityEngine.MeshFilter), typeof(UnityEngine.MeshRenderer));
            child.transform.SetParent(smr.bones[bone], false);
            child.GetComponent<UnityEngine.MeshFilter>().sharedMesh = made;
            var r = child.GetComponent<UnityEngine.MeshRenderer>();
            r.sharedMaterial = partName == "glass" ? glass : gear;
            r.shadowCastingMode = partName == "glass" ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
        }

        // it floats: the model is raised until the lowest point of its idle and its swim is off the ground
        var animator = go.GetComponentInChildren<UnityEngine.Animator>(true);
        var names = new System.Collections.Generic.List<string>();
        var lowest = float.MaxValue;
        var baked = new UnityEngine.Mesh();
        foreach (var clip in animator.runtimeAnimatorController.animationClips)
        {
            var low = float.MaxValue; var high = float.MinValue;
            var copy = UnityEngine.Object.Instantiate(go); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(copy, scene);
            var skin = copy.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>(true);
            for (var i = 0; i < 4; ++i)
            {
                clip.SampleAnimation(copy.GetComponentInChildren<UnityEngine.Animator>(true).gameObject, clip.length * i / 4f);
                skin.BakeMesh(baked, true);
                foreach (var v in baked.vertices) { var y = skin.transform.TransformPoint(v).y; low = UnityEngine.Mathf.Min(low, y); high = UnityEngine.Mathf.Max(high, y); }
            }
            UnityEngine.Object.DestroyImmediate(copy);
            names.Add(clip.name + " " + clip.length.ToString("0.00") + "s" + (clip.isLooping ? " loop" : "") + " y " + low.ToString("0.00") + ".." + high.ToString("0.00"));
            var l = clip.name.ToLowerInvariant();
            if (l == "dolphine_idle" || l == "dolphine_swimming") lowest = UnityEngine.Mathf.Min(lowest, low);
        }
        UnityEngine.Object.DestroyImmediate(baked);
        if (lowest < float.MaxValue) go.transform.localPosition = new UnityEngine.Vector3(0, Hover - lowest, 0);

        UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, outFolder + name + ".prefab", out var ok);
        log.AppendLine((ok ? "ok " : "FAILED ") + name + " raised " + go.transform.localPosition.y.ToString("0.00") + " | " + string.Join(", ", names));
    }
    finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
}

var stages = (Newtonsoft.Json.Linq.JArray)data["stages"];
UnityEditor.EditorApplication.CallbackFunction step = null;
step = () =>
{
    if (index < stages.Count)
    {
        var s = stages[index++];
        try { Build(s); } catch (System.Exception e) { log.AppendLine("ERROR " + s["name"] + ": " + e); }
        System.IO.File.WriteAllText(report, log.ToString());
        return;
    }
    UnityEditor.EditorApplication.update -= step;
    log.AppendLine("done");
    System.IO.File.WriteAllText(report, log.ToString());
};
UnityEditor.EditorApplication.update += step;
return "building " + stages.Count + " dolphins, report in " + report;
