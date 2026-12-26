// Run with: unity command eval_file --file tools/tower/tower-sea-ducks.cs --timeout 120, only MainWorld open, not playing.
//
// Hides the duck in a diving helmet (blender/sea/DiverDuck.py) in the places of floor 8 named in %TEMP%/tower-sea-ducks.txt
// (separated by spaces), one each, and saves them. Safe to run again: the duck is moved, never doubled. Run it after a
// rebuild by tower-sea-build.cs, which drops it. Where they are is in docs/easter-eggs.md.
if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.sceneCount != 1) return "only MainWorld open, not playing";
// where (x, z of the place), how high the look down starts, what it looks at, its size, how deep it sits
var spots = new System.Collections.Generic.Dictionary<string, (float X, float Z, float From, float AtX, float AtZ, float Size, float Down)>
{
    ["ShipGraveyard"] = (-9.2f, -92.4f, 12f, -4f, -84f, 0.95f, 0f),     // in the rowboat somebody came in
    ["KelpForest"] = (19.57f, 24.45f, 6.4f, 10f, 10f, 1.0f, 0.1f),       // on the pearl of the great clam
    ["SmugglersCave"] = (9.4f, 69.5f, 6f, 0f, 81f, 0.9f, 0f),            // on a bench of the Song Cave: she has one listener
    ["SunkenPort"] = (-1.7f, -10.9f, 4f, -8f, -24f, 0.85f, 0.05f),       // in the dry fountain
    ["Flagship"] = (5f, 80.3f, 5f, 5f, 84f, 0.85f, 0f),                  // in a chair at the captain's table: the only guest who came
    ["Maelstrom"] = (0f, 0f, 60f, 0f, -40f, 1.1f, 0.1f),                 // on the hat of the great skull (found below)
    ["Saltlantern"] = (30.6f, -26.2f, 3f, 24f, -34f, 0.95f, 0.14f),      // afloat in the last puddle
};
const string own = "Assets/World/Tower/Sea/Own/", sea = "Assets/World/Tower/Sea/";
var fbx = own + "DiverDuck.fbx";
UnityEditor.AssetDatabase.ImportAsset(fbx, UnityEditor.ImportAssetOptions.ForceSynchronousImport);
var im = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(fbx);
if (im.materialImportMode != UnityEditor.ModelImporterMaterialImportMode.None || im.importNormals != UnityEditor.ModelImporterNormals.Import)
{
    im.materialImportMode = UnityEditor.ModelImporterMaterialImportMode.None; im.importAnimation = false; im.importCameras = false; im.importLights = false; im.animationType = UnityEditor.ModelImporterAnimationType.None;
    im.importNormals = UnityEditor.ModelImporterNormals.Import; im.importTangents = UnityEditor.ModelImporterTangents.None; im.swapUVChannels = false; im.SaveAndReimport();
}
var log = new System.Text.StringBuilder();
foreach (var key in System.IO.File.ReadAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tower-sea-ducks.txt")).Split(new[] { ' ', '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries))
{
    var s = spots[key];
    var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Tower/Tower_" + key + ".unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
    var help = new System.Collections.Generic.List<UnityEngine.Collider>();
    try
    {
        var root = scene.GetRootGameObjects().Single(x => x.GetComponentInChildren<TowerSea>(true)).transform;
        var art = root.Find("Sunken Fleet"); var old = art.Find("Diver Duck"); if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
        // what is drawn has no colliders: borrowed ones for the look down, on the pieces close by
        foreach (var mf in art.GetComponentsInChildren<UnityEngine.MeshFilter>()) { var r = mf.GetComponent<UnityEngine.MeshRenderer>(); if (!r || !mf.sharedMesh || mf.name.StartsWith("Surface") || mf.name.StartsWith("Far")) continue; var c = mf.gameObject.AddComponent<UnityEngine.MeshCollider>(); c.sharedMesh = mf.sharedMesh; help.Add(c); }
        UnityEngine.Physics.SyncTransforms();
        bool Down(float x, float z, float from, out UnityEngine.Vector3 at)
        {
            var hit = UnityEngine.Physics.RaycastAll(root.TransformPoint(new UnityEngine.Vector3(x, from, z)), UnityEngine.Vector3.down, 200f).Where(h => help.Contains(h.collider)).OrderBy(h => h.distance).ToArray();
            at = hit.Length > 0 ? root.InverseTransformPoint(hit[0].point) : default; return hit.Length > 0;
        }
        var ok = true; UnityEngine.Vector3 p = default;
        if (key == "Maelstrom") { var top = -99f; for (var z = 44f; z < 51.5f; z += 0.25f) if (Down(0f, z, 30f, out var h) && h.y > top) { top = h.y; p = h; } ok = top > 0f; }
        else ok = Down(s.X, s.Z, s.From, out p);
        if (!ok) { log.AppendLine(key + " NOTHING to sit on"); continue; }
        var duck = new UnityEngine.GameObject("Diver Duck"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(duck, scene); duck.transform.SetParent(art, false);
        var to = new UnityEngine.Vector3(s.AtX - p.x, 0f, s.AtZ - p.z);
        duck.transform.localPosition = p + UnityEngine.Vector3.down * s.Down; duck.transform.localRotation = UnityEngine.Quaternion.LookRotation(to); duck.transform.localScale = UnityEngine.Vector3.one * s.Size;
        foreach (var mf in UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(fbx).GetComponentsInChildren<UnityEngine.MeshFilter>())
        {
            var part = new UnityEngine.GameObject(mf.name); part.transform.SetParent(duck.transform, false); part.AddComponent<UnityEngine.MeshFilter>().sharedMesh = mf.sharedMesh;
            part.AddComponent<UnityEngine.MeshRenderer>().sharedMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(sea + "Sea Live.mat");
        }
        foreach (var c in help) UnityEngine.Object.DestroyImmediate(c); help.Clear();
        // the script's own work, not a hand edit (Ravenfall > Tower Places)
        TowerPlaceEdits.Stamp(scene, "tower-sea-ducks.cs");
        log.AppendLine(key + " at " + duck.transform.localPosition.ToString("0.00") + " saved " + UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene));
    }
    finally { foreach (var c in help) if (c) UnityEngine.Object.DestroyImmediate(c); UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true); }
}
return log.ToString();
