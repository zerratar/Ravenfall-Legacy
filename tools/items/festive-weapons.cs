// The winter festival's weapon looks (docs/event-cosmetics-and-pets-design.md, "Weapon looks", update 1), written to
// Assets/Resources/Character/Weapons/Festive (the game's models are not in the repository):
//   Candy Cane.prefab         a one-handed sword look: the Poly Christmas candy cane, as long as the sword it replaces
//   Candy Cane Staff.prefab   a staff look: the same candy cane, as long as the staff
//   Wreath Shield.prefab      a shield look: the Poly Christmas wall wreath, as wide as the shield
//   Holly Bow.prefab          a bow look: the Iron Bow in holly green with berry red edges, a holly sprig at the grip
//   Icicle Greatsword.prefab  a two-handed sword look: the Iron 2H Sword in icy pale blue and white with a little glow
// Each one starts as a copy of an existing weapon of its kind (the first of its list below that is there), so the
// prefab root keeps that weapon's fit in the hand: the root's local position, rotation and scale is the fit
// (EquipmentFitWindow.cs). For the Poly Christmas pieces the old mesh is taken off the root and the new one hangs under
// it as "Model", turned so its longest axis lies along the old weapon's longest axis (the cane's straight end at the old
// grip, its hook at the old tip; the wreath's face where the shield's face was), scaled to the old weapon's length (or
// width, for the shield) and set on the old grip end (or the shield's middle). The bow and the greatsword keep their mesh
// and get new colors (as tools/items/eclipse-swords.cs recolors; the greatsword's atlas corner is cut out and run through
// an ice ramp, the bow's weapon shader takes the colors directly).
// The owner can refine each fit by hand in Ravenfall > Equipment Fit (its FindKinds needs the Festive folder listed,
// as the Dark Fortress one is); a fit saved there is recorded in tools/items/equipment-fits.json, and this script puts a
// recorded fit back on the prefab it remakes, so a rerun keeps the hand fits.
//   unity command eval_file --file "<repo>\tools\items\festive-weapons.cs" --timeout 60
// The answer lists, for each look, its source, what was turned and the sizes; rerun to rebuild (the prefabs and
// materials keep their GUIDs, the greatsword's mesh is made again).
const string W = "Assets/Resources/Character/Weapons/";
const string Folder = W + "Festive";
const string Kit = "Assets/polyperfect/Poly Christmas/Prefabs/Christmas/";
// a holly sprig at the bow's grip (the berry accents of the design); false leaves the bow plain
const bool HollySprig = true;
if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "not in play mode";
if (!UnityEditor.AssetDatabase.IsValidFolder(Folder)) UnityEditor.AssetDatabase.CreateFolder("Assets/Resources/Character/Weapons", "Festive");
var project = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, ".."));
var log = new System.Text.StringBuilder();
var inv = System.Globalization.CultureInfo.InvariantCulture;
UnityEngine.Color Hex(string h) { UnityEngine.ColorUtility.TryParseHtmlString(h, out var c); return c; }
string F(float f) => f.ToString("0.000", inv);

// the fits recorded by the Equipment Fit window
Newtonsoft.Json.Linq.JArray fits = null;
var fitsPath = System.IO.Path.Combine(project, "tools", "items", "equipment-fits.json");
if (System.IO.File.Exists(fitsPath)) fits = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(fitsPath))["fits"] as Newtonsoft.Json.Linq.JArray;
UnityEngine.Vector3 V(Newtonsoft.Json.Linq.JToken t) => new UnityEngine.Vector3((float)t["x"], (float)t["y"], (float)t["z"]);
bool RecordedFit(UnityEngine.GameObject root, string path)
{
    if (fits == null) return false;
    foreach (var f in fits)
    {
        if ((string)f["prefab"] != path) continue;
        root.transform.localPosition = V(f["position"]);
        root.transform.localEulerAngles = V(f["rotation"]);
        root.transform.localScale = V(f["scale"]);
        return true;
    }
    return false;
}

