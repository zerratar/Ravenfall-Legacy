// Builds Assets/Scenes/Tower/Tower_Bellowsend.unity: Bellowsend, the tower's fifth town (floor 5, the Emberforge Deeps;
// reached by beating part 40; concept docs/mockups/tower/band5/town-a-great-forge.jpg, with the brass and the banners of
// town-b-lava-street.jpg). A warm dwarven forge town in one round cavern: the great forge with its bellows at the back,
// a square in front of it inside a moat of lava crossed by four small bridges, the Molten Mug inn with its lava-vent
// bread oven in the west, Dagny's workshop of half-built brass sentries in the east, a pond with a great wheel, a grove
// of giant mushrooms the dwarves cut for timber, and four people (IslandNpc): Forgemaster Borin, Dagny Cogsworth, young
// Nugget with his pet rock, and Magda Kettleblack of the inn. Stroll spots, a work place for every skill
// (TowerTown.Work), a resting place in the inn's yard (!tower rest), the camera's way in (TowerCutscene), its own navmesh.
// Flat ground: the walkable floor is a slab, cut by the lava and the cavern's wall and blocked by boxes under the props,
// as Lingerwick's. At (3000, 0, -6000), beside whatever floor is loaded (Lingerwick 2400).
// Run with MainWorld active and the editor not playing. Writes %TEMP%/tower-bellowsend-build.txt.
var tmp = System.IO.Path.GetTempPath();
var log = new System.Text.StringBuilder();
try {
var origin = new UnityEngine.Vector3(3000f, 0f, -6000f);
var folder = "Assets/Scenes/Tower";
var dataFolder = folder + "/Tower_Bellowsend";
if (!UnityEditor.AssetDatabase.IsValidFolder(dataFolder)) UnityEditor.AssetDatabase.CreateFolder(folder, "Tower_Bellowsend");

var main = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive);
var root = new UnityEngine.GameObject("Tower Town - Bellowsend");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
root.transform.position = origin;
var town = root.AddComponent<TowerTown>();
town.Key = "bellowsend";
town.Radius = 80f;
// firelit from the lava and the forge: warm all round, bright enough that a wall turned from the light is not black
town.SkyAmbient = new UnityEngine.Color(0.62f, 0.40f, 0.28f);
town.EquatorAmbient = new UnityEngine.Color(0.66f, 0.46f, 0.33f);
town.GroundAmbient = new UnityEngine.Color(0.46f, 0.22f, 0.11f);
town.FogColor = new UnityEngine.Color(0.17f, 0.075f, 0.05f);
town.FogDensity = 0.006f;
town.SunColor = new UnityEngine.Color(1f, 0.74f, 0.48f);
town.SunIntensity = 1.0f;
town.SunAngles = new UnityEngine.Vector3(58f, 165f, 0f);
town.Fireflies = 6f;

var DR = "Assets/PolygonDungeonRealms/Prefabs/";
var DRE = DR + "Environments/SM_Env_";
var DRP = DR + "Props/SM_Prop_";
var FV = "Assets/Synty/PolygonFantasyVillage/Prefabs/";
var FK = "Assets/PolygonFantasyKingdom/Prefabs/";
var PD = "Assets/PolygonDungeon/Prefabs/Environments/";
var DFX = "Assets/Synty/PolygonDarkFortress/Prefabs/FX/";
var placed = 0;
var rng = new System.Random(41);
float R() => (float)rng.NextDouble();
T Pick<T>(params T[] of) => of[rng.Next(of.Length)];
UnityEngine.Vector3 V(float x, float z) => new UnityEngine.Vector3(x, 0f, z);
UnityEngine.Transform Group(string name) { var g = new UnityEngine.GameObject(name).transform; g.SetParent(root.transform, false); return g; }
float Facing(UnityEngine.Vector3 from, UnityEngine.Vector3 to) => UnityEngine.Mathf.Atan2(to.x - from.x, to.z - from.z) * UnityEngine.Mathf.Rad2Deg;
UnityEngine.Vector3 Polar(float deg, float r) => UnityEngine.Quaternion.Euler(0f, deg, 0f) * UnityEngine.Vector3.forward * r;
UnityEngine.Bounds BoundsOf(UnityEngine.GameObject go)
{
    var rs = go.GetComponentsInChildren<UnityEngine.Renderer>().Where(r => !(r is UnityEngine.ParticleSystemRenderer)).ToArray();
    if (rs.Length == 0) return new UnityEngine.Bounds(go.transform.position, UnityEngine.Vector3.zero);
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
}
// a prefab with its footprint's middle at a place, its foot on the ground (or lifted), turned by yaw
UnityEngine.GameObject Put(string path, UnityEngine.Vector3 local, float yaw, float scale, UnityEngine.Transform parent, float lift = 0f)
{
    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
    if (!prefab) { log.AppendLine("missing " + path); return null; }
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
    go.transform.SetParent(parent, true);
    go.transform.localScale = prefab.transform.localScale * scale;
    go.transform.rotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f) * prefab.transform.localRotation;
    go.transform.position = origin + local;
    var b = BoundsOf(go);
    go.transform.position += new UnityEngine.Vector3(origin.x + local.x - b.center.x, origin.y + lift - b.min.y, origin.z + local.z - b.center.z);
    placed++;
    return go;
}

var ground = Group("Ground");
var wallsRoot = Group("Cavern");
var buildings = Group("Buildings");
var props = Group("Props");
var lights = Group("Lights");
var fx = Group("Fx"); fx.gameObject.AddComponent<TowerFx>();
var nav = Group("Walkable");
var people = Group("People");

// ---- materials ----
var tinted = new System.Collections.Generic.Dictionary<string, UnityEngine.Material>();
UnityEngine.Material Tint(UnityEngine.Material m0, UnityEngine.Color tint, string tag)
{
    if (!m0) return m0;
    var k = m0.name + tag;
    if (tinted.TryGetValue(k, out var dm)) return dm;
    var path = dataFolder + "/" + m0.name.Replace(" ", "_") + "_" + tag + ".mat";
    dm = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (!dm) { dm = new UnityEngine.Material(m0); UnityEditor.AssetDatabase.CreateAsset(dm, path); } else dm.CopyPropertiesFromMaterial(m0);
    var col = dm.HasProperty("_BaseColor") ? dm.GetColor("_BaseColor") : dm.color;
    col = new UnityEngine.Color(col.r * tint.r, col.g * tint.g, col.b * tint.b, col.a);
    if (dm.HasProperty("_BaseColor")) dm.SetColor("_BaseColor", col);
    if (dm.HasProperty("_Color")) dm.SetColor("_Color", col);
    UnityEditor.EditorUtility.SetDirty(dm);
    tinted[k] = dm; return dm;
}
UnityEngine.GameObject TintAll(UnityEngine.GameObject go, UnityEngine.Color tint, string tag)
{
    if (!go) return go;
    foreach (var r in go.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) { var ms = r.sharedMaterials; for (var i = 0; i < ms.Length; i++) ms[i] = Tint(ms[i], tint, tag); r.sharedMaterials = ms; }
    foreach (var r in go.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) { var ms = r.sharedMaterials; for (var i = 0; i < ms.Length; i++) ms[i] = Tint(ms[i], tint, tag); r.sharedMaterials = ms; }
    return go;
}
UnityEngine.Material Own(string name, UnityEngine.Color color, UnityEngine.Color glow, float smooth)
{
    var path = dataFolder + "/" + name + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (!m) { m = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", smooth);
    if (glow.maxColorComponent > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow); m.globalIlluminationFlags = UnityEngine.MaterialGlobalIlluminationFlags.None; }
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
}
var fire = new UnityEngine.Color(1f, 0.58f, 0.24f);
var warm = new UnityEngine.Color(1f, 0.76f, 0.46f);
var cool = new UnityEngine.Color(0.45f, 0.80f, 1f);
var basalt = new UnityEngine.Color(0.60f, 0.50f, 0.47f);
var brass = new UnityEngine.Color(1.35f, 1.0f, 0.42f);
var bannerRed = new UnityEngine.Color(1.5f, 0.42f, 0.30f);
var houseStone = new UnityEngine.Color(0.98f, 0.84f, 0.70f);

