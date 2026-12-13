// gingerbread.cs (edit mode, unity command eval_file; never in play mode): makes the winter festival's Epic event pet,
// the Gingerbread Man (healer, fire, ranged bolt; docs/event-cosmetics-and-pets-design.md, "Winter festival 2026"), from
// the Poly Christmas gingerbread man, in its three looks:
//   Gingerbread Man.prefab     the biscuit on his own (stage 1)
//   Gingerbread Knight.prefab  a candy cane sword in his right hand and a gingerbread heart for a shield (stage 2)
//   Gingerbread King.prefab    the knight's kit and the EpiXR crown (stage 3)
// All in Assets/Resources/Pets/Christmas/, with their materials (copies of the packs' own, so a pack update cannot
// change them). A pet item keeps its prefab's scale and the game grows it 1.12x and 1.25x at the later stages
// (BattlePets.CompanionGrowth), so each prefab stands about 0.5 m tall at its root's scale of one, feet on the origin,
// facing +z like the other pet prefabs. The biscuit has no bones: no Animator, the game bobs unanimated models as they
// walk. Only meshes and materials go in (no colliders or scripts).
//   unity command eval_file --file "<repo>\tools\festival\gingerbread.cs" --timeout 60
// The kit's biscuit lies flat on its back (tools/festival/decor-festival.cs stands it up the same way); the script
// measures each piece and says in its answer what it turned, so a wrong guess shows there. Rerun to rebuild (the
// prefabs and materials keep their GUIDs).
const string Dir = "Assets/Resources/Pets/Christmas/";
const string Kit = "Assets/polyperfect/Poly Christmas/Prefabs/Christmas/";
const float Height = 0.5f;
if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "not in play mode";

// a kit prefab: at its path, or found by its name when the kit has moved
UnityEngine.GameObject Find(string path)
{
    var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
    if (go) return go;
    var name = System.IO.Path.GetFileNameWithoutExtension(path);
    foreach (var guid in UnityEditor.AssetDatabase.FindAssets(name + " t:Prefab"))
    {
        var p = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
        if (System.IO.Path.GetFileNameWithoutExtension(p) == name) return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);
    }
    return null;
}
var cookie = Find(Kit + "Gingerbread_Man.prefab");
var cane = Find(Kit + "Candy_Cane.prefab");
var heart = Find(Kit + "Gingerbread_Heart_A.prefab");
var crown = Find("Assets/EpiXR_PolygonHats/Prefabs/Lp_CrownHat01.prefab");
if (!cookie) return "no Gingerbread_Man prefab in Poly Christmas";
UnityEngine.Mesh MeshOf(UnityEngine.GameObject go) { var f = go ? go.GetComponentInChildren<UnityEngine.MeshFilter>() : null; return f ? f.sharedMesh : null; }
UnityEngine.Material MaterialOf(UnityEngine.GameObject go) { var r = go ? go.GetComponentInChildren<UnityEngine.MeshRenderer>() : null; return r ? r.sharedMaterial : null; }

