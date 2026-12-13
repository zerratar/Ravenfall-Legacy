// The daggers' models (docs/daggers-design.md): one prefab for each of the 14 metals (the Elder daggers use their metal's,
// as the swords do), written to Assets/Resources/Character/Weapons/Daggers/<Metal> Dagger.prefab, the path the server
// gives every dagger (RavenNest.Combat.DaggerInfo.Prefab). Until a build has them the game shows the metal's sword.
//   unity command eval_file --file "<repo>\tools\items\dagger-prefabs.cs" --timeout 60
// (edit mode; never in play mode). Temp/dagger-prefabs.job may hold "only=<metal>" to make one again.
//
// Each one starts as a copy of the metal's sword prefab, so it sits in the hand where the sword does (the root's
// transform is the hand's). The sword's meshes come out and a dagger model goes in, turned onto the sword's blade axis,
// its grip end on the sword's grip end and its length a share of the sword's (Length below). The Ventuar daggers
// (Emerald Dagger, Shiv) share the atlas of the Iron to Phantom swords, so they get the sword's own material and the
// metal's colors. Fit them by hand afterwards in Ravenfall > Equipment Fit (tools/items/equipment-fits.json), then
// render the icons with tools/items/dagger-icons.cs.
const string Folder = "Assets/Resources/Character/Weapons/Daggers";
const string Swords = "Assets/Resources/Character/Weapons/Swords";
// a dagger is about this much of its sword's length
const float Length = 0.6f;

// metal | dagger model | use the sword's material
var models = new (string Metal, string Model, bool SwordMaterial)[]
{
    ("Bronze", "Assets/Prefabs/Character/Weapons/Daggers/Dagger 01 Brown Gold.prefab", false),
    ("Iron", "Assets/Ventuar/RPGWeaponsPack/Prefabs/1HandedSwords/Emerald Dagger.prefab", true),
    ("Steel", "Assets/Prefabs/Character/Weapons/Daggers/Dagger 02 Grey Silver.prefab", false),
    ("Black", "Assets/Ventuar/RPGWeaponsPack/Prefabs/1HandedSwords/Emerald Dagger.prefab", true),
    ("Mithril", "Assets/Ventuar/RPGWeaponsPack/Prefabs/1HandedSwords/Emerald Dagger.prefab", true),
    ("Adamantite", "Assets/Ventuar/RPGWeaponsPack/Prefabs/1HandedSwords/Emerald Dagger.prefab", true),
    ("Rune", "Assets/Ventuar/RPGWeaponsPack/Prefabs/1HandedSwords/Shiv.prefab", true),
    ("Dragon", "Assets/Ventuar/RPGWeaponsPack/Prefabs/1HandedSwords/Shiv.prefab", true),
    ("Abraxas", "Assets/Ventuar/RPGWeaponsPack/Prefabs/1HandedSwords/Emerald Dagger.prefab", true),
    ("Phantom", "Assets/Ventuar/RPGWeaponsPack/Prefabs/1HandedSwords/Emerald Dagger.prefab", true),
    ("Lionsbane", "Assets/PolygonFantasyKingdom/Prefabs/Weapons/SM_Wep_Dagger_01.prefab", false),
    ("Ether", "Assets/PolygonElvenRealm/Prefabs/Weapons/SM_Wep_Dagger_07.prefab", false),
    ("Ancient", "Assets/PolygonElvenRealm/Prefabs/Weapons/SM_Wep_Dagger_08.prefab", false),
    ("Atlarus", "Assets/PolygonElvenRealm/Prefabs/Weapons/SM_Wep_Dagger_09.prefab", false),
};

if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "not in play mode";
var project = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, ".."));
var jobPath = System.IO.Path.Combine(project, "Temp", "dagger-prefabs.job");
string only = null;
if (System.IO.File.Exists(jobPath))
{
    foreach (var raw in System.IO.File.ReadAllLines(jobPath))
    {
        var line = raw.Trim();
        if (line.StartsWith("only=")) only = line.Substring(5).Trim();
    }
}
if (!UnityEditor.AssetDatabase.IsValidFolder(Folder)) UnityEditor.AssetDatabase.CreateFolder("Assets/Resources/Character/Weapons", "Daggers");