// the lava: the forge places' own (dark plates, bright cracks), made here so the town needs nothing of theirs
UnityEngine.Material lavaMat;
{
    var texPath = dataFolder + "/Lava.png";
    var n = 256; var cells = 7;
    var px = new UnityEngine.Color[n * n];
    var crng = new System.Random(11);
    var pts = new UnityEngine.Vector2[cells * cells];
    for (var i = 0; i < pts.Length; i++) pts[i] = new UnityEngine.Vector2((float)crng.NextDouble(), (float)crng.NextDouble());
    float Smooth(float t) { t = UnityEngine.Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    for (var y = 0; y < n; y++)
        for (var x = 0; x < n; x++)
        {
            var u = x / (float)n * cells; var v = y / (float)n * cells;
            float f1 = 9f, f2 = 9f;
            var cx = UnityEngine.Mathf.FloorToInt(u); var cy = UnityEngine.Mathf.FloorToInt(v);
            for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                {
                    var gx = cx + dx; var gy = cy + dy;
                    var c = pts[((gy % cells + cells) % cells) * cells + ((gx % cells + cells) % cells)];
                    var d = new UnityEngine.Vector2(gx + c.x - u, gy + c.y - v).magnitude;
                    if (d < f1) { f2 = f1; f1 = d; } else if (d < f2) f2 = d;
                }
            var crack = 1f - Smooth((f2 - f1) / 0.22f);
            var heat = UnityEngine.Mathf.PerlinNoise(x / (float)n * 5f + 3f, y / (float)n * 5f + 9f);
            var plate = UnityEngine.Color.Lerp(new UnityEngine.Color(0.45f, 0.08f, 0.02f), new UnityEngine.Color(0.98f, 0.36f, 0.05f), Smooth((heat - 0.25f) * 1.8f));
            px[y * n + x] = UnityEngine.Color.Lerp(plate, new UnityEngine.Color(1f, 0.80f, 0.28f), crack);
        }
    var tex = new UnityEngine.Texture2D(n, n, UnityEngine.TextureFormat.RGB24, false);
    tex.SetPixels(px); tex.Apply();
    System.IO.File.WriteAllBytes(texPath, UnityEngine.ImageConversion.EncodeToPNG(tex));
    UnityEngine.Object.DestroyImmediate(tex);
    UnityEditor.AssetDatabase.ImportAsset(texPath);
    var lavaTex = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texPath);
    lavaMat = Own("Lava", new UnityEngine.Color(0.55f, 0.55f, 0.55f), new UnityEngine.Color(1.2f, 1.0f, 0.9f), 0.15f);
    lavaMat.SetTexture("_BaseMap", lavaTex); lavaMat.SetTexture("_EmissionMap", lavaTex);
    UnityEditor.EditorUtility.SetDirty(lavaMat);
}
var waterMat = Own("Water", new UnityEngine.Color(0.10f, 0.30f, 0.36f), new UnityEngine.Color(0.02f, 0.10f, 0.13f), 0.9f);

// ---- what stands where: the walkable slab is blocked by boxes, and nothing is put into something else ----
var taken = new System.Collections.Generic.List<(UnityEngine.Vector3 at, float r)>();
void BlockBox(UnityEngine.Vector3 at, float w, float d, float yaw, float h = 2f)
{
    var c = new UnityEngine.GameObject("Blocker"); c.transform.SetParent(nav, false);
    c.transform.localPosition = at + UnityEngine.Vector3.up * h / 2f; c.transform.localRotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
    c.AddComponent<UnityEngine.BoxCollider>().size = new UnityEngine.Vector3(w, h, d);
}
void Block(UnityEngine.Vector3 at, float w, float d, float yaw, float h = 2f)
{
    BlockBox(at, w, d, yaw, h);
    taken.Add((at, UnityEngine.Mathf.Max(w, d) * 0.55f + 0.6f));
}
bool Free(UnityEngine.Vector3 at, float r) => !taken.Any(t => (t.at - at).magnitude < t.r + r);
UnityEngine.GameObject Prop(string path, UnityEngine.Vector3 at, float yaw, float scale, float blockW = 0f, float blockD = 0f, float lift = 0f)
{
    var go = Put(path, at, yaw, scale, props, lift);
    if (go && blockW > 0f) Block(at, blockW, blockD > 0f ? blockD : blockW, yaw);
    else if (go) taken.Add((at, 0.5f));
    return go;
}
var lightCount = 0;
void Lamp(UnityEngine.Vector3 local, UnityEngine.Color color, float range, float intensity, bool always = true)
{
    var l = new UnityEngine.GameObject("Light"); l.transform.SetParent(always ? lights : fx, false); l.transform.localPosition = local;
    var pl = l.AddComponent<UnityEngine.Light>(); pl.type = UnityEngine.LightType.Point; pl.color = color; pl.range = range; pl.intensity = intensity; pl.shadows = UnityEngine.LightShadows.None;
    lightCount++;
}
void Fire(UnityEngine.Vector3 at, float height, float scale, float range, float intensity, bool always = true)
{
    Put(DFX + "FX_Fire_01.prefab", at, 0f, scale, fx, height);
    Lamp(at + UnityEngine.Vector3.up * (height + 0.8f), fire, range, intensity, always);
}

// ---- the lava moat round the square, and where it is crossed ----
const float RW = 37f;                 // the cavern's floor: a disc this wide
const float CH = 2.4f;                // a channel's width
const float MX = 19f, MN = 6f, MS = -16f;   // the moat: arms at x = +-MX from z = MS to MN, joined along z = MN
var bridges = new[] { V(-10.5f, MN), V(10.5f, MN), V(-MX, -5f), V(MX, -5f) };
bool OnBridge(UnityEngine.Vector3 p) => bridges.Any(b => (b - p).magnitude < 2.6f);
// how far a point is from the nearest channel's middle line
float ToLava(UnityEngine.Vector3 p)
{
    float Seg(float ax, float az, float bx, float bz)
    {
        var a = new UnityEngine.Vector2(ax, az); var b = new UnityEngine.Vector2(bx, bz); var q = new UnityEngine.Vector2(p.x, p.z);
        var t = UnityEngine.Mathf.Clamp01(UnityEngine.Vector2.Dot(q - a, b - a) / (b - a).sqrMagnitude);
        return (q - (a + (b - a) * t)).magnitude;
    }
    return UnityEngine.Mathf.Min(UnityEngine.Mathf.Min(Seg(-MX, MN, MX, MN), Seg(-MX, MS, -MX, MN)), UnityEngine.Mathf.Min(Seg(MX, MS, MX, MN), Seg(0f, MN, 0f, 14f)));
}
bool InSquare(UnityEngine.Vector3 p) => UnityEngine.Mathf.Abs(p.x) < MX - 1.2f && p.z < MN - 1.2f && p.z > MS - 6f;

// ---- the ground: the dwarves' own floor over the whole cavern, lighter in the square and on the ways, darker in the yards ----
var stoneLight = new UnityEngine.Color(0.80f, 0.64f, 0.54f);
for (var x = -42.5f; x <= 42.5f; x += 5f)
    for (var z = -42.5f; z <= 42.5f; z += 5f)
    {
        var c = V(x, z);
        if (c.magnitude > RW + 5.5f) continue;
        var way = InSquare(c) || UnityEngine.Mathf.Abs(c.x) < 5f || (c.z < MS - 4f && c.z > MS - 14f && UnityEngine.Mathf.Abs(c.x) < 24f);
        var shade = way ? 0 : 1 + rng.Next(3);
        var tile = Put(DRE + "Dwarf_Floor_" + (1 + rng.Next(29)).ToString("00") + ".prefab", c, 90f * rng.Next(4), 1f, ground);
        TintAll(tile, shade == 0 ? stoneLight : new UnityEngine.Color(0.70f - shade * 0.07f, 0.60f - shade * 0.06f, 0.55f - shade * 0.055f), "Floor" + shade);
        if (tile) { var b = BoundsOf(tile); tile.transform.position += UnityEngine.Vector3.up * (origin.y - b.max.y); }
    }
{
    var slab = new UnityEngine.GameObject("Ground Slab"); slab.transform.SetParent(nav, false);
    slab.transform.localPosition = new UnityEngine.Vector3(0f, -0.25f, 0f);
    slab.AddComponent<UnityEngine.BoxCollider>().size = new UnityEngine.Vector3(90f, 0.5f, 90f);
    // the dark under and round it
    var voidPlane = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane);
    voidPlane.name = "Void"; UnityEngine.Object.DestroyImmediate(voidPlane.GetComponent<UnityEngine.Collider>());
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(voidPlane, scene);
    voidPlane.transform.SetParent(root.transform, false); voidPlane.transform.localPosition = new UnityEngine.Vector3(0f, -0.4f, 0f); voidPlane.transform.localScale = new UnityEngine.Vector3(60f, 1f, 60f);
    var vm = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(dataFolder + "/Void.mat");
    if (!vm) { vm = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Unlit")); UnityEditor.AssetDatabase.CreateAsset(vm, dataFolder + "/Void.mat"); }
    vm.SetColor("_BaseColor", new UnityEngine.Color(0.07f, 0.03f, 0.022f)); UnityEditor.EditorUtility.SetDirty(vm);
    voidPlane.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = vm; voidPlane.GetComponent<UnityEngine.MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
}