string FirstOf(params string[] paths)
{
    foreach (var p in paths) if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(W + p)) return W + p;
    return null;
}
UnityEngine.GameObject KitPiece(string name)
{
    var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Kit + name + ".prefab");
    if (go) return go;
    foreach (var guid in UnityEditor.AssetDatabase.FindAssets(name + " t:Prefab", new[] { "Assets/polyperfect" }))
    {
        var p = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
        if (System.IO.Path.GetFileNameWithoutExtension(p) == name) return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);
    }
    return null;
}

// a material in the Festive folder: updated in place when it is there already, so its GUID stays
UnityEngine.Material Keep(string name, UnityEngine.Material from)
{
    var path = Folder + "/" + name + ".mat";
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

// ---- measuring --------------------------------------------------------------------------------------------------------
// every vertex of what a root draws, in the root's own space (its fit left out)
System.Collections.Generic.List<UnityEngine.Vector3> RootVertices(UnityEngine.GameObject root)
{
    var list = new System.Collections.Generic.List<UnityEngine.Vector3>();
    var toRoot = root.transform.worldToLocalMatrix;
    foreach (var f in root.GetComponentsInChildren<UnityEngine.MeshFilter>(true))
    {
        if (!f.sharedMesh) continue;
        var m = toRoot * f.transform.localToWorldMatrix;
        foreach (var v in f.sharedMesh.vertices) list.Add(m.MultiplyPoint3x4(v));
    }
    return list;
}
void Box(System.Collections.Generic.IEnumerable<UnityEngine.Vector3> v, out UnityEngine.Vector3 min, out UnityEngine.Vector3 max)
{
    min = new UnityEngine.Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
    max = new UnityEngine.Vector3(float.MinValue, float.MinValue, float.MinValue);
    foreach (var p in v) { min = UnityEngine.Vector3.Min(min, p); max = UnityEngine.Vector3.Max(max, p); }
}
// the box's axes from the longest to the thinnest
int[] Order(UnityEngine.Vector3 size)
{
    var o = new[] { 0, 1, 2 };
    System.Array.Sort(o, (x, y) => size[y].CompareTo(size[x]));
    return o;
}
UnityEngine.Vector3 Axis(int i, float sign = 1f) { var a = UnityEngine.Vector3.zero; a[i] = sign; return a; }
// the turn that lays the frame (right, up) onto the frame (toRight, toUp)
UnityEngine.Quaternion Onto(UnityEngine.Vector3 right, UnityEngine.Vector3 up, UnityEngine.Vector3 toRight, UnityEngine.Vector3 toUp)
    => UnityEngine.Quaternion.LookRotation(UnityEngine.Vector3.Cross(toRight, toUp), toUp) * UnityEngine.Quaternion.Inverse(UnityEngine.Quaternion.LookRotation(UnityEngine.Vector3.Cross(right, up), up));

// a piece's wide end along its longest axis (a cane's hook), and which way that end leans across the second axis
void Ends(UnityEngine.Vector3[] v, int a, int b, out float wideSign, out float leanSign)
{
    float lo = float.MaxValue, hi = float.MinValue;
    foreach (var p in v) { lo = System.Math.Min(lo, p[a]); hi = System.Math.Max(hi, p[a]); }
    var len = hi - lo;
    float loMin = float.MaxValue, loMax = float.MinValue, hiMin = float.MaxValue, hiMax = float.MinValue, loSum = 0f, hiSum = 0f; int loN = 0, hiN = 0;
    foreach (var p in v)
    {
        if (p[a] <= lo + 0.2f * len) { loMin = System.Math.Min(loMin, p[b]); loMax = System.Math.Max(loMax, p[b]); loSum += p[b]; loN++; }
        if (p[a] >= hi - 0.2f * len) { hiMin = System.Math.Min(hiMin, p[b]); hiMax = System.Math.Max(hiMax, p[b]); hiSum += p[b]; hiN++; }
    }
    var hiWide = hiMax - hiMin >= loMax - loMin;
    wideSign = hiWide ? 1f : -1f;
    var lean = (hiSum / System.Math.Max(1, hiN) - loSum / System.Math.Max(1, loN)) * wideSign;
    leanSign = lean >= 0f ? 1f : -1f;
}

// ---- a Poly Christmas piece in place of a weapon's mesh -----------------------------------------------------------------
// "long": the piece is laid along the weapon, its narrow end on the weapon's grip end (the end nearer the root's origin,
// where Synty weapons have their pivot) and as long as the weapon; otherwise (a shield) it is laid face to face, as wide
// as the shield, on its middle, its front (the side its decorations stand out on) where the shield's face is (the side
// away from the root's origin, which is at the handle)
// A cane with a longer body, saved as <name> Mesh.asset: a staff needs a long thin body, and the cane scaled up whole to
// a staff's length was as thick as a log with a hook half a meter wide (the owner, 2026-12-13). The cane is a twisted
// four-sided bar: its straight end is a flat ring of four corners and each stripe a slanted ring above the last. The body
// carries on from that end ring with the same corners and the same slant, a stripe the cane's own length, red and cream
// in turn (the end stripe is cream), flat shaded like the kit, and ends flat as the cane did.
UnityEngine.Mesh Longer(string name, UnityEngine.Mesh mesh, int bands)
{
    var v = mesh.vertices;
    Box(v, out var min, out var max);
    var o = Order(max - min);
    int a = o[0], b = o[1];
    Ends(v, a, b, out var wide, out var _);
    var len = max[a] - min[a];
    float Along(UnityEngine.Vector3 p) => wide > 0f ? p[a] - min[a] : max[a] - p[a];
    var down = Axis(a, -wide);
    UnityEngine.Vector3 Flat(UnityEngine.Vector3 p) { p[a] = 0f; return p; }
    // the end ring's corners, in turn around the bar
    var corners = new System.Collections.Generic.List<UnityEngine.Vector3>();
    foreach (var p in v)
        if (Along(p) <= 0.001f * len && !corners.Exists(q => (q - p).sqrMagnitude < 1e-10f)) corners.Add(p);
    var centre = UnityEngine.Vector3.zero;
    foreach (var p in corners) centre += p;
    centre /= System.Math.Max(1, corners.Count);
    // the cap's middle point is not a corner
    corners.RemoveAll(p => Flat(p - centre).magnitude < 0.2f * Flat(corners[0] - centre).magnitude && corners.Count > 3);
    centre = UnityEngine.Vector3.zero;
    foreach (var p in corners) centre += p;
    centre /= corners.Count;
    var c2 = o[2];
    corners.Sort((p, q) => System.Math.Atan2(p[c2] - centre[c2], p[b] - centre[b]).CompareTo(System.Math.Atan2(q[c2] - centre[c2], q[b] - centre[b])));
    // the next ring up: for each corner the nearest point (across) above the end; its height is the stripe length and the
    // slant
    var rise = new float[corners.Count];
    for (var j = 0; j < corners.Count; j++)
    {
        var best = float.MaxValue;
        foreach (var p in v)
        {
            var h = Along(p);
            if (h <= 0.01f * len || h > 0.45f * len) continue;
            if (Flat(p - corners[j]).magnitude > 0.35f * Flat(corners[j] - centre).magnitude) continue;
            best = System.Math.Min(best, h);
        }
        rise[j] = best == float.MaxValue ? 0.18f * len : best;
    }
    var stripe = 0f;
    foreach (var r in rise) stripe += r;
    stripe /= corners.Count;
    var red = new UnityEngine.Vector2(0.30f, 0.77f);
    var cream = new UnityEngine.Vector2(0.61f, 0.79f);
    var outV = new System.Collections.Generic.List<UnityEngine.Vector3>(v);
    var outN = new System.Collections.Generic.List<UnityEngine.Vector3>(mesh.normals);
    var outUv = new System.Collections.Generic.List<UnityEngine.Vector2>(mesh.uv);
    var outT = new System.Collections.Generic.List<int>(mesh.triangles);
    // ring k below the end: flat at the end (k 0) and at the bottom (k bands), slanted as the cane's in between
    UnityEngine.Vector3 Corner(int k, int j)
    {
        var drop = k * stripe - (k == 0 || k == bands ? 0f : rise[j] - stripe);
        return corners[j] + down * drop;
    }
    void Face(UnityEngine.Vector3[] q, UnityEngine.Vector2 uv)
    {
        var i = outV.Count;
        var mid = UnityEngine.Vector3.zero;
        foreach (var p in q) mid += p;
        mid /= q.Length;
        var normal = UnityEngine.Vector3.Cross(q[1] - q[0], q[2] - q[0]).normalized;
        var outward = Flat(mid - centre);
        var flip = q.Length == 4 ? UnityEngine.Vector3.Dot(normal, outward) < 0f : UnityEngine.Vector3.Dot(normal, down) < 0f;
        if (flip) normal = -normal;
        foreach (var p in q) { outV.Add(p); outN.Add(normal); outUv.Add(uv); }
        for (var t = 1; t + 1 < q.Length; t++)
            if (flip) outT.AddRange(new[] { i, i + t + 1, i + t }); else outT.AddRange(new[] { i, i + t, i + t + 1 });
    }
    var n = corners.Count;
    for (var k = 0; k < bands; k++)
    {
        var uv = k % 2 == 0 ? red : cream;
        for (var j = 0; j < n; j++)
            Face(new[] { Corner(k, j), Corner(k, (j + 1) % n), Corner(k + 1, (j + 1) % n), Corner(k + 1, j) }, uv);
    }
    var cap = new UnityEngine.Vector3[n];
    for (var j = 0; j < n; j++) cap[j] = Corner(bands, j);
    Face(cap, bands % 2 == 0 ? cream : red);
    var longer = new UnityEngine.Mesh { name = name };
    longer.SetVertices(outV); longer.SetNormals(outN); longer.SetUVs(0, outUv); longer.SetTriangles(outT, 0);
    longer.RecalculateBounds();
    var meshPath = Folder + "/" + name + " Mesh.asset";
    var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(meshPath);
    if (existing) { existing.Clear(); UnityEditor.EditorUtility.CopySerialized(longer, existing); UnityEngine.Object.DestroyImmediate(longer); return existing; }
    UnityEditor.AssetDatabase.CreateAsset(longer, meshPath);
    return longer;
}

string Replace(string name, string[] sources, string piece, bool along, float lengthFactor, int bodyBands = 0)
{
    var source = FirstOf(sources);
    if (source == null) return name + ": NO SOURCE (" + string.Join(", ", sources) + ")";
    var kit = KitPiece(piece);
    var filter = kit ? kit.GetComponentInChildren<UnityEngine.MeshFilter>() : null;
    if (!filter || !filter.sharedMesh) return name + ": NO KIT PIECE " + piece;
    var mesh = filter.sharedMesh;
    if (bodyBands > 0) mesh = Longer(name, mesh, bodyBands);
    var kitMaterial = kit.GetComponentInChildren<UnityEngine.MeshRenderer>().sharedMaterial;
    var material = Keep("Festive " + kitMaterial.name, kitMaterial);

    var path = Folder + "/" + name + ".prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(source);
    try
    {
        root.name = name;
        // the old weapon as drawn, in the root's space
        var old = RootVertices(root);
        if (old.Count == 0) return name + ": the source draws nothing";
        Box(old, out var smin, out var smax);
        var ssize = smax - smin;
        var so = Order(ssize);
        // the old weapon's tip: the end of its longest axis farther from the origin; its face: away from the origin
        var tipSign = System.Math.Abs(smax[so[0]]) >= System.Math.Abs(smin[so[0]]) ? 1f : -1f;
        var sCenter = (smin + smax) * 0.5f;
        var faceSign = sCenter[so[2]] >= 0f ? 1f : -1f;

        // the old visuals off: the root's mesh, its colliders, everything under it (a staff's glow)
        foreach (var c in root.GetComponents<UnityEngine.Collider>()) UnityEngine.Object.DestroyImmediate(c);
        var r0 = root.GetComponent<UnityEngine.MeshRenderer>(); if (r0) UnityEngine.Object.DestroyImmediate(r0);
        var f0 = root.GetComponent<UnityEngine.MeshFilter>(); if (f0) UnityEngine.Object.DestroyImmediate(f0);
        for (var i = root.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

        // the piece's own axes
        var pv = mesh.vertices;
        Box(pv, out var pmin, out var pmax);
        var psize = pmax - pmin;
        var po = Order(psize);
        UnityEngine.Quaternion turn;
        string how;
        if (along)
        {
            Ends(pv, po[0], po[1], out var wide, out var lean);
            // the wide end (the hook) to the tip, its lean along the old weapon's second axis
            turn = Onto(Axis(po[1], lean), Axis(po[0], wide), Axis(so[1]), Axis(so[0], tipSign));
            how = "hook to the tip";
        }
        else
        {
            // face to face: the piece's front is the side most of its vertices stand out on
            var mean = 0f;
            foreach (var p in pv) mean += p[po[2]];
            mean /= System.Math.Max(1, pv.Length);
            var front = mean >= (pmin[po[2]] + pmax[po[2]]) * 0.5f ? 1f : -1f;
            turn = Onto(Axis(po[1]), Axis(po[0]), Axis(so[1]), Axis(so[0]));
            if (UnityEngine.Vector3.Dot(turn * Axis(po[2], front), Axis(so[2], faceSign)) < 0f)
            {
                turn = Onto(Axis(po[1], -1f), Axis(po[0]), Axis(so[1]), Axis(so[0]));
                how = "face out (turned over)";
            }
            else how = "face out";
        }
        var scale = ssize[so[0]] * lengthFactor / psize[po[0]];
        var turned = new UnityEngine.Vector3[pv.Length];
        for (var i = 0; i < pv.Length; i++) turned[i] = turn * (pv[i] * scale);
        Box(turned, out var tmin, out var tmax);
        var delta = sCenter - (tmin + tmax) * 0.5f;
        if (along)
        {
            // the narrow end on the old grip end
            var axis = so[0];
            var grip = tipSign > 0f ? smin[axis] : smax[axis];
            var end = tipSign > 0f ? tmin[axis] : tmax[axis];
            delta[axis] = grip - end;
        }

        var model = new UnityEngine.GameObject("Model", typeof(UnityEngine.MeshFilter), typeof(UnityEngine.MeshRenderer));
        model.transform.SetParent(root.transform, false);
        model.transform.localPosition = delta;
        model.transform.localRotation = turn;
        model.transform.localScale = UnityEngine.Vector3.one * scale;
        model.GetComponent<UnityEngine.MeshFilter>().sharedMesh = mesh;
        model.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = material;
        var fit = RecordedFit(root, path);
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
        return name + ": from " + System.IO.Path.GetFileNameWithoutExtension(source) + " (" + F(ssize[so[0]]) + " long in its root's space), " + piece + " scaled " + F(scale) + ", " + how
            + (fit ? ", recorded fit put back" : "");
    }
    finally
    {
        UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    }
}

// ---- the holly bow: the weapon shader's colors --------------------------------------------------------------------------
string Holly()
{
    const string name = "Holly Bow";
    var source = FirstOf("Bows/Iron Bow.prefab", "Bows/Steel Bow.prefab", "Bows/Default Bow.prefab");
    if (source == null) return name + ": NO SOURCE";
    var path = Folder + "/" + name + ".prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(source);
    try
    {
        root.name = name;
        var renderer = root.GetComponentInChildren<UnityEngine.MeshRenderer>();
        if (!renderer || !renderer.sharedMaterial) return name + ": the source has no material";
        var material = Keep(name, renderer.sharedMaterial);
        string how;
        if (material.HasProperty("_BodyColor"))
        {
            // the weapon shader (Assets/Shaders/Weapon.shader): limbs holly green, the inner edge a lighter leaf
            // green, the edges and the grip berry red, a dim red glow where the weapon glows
            material.SetColor("_BodyColor", Hex("#1E5A2E"));
            material.SetColor("_InnerEdgeColor", Hex("#2E7A3E"));
            material.SetColor("_EdgeColor", Hex("#C8102E"));
            material.SetColor("_HandleColor", Hex("#8E0F22"));
            if (material.HasProperty("_Emission")) material.SetColor("_Emission", new UnityEngine.Color(0.35f, 0.04f, 0.05f, 0f));
            how = "weapon shader colors";
        }
        else
        {
            material.SetColor("_BaseColor", Hex("#2E6A3A"));
            how = "tinted green (no weapon shader on the source)";
        }
        UnityEditor.EditorUtility.SetDirty(material);
        foreach (var r in root.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) r.sharedMaterial = material;

        var sprig = HollySprig ? KitPiece("Holly_Plant") : null;
        var sprigFilter = sprig ? sprig.GetComponentInChildren<UnityEngine.MeshFilter>() : null;
        if (sprigFilter && sprigFilter.sharedMesh)
        {
            // at the grip (the bow's middle), on the side of it, about a fifth of the bow long, laid along the bow
            var old = RootVertices(root);
            Box(old, out var smin, out var smax);
            var ssize = smax - smin;
            var so = Order(ssize);
            var mesh = sprigFilter.sharedMesh;
            Box(mesh.vertices, out var pmin, out var pmax);
            var psize = pmax - pmin;
            var po = Order(psize);
            var turn = Onto(Axis(po[1]), Axis(po[0]), Axis(so[1]), Axis(so[0]));
            var scale = 0.2f * ssize[so[0]] / psize[po[0]];
            var center = (smin + smax) * 0.5f;
            var side = Axis(so[2], center[so[2]] >= 0f ? 1f : -1f) * (ssize[so[2]] * 0.5f + psize[po[2]] * scale * 0.3f);
            var go = new UnityEngine.GameObject("Holly Sprig", typeof(UnityEngine.MeshFilter), typeof(UnityEngine.MeshRenderer));
            go.transform.SetParent(root.transform, false);
            go.transform.localRotation = turn;
            go.transform.localScale = UnityEngine.Vector3.one * scale;
            go.transform.localPosition = center + side - turn * ((pmin + pmax) * 0.5f * scale);
            go.GetComponent<UnityEngine.MeshFilter>().sharedMesh = mesh;
            var kitMaterial = sprig.GetComponentInChildren<UnityEngine.MeshRenderer>().sharedMaterial;
            go.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = Keep("Festive " + kitMaterial.name, kitMaterial);
            how += ", holly sprig at the grip";
        }
        else if (HollySprig) how += ", NO Holly_Plant in the kit (no sprig)";
        var fit = RecordedFit(root, path);
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
        return name + ": from " + System.IO.Path.GetFileNameWithoutExtension(source) + ", " + how + (fit ? ", recorded fit put back" : "");
    }
    finally
    {
        UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    }
}

// ---- the icicle greatsword: the atlas corner through an ice ramp (as eclipse-swords.cs) ----------------------------------
string Icicle()
{
    const string name = "Icicle Greatsword";
    var source = FirstOf("Swords/Iron 2H Sword.prefab", "Swords/Steel 2H Sword.prefab", "Swords/2H Sword.prefab");
    if (source == null) return name + ": NO SOURCE";
    var sourcePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(source);
    var sourceRenderer = sourcePrefab.GetComponentInChildren<UnityEngine.MeshRenderer>();
    var sourceMaterial = sourceRenderer.sharedMaterial;
    var sourceMesh = sourceRenderer.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
    var albedo = (sourceMaterial.HasProperty("_BaseMap") ? sourceMaterial.GetTexture("_BaseMap") : null) ?? sourceMaterial.mainTexture;
    if (!albedo) return name + ": the source material has no texture";

    // the corner of the atlas the sword uses, with a few pixels to spare
    var uvs = sourceMesh.uv;
    float u0 = 1, v0 = 1, u1 = 0, v1 = 0;
    foreach (var uv in uvs) { u0 = UnityEngine.Mathf.Min(u0, uv.x); v0 = UnityEngine.Mathf.Min(v0, uv.y); u1 = UnityEngine.Mathf.Max(u1, uv.x); v1 = UnityEngine.Mathf.Max(v1, uv.y); }
    // UVs outside 0-1 (a tiled texture): the whole texture, the UVs left as they are
    var tiled = u0 < 0f || v0 < 0f || u1 > 1f || v1 > 1f;
    if (tiled) { u0 = 0; v0 = 0; u1 = 1; v1 = 1; }
    var tw = albedo.width; var th = albedo.height;
    var x0 = tiled ? 0 : UnityEngine.Mathf.Max(0, UnityEngine.Mathf.FloorToInt(u0 * tw) - 4);
    var y0 = tiled ? 0 : UnityEngine.Mathf.Max(0, UnityEngine.Mathf.FloorToInt(v0 * th) - 4);
    var x1 = tiled ? tw : UnityEngine.Mathf.Min(tw, UnityEngine.Mathf.CeilToInt(u1 * tw) + 4);
    var y1 = tiled ? th : UnityEngine.Mathf.Min(th, UnityEngine.Mathf.CeilToInt(v1 * th) + 4);
    var w = x1 - x0;
    var h = y1 - y0;
    var rt = UnityEngine.RenderTexture.GetTemporary(tw, th, 0, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB);
    UnityEngine.Graphics.Blit(albedo, rt);
    var was = UnityEngine.RenderTexture.active;
    UnityEngine.RenderTexture.active = rt;
    var copy = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.RGBA32, false);
    copy.ReadPixels(new UnityEngine.Rect(x0, y0, w, h), 0, 0);
    copy.Apply();
    UnityEngine.RenderTexture.active = was;
    UnityEngine.RenderTexture.ReleaseTemporary(rt);
    var px = copy.GetPixels32();
    // by brightness: a deep ice blue in the shadows of the hilt, pale blue, white on the blade
    for (var i = 0; i < px.Length; i++)
    {
        var p = px[i];
        var t = UnityEngine.Mathf.Clamp01(((0.299f * p.r + 0.587f * p.g + 0.114f * p.b) / 255f - 0.08f) / 0.7f);
        var c = t < 0.5f ? UnityEngine.Color.Lerp(Hex("#24507E"), Hex("#A9D8F5"), t * 2f) : UnityEngine.Color.Lerp(Hex("#A9D8F5"), Hex("#F4FBFF"), (t - 0.5f) * 2f);
        px[i] = new UnityEngine.Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), p.a);
    }
    copy.SetPixels32(px);
    copy.Apply();
    var texturePath = Folder + "/" + name + " Albedo.png";
    System.IO.File.WriteAllBytes(texturePath, UnityEngine.ImageConversion.EncodeToPNG(copy));
    UnityEngine.Object.DestroyImmediate(copy);
    UnityEditor.AssetDatabase.ImportAsset(texturePath, UnityEditor.ImportAssetOptions.ForceUpdate);
    var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texturePath);
    importer.sRGBTexture = true;
    importer.mipmapEnabled = true;
    importer.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
    importer.SaveAndReimport();
    var ice = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texturePath);

    // one mesh with its UVs moved onto the cut
    var meshPath = Folder + "/" + name + " Mesh.asset";
    UnityEditor.AssetDatabase.DeleteAsset(meshPath);
    var mesh = UnityEngine.Object.Instantiate(sourceMesh);
    mesh.name = name;
    if (!tiled)
    {
        var moved = new UnityEngine.Vector2[uvs.Length];
        for (var i = 0; i < uvs.Length; i++) moved[i] = new UnityEngine.Vector2((uvs[i].x * tw - x0) / w, (uvs[i].y * th - y0) / h);
        mesh.uv = moved;
    }
    UnityEditor.AssetDatabase.CreateAsset(mesh, meshPath);

    // the material: the ice for color and, faint, for glow (the game's Lit graph adds its emission map times its color)
    var material = Keep(name, sourceMaterial);
    foreach (var p in new[] { "_BaseMap", "_MainTex", "_EmissionMap" }) if (material.HasProperty(p)) material.SetTexture(p, ice);
    foreach (var p in new[] { "_BumpMap", "_Normal_Map" }) if (material.HasProperty(p)) material.SetTexture(p, null);
    material.DisableKeyword("_NORMALMAP");
    if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", UnityEngine.Color.white);
    if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", Hex("#8CC8FF") * 0.3f);
    material.EnableKeyword("_EMISSION");
    if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.85f);
    if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0.15f);
    UnityEditor.EditorUtility.SetDirty(material);

    var path = Folder + "/" + name + ".prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(source);
    try
    {
        root.name = name;
        foreach (var f in root.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) if (f.sharedMesh == sourceMesh) f.sharedMesh = mesh;
        foreach (var r in root.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) r.sharedMaterial = material;
        var fit = RecordedFit(root, path);
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
        return name + ": from " + System.IO.Path.GetFileNameWithoutExtension(source) + ", " + (tiled ? "whole texture " : "atlas cut ") + w + "x" + h + " at " + x0 + "," + y0 + (fit ? ", recorded fit put back" : "");
    }
    finally
    {
        UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    }
}

