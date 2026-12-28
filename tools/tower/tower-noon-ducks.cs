// Run with: unity command eval_file --file tools/tower/tower-noon-ducks.cs --timeout 120, only MainWorld open, not playing.
//
// Hides the duck on holiday (blender/noon/Duck.py) in the places of floor 9 named in %TEMP%/tower-noon-ducks.txt (separated
// by spaces), one each, and saves them. Safe to run again: the duck is moved, never doubled. Run it after a rebuild by
// tower-noon-build.cs, which drops it. Where they are is in docs/easter-eggs.md.
if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.sceneCount != 1) return "only MainWorld open, not playing";
// where (x, z of the place), how high the look down starts, what it looks at, its size, how deep it sits
var spots = new System.Collections.Generic.Dictionary<string, (float X, float Z, float From, float AtX, float AtZ, float Size, float Down)>
{
    ["SunSteps"] = (22.6f, -42.4f, 12f, 8f, -52f, 0.85f, 0.16f),        // afloat in the fountain by the feast
    ["Vineyards"] = (33f, -74f, 7f, 20f, -80f, 0.7f, 0.10f),            // on the scarecrow's helmet: it has stopped trying
    ["Baths"] = (-3f, 39.0f, 6f, -3f, 16f, 1.0f, 0.18f),                // in the Quiet Pool, being quiet
    ["Forum"] = (39.4f, -42.0f, 2.3f, 30f, -42f, 0.62f, 0f),            // among the noses, and not for sale
    ["Senate"] = (14.86f, 23.02f, 6f, 9f, 6f, 0.75f, 0f),               // a senator's empty seat: it has not voted yet
    ["Colosseum"] = (32.54f, 21.13f, 9f, 0f, 0f, 0.85f, 0f),            // in the second row: the only one who is not clapping
    ["Longnoon"] = (13.2f, -32.5f, 4f, 6f, -20f, 0.7f, 0.08f),          // in a hammock
};
const string own = "Assets/World/Tower/Noon/Own/", noon = "Assets/World/Tower/Noon/";
var fbx = own + "Duck.fbx";
UnityEditor.AssetDatabase.ImportAsset(fbx, UnityEditor.ImportAssetOptions.ForceSynchronousImport);
var im = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(fbx);
if (im.materialImportMode != UnityEditor.ModelImporterMaterialImportMode.None || im.importNormals != UnityEditor.ModelImporterNormals.Import)
{
    im.materialImportMode = UnityEditor.ModelImporterMaterialImportMode.None; im.importAnimation = false; im.importCameras = false; im.importLights = false; im.animationType = UnityEditor.ModelImporterAnimationType.None;
    im.importNormals = UnityEditor.ModelImporterNormals.Import; im.importTangents = UnityEditor.ModelImporterTangents.None; im.swapUVChannels = false; im.SaveAndReimport();
}
var log = new System.Text.StringBuilder();
foreach (var key in System.IO.File.ReadAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tower-noon-ducks.txt")).Split(new[] { ' ', '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries))
{
    var s = spots[key];
    var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Tower/Tower_" + key + ".unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
    var help = new System.Collections.Generic.List<UnityEngine.Collider>();
    try
    {
        var root = scene.GetRootGameObjects().Single(x => x.GetComponentInChildren<TowerNoon>(true)).transform;
        var art = root.Find("Everlasting Noon"); var old = art.Find("Holiday Duck"); if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
        // what is drawn has no colliders: borrowed ones for the look down, on the pieces close by
        foreach (var mf in art.GetComponentsInChildren<UnityEngine.MeshFilter>()) { var r = mf.GetComponent<UnityEngine.MeshRenderer>(); if (!r || !mf.sharedMesh || mf.name.StartsWith("Surface") || mf.name.StartsWith("Far")) continue; var c = mf.gameObject.AddComponent<UnityEngine.MeshCollider>(); c.sharedMesh = mf.sharedMesh; help.Add(c); }
        UnityEngine.Physics.SyncTransforms();
        bool Down(float x, float z, float from, out UnityEngine.Vector3 at)
        {
            var hit = UnityEngine.Physics.RaycastAll(root.TransformPoint(new UnityEngine.Vector3(x, from, z)), UnityEngine.Vector3.down, 200f).Where(h => help.Contains(h.collider)).OrderBy(h => h.distance).ToArray();
            at = hit.Length > 0 ? root.InverseTransformPoint(hit[0].point) : default; return hit.Length > 0;
        }
        var ok = true; UnityEngine.Vector3 p = default;
        ok = Down(s.X, s.Z, s.From, out p);
        if (!ok) { log.AppendLine(key + " NOTHING to sit on"); continue; }
        var duck = new UnityEngine.GameObject("Holiday Duck"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(duck, scene); duck.transform.SetParent(art, false);
        var to = new UnityEngine.Vector3(s.AtX - p.x, 0f, s.AtZ - p.z);
        duck.transform.localPosition = p + UnityEngine.Vector3.down * s.Down; duck.transform.localRotation = UnityEngine.Quaternion.LookRotation(to); duck.transform.localScale = UnityEngine.Vector3.one * s.Size;
        foreach (var mf in UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(fbx).GetComponentsInChildren<UnityEngine.MeshFilter>())
        {
            var part = new UnityEngine.GameObject(mf.name); part.transform.SetParent(duck.transform, false); part.AddComponent<UnityEngine.MeshFilter>().sharedMesh = mf.sharedMesh;
            part.AddComponent<UnityEngine.MeshRenderer>().sharedMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(noon + "Noon Live.mat");
        }
        foreach (var c in help) UnityEngine.Object.DestroyImmediate(c); help.Clear();
        // the script's own work, not a hand edit (Ravenfall > Tower Places)
        TowerPlaceEdits.Stamp(scene, "tower-noon-ducks.cs");
        log.AppendLine(key + " at " + duck.transform.localPosition.ToString("0.00") + " saved " + UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene));
    }
    finally { foreach (var c in help) if (c) UnityEngine.Object.DestroyImmediate(c); UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true); }
}
return log.ToString();