// ---- the lava: a glowing strip in each channel, a heavy stone beam down each side, light along it ----
void Strip(UnityEngine.Vector3 a, UnityEngine.Vector3 b)
{
    var mid = (a + b) * 0.5f; var len = (b - a).magnitude; var alongX = UnityEngine.Mathf.Abs(b.x - a.x) > UnityEngine.Mathf.Abs(b.z - a.z);
    var s = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane);
    s.name = "Lava"; UnityEngine.Object.DestroyImmediate(s.GetComponent<UnityEngine.Collider>());
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(s, scene);
    s.transform.SetParent(ground, false); s.transform.localPosition = mid + UnityEngine.Vector3.up * 0.035f;
    s.transform.localScale = alongX ? new UnityEngine.Vector3((len + CH) / 10f, 1f, CH / 10f) : new UnityEngine.Vector3(CH / 10f, 1f, (len + CH) / 10f);
    var mr = s.GetComponent<UnityEngine.MeshRenderer>();
    var m = new UnityEngine.Material(lavaMat); m.name = "Lava " + (alongX ? "X" : "Z") + UnityEngine.Mathf.RoundToInt(len);
    m.SetTextureScale("_BaseMap", alongX ? new UnityEngine.Vector2((len + CH) / 6f, CH / 6f) : new UnityEngine.Vector2(CH / 6f, (len + CH) / 6f));
    var stripPath = dataFolder + "/" + m.name.Replace(" ", "_") + "_" + UnityEngine.Mathf.RoundToInt(mid.x + 100) + "_" + UnityEngine.Mathf.RoundToInt(mid.z + 100) + ".mat";
    UnityEditor.AssetDatabase.DeleteAsset(stripPath);
    UnityEditor.AssetDatabase.CreateAsset(m, stripPath);
    mr.sharedMaterial = m; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
    // not walkable but at its bridges; the beams along its edges
    var dir = (b - a).normalized; var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, dir);
    for (var t = 0f; t < len; t += 1.2f)
    {
        var p = a + dir * (t + 0.6f);
        if (OnBridge(p)) continue;
        BlockBox(p, alongX ? 1.25f : CH + 0.5f, alongX ? CH + 0.5f : 1.25f, 0f, 1.2f);
    }
    // half-length pieces, so they end clean at a bridge's sides
    for (var t = 0f; t + 2.4f <= len + 0.1f; t += 2.5f)
        foreach (var sgn in new[] { -1f, 1f })
        {
            var on = a + dir * (t + 1.25f);
            if (bridges.Any(bg => (bg - on).magnitude < 3.3f)) continue;
            var p = on + side * sgn * (CH * 0.5f + 0.28f);
            var beam = Put(DRE + "Dwarf_Wall_Trim_0" + Pick(1, 2, 3) + ".prefab", p, alongX ? 0f : 90f, 1f, ground, -0.42f);
            if (!beam) continue;
            beam.transform.localScale = new UnityEngine.Vector3(beam.transform.localScale.x * 0.5f, beam.transform.localScale.y, beam.transform.localScale.z * 1.3f);
            var bb = BoundsOf(beam); beam.transform.position += new UnityEngine.Vector3(origin.x + p.x - bb.center.x, origin.y - 0.42f - bb.min.y, origin.z + p.z - bb.center.z);
            TintAll(beam, basalt, "Basalt");
        }
    for (var t = 3f; t < len; t += 9f) Lamp(a + dir * t + UnityEngine.Vector3.up * 1.1f, fire, 9f, 1.9f, ((int)(t / 9f)) % 2 == 0);
    taken.Add((mid, 0f));
}
Strip(V(-MX, MN), V(MX, MN));
Strip(V(-MX, MS), V(-MX, MN));
Strip(V(MX, MS), V(MX, MN));
Strip(V(0f, MN), V(0f, 13.4f));
// where an arm ends the lava goes under a grate
foreach (var sx in new[] { -MX, MX })
{
    Put(DRE + "Dwarf_Grate_Floor_01.prefab", V(sx, MS - 1.0f), 0f, 1.15f, ground, -0.25f);
    BlockBox(V(sx, MS - 1.0f), 3.2f, 2.8f, 0f, 1f);
}
// the bridges: a slab of the floor's own stone over the channel, a low balustrade at each side
foreach (var b in bridges)
{
    var alongX = UnityEngine.Mathf.Abs(b.z - MN) < 0.1f;    // the channel it crosses runs along x
    var deck = Put(DRE + "Dwarf_Floor_" + Pick("05", "11", "17") + ".prefab", b, 0f, 1f, ground);
    if (deck)
    {
        deck.transform.localScale = alongX ? new UnityEngine.Vector3(0.84f, 0.4f, 0.72f) : new UnityEngine.Vector3(0.72f, 0.4f, 0.84f);
        var bb = BoundsOf(deck); deck.transform.position += new UnityEngine.Vector3(origin.x + b.x - bb.center.x, origin.y + 0.05f - bb.min.y, origin.z + b.z - bb.center.z);
        TintAll(deck, stoneLight, "Floor0");
    }
    foreach (var sgn in new[] { -1f, 1f })
    {
        var at = b + (alongX ? V(sgn * 2.25f, 0f) : V(0f, sgn * 2.25f));
        var rail = Put(DRE + "Dwarf_Balustrade_0" + Pick(1, 2) + ".prefab", at, alongX ? 90f : 0f, 1.25f, props);
        BlockBox(at, alongX ? 0.4f : 3.4f, alongX ? 3.4f : 0.4f, 0f, 1f);
    }
    taken.Add((b, 3f));
}

// ---- the cavern: rock all round, leaning in, and what is past the floor's edge is not walkable ----
{
    var rock = new UnityEngine.Color(0.78f, 0.55f, 0.44f);
    for (var k = 0; k < 24; k++)
    {
        var a = k * 15f + (R() - 0.5f) * 6f;
        var rr = RW + 8.5f + R() * 4f;
        var cliff = Put(DRE + "Rock_Cliff_0" + (1 + k % 3) + ".prefab", Polar(a, rr), a + 180f + (R() - 0.5f) * 30f, 1.25f + R() * 0.35f, wallsRoot, -3f);
        TintAll(cliff, rock, "Rock");
    }
    // a second, higher ring behind: the cavern goes up into the dark
    for (var k = 0; k < 14; k++)
    {
        var a = k * 25.7f + 9f;
        var cliff = Put(DRE + "Rock_Cliff_0" + (1 + (k + 1) % 3) + ".prefab", Polar(a, RW + 24f + R() * 6f), a + 180f, 1.9f + R() * 0.4f, wallsRoot, 4f);
        TintAll(cliff, new UnityEngine.Color(0.5f, 0.33f, 0.27f), "RockFar");
    }
    for (var k = 0; k < 36; k++)
    {
        var a = k * 10f;
        BlockBox(Polar(a, RW + 2.2f), 7.2f, 4f, a, 3f);
    }
    // boulders and fallen rock at the wall's foot
    for (var k = 0; k < 40; k++)
    {
        var a = R() * 360f; var at = Polar(a, RW - 0.5f + R() * 2.5f);
        Put(DRE + Pick("Rock_Medium_01", "Rock_Medium_02", "Rock_Medium_03", "Rock_Round_01", "Rock_Round_02") + ".prefab", at, R() * 360f, 0.7f + R() * 0.7f, wallsRoot, -0.3f);
    }
}

