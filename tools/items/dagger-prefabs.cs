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

// The Ventuar metals' textures are recolored copies of one atlas where only the cells the swords use change color, so a
// dagger on the sword's material keeps its own blade cell's color (the Emerald Dagger's lime) on every metal. Its blade
// is moved onto the sword's: a copy of its mesh (saved beside the prefab) whose points showing the blade's color in the
// plain atlas take the UV of the sword's tip.
UnityEngine.Color32[] atlasPixels = null; int atlasW = 0, atlasH = 0;
UnityEngine.Color32 Atlas(UnityEngine.Vector2 uv)
{
    if (atlasPixels == null)
    {
        var tex = new UnityEngine.Texture2D(2, 2);
        UnityEngine.ImageConversion.LoadImage(tex, System.IO.File.ReadAllBytes(System.IO.Path.Combine(project, "Assets/Ventuar/RPGWeaponsPack/FileAssets/Textures/RPGWeaponsPackTextureAtlas.png")));
        atlasPixels = tex.GetPixels32(); atlasW = tex.width; atlasH = tex.height;
        UnityEngine.Object.DestroyImmediate(tex);
    }
    var x = UnityEngine.Mathf.Clamp((int)(UnityEngine.Mathf.Repeat(uv.x, 1f) * atlasW), 0, atlasW - 1);
    var y = UnityEngine.Mathf.Clamp((int)(UnityEngine.Mathf.Repeat(uv.y, 1f) * atlasH), 0, atlasH - 1);
    return atlasPixels[y * atlasW + x];
}
int Far(UnityEngine.Vector3[] points, UnityEngine.Vector3 from, UnityEngine.Vector3 dir)
{
    var best = 0; var bestD = float.MinValue;
    for (var i = 0; i < points.Length; i++) { var d = UnityEngine.Vector3.Dot(points[i] - from, dir); if (d > bestD) { bestD = d; best = i; } }
    return best;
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
        // the UV of the sword's tip: its blade's cell
        var bladeUv = UnityEngine.Vector2.zero;
        var hasBladeUv = false;
        var swordFilter = swordRenderer ? swordRenderer.GetComponent<UnityEngine.MeshFilter>() : null;
        if (swordFilter && swordFilter.sharedMesh && swordFilter.sharedMesh.uv.Length > 0)
        {
            var toRoot = root.transform.worldToLocalMatrix * swordFilter.transform.localToWorldMatrix;
            var pts = System.Array.ConvertAll(swordFilter.sharedMesh.vertices, v => toRoot.MultiplyPoint3x4(v));
            // the cell most of the blade's far half uses (the tip alone can be an edge's lighter cell)
            var dir = (swordTip - swordGrip).normalized;
            var len = (swordTip - swordGrip).magnitude;
            var swordUvs = swordFilter.sharedMesh.uv;
            var counts = new System.Collections.Generic.Dictionary<UnityEngine.Vector2Int, (int n, UnityEngine.Vector2 uv)>();
            for (var i = 0; i < pts.Length; i++)
            {
                if (UnityEngine.Vector3.Dot(pts[i] - swordGrip, dir) < len * 0.5f) continue;
                var cell = new UnityEngine.Vector2Int(UnityEngine.Mathf.FloorToInt(swordUvs[i].x * 64f), UnityEngine.Mathf.FloorToInt(swordUvs[i].y * 64f));
                counts[cell] = counts.TryGetValue(cell, out var e) ? (e.n + 1, e.uv) : (1, swordUvs[i]);
            }
            // the blade is grey in the plain atlas (the wraps are brown); of the grey cells it uses a lot, the darkest, as
            // the light one is the edge's shine and turns white in the light. Phantom's sword is white: the lightest.
            bool Grey(UnityEngine.Color32 c) => System.Math.Abs(c.r - c.g) < 12 && System.Math.Abs(c.g - c.b) < 12;
            var top = 0;
            foreach (var kv in counts) if (Grey(Atlas(kv.Value.uv))) top = System.Math.Max(top, kv.Value.n);
            var lightest = metal == "Phantom";
            var best = lightest ? int.MinValue : int.MaxValue;
            foreach (var kv in counts)
            {
                var c = Atlas(kv.Value.uv);
                if (!Grey(c) || kv.Value.n * 4 < top) continue;
                var v = c.r + c.g + c.b;
                if (lightest ? v > best : v < best) { best = v; bladeUv = kv.Value.uv; }
            }
            hasBladeUv = top > 0;
        }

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

        if (swordMaterial && material && hasBladeUv)
        {
            var meshPath = Folder + "/" + metal + " Dagger Mesh.asset";
            UnityEditor.AssetDatabase.DeleteAsset(meshPath);
            foreach (var f in dagger.GetComponentsInChildren<UnityEngine.MeshFilter>(true))
            {
                if (!f.sharedMesh) continue;
                var mesh = UnityEngine.Object.Instantiate(f.sharedMesh);
                mesh.name = metal + " Dagger";
                var toRoot = root.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var verts = mesh.vertices;
                var uvs = mesh.uv;
                var pts = System.Array.ConvertAll(verts, v => toRoot.MultiplyPoint3x4(v));
                var blade = Atlas(uvs[Far(pts, grip, (tip - grip).normalized)]);
                var moved = 0;
                for (var i = 0; i < uvs.Length; i++)
                {
                    var c = Atlas(uvs[i]);
                    if (System.Math.Abs(c.r - blade.r) + System.Math.Abs(c.g - blade.g) + System.Math.Abs(c.b - blade.b) > 24) continue;
                    uvs[i] = bladeUv;
                    moved++;
                }
                mesh.uv = uvs;
                UnityEditor.AssetDatabase.CreateAsset(mesh, meshPath);
                f.sharedMesh = mesh;
                log.Append(metal + ": " + moved + "/" + uvs.Length + " blade points; ");
                break;
            }
        }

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