// A model's blade in the root's space: the grip end, the way to the tip, the length and the width's way. Measured in
// the space of its biggest mesh (models are built along their own axes, the pivot at the grip), with every mesh of it.
bool Measure(UnityEngine.Transform root, UnityEngine.MeshFilter[] filters, out UnityEngine.Vector3 grip, out UnityEngine.Vector3 tip, out UnityEngine.Vector3 across)
{
    grip = tip = across = UnityEngine.Vector3.zero;
    UnityEngine.MeshFilter main = null;
    foreach (var f in filters)
        if (f.sharedMesh && (!main || f.sharedMesh.bounds.size.sqrMagnitude > main.sharedMesh.bounds.size.sqrMagnitude)) main = f;
    if (!main) return false;
    var toMain = main.transform.worldToLocalMatrix;
    var min = new UnityEngine.Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
    var max = -min;
    foreach (var f in filters)
    {
        if (!f.sharedMesh) continue;
        var m = toMain * f.transform.localToWorldMatrix;
        foreach (var v in f.sharedMesh.vertices)
        {
            var p = m.MultiplyPoint3x4(v);
            min = UnityEngine.Vector3.Min(min, p);
            max = UnityEngine.Vector3.Max(max, p);
        }
    }
    var size = max - min;
    var axis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
    var second = axis == 0 ? (size.y >= size.z ? 1 : 2) : axis == 1 ? (size.x >= size.z ? 0 : 2) : (size.x >= size.y ? 0 : 1);
    var center = (min + max) * 0.5f;
    var a = center; a[axis] = min[axis];
    var b = center; b[axis] = max[axis];
    // the grip is the end nearer the pivot
    if (UnityEngine.Mathf.Abs(b[axis]) < UnityEngine.Mathf.Abs(a[axis])) { var t = a; a = b; b = t; }
    var w = UnityEngine.Vector3.zero; w[second] = 1f;
    var toRoot = root.worldToLocalMatrix * main.transform.localToWorldMatrix;
    grip = toRoot.MultiplyPoint3x4(a);
    tip = toRoot.MultiplyPoint3x4(b);
    across = toRoot.MultiplyVector(w).normalized;
    return true;
}

var log = new System.Text.StringBuilder();
var made = 0;
foreach (var (metal, model, swordMaterial) in models)
{
    if (only != null && !string.Equals(only, metal, System.StringComparison.OrdinalIgnoreCase)) continue;
    var swordPath = Swords + "/" + metal + " Sword.prefab";
    var prefabPath = Folder + "/" + metal + " Dagger.prefab";
    var source = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(model);
    if (!source) { log.Append(metal + ": no model " + model + "; "); continue; }
    if (!UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(swordPath)) { log.Append(metal + ": no sword " + swordPath + "; "); continue; }

    UnityEditor.AssetDatabase.DeleteAsset(prefabPath);
    if (!UnityEditor.AssetDatabase.CopyAsset(swordPath, prefabPath)) { log.Append(metal + ": the sword could not be copied; "); continue; }
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(prefabPath);
    try
    {
        root.name = metal + " Dagger";
        var swordFilters = root.GetComponentsInChildren<UnityEngine.MeshFilter>(true);
        if (!Measure(root.transform, swordFilters, out var swordGrip, out var swordTip, out var swordAcross)) { log.Append(metal + ": the sword has no mesh; "); continue; }
        var swordRenderer = root.GetComponentInChildren<UnityEngine.MeshRenderer>(true);
        var material = swordRenderer ? swordRenderer.sharedMaterial : null;

        // the sword's meshes out (a child that only held a mesh, the runes' lettering, goes with them)
        foreach (var f in swordFilters)
        {
            var go = f.gameObject;
            var r = go.GetComponent<UnityEngine.MeshRenderer>();
            if (go != root && go.transform.childCount == 0) { UnityEngine.Object.DestroyImmediate(go); continue; }
            if (r) UnityEngine.Object.DestroyImmediate(r);
            UnityEngine.Object.DestroyImmediate(f);
        }

        // the dagger under a holder at the root's origin, measured there, then the holder turned, scaled and moved
        var holder = new UnityEngine.GameObject("Dagger");
        holder.transform.SetParent(root.transform, false);
        var dagger = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(source, holder.transform, false);
        dagger.name = source.name;
        foreach (var c in dagger.GetComponentsInChildren<UnityEngine.Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        foreach (var rb in dagger.GetComponentsInChildren<UnityEngine.Rigidbody>(true)) UnityEngine.Object.DestroyImmediate(rb);
        if (swordMaterial && material)
            foreach (var r in dagger.GetComponentsInChildren<UnityEngine.Renderer>(true)) r.sharedMaterial = material;
        if (!Measure(root.transform, dagger.GetComponentsInChildren<UnityEngine.MeshFilter>(true), out var grip, out var tip, out var across)) { log.Append(metal + ": the dagger has no mesh; "); continue; }

        var swordLength = (swordTip - swordGrip).magnitude;
        var daggerLength = (tip - grip).magnitude;
        var scale = daggerLength > 0 ? Length * swordLength / daggerLength : 1f;
        var turn = UnityEngine.Quaternion.LookRotation((swordTip - swordGrip).normalized, swordAcross)
            * UnityEngine.Quaternion.Inverse(UnityEngine.Quaternion.LookRotation((tip - grip).normalized, across));
        holder.transform.localRotation = turn;
        holder.transform.localScale = UnityEngine.Vector3.one * scale;
        holder.transform.localPosition = swordGrip - turn * (grip * scale);

        UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        made++;
    }
    finally
    {
        UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    }
}
UnityEditor.AssetDatabase.SaveAssets();
return made + " dagger prefab(s) made in " + Folder + (log.Length > 0 ? ". " + log : "");