// ---- the great forge at the back of the cavern, its bellows, and the feed of lava out of its mouth ----
var forgeAt = V(0f, 22.5f);
{
    var forge = Put(DRE + "Dwarf_Forge_Smelter_01.prefab", forgeAt, 180f, 1.05f, buildings);
    TintAll(forge, houseStone, "House");
    Block(forgeAt, 17.4f, 17.4f, 0f, 4f);
    if (forge) log.AppendLine("forge " + BoundsOf(forge).size.ToString("F1"));
    Fire(V(0f, 13.6f), 0.6f, 1.6f, 20f, 4.2f);
    Lamp(V(0f, 12f) + UnityEngine.Vector3.up * 5f, fire, 26f, 3.4f);
    Lamp(forgeAt + UnityEngine.Vector3.up * 21f, fire, 30f, 3f, false);
    // the bellows, east of it, blowing into its side; a brass pipe-work of cogs on the tower's flank
    var bellows = Put(FK + "Props/SM_Prop_Bellows_01.prefab", V(12.6f, 19.5f), 270f, 2.3f, buildings);
    Block(V(12.6f, 19.5f), 9.4f, 5f, 0f, 3f);
    for (var i = 0; i < 5; i++)
    {
        var cog = Put(DRP + "Dwarf_Cog_Large_0" + (1 + i) + ".prefab", V(-9.3f, 17f + i * 2.6f), 0f, 1.5f + (i % 2) * 0.5f, buildings, 2.2f + (i % 3) * 1.7f);
        if (cog) { cog.transform.rotation = UnityEngine.Quaternion.Euler(0f, 0f, 90f); TintAll(cog, brass, "Brass"); }
    }
    foreach (var (x, z) in new[] { (-9.6f, 15f), (-9.6f, 29f), (9.6f, 28.5f) }) TintAll(Put(DRP + "Dwarf_Cog_Shaft_01.prefab", V(x, z), 0f, 1f, buildings), brass, "Brass");
    // red banners down its front
    foreach (var x in new[] { -5.2f, 5.2f }) TintAll(Put(DRP + "Banner_0" + Pick(1, 3) + ".prefab", V(x, 13.75f), 0f, 0.7f, buildings, 4.5f), bannerRed, "Banner");
}

// ---- the Molten Mug in the west, Dagny's workshop in the east, a store by the way in ----
UnityEngine.GameObject House(string path, UnityEngine.Vector3 at, float yaw, float scale, float lift = 0f)
{
    var go = Put(path, at, yaw, scale, buildings, lift);
    if (!go) return null;
    TintAll(go, houseStone, "House");
    var b = BoundsOf(go);
    Block(at, b.size.x + 0.5f, b.size.z + 0.5f, 0f, 3f);
    log.AppendLine(System.IO.Path.GetFileNameWithoutExtension(path) + " " + b.size.ToString("F1") + " at " + at);
    return go;
}
var innAt = V(-30.5f, -3f);
{
    House(DR + "Buildings/SM_Bld_Dwarf_Building_01.prefab", innAt, 90f, 0.62f);
    // the sign of the mug over its door, the door's lanterns, kegs along its front
    var signAt = V(-24.9f, -3f);
    var mug = Put(FV + "Props/SM_Prop_Food_Beer_Mug_01.prefab", signAt + V(0.5f, 0f), 90f, 12f, buildings, 4.9f);
    Lamp(signAt + V(1.5f, 0f) + UnityEngine.Vector3.up * 3f, warm, 12f, 2.6f);
    foreach (var z in new[] { -8.2f, 2.2f }) { Prop(FK + "Props/SM_Prop_Barrel_Stack_0" + Pick(1, 2) + ".prefab", V(-24.6f, z), 90f, 0.9f, 1.1f, 3.2f); }
    foreach (var z in new[] { -5.6f, -0.4f }) { Prop(FK + "Props/SM_Prop_Street_Lamp_01.prefab", V(-23.9f, z), 90f, 1.15f, 0.5f); Lamp(V(-23.6f, z) + UnityEngine.Vector3.up * 3f, warm, 8f, 1.8f, false); }
    // tables out in front for those who drink standing up (dwarves do not sit to drink)
    foreach (var (x, z) in new[] { (-22.6f, -11.2f), (-22.4f, 3.6f) })
    {
        Prop(DRP + "Dwarf_Table_Small_01.prefab", V(x, z), R() * 360f, 1.2f, 1.6f);
        Put(FV + "Props/SM_Prop_Food_Beer_Mug_0" + Pick(1, 2) + ".prefab", V(x + 0.2f, z), R() * 360f, 1.4f, props, 0.72f);
    }
}
var shopAt = V(30.5f, -4f);
{
    House(DR + "Buildings/SM_Bld_Dwarf_Building_03.prefab", shopAt, 270f, 1.15f);
    Lamp(V(25.4f, -4f) + UnityEngine.Vector3.up * 3f, warm, 12f, 2.6f);
    // the half-built sentries in front of it: brass, standing as they were left
    var golem = "Assets/PolygonFantasyRivals/Prefabs/Characters/Character_BR_MechanicalGolem_01.prefab";
    var idle = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.RuntimeAnimatorController>("Assets/Animations/Barkeep.controller");
    foreach (var (x, z, yaw, sc) in new[] { (24.4f, -9.6f, 262f, 0.56f), (24.6f, 1.8f, 280f, 0.5f), (27.2f, 4.8f, 235f, 0.44f) })
    {
        var g = Put(golem, V(x, z), yaw, sc, buildings);
        if (!g) continue;
        TintAll(g, brass, "Brass");
        foreach (var a in g.GetComponentsInChildren<UnityEngine.Animator>(true)) { a.runtimeAnimatorController = idle; a.applyRootMotion = false; a.speed = 0f; }
        foreach (var c in g.GetComponentsInChildren<UnityEngine.Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        Block(V(x, z), 1.6f, 1.6f, 0f);
    }
    Prop(DRP + "Dwarf_Cog_Box_01.prefab", V(22.8f, 6.6f), 20f, 0.8f, 2f, 0f, 0.6f);
    for (var i = 0; i < 6; i++) TintAll(Prop(DRP + "Dwarf_Cog_Pile_0" + (1 + i % 5) + ".prefab", V(23.4f + R() * 4.5f, -1.5f + (R() - 0.5f) * 12f), R() * 360f, 1.1f), brass, "Brass");
    TintAll(Prop(DRP + "Dwarf_Crane_01.prefab", V(31.5f, 8.6f), 200f, 0.5f, 2.6f, 2.6f, 1f), basalt, "Basalt");
}

// ---- the square: the rune stone in its middle, stalls, lamps on posts, the ore carts' rail from the mine to the forge ----
var mid = V(0f, -6f);
{
    var stone = Put(DRE + "Dwarf_Obelisk_02.prefab", mid, 0f, 1.25f, props);
    Block(mid, 3.2f, 3.2f, 0f);
    Lamp(mid + UnityEngine.Vector3.up * 3.2f, cool, 12f, 2.6f);
    Put(DRE + "Dwarf_Floor_Round_01.prefab", mid, 0f, 1.5f, ground, 0.03f);
    foreach (var (x, z, n) in new[] { (-12.2f, -11.5f, "01"), (12.2f, -11.5f, "03"), (-12.6f, 0.4f, "05"), (12.6f, 0.4f, "07") })
    {
        var at = V(x, z);
        Prop(FK + "Props/SM_Prop_Market_Stall_" + n + ".prefab", at, Facing(at, mid), 1f, 4.2f, 3.2f);
        Lamp(at + UnityEngine.Vector3.up * 2.7f, warm, 8f, 1.8f, false);
        var side = UnityEngine.Quaternion.Euler(0f, Facing(at, mid) + 90f, 0f) * UnityEngine.Vector3.forward;
        Prop(FK + "Props/SM_Prop_Crate_Wood_01.prefab", at + side * 3f, R() * 360f, 1f, 1.1f);
        Prop(FK + "Props/SM_Prop_Barrel_01.prefab", at - side * 3f, R() * 360f, 1.1f, 0.9f);
    }
    foreach (var (x, z) in new[] { (-6f, -15.5f), (6f, -15.5f), (-16.4f, -9.2f), (16.4f, -9.2f), (-6f, 3.6f), (6f, 3.6f), (-5f, -24f), (5f, -24f), (-5f, -33f), (5f, -33f) })
    {
        var at = V(x, z);
        Prop(FK + "Props/SM_Prop_Street_Lamp_0" + Pick(1, 2) + ".prefab", at, Facing(at, mid) + 90f, 1.2f, 0.5f);
        Lamp(at + UnityEngine.Vector3.up * 3.2f, warm, 9f, 2f, x < 0f);
    }
    foreach (var a in new[] { 60f, 120f, 240f, 300f })
    {
        var at = mid + Polar(a, 5.2f);
        Prop(DRP + "Dwarf_Chair_Bench_01.prefab", at, Facing(at, mid) + 90f, 1.5f, 2.4f, 0.8f);
    }
}

// ---- the pond and its great wheel, north-east (the one cool place in town) ----
var pondAt = V(25f, 14f);
{
    var water = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cylinder);
    water.name = "Pond"; UnityEngine.Object.DestroyImmediate(water.GetComponent<UnityEngine.Collider>());
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(water, scene);
    water.transform.SetParent(ground, false); water.transform.localPosition = pondAt + UnityEngine.Vector3.up * 0.03f; water.transform.localScale = new UnityEngine.Vector3(11f, 0.02f, 11f);
    var wr = water.GetComponent<UnityEngine.MeshRenderer>(); wr.sharedMaterial = waterMat; wr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    Block(pondAt, 9.6f, 9.6f, 0f, 0.6f);
    for (var i = 0; i < 14; i++) Put(DRE + Pick("Rock_Medium_01", "Rock_Medium_02", "Rock_Medium_03") + ".prefab", pondAt + Polar(i * 25.7f + R() * 8f, 5.6f + R() * 0.4f), R() * 360f, 0.55f + R() * 0.35f, props, -0.25f);
    Lamp(pondAt + UnityEngine.Vector3.up * 1.6f, cool, 13f, 2.2f);
    // the wheel stands in the pond's west edge, turned by the fall of water the dwarves let in from above
    var wheel = Put(DRE + "Dwarf_Lava_Wheel_01.prefab", pondAt + V(-5.6f, 2.2f), 90f, 1.15f, buildings, -1.1f);
    { var bm = Own("WheelBrass", new UnityEngine.Color(0.74f, 0.50f, 0.17f), new UnityEngine.Color(0.05f, 0.025f, 0.0f), 0.5f); foreach (var r in wheel.GetComponentsInChildren<UnityEngine.Renderer>()) { var ms = r.sharedMaterials; for (var i = 0; i < ms.Length; i++) ms[i] = bm; r.sharedMaterials = ms; } }
    Block(pondAt + V(-5.6f, 2.2f), 3f, 8.6f, 0f, 3f);
    Put(FK + "Vehicles/SM_Veh_Boat_Dinghy_01.prefab", pondAt + V(1.2f, 0.4f), 35f, 0.9f, props, 0.06f);
}