// a material written next to the prefabs: updated in place when it is there already, so its GUID stays
UnityEngine.Material Keep(string name, UnityEngine.Material from)
{
    if (!from) return null;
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
var cookieMat = Keep("Mat_Gingerbread", MaterialOf(cookie));
// the cane and the heart are on the same atlas as the biscuit in the kit: then they share its copy
UnityEngine.Material SameOr(UnityEngine.GameObject go, string name) => MaterialOf(go) == MaterialOf(cookie) ? cookieMat : Keep(name, MaterialOf(go));
var caneMat = cane ? SameOr(cane, "Mat_GingerbreadCane") : null;
var heartMat = heart ? SameOr(heart, "Mat_GingerbreadHeart") : null;
var crownMat = crown ? Keep("Mat_GingerbreadCrown", MaterialOf(crown)) : null;

UnityEngine.Vector3[] Turned(UnityEngine.Mesh mesh, UnityEngine.Quaternion r, float scale = 1f)
{
    var v = mesh.vertices;
    for (var i = 0; i < v.Length; i++) v[i] = r * (v[i] * scale);
    return v;
}
void Box(UnityEngine.Vector3[] v, out UnityEngine.Vector3 min, out UnityEngine.Vector3 max)
{
    min = new UnityEngine.Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
    max = new UnityEngine.Vector3(float.MinValue, float.MinValue, float.MinValue);
    foreach (var p in v) { min = UnityEngine.Vector3.Min(min, p); max = UnityEngine.Vector3.Max(max, p); }
}
// how wide (x) the vertices between two heights are
float WidthIn(UnityEngine.Vector3[] v, float from, float to)
{
    float a = float.MaxValue, b = float.MinValue;
    foreach (var p in v) if (p.y >= from && p.y <= to) { if (p.x < a) a = p.x; if (p.x > b) b = p.x; }
    return b > a ? b - a : 0f;
}

var notes = new System.Text.StringBuilder();
// a flat piece (the biscuit, the heart) stood up, facing +z: lying flat it is turned up (as decor-festival.cs does),
// side on it is turned round; "tall" turns a piece that is still wider than high a quarter turn; the head end goes up
// (narrower at the top for the man, whose legs spread; wider at the top for the heart, whose point is at the bottom);
// and the side with the icing (more of the vertices in front of its middle) faces front
UnityEngine.Quaternion Upright(UnityEngine.Mesh mesh, bool tall, bool narrowTop, string what)
{
    var s = mesh.bounds.size;
    var r = UnityEngine.Quaternion.identity;
    if (s.y <= s.x && s.y <= s.z) { r = UnityEngine.Quaternion.Euler(90f, 0f, 0f); notes.Append(what + " stood up from lying flat; "); }
    else if (s.x <= s.y && s.x <= s.z) { r = UnityEngine.Quaternion.Euler(0f, 90f, 0f); notes.Append(what + " turned from side on; "); }
    UnityEngine.Vector3 min, max;
    var v = Turned(mesh, r);
    Box(v, out min, out max);
    if (tall && max.x - min.x > (max.y - min.y) * 1.05f) { r = UnityEngine.Quaternion.Euler(0f, 0f, 90f) * r; notes.Append(what + " turned a quarter (was wider than high); "); v = Turned(mesh, r); Box(v, out min, out max); }
    var h = max.y - min.y;
    var top = WidthIn(v, max.y - 0.2f * h, max.y);
    var bottom = WidthIn(v, min.y, min.y + 0.2f * h);
    if ((top < bottom) != narrowTop) { r = UnityEngine.Quaternion.Euler(0f, 0f, 180f) * r; notes.Append(what + " turned head up; "); v = Turned(mesh, r); Box(v, out min, out max); }
    var mean = 0f;
    foreach (var p in v) mean += p.z;
    mean /= System.Math.Max(1, v.Length);
    if (mean < (min.z + max.z) * 0.5f) { r = UnityEngine.Quaternion.Euler(0f, 180f, 0f) * r; notes.Append(what + " turned to face front; "); }
    return r;
}

// the cane: its longest axis up, its wide end (the hook) at the top, the hook bending toward +x
UnityEngine.Quaternion CaneUp(UnityEngine.Mesh mesh)
{
    var s = mesh.bounds.size;
    var a = s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2;
    var b = a == 0 ? (s.y >= s.z ? 1 : 2) : a == 1 ? (s.x >= s.z ? 0 : 2) : (s.x >= s.y ? 0 : 1);
    var axisA = UnityEngine.Vector3.zero; axisA[a] = 1f;
    var axisB = UnityEngine.Vector3.zero; axisB[b] = 1f;
    var v = mesh.vertices;
    float lo = float.MaxValue, hi = float.MinValue;
    foreach (var p in v) { lo = System.Math.Min(lo, p[a]); hi = System.Math.Max(hi, p[a]); }
    var len = hi - lo;
    // the spread across the cane near each end, and where the ends lean across it
    float loMin = float.MaxValue, loMax = float.MinValue, hiMin = float.MaxValue, hiMax = float.MinValue, loSum = 0f, hiSum = 0f; int loN = 0, hiN = 0;
    foreach (var p in v)
    {
        if (p[a] <= lo + 0.2f * len) { loMin = System.Math.Min(loMin, p[b]); loMax = System.Math.Max(loMax, p[b]); loSum += p[b]; loN++; }
        if (p[a] >= hi - 0.2f * len) { hiMin = System.Math.Min(hiMin, p[b]); hiMax = System.Math.Max(hiMax, p[b]); hiSum += p[b]; hiN++; }
    }
    var hookHigh = hiMax - hiMin >= loMax - loMin;
    var up = hookHigh ? axisA : -axisA;
    var lean = hookHigh ? hiSum / System.Math.Max(1, hiN) - loSum / System.Math.Max(1, loN) : loSum / System.Math.Max(1, loN) - hiSum / System.Math.Max(1, hiN);
    var side = lean >= 0f ? axisB : -axisB;
    // the frame (side, up, forward) turned onto (+x, +y, +z)
    return UnityEngine.Quaternion.Inverse(UnityEngine.Quaternion.LookRotation(UnityEngine.Vector3.Cross(side, up), up));
}

// ---- the biscuit, measured once ---------------------------------------------------------------------------------------
var cookieMesh = MeshOf(cookie);
if (!cookieMesh) return "the gingerbread man has no mesh";
var turn = Upright(cookieMesh, true, true, "the man");
UnityEngine.Vector3 cmin, cmax;
Box(Turned(cookieMesh, turn), out cmin, out cmax);
var scale = Height / (cmax.y - cmin.y);
// feet on the origin, the middle over it
var at = new UnityEngine.Vector3(-(cmin.x + cmax.x) * 0.5f * scale, -cmin.y * scale, -(cmin.z + cmax.z) * 0.5f * scale);
var body = Turned(cookieMesh, turn, scale);
for (var i = 0; i < body.Length; i++) body[i] += at;
UnityEngine.Vector3 bmin, bmax;
Box(body, out bmin, out bmax);
// the hands: the outermost points round the arms' height; the head: the top fifth
UnityEngine.Vector3 handR = new UnityEngine.Vector3(float.MinValue, 0, 0), handL = new UnityEngine.Vector3(float.MaxValue, 0, 0);
foreach (var p in body)
{
    if (p.y < 0.4f * Height || p.y > 0.85f * Height) continue;
    if (p.x > handR.x) handR = p;
    if (p.x < handL.x) handL = p;
}
float headMin = float.MaxValue, headMax = float.MinValue;
foreach (var p in body) if (p.y >= 0.78f * Height) { headMin = System.Math.Min(headMin, p.x); headMax = System.Math.Max(headMax, p.x); }
var headWidth = headMax > headMin ? headMax - headMin : 0.3f * Height;
var headX = headMax > headMin ? (headMin + headMax) * 0.5f : 0f;
var front = bmax.z;
var heartMesh = MeshOf(heart);
var heartUp = heartMesh ? Upright(heartMesh, false, false, "the heart") : UnityEngine.Quaternion.identity;

// ---- building ---------------------------------------------------------------------------------------------------------
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var log = new System.Text.StringBuilder();
try
{
    UnityEngine.GameObject Part(UnityEngine.Transform parent, string name, UnityEngine.Mesh mesh, UnityEngine.Material material, UnityEngine.Vector3 position, UnityEngine.Quaternion rotation, float size)
    {
        var go = new UnityEngine.GameObject(name, typeof(UnityEngine.MeshFilter), typeof(UnityEngine.MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = rotation;
        go.transform.localScale = UnityEngine.Vector3.one * size;
        go.GetComponent<UnityEngine.MeshFilter>().sharedMesh = mesh;
        go.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = material;
        return go;
    }

    string Make(string name, bool armed, bool crowned)
    {
        var root = new UnityEngine.GameObject(name);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
        Part(root.transform, "Gingerbread", cookieMesh, cookieMat, at, turn, scale);
        var parts = name + ": man";
        if (armed && cane && MeshOf(cane))
        {
            // a candy cane sword in the right hand (+x, he faces +z): held near its straight end, the hook at the top
            // bending outward, the top leaning out and forward a little
            var caneMesh = MeshOf(cane);
            var up = CaneUp(caneMesh);
            UnityEngine.Vector3 min, max;
            var caneVerts = Turned(caneMesh, up);
            Box(caneVerts, out min, out max);
            var size = 0.62f * Height / (max.y - min.y);
            // the shaft's middle near the bottom (the hook bends away from it)
            float sx = 0f, sz = 0f; var n = 0;
            foreach (var p in caneVerts) if (p.y <= min.y + 0.3f * (max.y - min.y)) { sx += p.x; sz += p.z; n++; }
            var grip = new UnityEngine.Vector3(sx / System.Math.Max(1, n), min.y + 0.2f * (max.y - min.y), sz / System.Math.Max(1, n)) * size;
            var tilt = UnityEngine.Quaternion.Euler(12f, 0f, -18f);
            var hand = new UnityEngine.Vector3(handR.x - 0.035f * Height, handR.y, front + 0.01f);
            Part(root.transform, "Candy Cane", caneMesh, caneMat, hand - tilt * grip, tilt * up, size);
            parts += ", cane";
        }
        if (armed && heartMesh)
        {
            // a gingerbread heart on the left arm, a little in front of it, point down
            var up = heartUp;
            UnityEngine.Vector3 min, max;
            Box(Turned(heartMesh, up), out min, out max);
            var size = 0.36f * Height / (max.y - min.y);
            var middle = (min + max) * 0.5f * size;
            var face = UnityEngine.Quaternion.Euler(0f, -10f, 0f);
            var hand = new UnityEngine.Vector3(handL.x + 0.03f * Height, handL.y - 0.03f * Height, front + (max.z - min.z) * 0.5f * size + 0.005f);
            Part(root.transform, "Heart Shield", heartMesh, heartMat, hand - face * middle, face * up, size);
            parts += ", heart shield";
        }
        if (crowned && crown && MeshOf(crown))
        {
            // the crown on his head, its rim a little below the top of the head, tipped to one side
            var crownMesh = MeshOf(crown);
            var b = crownMesh.bounds;
            var width = System.Math.Max(b.size.x, b.size.z);
            var size = 0.75f * headWidth / width;
            var tip = UnityEngine.Quaternion.Euler(0f, 0f, -8f);
            var rim = new UnityEngine.Vector3(b.center.x, b.min.y, b.center.z) * size;
            var top = new UnityEngine.Vector3(headX, Height - 0.05f * Height, (bmin.z + bmax.z) * 0.5f);
            Part(root.transform, "Crown", crownMesh, crownMat, top - tip * rim, tip, size);
            parts += ", crown";
        }
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, Dir + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return parts;
    }

    log.Append(Make("Gingerbread Man", false, false) + "\n");
    log.Append(Make("Gingerbread Knight", true, false) + "\n");
    log.Append(Make("Gingerbread King", true, true) + "\n");
}
finally
{
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
}
UnityEditor.AssetDatabase.SaveAssets();
if (!cane) log.Append("NO Candy_Cane prefab: the knight has no sword\n");
if (!heartMesh) log.Append("NO Gingerbread_Heart_A prefab: the knight has no shield\n");
if (!crown) log.Append("NO EpiXR Lp_CrownHat01 prefab: the king has no crown\n");
var inv = System.Globalization.CultureInfo.InvariantCulture;
return log + "kit size " + (cmax - cmin).ToString("0.000") + " scaled " + scale.ToString("0.000", inv) + " to " + Height.ToString("0.00", inv)
    + " m; hands at " + handR.ToString("0.000") + " / " + handL.ToString("0.000") + ", head " + headWidth.ToString("0.000", inv) + " wide; " + notes;