// Temp/festive-weapons.job may hold "only=<look name>" to remake just that one
string only = null;
var jobPath = System.IO.Path.Combine(project, "Temp", "festive-weapons.job");
if (System.IO.File.Exists(jobPath))
    foreach (var raw in System.IO.File.ReadAllLines(jobPath))
        if (raw.Trim().StartsWith("only=")) only = raw.Trim().Substring(5).Trim();
foreach (var (look, make) in new (string, System.Func<string>)[]
{
    ("Candy Cane", () => Replace("Candy Cane", new[] { "Swords/Iron Sword.prefab", "Swords/Steel Sword.prefab", "Swords/1H Sword.prefab" }, "Candy_Cane", true, 1f)),
    // the cane with 16 more stripes under it: a staff's long thin body under a hook of a normal size
    ("Candy Cane Staff", () => Replace("Candy Cane Staff", new[] { "Staffs/Iron Staff.prefab", "Staffs/Steel Staff.prefab", "Staffs/Bronze Staff.prefab" }, "Candy_Cane", true, 1f, bodyBands: 16)),
    ("Wreath Shield", () => Replace("Wreath Shield", new[] { "Shields/Iron Shield.prefab", "Shields/Steel Shield.prefab" }, "Wreath_Wall", false, 1f)),
    ("Holly Bow", Holly),
    ("Icicle Greatsword", Icicle),
})
{
    if (only != null && !string.Equals(only, look, System.StringComparison.OrdinalIgnoreCase)) continue;
    try { log.Append(make() + "\n"); }
    catch (System.Exception e) { log.Append("FAILED: " + e.Message + "\n"); }
}
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