// ---- work places (docs/tower-design.md, section 16): every skill has one; stands face the work ----
var work = Group("Work"); town.Work = work;
var workProps = Group("Work Props");
var standCount = 0;
UnityEngine.Transform WorkPlace(string kind) { var t = new UnityEngine.GameObject(kind).transform; t.SetParent(work, false); return t; }
void StandAt(UnityEngine.Transform place, UnityEngine.Vector3 at, UnityEngine.Vector3 toward)
{
    var s = new UnityEngine.GameObject("Stand " + (place.childCount + 1)).transform; s.SetParent(place, false);
    s.position = origin + at; s.rotation = UnityEngine.Quaternion.Euler(0f, Facing(at, toward), 0f);
    taken.Add((at, 0.7f)); standCount++;
}
void Around(UnityEngine.Transform place, UnityEngine.Vector3 c, float r, int n, float from, float to)
{
    for (var i = 0; i < n; i++)
    {
        var a = n == 1 ? (from + to) * 0.5f : UnityEngine.Mathf.Lerp(from, to, i / (float)(n - 1));
        StandAt(place, c + Polar(a, r), c);
    }
}
UnityEngine.GameObject WProp(string path, UnityEngine.Vector3 at, float yaw, float scale, float blockW = 0f, float blockD = 0f, float lift = 0f)
{
    var go = Put(path, at, yaw, scale, workProps, lift);
    if (go && blockW > 0f) Block(at, blockW, blockD > 0f ? blockD : blockW, yaw);
    return go;
}
// Crafting: the anvils in front of the great forge, either side of the lava that runs out of it
{
    var place = WorkPlace("Crafting");
    foreach (var x in new[] { -11.5f, -6.5f, 6.5f })
    {
        var at = V(x, 10.6f);
        WProp(DRP + "Anvil_01.prefab", at, 0f, 1.25f, 2f, 1f);
        StandAt(place, at + V(0f, -1.6f), at);
        StandAt(place, at + V(0f, 1.6f), at);
    }
    WProp(FK + "Props/SM_Prop_Workbench_Forge_01_Preset.prefab", V(-15.5f, 12.2f), 90f, 1f, 1.8f, 2.6f);
    WProp(DRP + "Dwarf_Smelter_Mould_01.prefab", V(4.4f, 10.2f), 0f, 0.55f);
    Lamp(V(-9f, 10.6f) + UnityEngine.Vector3.up * 1.6f, fire, 8f, 1.8f, false);
}
// Mining: the ore face in the north-west wall, the carts and their rail down to the forge
{
    var place = WorkPlace("Mining"); var c = V(-22f, 24.5f);
    var face = WProp(DRE + "Crystals_Cluster_Large_0" + Pick(1, 2) + ".prefab", c + V(-3f, 3.4f), 140f, 0.9f, 5f, 4f, -0.6f);
    TintAll(face, new UnityEngine.Color(1.2f, 0.85f, 0.45f), "Ore");
    WProp(DRE + "Rock_Round_01.prefab", c + V(1.8f, 4.6f), 30f, 1.1f, 6f, 4.4f, -0.4f);
    Lamp(c + V(-1f, 2f) + UnityEngine.Vector3.up * 2f, warm, 10f, 2f);
    for (var i = 0; i < 5; i++) StandAt(place, c + V(-4.4f + i * 2.2f, -0.2f - (i % 2) * 0.5f), c + V(-1f + i * 0.4f, 4.4f));
    TintAll(Put(DRP + "Dwarf_Cart_Rail_01.prefab", V(-13.2f, 14.8f), 0f, 1f, workProps), basalt, "Basalt");
    TintAll(Put(DRP + "Dwarf_Cart_Rail_01.prefab", V(-19.2f, 18.4f), 132f, 1f, workProps), basalt, "Basalt");
    WProp(DRP + "Dwarf_Cart_01.prefab", V(-19.6f, 18.8f), 132f, 0.9f, 2.4f, 2f);
    WProp(DRP + "Dwarf_Cart_03.prefab", V(-11.4f, 14.8f), 90f, 0.9f, 2.4f, 2f);
    for (var i = 0; i < 4; i++) Put(DRP + "Ore_Insert_" + Pick("Large", "Small") + "_01.prefab", c + V(-6f + i * 3.2f + R(), 1.6f + R()), R() * 360f, 1.2f, workProps, 0.02f);
}
// Woodcutting: the grove of giant mushrooms in the west, which is where a dwarf's timber comes from
{
    var place = WorkPlace("Woodcutting");
    foreach (var (x, z, n, sc) in new[] { (-30.5f, 12.8f, 1, 2.4f), (-25.5f, 18.6f, 5, 2.6f), (-31f, 18.4f, 2, 2.2f) })
    {
        var at = V(x, z);
        WProp(PD + "Misc/SM_Env_Mushroom_Giant_0" + n + ".prefab", at, R() * 360f, sc);
        Block(at, 1.3f, 1.3f, 0f);
        Around(place, at, 1.9f, 2, 100f, 200f);
        for (var k = 0; k < 4; k++) Put(PD + "Misc/SM_Env_Mushroom_Small_0" + Pick(1, 2, 4) + ".prefab", at + Polar(k * 90f + 300f + R() * 40f, 2.2f + R()), R() * 360f, 0.8f + R() * 0.6f, workProps);
    }
    WProp(FK + "Props/SM_Prop_Ground_Logs_01.prefab", V(-33.2f, 15.2f), 20f, 0.5f, 3f, 3f, 0.2f);
    Lamp(V(-29f, 16.5f) + UnityEngine.Vector3.up * 3f, new UnityEngine.Color(0.6f, 1f, 0.75f), 12f, 2f);
}
// Gathering: small mushrooms and cave moss in planters behind the forge's west side
{
    var place = WorkPlace("Gathering");
    for (var i = 0; i < 4; i++)
    {
        var at = V(-18.5f + i * 2.7f, 33.2f - i * 0.7f);
        if (at.magnitude > RW - 1.4f) at = at.normalized * (RW - 1.4f);
        WProp(FV + "Props/SM_Prop_Planter_0" + (4 + i % 2) + ".prefab", at, 0f, 1.5f, 1.2f);
        WProp(PD + "Misc/SM_Env_Mushroom_Small_0" + Pick(1, 2, 4) + ".prefab", at, R() * 360f, 0.7f, 0f, 0f, 0.55f);
        StandAt(place, at + V(0.3f, -1.8f), at);
    }
    Lamp(V(-14.5f, 31f) + UnityEngine.Vector3.up * 2f, new UnityEngine.Color(0.6f, 1f, 0.75f), 9f, 1.8f, false);
}
// Farming: beds of cabbages and pumpkins behind the bellows, under a glowing crystal (they grow, nobody knows why)
{
    var place = WorkPlace("Farming");
    for (var r = 0; r < 2; r++)
        for (var i = 0; i < 5; i++)
        {
            var at = V(10.6f + i * 1.7f, 32.8f - r * 1.8f - i * 0.75f);
            WProp(FK + "Props/" + (i % 2 == 0 ? "SM_Prop_Cabbage_01" : "SM_Prop_Pumpkin_01") + ".prefab", at, R() * 360f, 1.5f);
        }
    Block(V(14f, 30.4f), 8.6f, 3.4f, 24f, 0.6f);
    for (var i = 0; i < 4; i++) StandAt(place, V(10.4f + i * 2.1f, 28.4f - i * 0.95f), V(11f + i * 2.1f, 31.4f - i * 0.95f));
    WProp(DRE + "Obelisk_Glow_01.prefab", V(19.6f, 29.2f), 0f, 0.42f, 1.8f);
    Lamp(V(18f, 28.4f) + UnityEngine.Vector3.up * 2.6f, cool, 10f, 2.2f);
}
// Fishing and Sailing: the pond, and the dinghy on it that has nowhere to go
{
    var fish = WorkPlace("Fishing"); var sail = WorkPlace("Sailing");
    Around(fish, pondAt, 6.3f, 4, 95f, 200f);
    Around(sail, pondAt, 6.3f, 2, 20f, 60f);
}
// Cooking: the Molten Mug's bread oven, which is a lava vent with a door on it
{
    var place = WorkPlace("Cooking"); var c = V(-28.5f, 8.4f);
    WProp(FK + "Props/SM_Prop_Pizza_Oven_01.prefab", c, 100f, 1.7f, 2.4f);
    Fire(c + V(0.5f, -0.1f), 0.5f, 0.5f, 8f, 2f);
    WProp(DRP + "Dwarf_Table_01.prefab", c + V(3.4f, 1.8f), 10f, 1.3f, 2.8f, 2f);
    for (var i = 0; i < 4; i++) Put(FV + "Props/SM_Prop_Food_Bread_Loaf_0" + (1 + i) + ".prefab", c + V(2.6f + i * 0.5f, 1.8f), R() * 360f, 1.5f, workProps, 0.8f);
    WProp(FK + "Props/SM_Prop_Bread_Crate_01.prefab", c + V(-1.2f, 2.6f), 30f, 1.3f, 1.1f);
    Around(place, c, 2.6f, 3, 70f, 150f); Around(place, c + V(3.4f, 1.8f), 2.1f, 1, 180f, 180f);
}
// Alchemy: Dagny's oils and tinctures, brewed in a smelting pot she borrowed and never gave back
{
    var place = WorkPlace("Alchemy"); var c = V(29f, -13.6f);
    WProp(FV + "Props/SM_Prop_Cauldron_01.prefab", c, 0f, 2.1f, 1.7f);
    WProp(DRP + "Dwarf_Table_02.prefab", c + V(3.3f, 0.6f), 0f, 1.3f, 2.8f, 2f);
    WProp(DRP + "Barrel_Shelf_Large_01.prefab", c + V(1.6f, 3.2f), 180f, 1f, 2.2f, 1f);
    Lamp(c + UnityEngine.Vector3.up * 1.8f, new UnityEngine.Color(0.6f, 1f, 0.5f), 8f, 2f);
    Around(place, c, 2.5f, 3, 200f, 300f);
}
// Magic: the rune stone in the middle of the square
{
    var place = WorkPlace("Magic");
    Around(place, mid, 3.6f, 4, 135f, 225f);
}
// Melee (attack, strength, defense): armor dummies under the south-west wall; Healing watches over them
{
    var place = WorkPlace("Melee"); var heal = WorkPlace("Healing");
    for (var i = 0; i < 5; i++)
    {
        var at = Polar(199f + i * 5.2f, RW - 3.2f);
        WProp(FK + "Props/BattleGround/SM_Prop_Dummy_Armour_0" + (1 + i % 2) + ".prefab", at, Facing(at, V(0f, 0f)), 1.15f, 0.8f);
        StandAt(place, at * ((RW - 4.9f) / (RW - 3.2f)), at);
    }
    for (var i = 0; i < 3; i++) StandAt(heal, Polar(200f + i * 6.5f, RW - 9.5f), Polar(200f + i * 6.5f, RW - 3f));
    Lamp(Polar(206f, RW - 5f) + UnityEngine.Vector3.up * 3f, warm, 12f, 2.2f);
}
// Ranged: targets against the south-east wall, shot at from back toward the square
{
    var place = WorkPlace("Ranged");
    for (var i = 0; i < 4; i++)
    {
        var at = Polar(146f + i * 5f, RW - 2.6f);
        WProp(FV + "Props/SM_Prop_Archery_Target_01.prefab", at, Facing(at, V(0f, 0f)), 1.1f, 1.2f);
        StandAt(place, at * ((RW - 11.6f) / (RW - 2.6f)), at);
    }
    Lamp(Polar(158f, RW - 4f) + UnityEngine.Vector3.up * 3f, warm, 12f, 2.2f);
}
// Taming: a pen for whatever follows a climber home, in the east under the wall
{
    var place = WorkPlace("Taming"); var c = V(29f, -24.5f);
    if (c.magnitude > RW - 4.5f) c = c.normalized * (RW - 4.5f);
    for (var i = 0; i < 8; i++)
    {
        if (i == 6) continue; // the way in, from the west
        WProp(FK + "Props/SM_Prop_Fence_01.prefab", c + Polar(i * 45f, 3.1f), i * 45f, 1f);
    }
    WProp(FV + "Props/SM_Prop_Hay_Bale_01.prefab", c + V(0.8f, 1f), 30f, 1f, 1.6f, 1f);
    Around(place, c, 4.7f, 3, 240f, 300f);
}
log.AppendLine("work stands " + standCount);

