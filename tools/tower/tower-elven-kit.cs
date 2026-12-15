// Floor 7 (the Starfall Court): the Elven Realm pack's demo scene has its buildings put together from the pack's small
// modular pieces (towers, houses, bridges, the great hall), hundreds of renderers each. This copies the ones named in
// %TEMP%/tower-elven-kit.txt (one demo object name per line, "Name=KitName" to rename; its "_LOD_SetDress" dressing goes
// with it) into Assets/World/Tower/Elven as one prefab each, its meshes merged into one per material (a tower is a
// handful of renderers, not 400) and saved as a binary FBX in Models (in git LFS), its foot's middle at the prefab's origin. The builders (tower-elven-open-build.cs,
// tower-elven-build.cs) place them. Rerun after changing the list; each run makes only the names listed.
// Also renders each to %TEMP%/kit-<name>.png. Writes %TEMP%/tower-elven-kit-log.txt. Editor only, not in play mode.
var tmp = System.IO.Path.GetTempPath();
var log = new System.Text.StringBuilder();
var main = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEngine.SceneManagement.Scene demo = default;
try {
var folder = "Assets/World/Tower/Elven";
if (!UnityEditor.AssetDatabase.IsValidFolder(folder)) UnityEditor.AssetDatabase.CreateFolder("Assets/World/Tower", "Elven");
var names = System.IO.File.ReadAllLines(System.IO.Path.Combine(tmp, "tower-elven-kit.txt")).Select(l => l.Trim()).Where(l => l.Length > 0).ToArray();
demo = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PolygonElvenRealm/Scenes/Demo_01.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
var all = demo.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<UnityEngine.Transform>(true)).ToArray();
foreach (var line in names)
{
    var parts = line.Split('=');
    var src = parts[0].Trim(); var kitName = parts.Length > 1 ? parts[1].Trim() : src.Replace(" ", "").Replace("(", "_").Replace(")", "");
    var go = all.FirstOrDefault(t => t.name == src);
    if (!go) { log.AppendLine("no " + src); continue; }
    var dress = all.FirstOrDefault(t => t.name == src + "_LOD_SetDress");
    var filters = go.GetComponentsInChildren<UnityEngine.MeshFilter>(false).ToList();
    if (dress) filters.AddRange(dress.GetComponentsInChildren<UnityEngine.MeshFilter>(false));
    filters = filters.Where(f => f.sharedMesh && f.GetComponent<UnityEngine.MeshRenderer>() && f.GetComponent<UnityEngine.MeshRenderer>().enabled && f.gameObject.activeInHierarchy).ToList();
    // the foot's middle: the bounds' bottom centre
    var b = new UnityEngine.Bounds(); var first = true;
    foreach (var f in filters) { var rb = f.GetComponent<UnityEngine.MeshRenderer>().bounds; if (first) { b = rb; first = false; } else b.Encapsulate(rb); }
    var pivot = new UnityEngine.Vector3(b.center.x, b.min.y, b.center.z);
    var toLocal = UnityEngine.Matrix4x4.Translate(-pivot);
    // one merged mesh per material
    var groups = new System.Collections.Generic.Dictionary<UnityEngine.Material, System.Collections.Generic.List<UnityEngine.CombineInstance>>();
    foreach (var f in filters)
    {
        var mr = f.GetComponent<UnityEngine.MeshRenderer>(); var mats = mr.sharedMaterials;
        for (var s = 0; s < f.sharedMesh.subMeshCount && s < mats.Length; s++)
        {
            if (!mats[s]) continue;
            if (!groups.TryGetValue(mats[s], out var list)) groups[mats[s]] = list = new System.Collections.Generic.List<UnityEngine.CombineInstance>();
            list.Add(new UnityEngine.CombineInstance { mesh = f.sharedMesh, subMeshIndex = s, transform = toLocal * f.transform.localToWorldMatrix });
        }
    }
    var root = new UnityEngine.GameObject(kitName);
    // the merged meshes go out as a binary FBX (a mesh asset is text, and the pack is heavy: the palace's was 100 MB)
    UnityEditor.AssetDatabase.DeleteAsset(folder + "/" + kitName + "_Meshes.asset");
    if (!UnityEditor.AssetDatabase.IsValidFolder(folder + "/Models")) UnityEditor.AssetDatabase.CreateFolder(folder, "Models");
    var fbxPath = folder + "/Models/" + kitName + ".fbx";
    var k = 0; var tris = 0;
    foreach (var kv in groups)
    {
        var m = new UnityEngine.Mesh { name = kitName + "_" + kv.Key.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        m.CombineMeshes(kv.Value.ToArray(), true, true);
        m.RecalculateBounds();
        tris += m.triangles.Length / 3;
        var part = new UnityEngine.GameObject(kv.Key.name); part.transform.SetParent(root.transform, false);
        part.AddComponent<UnityEngine.MeshFilter>().sharedMesh = m;
        part.AddComponent<UnityEngine.MeshRenderer>().sharedMaterial = kv.Key;
        k++;
    }
    UnityEditor.Formats.Fbx.Exporter.ModelExporter.ExportObject(System.IO.Path.GetFullPath(fbxPath), root, new UnityEditor.Formats.Fbx.Exporter.ExportModelOptions { ExportFormat = UnityEditor.Formats.Fbx.Exporter.ExportFormat.Binary });
    UnityEditor.AssetDatabase.ImportAsset(fbxPath, UnityEditor.ImportAssetOptions.ForceUpdate);
    var imp = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(fbxPath);
    imp.materialImportMode = UnityEditor.ModelImporterMaterialImportMode.None;
    imp.importCameras = false; imp.importLights = false; imp.importAnimation = false; imp.animationType = UnityEditor.ModelImporterAnimationType.None;
    imp.importBlendShapes = false; imp.isReadable = false; imp.indexFormat = UnityEditor.ModelImporterIndexFormat.UInt32;
    imp.SaveAndReimport();
    // the prefab: the model with the pack's materials on its parts (each part is named for its material)
    var model = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(fbxPath);
    var inst = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(model);
    inst.name = kitName;
    foreach (var r in inst.GetComponentsInChildren<UnityEngine.MeshRenderer>(true))
    {
        var mat = groups.Keys.FirstOrDefault(x => x.name == r.gameObject.name || x.name.Replace(" ", "_") == r.gameObject.name);
        if (!mat) log.AppendLine("  no material for part " + r.gameObject.name);
        r.sharedMaterials = r.sharedMaterials.Select(_ => mat).ToArray();
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(inst, folder + "/" + kitName + ".prefab");
    UnityEngine.Object.DestroyImmediate(inst);
    // a picture
    var cam = new UnityEngine.GameObject("kit cam").AddComponent<UnityEngine.Camera>();
    cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.2f, 0.22f, 0.3f);
    cam.fieldOfView = 40f; cam.farClipPlane = 2000f;
    root.transform.position = new UnityEngine.Vector3(0f, -5000f, 0f);
    var ext = b.extents.magnitude;
    cam.transform.position = root.transform.position + new UnityEngine.Vector3(0.7f, 0.55f, -1f).normalized * ext * 3.0f + UnityEngine.Vector3.up * b.size.y * 0.5f;
    cam.transform.LookAt(root.transform.position + UnityEngine.Vector3.up * b.size.y * 0.45f);
    var rt = new UnityEngine.RenderTexture(640, 640, 24); cam.targetTexture = rt; cam.Render();
    UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(640, 640, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 640, 640), 0, 0); tex.Apply();
    System.IO.File.WriteAllBytes(System.IO.Path.Combine(tmp, "kit-" + kitName + ".png"), UnityEngine.ImageConversion.EncodeToPNG(tex));
    UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(cam.gameObject);
    UnityEngine.Object.DestroyImmediate(root);
    log.AppendLine(kitName + " from " + filters.Count + " pieces: " + k + " materials, " + tris + " tris, size " + b.size.ToString("F1") + ", fbx " + (new System.IO.FileInfo(fbxPath).Length / 1048576f).ToString("F1") + " MB");
}
} catch (System.Exception e) { log.AppendLine("ERROR " + e); }
if (demo.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(demo, true);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(main);
System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-elven-kit-log.txt"), log.ToString());
return null;
