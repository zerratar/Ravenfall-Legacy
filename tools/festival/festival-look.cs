// The winter festival's look on Home (docs/winter-festival-design.md, section 4): a decorated tree with presents and a
// snowman on the town hall plaza (spots that are on the plaza for every town hall tier), and at the tavern a wreath
// over the door, light strings along the front and a small tree with presents by the door. All Poly Christmas.
//   unity command eval_file --file "<repo>\tools\festival\festival-look.cs" --timeout 60   (edit mode)
// It writes Assets/Village/Decor/Resources/Seasons/christmas.prefab: every piece at its place in the world (the root
// at the origin), set on the ground by a ray. SeasonEventManager shows Resources/Seasons/<season> while
// RavenNest.Combat.Seasons says that season runs (so the server's window, in UTC, the same for every streamer).
// Made again from nothing each run; force-add the prefab and its meta (prefabs are ignored in this repository).
if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "not in play mode";
const string Kit = "Assets/polyperfect/Poly Christmas/Prefabs/";
const string Folder = "Assets/Village/Decor/Resources/Seasons";
if (!UnityEditor.AssetDatabase.IsValidFolder(Folder)) UnityEditor.AssetDatabase.CreateFolder("Assets/Village/Decor/Resources", "Seasons");

// where a kit prefab is (the pack keeps them in a few folders)
string Find(string name)
{
    foreach (var guid in UnityEditor.AssetDatabase.FindAssets(name + " t:Prefab", new[] { "Assets/polyperfect/Poly Christmas" }))
    {
        var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
        if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return path;
    }
    return null;
}

var root = new UnityEngine.GameObject("christmas");
var log = new System.Text.StringBuilder();
var missing = 0;

// the ground under a spot: the highest collider a ray from above meets (terrain, the plaza, a step)
float Ground(float x, float z)
{
    var hits = UnityEngine.Physics.RaycastAll(new UnityEngine.Vector3(x, 80f, z), UnityEngine.Vector3.down, 120f, ~0, UnityEngine.QueryTriggerInteraction.Ignore);
    var y = float.NaN;
    foreach (var h in hits) if (float.IsNaN(y) || h.point.y > y) y = h.point.y;
    return float.IsNaN(y) ? 0f : y;
}

// a piece: its height in meters (0 keeps the kit's size), on the ground plus a lift, or at an absolute height
UnityEngine.GameObject Put(string name, float x, float z, float rotY, float height, float lift = 0f, float absoluteY = float.NaN, float rotX = 0f, float rotZ = 0f, float width = 0f)
{
    var path = Find(name);
    if (path == null) { missing++; log.Append("missing " + name + "; "); return null; }
    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, root.transform);
    go.transform.rotation = UnityEngine.Quaternion.Euler(rotX, rotY, rotZ);
    go.transform.position = UnityEngine.Vector3.zero;
    var renderers = go.GetComponentsInChildren<UnityEngine.Renderer>();
    var b = renderers.Length > 0 ? renderers[0].bounds : new UnityEngine.Bounds();
    foreach (var r in renderers) b.Encapsulate(r.bounds);
    var scale = 1f;
    if (height > 0 && b.size.y > 0.001f) scale = height / b.size.y;
    if (width > 0) scale = width / UnityEngine.Mathf.Max(0.001f, UnityEngine.Mathf.Max(b.size.x, b.size.z));
    go.transform.localScale = UnityEngine.Vector3.one * scale;
    var bottom = b.min.y * scale;
    var y = float.IsNaN(absoluteY) ? Ground(x, z) + lift - bottom : absoluteY;
    go.transform.position = new UnityEngine.Vector3(x, y, z);
    log.Append(name + " " + (b.size * scale).ToString("0.0") + "; ");
    return go;
}

// ---- the town hall plaza: the tree east of the fountain, the snowman west of it --------------------------------------
const float TreeX = -10.5f, TreeZ = -110.5f;
Put("Tree_Christmass", TreeX, TreeZ, 20f, 6.5f);
var gifts = new[] { "Gift_Christmas_Cube_A", "Gift_Christmas_Cylinder_A", "Gift_Christmas_Cube_C", "Gift_Christmas_Cylinder_C", "Gift_Christmas_Cube_D", "Bag_Gift_Christmas_A" };
for (var i = 0; i < gifts.Length; i++)
{
    var a = (i / (float)gifts.Length) * UnityEngine.Mathf.PI * 2f + 0.4f;
    var r = 2.2f + (i % 2) * 0.4f;
    Put(gifts[i], TreeX + UnityEngine.Mathf.Cos(a) * r, TreeZ + UnityEngine.Mathf.Sin(a) * r, i * 47f, 0.55f + (i % 3) * 0.12f);
}
Put("Snowman_A", -31.5f, -114.5f, 150f, 2.1f);

// ---- the tavern (its front faces east, the door at x -57.7, z 101.6) -------------------------------------------------
Put("Tree_Christmass", -55.6f, 106.4f, 0f, 3.2f);
Put("Gift_Christmas_Cube_B", -54.5f, 105.6f, 30f, 0.5f);
Put("Gift_Christmas_Long_A", -54.6f, 107.4f, 75f, 0.45f);
Put("Snowman_B", -53.4f, 109.6f, 250f, 1.6f);
// the wreath on the door (SM_Bld_House_Door_04: its face at x -58, z 101.1, 0.7 to 4 m), the light strings along the
// beam of the two wings' fronts
Put("Wreath_Wall", -57.95f, 101.1f, 90f, 0.75f, absoluteY: 2.9f);
Put("Light_String_Color_Big_3m_Christmas", -57.2f, 95.6f, 90f, 0f, absoluteY: 4.1f);
Put("Light_String_Color_Big_3m_Christmas", -57.2f, 105.6f, 90f, 0f, absoluteY: 4.1f);

var placed = root.transform.childCount;
var prefabPath = Folder + "/christmas.prefab";
UnityEditor.AssetDatabase.DeleteAsset(prefabPath);
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
UnityEngine.Object.DestroyImmediate(root);
return placed + " pieces, " + missing + " missing: " + log;