// ---- the resting place (!tower rest): the Molten Mug's yard, a fire pit with benches to sit on and beds to sleep in ----
{
    var rest = Group("Resting Place");
    var restSpots = new UnityEngine.GameObject("Rest Spots").transform; restSpots.SetParent(rest, false);
    town.RestSpots = restSpots;
    var c = V(-27.5f, -17.5f);
    Prop(DRP + "Dwarf_Brazier_01.prefab", c, 0f, 1f, 2.2f);
    Fire(c, 1.1f, 1f, 12f, 2.8f);
    for (var i = 0; i < 8; i++)
    {
        var a = i * 45f + 20f;
        var at = c + Polar(a, 3.4f);
        var sleep = i % 4 == 3;
        var yaw = Facing(at, c);
        var s = new UnityEngine.GameObject((sleep ? "Sleep " : "Sit ") + (i + 1)).transform; s.SetParent(restSpots, false);
        if (sleep)
        {
            var bed = Put(DRP + "Dwarf_Bed_0" + Pick(1, 2) + ".prefab", at, yaw, 1f, rest); taken.Add((at, 1.5f));
            s.SetPositionAndRotation(origin + at + UnityEngine.Vector3.up * (bed ? BoundsOf(bed).max.y - origin.y - 0.12f : 0.5f), UnityEngine.Quaternion.Euler(0f, yaw, 0f));
        }
        else
        {
            var seat = Put(FK + "Props/Furniture/SM_Prop_Bench_Seat_01.prefab", at, yaw + 90f, 0.9f, rest); taken.Add((at, 1.2f));
            s.SetPositionAndRotation(origin + at + UnityEngine.Vector3.up * (seat ? BoundsOf(seat).max.y - origin.y - 0.02f : 0.4f), UnityEngine.Quaternion.Euler(0f, yaw, 0f));
        }
    }
}

