// Puts Longnoon's four people (IslandNpc) into Assets/Scenes/Tower/Tower_Longnoon.unity, on the marks its builder
// (tower-noon-build.cs) left for them under "People Marks": Titus Gnomon in his sundial yard, Nona Umbra by the Drawn
// Curtain's door, Lucilla at her lamp stall and Vesper the night watchman by his bench. The characters are the packs',
// used as prefabs only. Safe to run again: it replaces the "People" group and nothing else; run it after the town is
// rebuilt. Run with MainWorld active and the editor not playing. Writes %TEMP%/tower-longnoon-people.txt.
var tmp = System.IO.Path.GetTempPath();
var log = new System.Text.StringBuilder();
try {
var scenePath = "Assets/Scenes/Tower/Tower_Longnoon.unity";
var open = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(scenePath);
var wasOpen = open.IsValid() && open.isLoaded;
var scene = wasOpen ? open : UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
var root = System.Linq.Enumerable.First(scene.GetRootGameObjects(), g => g.GetComponent<TowerTown>());
var marks = root.transform.Find("People Marks");
var old = root.transform.Find("People");
if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
var people = new UnityEngine.GameObject("People").transform; people.SetParent(root.transform, false);
var CHR = "Assets/PolygonAncientEmpire/Prefabs/Characters/";
var idle = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.RuntimeAnimatorController>("Assets/Animations/Barkeep.controller");

// the paving is drawn a little above the walking ground: where the stones are under a mark
float Ground(UnityEngine.Vector3 at)
{
    var y = float.MinValue;
    foreach (var f in root.GetComponentsInChildren<UnityEngine.MeshFilter>())
    {
        var r = f.GetComponent<UnityEngine.MeshRenderer>();
        if (!r || !f.sharedMesh || f.GetComponentInParent<IslandNpc>()) continue;
        var b = r.bounds;
        if (at.x < b.min.x || at.x > b.max.x || at.z < b.min.z || at.z > b.max.z || b.min.y > at.y + 0.2f) continue;
        var v = f.sharedMesh.vertices; var t = f.sharedMesh.triangles; var m = f.transform.localToWorldMatrix;
        for (var i = 0; i < v.Length; i++) v[i] = m.MultiplyPoint3x4(v[i]);
        for (var i = 0; i < t.Length; i += 3)
        {
            UnityEngine.Vector3 a = v[t[i]], c = v[t[i + 1]], d = v[t[i + 2]];
            var den = (c.z - d.z) * (a.x - d.x) + (d.x - c.x) * (a.z - d.z);
            if (UnityEngine.Mathf.Abs(den) < 1e-6f) continue;
            var u = ((c.z - d.z) * (at.x - d.x) + (d.x - c.x) * (at.z - d.z)) / den;
            var w = ((d.z - a.z) * (at.x - d.x) + (a.x - d.x) * (at.z - d.z)) / den;
            if (u < 0f || w < 0f || u + w > 1f) continue;
            var h = u * a.y + w * c.y + (1f - u - w) * d.y;
            if (h < at.y + 0.2f && h > y) y = h;
        }
    }
    return y > at.y - 0.2f ? y : at.y;
}
UnityEngine.Transform Bone(UnityEngine.GameObject go, string name)
{
    foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == name) return t;
    log.AppendLine("ERROR no bone " + name + " on " + go.name);
    return null;
}
// an attachment or a held thing on a bone
UnityEngine.GameObject Attach(UnityEngine.GameObject to, string bone, string path, UnityEngine.Vector3 at, UnityEngine.Vector3 turn, float scale)
{
    var b = to ? Bone(to, bone) : null;
    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
    if (!b || !prefab) { if (!prefab) log.AppendLine("ERROR no " + path); return null; }
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
    go.transform.SetParent(b, false);
    go.transform.localPosition = at; go.transform.localEulerAngles = turn; go.transform.localScale = UnityEngine.Vector3.one * scale;
    foreach (var c in go.GetComponentsInChildren<UnityEngine.Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
    return go;
}
UnityEngine.GameObject Person(string key, string model, float height)
{
    var mark = marks ? marks.Find(key) : null;
    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(model.Contains("/") ? model : CHR + model + ".prefab");
    if (!mark || !prefab) { log.AppendLine("ERROR no " + (mark ? "model " + model : "mark") + " for " + key); return null; }
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
    go.name = key;
    go.transform.SetParent(people, false);
    go.transform.SetPositionAndRotation(new UnityEngine.Vector3(mark.position.x, Ground(mark.position), mark.position.z), UnityEngine.Quaternion.Euler(0f, mark.eulerAngles.y, 0f));
    float Tall() { var h = 0f; foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>()) if (r.enabled) h = UnityEngine.Mathf.Max(h, r.bounds.max.y - go.transform.position.y); return h; }
    go.transform.localScale = UnityEngine.Vector3.one * (height / Tall());
    foreach (var a in go.GetComponentsInChildren<UnityEngine.Animator>(true)) { a.runtimeAnimatorController = idle; a.applyRootMotion = false; }
    foreach (var c in go.GetComponentsInChildren<UnityEngine.Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
    var npc = go.AddComponent<IslandNpc>();
    npc.Key = key; npc.HeadHeight = height + 0.1f; npc.TalkDistance = 3.5f;
    log.AppendLine("person " + key + " " + model + " height " + Tall().ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + " at " + (go.transform.position - root.transform.position).ToString("F3") + " yaw " + go.transform.eulerAngles.y.ToString("F0"));
    return go;
}
// something set down beside a person, on the ground they stand on
void Beside(UnityEngine.GameObject who, string path, float right, float ahead, float height, float turn)
{
    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
    if (!who || !prefab) { log.AppendLine("ERROR no " + path); return; }
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene); go.name = System.IO.Path.GetFileNameWithoutExtension(path); go.transform.SetParent(people, true);
    foreach (var c in go.GetComponentsInChildren<UnityEngine.Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
    var t = who.transform; go.transform.rotation = t.rotation * UnityEngine.Quaternion.Euler(0f, turn, 0f); go.transform.position = t.position;
    UnityEngine.Bounds All() { var rs = go.GetComponentsInChildren<UnityEngine.Renderer>(); var o = rs[0].bounds; foreach (var r in rs) o.Encapsulate(r.bounds); return o; }
    go.transform.localScale *= height / All().size.y; var b = All(); var want = t.position + t.right * right + t.forward * ahead;
    go.transform.position += new UnityEngine.Vector3(want.x - b.center.x, t.position.y - b.min.y, want.z - b.center.z);
}
var titus = Person("titus", "SM_Chr_Politician_Male_01", 1.86f);
var nona = Person("nona", "SM_Chr_Upperclass_Female_01", 1.80f);
var lucilla = Person("lucilla", "SM_Chr_Farmer_Female_01", 1.70f);
Beside(lucilla, "Assets/Synty/PolygonPirateRealm/Prefabs/Props/SM_Prop_Lantern_01.prefab", 0.60f, 0.25f, 0.45f, 20f);
var vesper = Person("vesper", "SM_Chr_Soldier_Male_01", 1.90f);          // the night watchman, off duty
Beside(vesper, "Assets/Synty/PolygonPirateRealm/Prefabs/Props/SM_Prop_Lantern_01.prefab", 0.60f, 0.20f, 0.55f, -15f);
// Nona is a night person
var night = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(UnityEditor.AssetDatabase.GUIDToAssetPath(UnityEditor.AssetDatabase.FindAssets("PolygonAncientEmpire_02_B t:material")[0]));
if (nona) foreach (var r in nona.GetComponentsInChildren<UnityEngine.Renderer>()) r.sharedMaterial = night;

// registered as built, so Ravenfall > Tower Places does not take them for hand edits (and put a second set back)
log.AppendLine("ids: " + TowerPlaceEdits.Stamp(scene, "tower-longnoon-people.cs") + " new");
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath);
if (!wasOpen) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
log.AppendLine("saved " + scenePath);
} catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-longnoon-people.txt"), log.ToString());
return null;