// ---- the people: dwarves, with the islands' own standing idle ----
{
    var idle = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.RuntimeAnimatorController>("Assets/Animations/Barkeep.controller");
    void Person(string key, string model, UnityEngine.Vector3 at, UnityEngine.Vector3 face, float scale)
    {
        var go = Put(DR + "Characters/" + model + ".prefab", at, Facing(at, face), scale, people);
        if (!go) { log.AppendLine("no model " + model + " for " + key); return; }
        go.name = key;
        go.transform.position = origin + at;
        foreach (var a in go.GetComponentsInChildren<UnityEngine.Animator>(true)) { a.runtimeAnimatorController = idle; a.applyRootMotion = false; }
        var npc = go.AddComponent<IslandNpc>();
        npc.Key = key; npc.HeadHeight = 1.9f * scale; npc.TalkDistance = 3.5f;
        taken.Add((at, 1f));
        Lamp(at + UnityEngine.Vector3.up * 2.2f, warm, 5f, 1.3f, false);
    }
    Person("borin", "Chr_BR_Dwarf_Worker_01", V(2.4f, 9.2f), V(0f, -10f), 1.1f);            // before his forge
    Person("dagny", "Chr_BR_Dwarf_Miner_01", V(24.6f, -4f), V(0f, -4f), 1f);                // at her workshop's door, among the sentries
    Person("nugget", "Chr_BR_Dwarf_Casual_Male_01", V(4.6f, -11f), V(0f, -20f), 0.72f);     // in the square with his rock
    Person("magda", "Chr_BR_Dwarf_Casual_Female_01", V(-23.6f, -3f), V(0f, -3f), 1f);       // at the Molten Mug's door
    // Pebble, Nugget's pet rock, at his feet
    Put(DRE + "Rock_Medium_02.prefab", V(5.5f, -11.3f), 40f, 0.34f, people);
}

// ---- arrival and strolls ----
var spawn = new UnityEngine.GameObject("Spawn Point"); spawn.transform.SetParent(root.transform, false);
spawn.transform.position = origin + V(0f, -30f);
town.SpawnPoint = spawn.transform;
var strolls = Group("Strolls"); town.Strolls = strolls;
foreach (var (x, z) in new[] { (0f, -26f), (-3f, -18f), (3f, -18f), (-9f, -8f), (9f, -4f), (-6f, 0f), (7f, -12f), (-10.5f, 3f), (10.5f, 3f), (-3.6f, 11.6f), (4f, 12f), (-14.5f, -5f), (14.5f, -5f), (-22f, 8f), (15.5f, 9.5f), (-14f, -26f), (14f, -24f), (-24f, 14f), (-15f, 18f), (-10f, -22f) })
{
    var at = V(x, z);
    if (!Free(at, 0.6f) || ToLava(at) < CH * 0.5f + 0.8f && !OnBridge(at)) { log.AppendLine("stroll moved off " + at); continue; }
    var s = new UnityEngine.GameObject("Stroll"); s.transform.SetParent(strolls, false); s.transform.position = origin + at;
}

// ---- the town's own things: banners, torches on the walls, stores, carts, heaps of ore and gold ----
{
    // red banners on posts round the square and along the way in
    foreach (var (x, z) in new[] { (-16.6f, -14.6f), (16.6f, -14.6f), (-16.6f, 3.4f), (16.6f, 3.4f) })
    {
        var at = V(x, z);
        TintAll(Prop(DRE + "Dwarf_Pillar_01.prefab", at, 0f, 1f, 1.4f), basalt, "Basalt");
        TintAll(Put(DRP + "Banner_0" + Pick(2, 4, 5) + ".prefab", at + V(0f, -0.72f), 0f, 0.42f, props, 0.7f), bannerRed, "Banner");
    }
    // braziers at the wall's foot all round, and where the ways meet it
    for (var k = 0; k < 12; k++)
    {
        var at = Polar(k * 30f + 14f, RW - 1.8f);
        if (!Free(at, 1.6f)) continue;
        Prop(DRP + "Dwarf_Brazier_01.prefab", at, R() * 360f, 0.8f, 1.8f);
        Fire(at, 0.9f, 0.8f, 13f, 2.4f, k % 2 == 0);
    }
    // brass pipes and cogs on the cavern's wall behind the workshop and the inn (concept B)
    foreach (var a in new[] { 62f, 78f, 96f, 262f, 284f, 300f })
    {
        var at = Polar(a, RW + 1.2f);
        var shaft = Put(DRP + "Dwarf_Cog_Shaft_01.prefab", at, a, 1.2f, wallsRoot); TintAll(shaft, brass, "Brass");
        var cog = Put(DRP + "Dwarf_Cog_Large_0" + Pick(1, 2, 3, 4, 5) + ".prefab", Polar(a, RW + 0.4f), 0f, 2.2f, wallsRoot, 4f + R() * 3f);
        if (cog) { cog.transform.rotation = UnityEngine.Quaternion.Euler(90f, a, 0f); TintAll(cog, brass, "Brass"); }
    }
    // the rest of the town, on rock terraces at the cavern's wall: small houses with a light at each door, nobody walks there
    foreach (var (a, up, sc) in new[] { (22f, 3.6f, 0.8f), (40f, 2.4f, 0.9f), (78f, 3.2f, 0.85f), (140f, 2.6f, 0.9f), (176f, 3.8f, 0.8f), (228f, 2.4f, 0.9f), (250f, 3.6f, 0.8f), (285f, 3.0f, 0.85f), (338f, 3.4f, 0.8f) })
    {
        var at = Polar(a, RW + 4.4f);
        var rock = Put(DRE + "Rock_Round_0" + Pick(1, 2) + ".prefab", at, R() * 360f, 3.0f, wallsRoot);
        if (rock) { TintAll(rock, new UnityEngine.Color(0.78f, 0.55f, 0.44f), "Rock"); var rb = BoundsOf(rock); rock.transform.position += UnityEngine.Vector3.up * (origin.y + up + 0.15f - rb.max.y); }
        var h = Put(DR + "Buildings/SM_Bld_Dwarf_Building_02.prefab", at, a + 180f, sc, wallsRoot, up - 0.25f);
        TintAll(h, houseStone, "House");
        Lamp(Polar(a, RW + 0.4f) + UnityEngine.Vector3.up * (up + 2.4f), warm, 10f, 2.6f, false);
    }
    // the way in: an arch of the dwarves' stone at the cavern's south, two stone dwarves on watch
    {
        foreach (var x in new[] { -5f, 5f })
        {
            TintAll(Prop(DRE + "Dwarf_Pillar_0" + Pick(1, 2) + ".prefab", V(x, -34.6f), 0f, 1.3f, 1.8f), basalt, "Basalt");
            TintAll(Prop(DRE + "Statue_01.prefab", V(x * 1.32f, -28.5f), x < 0f ? 20f : -20f, 1.25f, 2.2f), basalt, "Basalt");
            Prop(DRP + "Dwarf_Brazier_01.prefab", V(x * 1.44f, -32.2f), 0f, 0.8f, 1.8f); Fire(V(x * 1.44f, -32.2f), 0.9f, 0.8f, 12f, 2.4f);
        }
        TintAll(Put(DRE + "Dwarf_Beam_01.prefab", V(0f, -34.6f), 0f, 2.3f, props, 6.2f), basalt, "Basalt");
        TintAll(Put(DRP + "Banner_01.prefab", V(0f, -34.2f), 0f, 0.36f, props, 2.6f), bannerRed, "Banner");
    }
    // the ore rail along the square's south side, two carts on it, heaps of ore and ingots where they are tipped
    {
        for (var x = -10f; x <= 10.1f; x += 10f) Put(DRP + "Dwarf_Cart_Rail_01.prefab", V(x, -19.6f), 0f, 1f, props);
        Prop(DRP + "Dwarf_Cart_01.prefab", V(-10.5f, -19.6f), 90f, 0.9f, 2.4f, 2f);
        Prop(DRP + "Dwarf_Cart_02.prefab", V(11f, -19.6f), 90f, 0.9f, 2.4f, 2f);
        foreach (var (x, z) in new[] { (-13.6f, -18.2f), (13.8f, -21.2f), (8.2f, -21.4f) }) { TintAll(Prop(DRE + "Ore_Pile_0" + Pick(1, 2) + ".prefab", V(x, z), R() * 360f, 0.9f, 1.6f), new UnityEngine.Color(1.15f, 0.85f, 0.55f), "Ore"); }
    }
    // braziers at the square's corners and by the bridges: the square is the lit heart of the town
    foreach (var (x, z) in new[] { (-15.6f, -18f), (15.6f, -18f), (-7f, -1.5f), (7f, -1.5f), (-15.8f, -1.5f), (15.8f, -1.5f) })
    {
        var at = V(x, z);
        if (!Free(at, 1.2f)) continue;
        Prop(DRP + "Dwarf_Brazier_01.prefab", at, R() * 360f, 0.7f, 1.6f);
        Fire(at, 0.8f, 0.7f, 12f, 2.4f, x < 0f);
    }
    // stores and clutter near what stands already, never out in the open square
    var clutter = new[] { (FK + "Props/SM_Prop_Barrel_01.prefab", 1.1f, 0.9f), (FK + "Props/SM_Prop_Crate_Wood_01.prefab", 1f, 1.2f), (FK + "Props/SM_Prop_Crate_Stack_01.prefab", 0.8f, 2.2f), (DRP + "Barrel_Small_01.prefab", 1.2f, 0.8f), (DRP + "Crate_01.prefab", 1f, 1.1f), (DRP + "Dwarf_Weapon_Barrel_01.prefab", 1.2f, 1f), (DRP + "Dwarf_TreasureChest_01.prefab", 0.6f, 2.2f), (DRP + "Gold_Pile_02.prefab", 0.35f, 1.6f), (DRP + "Dwarf_Cog_Pile_02.prefab", 1.2f, 1.6f), (DRE + "Rock_Medium_01.prefab", 0.7f, 1.1f) };
    var made = 0; var tries = 0;
    while (made < 46 && tries++ < 1600)
    {
        var at = Polar(R() * 360f, 6f + R() * (RW - 8f));
        var near = taken.Where(t => t.r > 2.5f).Select(t => (t.at - at).magnitude - t.r).DefaultIfEmpty(99f).Min();
        var c = clutter[rng.Next(clutter.Length)];
        if (near > 3.6f || !Free(at, c.Item3 * 0.5f + 0.7f) || (InSquare(at) && at.z > MS) || ToLava(at) < CH * 0.5f + 1.4f || UnityEngine.Mathf.Abs(at.x) < 4.5f) continue;
        Prop(c.Item1, at, R() * 360f, c.Item2, c.Item3, c.Item3 > 2f ? c.Item3 * 0.6f : 0f);
        made++;
    }
    // small mushrooms, loose rock and rubble in the yards, so the floor is not bare between things
    var bits = 0; tries = 0;
    while (bits < 70 && tries++ < 1500)
    {
        var at = Polar(R() * 360f, 20f + R() * (RW - 21f));
        if (InSquare(at) || UnityEngine.Mathf.Abs(at.x) < 5.5f || ToLava(at) < CH * 0.5f + 1f || !Free(at, 0.8f)) continue;
        Put(Pick(PD + "Misc/SM_Env_Mushroom_Small_01.prefab", PD + "Misc/SM_Env_Mushroom_Small_02.prefab", DRE + "Rock_Small_01.prefab", DRE + "Rock_Small_02.prefab", DRE + "Rock_Small_03.prefab", DRE + "Rubble_Rocks_01.prefab", DRE + "Tiles_Loose_01.prefab"), at, R() * 360f, 0.8f + R() * 0.8f, props);
        bits++;
    }
    log.AppendLine("clutter " + made + ", bits " + bits + ", lights " + lightCount);
}

// ---- navmesh: from the slab, the lava, the wall and the blockers ----
var surface = nav.gameObject.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
surface.agentTypeID = 0;
surface.collectObjects = Unity.AI.Navigation.CollectObjects.Children;
surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
surface.layerMask = ~0;
surface.defaultArea = 0;
surface.BuildNavMesh();
var navPath = dataFolder + "/NavMesh.asset";
if (surface.navMeshData) { UnityEditor.AssetDatabase.DeleteAsset(navPath); UnityEditor.AssetDatabase.CreateAsset(surface.navMeshData, navPath); log.AppendLine("navmesh " + surface.navMeshData.sourceBounds); }
else log.AppendLine("navmesh build gave nothing");
UnityEngine.AI.NavMesh.SamplePosition(origin + V(0f, -30f), out var startHit, 3f, -1);
var unreachable = 0;
foreach (var st in root.GetComponentsInChildren<UnityEngine.Transform>())
{
    if (!st.name.StartsWith("Stand") && st.name != "Stroll" && !st.name.StartsWith("Sit") && !st.name.StartsWith("Sleep")) continue;
    var path = new UnityEngine.AI.NavMeshPath();
    if (!UnityEngine.AI.NavMesh.SamplePosition(st.position, out var b, 1.5f, -1)) { unreachable++; log.AppendLine("off navmesh " + st.parent.name + "/" + st.name + " " + (st.position - origin).ToString("F1")); continue; }
    UnityEngine.AI.NavMesh.CalculatePath(startHit.position, b.position, -1, path);
    if (path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) { unreachable++; log.AppendLine("no path to " + st.parent.name + "/" + st.name + " " + (st.position - origin).ToString("F1")); }
}
log.AppendLine("places unreachable: " + unreachable + ", lights " + lightCount + ", placed " + placed);

// ---- the cutscene (TowerCutscene): the camera's way in, the first time a stream gets here ----
var cut = Group("Cutscene");
void Pose(UnityEngine.Transform row, int n, float x, float y, float z, float lx, float ly, float lz)
{
    var pose = new UnityEngine.GameObject("Shot " + n).transform; pose.SetParent(row, false);
    pose.position = origin + new UnityEngine.Vector3(x, y, z);
    pose.LookAt(origin + new UnityEngine.Vector3(lx, ly, lz));
}
{
    var row = new UnityEngine.GameObject("Arrival").transform; row.SetParent(cut, false);
    Pose(row, 1, 0f, 46f, -74f, 0f, 2f, 6f);
    Pose(row, 2, 24f, 20f, -40f, 0f, 3f, 2f);
    Pose(row, 3, -10f, 8f, -20f, 3f, 5f, 12f);
    Pose(row, 4, 2f, 6f, -4f, 0f, 10f, 22f);
}
town.Cutscene = cut;
town.TitleColor = new UnityEngine.Color(1f, 0.74f, 0.36f);
town.TitleOutline = new UnityEngine.Color(0.26f, 0.08f, 0.02f);

var scenePath = folder + "/Tower_Bellowsend.unity";
TowerPlaceEdits.AfterBuild(scene, scenePath, log);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath);
UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(main);
log.AppendLine("saved " + scenePath);
} catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-bellowsend-build.txt"), log.ToString());
return null;
