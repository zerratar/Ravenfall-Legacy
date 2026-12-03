// Builds Assets/Scenes/Tower/Tower_Lingerwick.unity: Lingerwick, the tower's fourth town (floor 4, the Dread Citadel;
// reached by beating part 30; concept docs/mockups/tower/band4/town-b-ghost-quarter.jpg). A friendly ghost quarter inside
// the citadel's walls: a cobbled square round a fountain of soul water, timbered houses, the Last Rest inn, market stalls,
// teal lanterns and candles, and four people who died centuries ago and never closed (IslandNpc, drawn as ghosts): Mayor
// Morrow, Wick the lamplighter, Little Dot and Barnaby Stillwater. Stroll spots, a work place for every skill
// (TowerTown.Work), a resting place by the inn (!tower rest), the camera's way in (TowerCutscene), its own navmesh.
// Flat ground (a square inside walls): the walkable floor is a slab, props block it with boxes, as the citadel kit's rooms.
// At (2400, 0, -6000), beside whatever floor is loaded (Mossgate 600, Rimeholt 1200, Galewharf 1800).
// Run with MainWorld active and the editor not playing. Writes %TEMP%/tower-lingerwick-build.txt.
var tmp = System.IO.Path.GetTempPath();
var log = new System.Text.StringBuilder();
try {
var origin = new UnityEngine.Vector3(2400f, 0f, -6000f);
var folder = "Assets/Scenes/Tower";
var dataFolder = folder + "/Tower_Lingerwick";
if (!UnityEditor.AssetDatabase.IsValidFolder(dataFolder)) UnityEditor.AssetDatabase.CreateFolder(folder, "Tower_Lingerwick");

var main = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive);
var root = new UnityEngine.GameObject("Tower Town - Lingerwick");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
root.transform.position = origin;
var town = root.AddComponent<TowerTown>();
town.Key = "lingerwick";
town.Radius = 95f;
// a violet dusk under a pale teal moon: the one warm place on the floor
town.SkyAmbient = new UnityEngine.Color(0.62f, 0.54f, 0.84f);
town.EquatorAmbient = new UnityEngine.Color(0.50f, 0.42f, 0.64f);
town.GroundAmbient = new UnityEngine.Color(0.14f, 0.11f, 0.18f);
town.FogColor = new UnityEngine.Color(0.20f, 0.15f, 0.30f);
town.FogDensity = 0.0045f;
town.SunColor = new UnityEngine.Color(0.72f, 0.92f, 0.96f);
town.SunIntensity = 1.15f;
town.SunAngles = new UnityEngine.Vector3(52f, 150f, 0f);
town.Fireflies = 7f;

var DF = "Assets/Synty/PolygonDarkFortress/Prefabs/";
var FV = "Assets/Synty/PolygonFantasyVillage/Prefabs/";
var FK = "Assets/PolygonFantasyKingdom/Prefabs/";
var PD = "Assets/PolygonDungeon/Prefabs/Environments/";
var DR = "Assets/PolygonDungeonRealms/Prefabs/";
var placed = 0;
var rng = new System.Random(23);
float R() => (float)rng.NextDouble();
T Pick<T>(params T[] of) => of[rng.Next(of.Length)];
UnityEngine.Vector3 V(float x, float z) => new UnityEngine.Vector3(x, 0f, z);
UnityEngine.Vector3 One(float s) => UnityEngine.Vector3.one * s;
UnityEngine.Transform Group(string name) { var g = new UnityEngine.GameObject(name).transform; g.SetParent(root.transform, false); return g; }
float Facing(UnityEngine.Vector3 from, UnityEngine.Vector3 to) => UnityEngine.Mathf.Atan2(to.x - from.x, to.z - from.z) * UnityEngine.Mathf.Rad2Deg;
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
var wallsRoot = Group("Walls");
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
void TintAll(UnityEngine.GameObject go, UnityEngine.Color tint, string tag)
{
    if (!go) return;
    foreach (var r in go.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) { var ms = r.sharedMaterials; for (var i = 0; i < ms.Length; i++) ms[i] = Tint(ms[i], tint, tag); r.sharedMaterials = ms; }
}
void TintWhere(UnityEngine.GameObject go, UnityEngine.Color tint, string tag, System.Func<UnityEngine.MeshRenderer, UnityEngine.Material, bool> which)
{
    if (!go) return;
    foreach (var r in go.GetComponentsInChildren<UnityEngine.MeshRenderer>(true))
    {
        var ms = r.sharedMaterials; var any = false;
        for (var i = 0; i < ms.Length; i++) if (ms[i] && which(r, ms[i])) { ms[i] = Tint(ms[i], tint, tag); any = true; }
        if (any) r.sharedMaterials = ms;
    }
}
// the concept's look (docs/mockups/tower/band4/town-b-ghost-quarter.jpg): purple roofs, violet leaves and flowers
var roofPurple = new UnityEngine.Color(0.56f, 0.40f, 1.9f);
// trees, bushes and ivy have the packs' foliage shader, with its own leaf colours: set, not multiplied
void Violet(UnityEngine.GameObject go)
{
    if (!go) return;
    foreach (var r in go.GetComponentsInChildren<UnityEngine.MeshRenderer>(true))
    {
        var ms = r.sharedMaterials; var any = false;
        for (var i = 0; i < ms.Length; i++)
        {
            var m0 = ms[i];
            if (!m0 || !m0.HasProperty("_Leaf_Base_Color")) continue;
            var k = m0.name + "Violet";
            if (!tinted.TryGetValue(k, out var dm))
            {
                var path = dataFolder + "/" + m0.name.Replace(" ", "_") + "_Violet.mat";
                dm = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
                if (!dm) { dm = new UnityEngine.Material(m0); UnityEditor.AssetDatabase.CreateAsset(dm, path); } else dm.CopyPropertiesFromMaterial(m0);
                dm.SetColor("_Leaf_Base_Color", new UnityEngine.Color(0.40f, 0.21f, 0.62f));
                dm.SetColor("_Leaf_Noise_Color", new UnityEngine.Color(0.66f, 0.38f, 0.86f));
                dm.SetColor("_Leaf_Noise_Large_Color", new UnityEngine.Color(0.50f, 0.27f, 0.74f));
                if (dm.HasProperty("_Frosting_Color")) dm.SetColor("_Frosting_Color", new UnityEngine.Color(0.80f, 0.60f, 0.95f));
                UnityEditor.EditorUtility.SetDirty(dm);
                tinted[k] = dm;
            }
            ms[i] = dm; any = true;
        }
        if (any) r.sharedMaterials = ms;
    }
}
var leafViolet = new UnityEngine.Color(1.15f, 0.62f, 1.9f);
var flowerViolet = new UnityEngine.Color(1.05f, 0.70f, 1.7f);
bool IsRoof(UnityEngine.MeshRenderer r, UnityEngine.Material m) => r.name.Contains("Roof") || m.name.StartsWith("Thatch") || m.name.StartsWith("Roof_Tiles");
bool IsLeaf(UnityEngine.MeshRenderer r, UnityEngine.Material m) => m.name.StartsWith("Leaves") || m.name.StartsWith("Vines") || m.name.StartsWith("Roses") || m.name.StartsWith("Wildflowers") || r.name.Contains("Vine") || r.name.Contains("Flowers") || r.name.Contains("Leaves");
var teal = new UnityEngine.Color(0.35f, 1f, 0.86f);
var warm = new UnityEngine.Color(1f, 0.72f, 0.42f);
var greenFlames = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Synty/PolygonDarkFortress/Materials/FX/Fire/FireFrames_Green_01.mat");
// a ghost's look: see-through teal that glows a little (the island people's own models under it)
var ghostPath = dataFolder + "/Ghost.mat";
var ghostMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(ghostPath);
if (!ghostMat) { ghostMat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); UnityEditor.AssetDatabase.CreateAsset(ghostMat, ghostPath); }
ghostMat.SetFloat("_Surface", 1f); ghostMat.SetFloat("_Blend", 0f); ghostMat.SetOverrideTag("RenderType", "Transparent");
ghostMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); ghostMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); ghostMat.SetInt("_ZWrite", 0);
ghostMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); ghostMat.renderQueue = 3000;
ghostMat.SetColor("_BaseColor", new UnityEngine.Color(0.62f, 1f, 0.92f, 0.62f));
ghostMat.EnableKeyword("_EMISSION"); ghostMat.SetColor("_EmissionColor", new UnityEngine.Color(0.10f, 0.42f, 0.36f)); ghostMat.globalIlluminationFlags = UnityEngine.MaterialGlobalIlluminationFlags.None;
ghostMat.SetFloat("_Smoothness", 0.2f);
UnityEditor.EditorUtility.SetDirty(ghostMat);

// ---- what stands where: the walkable slab is blocked by boxes, and nothing is put into something else ----
var taken = new System.Collections.Generic.List<(UnityEngine.Vector3 at, float r)>();
void Block(UnityEngine.Vector3 at, float w, float d, float yaw, float h = 2f)
{
    var c = new UnityEngine.GameObject("Blocker"); c.transform.SetParent(nav, false);
    c.transform.localPosition = at + UnityEngine.Vector3.up * h / 2f; c.transform.localRotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
    c.AddComponent<UnityEngine.BoxCollider>().size = new UnityEngine.Vector3(w, h, d);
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

// ---- the ground: cobbles (the dungeon pack's 5 m tiles, a warm violet-grey) over the whole quarter ----
float X0 = -50f, X1 = 50f, Z0 = -50f, Z1 = 50f;
var cobble = new UnityEngine.Color(0.86f, 0.80f, 0.98f);
var plain = new[] { "SM_Env_Tiles_01", "SM_Env_Tiles_02", "SM_Env_Tiles_03", "SM_Env_Tiles_04", "SM_Env_Tiles_05", "SM_Env_Tiles_06", "SM_Env_Tiles_07", "SM_Env_Tiles_08" };
for (var x = X0; x < X1 - 0.1f; x += 5f)
    for (var z = Z0; z < Z1 - 0.1f; z += 5f)
    {
        var c = V(x + 2.5f, z + 2.5f);
        var ring = UnityEngine.Mathf.Abs(c.magnitude - 9f) < 3.6f;
        var tg = Put(PD + "Floors/" + (ring ? "SM_Env_Tiles_Ornate_0" + (1 + rng.Next(2)) : plain[rng.Next(plain.Length)]) + ".prefab", c, 90f * rng.Next(4), 1f, ground);
        // the square and the four ways to it in the cobbles' own colour; the yards between them darker, in three
        // shades dealt out by chance, so the quarter's ground is not one sheet
        var street = UnityEngine.Mathf.Abs(c.x) < 5f || UnityEngine.Mathf.Abs(c.z) < 5f || c.magnitude < 19f;
        var shade = street ? 0 : 1 + rng.Next(3);
        TintAll(tg, shade == 0 ? cobble : new UnityEngine.Color(cobble.r * (0.74f - shade * 0.06f), cobble.g * (0.78f - shade * 0.05f), cobble.b * (0.80f - shade * 0.05f)), "Cobble" + shade);
        if (tg) { var b = BoundsOf(tg); tg.transform.position += UnityEngine.Vector3.up * (origin.y + 0.02f - b.max.y); }
    }
{
    var slab = new UnityEngine.GameObject("Ground Slab"); slab.transform.SetParent(nav, false);
    slab.transform.localPosition = new UnityEngine.Vector3((X0 + X1) / 2f, -0.25f, (Z0 + Z1) / 2f);
    slab.AddComponent<UnityEngine.BoxCollider>().size = new UnityEngine.Vector3(X1 - X0, 0.5f, Z1 - Z0);
    // the dark under and round it
    var voidPlane = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane);
    voidPlane.name = "Void"; UnityEngine.Object.DestroyImmediate(voidPlane.GetComponent<UnityEngine.Collider>());
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(voidPlane, scene);
    voidPlane.transform.SetParent(root.transform, false); voidPlane.transform.localPosition = new UnityEngine.Vector3(0f, -0.3f, 0f); voidPlane.transform.localScale = new UnityEngine.Vector3(60f, 1f, 60f);
    var vm = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(dataFolder + "/Void.mat");
    if (!vm) { vm = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Unlit")); UnityEditor.AssetDatabase.CreateAsset(vm, dataFolder + "/Void.mat"); }
    vm.SetColor("_BaseColor", new UnityEngine.Color(0.05f, 0.035f, 0.08f)); UnityEditor.EditorUtility.SetDirty(vm);
    voidPlane.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = vm; voidPlane.GetComponent<UnityEngine.MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
}

// ---- the citadel's walls round the quarter: tall on three sides, the great gate up to the citadel in the north, low
// parapets and an open way in on the south (where the climbers arrive, and where the camera looks in from) ----
var stone = new UnityEngine.Color(0.74f, 0.70f, 0.86f);
void WallPiece(UnityEngine.Vector3 at, float yaw, bool tall)
{
    var w = Put(DF + "Buildings/" + (tall ? Pick("SM_Bld_Wall_L_01", "SM_Bld_Wall_L_02", "SM_Bld_Wall_L_03", "SM_Bld_Wall_L_Window_01") : Pick("SM_Bld_Battlements_01", "SM_Bld_Battlements_02")) + ".prefab", at, yaw, 1f, wallsRoot);
    TintAll(w, stone, "Stone");
    var c = new UnityEngine.GameObject("Wall"); c.transform.SetParent(nav, false);
    c.transform.localPosition = at + UnityEngine.Vector3.up * 1.5f; c.transform.localRotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
    c.AddComponent<UnityEngine.BoxCollider>().size = new UnityEngine.Vector3(5.2f, 3f, 0.9f);
    // battlements on top of the tall walls: a curtain wall, not a room's
    if (tall) { var top = Put(DF + "Buildings/SM_Bld_Battlements_01.prefab", at, yaw, 1f, wallsRoot, 6f); TintAll(top, stone, "Stone"); }
}
for (var x = X0 + 2.5f; x < X1; x += 5f)
{
    if (UnityEngine.Mathf.Abs(x) > 5.1f) WallPiece(V(x, Z1), 0f, true);
    if (UnityEngine.Mathf.Abs(x) > 7.6f) WallPiece(V(x, Z0), 0f, false);
}
for (var z = Z0 + 2.5f; z < Z1; z += 5f) { WallPiece(V(X0, z), 90f, true); WallPiece(V(X1, z), 90f, true); }
{
    // the gate up to the citadel: shut, sealed with ghostfire until the floor's parts are won
    var gate = Put(DF + "Buildings/SM_Bld_Wall_L_Gate_01.prefab", V(0f, Z1), 0f, 1f, wallsRoot); TintAll(gate, stone, "Stone");
    Block(V(0f, Z1), 10.4f, 3f, 0f, 3f);
    foreach (var (x, z) in new[] { (X0, Z0), (X1, Z0), (X0, Z1), (X1, Z1) })
    {
        var t = Put(DF + "Buildings/SM_Bld_Corner_Tower_0" + Pick(1, 2) + ".prefab", V(x, z), 0f, 2.1f, wallsRoot); TintAll(t, stone, "Stone");
        Block(V(x, z), 7f, 7f, 0f, 3f);
    }
}
void Ghostfire(UnityEngine.Vector3 at, bool big)
{
    Prop(DF + "Props/" + (big ? "SM_Prop_Brazier_03" : "SM_Prop_Brazier_05") + ".prefab", at, R() * 360f, big ? 1.6f : 1.5f, 1.4f);
    var f = Put(DF + "FX/FX_Fire_01.prefab", at, 0f, big ? 1.2f : 0.8f, fx, big ? 1.9f : 1.65f);
    if (f && greenFlames) foreach (var pr in f.GetComponentsInChildren<UnityEngine.ParticleSystemRenderer>(true)) { var ms = pr.sharedMaterials; for (var i = 0; i < ms.Length; i++) if (ms[i] && ms[i].name.StartsWith("FireFrames")) ms[i] = greenFlames; pr.sharedMaterials = ms; }
    Lamp(at + UnityEngine.Vector3.up * 2.6f, teal, big ? 14f : 10f, big ? 3f : 2.2f);
}
Ghostfire(V(-7.5f, Z1 - 3.5f), true); Ghostfire(V(7.5f, Z1 - 3.5f), true);
Ghostfire(V(-9.5f, Z0 + 2f), true); Ghostfire(V(9.5f, Z0 + 2f), true);

// ---- the fountain of soul water in the middle of the square ----
var mid = V(0f, 0f);
{
    var f = Put(FK + "Environments/SM_Env_Fountain_01.prefab", mid, 0f, 1.5f, props); TintAll(f, stone, "Stone");
    Block(mid, 7.4f, 7.4f, 0f, 1.2f);
    var water = Put(DF + "Environment/SM_Env_Spirit_Pool_01.prefab", mid, 0f, 0.78f, props, 0.55f);
    // the hooded figure of the concept, over the water, with the soul light in its hands
    var statue = Put(DF + "Props/SM_Prop_Statue_01.prefab", mid, 180f, 1.5f, props, 4.3f); TintAll(statue, stone, "Stone");
    Lamp(mid + UnityEngine.Vector3.up * 6.2f, teal, 14f, 2.6f, false);
    Lamp(mid + UnityEngine.Vector3.up * 2.2f, teal, 16f, 3.2f);
    for (var i = 0; i < 8; i++)
    {
        var at = mid + UnityEngine.Quaternion.Euler(0f, i * 45f + 22f, 0f) * UnityEngine.Vector3.forward * 5.2f;
        if (i % 2 == 0) { Prop(FV + "Props/SM_Prop_Candle_0" + Pick(3, 4, 5) + ".prefab", at, R() * 360f, 1.1f); Lamp(at + UnityEngine.Vector3.up * 0.9f, warm, 4.5f, 1f, false); }
        else Prop(FV + "Props/SM_Prop_Planter_01.prefab", at, i * 45f + 22f, 1.3f, 1.4f, 1.8f);
    }
}

// ---- houses round the square, their doors toward it ----
UnityEngine.GameObject Building(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 face, float scale = 1f)
{
    var go = Put(FV + "Buildings/Preset/" + name + ".prefab", at, Facing(at, face), scale, buildings);
    if (!go) return null;
    var b = BoundsOf(go);
    Block(at, b.size.x + 0.6f, b.size.z + 0.6f, 0f, 3f);
    log.AppendLine(name + " " + b.size.ToString("F1"));
    TintWhere(go, roofPurple, "Roof", IsRoof);
    TintWhere(go, leafViolet, "Leaf", (r, m) => !IsRoof(r, m) && IsLeaf(r, m) && !m.HasProperty("_Leaf_Base_Color"));
    Violet(go);
    // a lantern's teal at the door side, a candle's warmth beside it
    var front = (face - at); front.y = 0f; front = front.sqrMagnitude > 0.01f ? front.normalized : UnityEngine.Vector3.forward;
    var door = at + front * (UnityEngine.Mathf.Min(b.size.x, b.size.z) * 0.5f + 1.2f);
    Lamp(door + UnityEngine.Vector3.up * 2.6f, teal, 9f, 1.9f);
    Lamp(door + UnityEngine.Vector3.up * 1.0f, warm, 5f, 1.1f, false);
    return go;
}
// a small building in a gap by the walls, when the place is free (the work places come first)
void Infill(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 face, float need)
{
    if (!Free(at, need)) { log.AppendLine("no room for " + name + " at " + at); return; }
    Building(name, at, face);
}
var inn = Building("Bld_Preset_Tavern_01", V(-35f, 34f), V(-35f, 0f));
Building("Bld_Preset_House_01", V(-41f, 5f), V(0f, 5f));
Building("Bld_Preset_House_02", V(-40f, -24f), V(0f, -24f));
Building("Bld_Preset_House_03", V(38f, 36f), V(38f, 0f));
Building("Bld_Preset_Smithy_01", V(42f, 6f), V(0f, 6f));
Building("Bld_Preset_House_04", V(38f, -24f), V(0f, -24f));
// small buildings in the gaps along the walls and two that close the square's corners toward the south
Infill("Bld_Preset_Shed_01", V(-44f, 19f), V(0f, 19f), 4.5f);
Infill("Bld_Preset_Warehouse_01", V(43f, 21f), V(0f, 21f), 5.5f);
Infill("Bld_Preset_Shed_02", V(44.5f, -36f), V(0f, -36f), 4.5f);
Infill("Bld_Preset_Shed_04", V(-30f, -38f), V(-30f, 0f), 4.5f);
Infill("Bld_Preset_Shed_03", V(31f, 44f), V(31f, 0f), 4f);

// ---- the market: stalls in an arc south of the fountain, each with its lantern ----
var stalls = new[] { (V(-13f, -9f), "SM_Prop_Market_Stall_03"), (V(-7f, -15f), "SM_Prop_Market_Stall_01"), (V(7f, -15f), "SM_Prop_Market_Stall_07"), (V(13f, -9f), "SM_Prop_Market_Stall_05") };
foreach (var (at, name) in stalls)
{
    Prop(FK + "Props/" + name + ".prefab", at, Facing(at, mid), 1f, 4f, 3.2f);
    Lamp(at + UnityEngine.Vector3.up * 2.6f, teal, 8f, 1.8f);
    var side = UnityEngine.Quaternion.Euler(0f, Facing(at, mid) + 90f, 0f) * UnityEngine.Vector3.forward;
    Prop(FV + "Props/SM_Prop_Barrel_01.prefab", at + side * 2.9f, R() * 360f, 1.1f, 0.9f);
    Prop(FV + "Props/SM_Prop_Crate_01.prefab", at - side * 2.9f, R() * 360f, 1.2f, 1.1f);
}
foreach (var at in new[] { V(-17f, -25f), V(17f, -25f) })
{
    Prop(FK + "Props/" + Pick("SM_Prop_Market_Stall_02", "SM_Prop_Market_Stall_04", "SM_Prop_Market_Stall_06") + ".prefab", at, Facing(at, mid), 1f, 4f, 3.2f);
    Lamp(at + UnityEngine.Vector3.up * 2.6f, teal, 8f, 1.8f);
}
// the chapel yard, east of the market: a shrine, and the graves the townsfolk officially live in, each kept with a
// candle and flowers (the ghosts tend their own)
{
    var c = V(23f, -13f);
    var shrine = Prop(DF + "Props/SM_Prop_Shrine_01.prefab", c + V(4.5f, 0f), 270f, 0.8f, 4.6f, 5f); TintAll(shrine, stone, "Stone");
    Lamp(c + V(1.5f, 0f) + UnityEngine.Vector3.up * 2.4f, teal, 10f, 2.2f);
    for (var r = 0; r < 2; r++)
        for (var i = 0; i < 4; i++)
        {
            var at = c + V(-2.5f - i * 2.2f, r == 0 ? -3.2f : 3.2f);
            Prop(DF + "Props/SM_Prop_Grave_01.prefab", at, 90f + (R() - 0.5f) * 16f, 1.7f, 0.9f);
            Prop(FV + "Environment/SM_Env_Flowers_0" + Pick(1, 2, 3) + ".prefab", at + V(0f, r == 0 ? 0.9f : -0.9f), R() * 360f, 0.45f);
            if (i % 2 == 0) { Prop(FV + "Props/SM_Prop_Candle_0" + Pick(3, 4, 5) + ".prefab", at + V(0.7f, r == 0 ? 0.9f : -0.9f), R() * 360f, 0.8f); Lamp(at + UnityEngine.Vector3.up * 0.8f, warm, 3.5f, 0.9f, false); }
        }
}
// teal lanterns on posts along the ways in (a candle stand with a lantern's light), candles at every door
void LanternPost(UnityEngine.Vector3 at)
{
    Prop(DF + "Props/SM_Prop_Candle_Stand_02.prefab", at, R() * 360f, 1.7f, 0.7f);
    Put(FV + "Props/SM_Prop_Lantern_03.prefab", at, 0f, 0.9f, props, 2.3f);
    Lamp(at + UnityEngine.Vector3.up * 2.8f, teal, 9f, 2f);
}
foreach (var (x, z) in new[] { (-5f, -40f), (5f, -40f), (-5f, -28f), (5f, -28f), (-18f, 0f), (18f, 0f), (-6f, 18f), (6f, 18f), (-5f, 30f), (5f, 30f), (-5f, 41f), (5f, 41f), (-28f, 14f), (28f, 14f), (-28f, -12f), (28f, -12f), (-22f, -36f), (30f, -40f) }) LanternPost(V(x, z));
// benches by the fountain, flowers along the walls
foreach (var a in new[] { 70f, 110f, 250f, 290f })
{
    var at = mid + UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * 8.2f;
    Prop(FV + "Props/SM_Prop_Bench_01.prefab", at, Facing(at, mid), 1.2f, 2.2f, 1f);
}
for (var i = 0; i < 22; i++)
{
    var onX = i % 2 == 0;
    var at = onX ? V(X0 + 4f + R() * (X1 - X0 - 8f), Pick(Z1 - 1.6f, Z1 - 1.6f, Z0 + 1.4f)) : V(Pick(X0 + 1.6f, X1 - 1.6f), Z0 + 4f + R() * (Z1 - Z0 - 8f));
    if (UnityEngine.Mathf.Abs(at.x) < 9f || !Free(at, 0.8f)) continue;
    TintWhere(Prop(FV + "Props/SM_Prop_Planter_0" + Pick(1, 2, 3) + ".prefab", at, onX ? 0f : 90f, 1.3f, 1.4f, 1.6f), flowerViolet, "Violet", IsLeaf);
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
// stands on an arc round a thing (compass degrees: 0 north, 90 east), facing it
void Around(UnityEngine.Transform place, UnityEngine.Vector3 c, float r, int n, float from, float to)
{
    for (var i = 0; i < n; i++)
    {
        var a = n == 1 ? (from + to) * 0.5f : UnityEngine.Mathf.Lerp(from, to, i / (float)(n - 1));
        StandAt(place, c + UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * r, c);
    }
}
UnityEngine.GameObject WProp(string path, UnityEngine.Vector3 at, float yaw, float scale, float blockW = 0f, float blockD = 0f, float lift = 0f)
{
    var go = Put(path, at, yaw, scale, workProps, lift);
    if (go && blockW > 0f) Block(at, blockW, blockD > 0f ? blockD : blockW, yaw);
    return go;
}
// Melee (attack, strength, defense): armor dummies in a row under the north wall; Healing watches over them
{
    var place = WorkPlace("Melee"); var heal = WorkPlace("Healing");
    for (var i = 0; i < 5; i++)
    {
        var at = V(-21f + i * 2.6f, 47f);
        WProp(FK + "Props/BattleGround/SM_Prop_Dummy_Armour_0" + (1 + i % 2) + ".prefab", at, 180f, 1.15f, 0.8f);
        StandAt(place, at + V(0f, -1.5f), at);
    }
    for (var i = 0; i < 3; i++) StandAt(heal, V(-19f + i * 3.2f, 41.5f), V(-19f + i * 3.2f, 47f));
}
// Ranged: targets against the north wall east of the gate, shot at from down the lane
{
    var place = WorkPlace("Ranged");
    for (var i = 0; i < 4; i++)
    {
        var at = V(10f + i * 2.8f, 47.5f);
        WProp(FV + "Props/SM_Prop_Archery_Target_01.prefab", at, 180f, 1.1f, 1.2f);
        StandAt(place, at + V(0f, -9f), at);
    }
}
// Magic: a ring of crystals the ghosts keep for practice, north-east
{
    var place = WorkPlace("Magic"); var c = V(24f, 20f);
    for (var i = 0; i < 3; i++) WProp(DF + "Props/SM_Prop_Crystal_0" + (1 + i) + ".prefab", c + UnityEngine.Quaternion.Euler(0f, i * 120f, 0f) * UnityEngine.Vector3.forward * 0.9f, R() * 360f, 1.3f);
    Block(c, 2.4f, 2.4f, 0f); Lamp(c + UnityEngine.Vector3.up * 1.6f, new UnityEngine.Color(0.75f, 0.4f, 1f), 9f, 2.2f);
    Around(place, c, 5.5f, 4, 160f, 290f);
}
// Crafting: the smithy's anvils, out in front of it
{
    var place = WorkPlace("Crafting");
    foreach (var at in new[] { V(31f, 9.5f), V(31f, 2.5f) })
    {
        WProp(FV + "Props/SM_Prop_Anvil_01.prefab", at, 90f, 1.3f, 1f);
        Around(place, at, 1.3f, 2, 230f, 310f);
    }
    WProp(FV + "Props/SM_Prop_Work_Bench_01.prefab", V(33.5f, 6f), 270f, 1.1f, 1f, 2f);
}
// Mining: a heap of ore a ghost miner never finished carting off, south-east corner
{
    var place = WorkPlace("Mining"); var c = V(44f, -44.5f);
    WProp(DR + "Props/SM_Prop_Ore_Insert_Large_01.prefab", c, 0f, 1.6f, 3f);
    WProp(DR + "Props/SM_Prop_Ore_Insert_Large_01.prefab", c + V(-4.2f, 0.6f), 140f, 1.3f, 2.4f);
    WProp(FV + "Vehicles/SM_Veh_Cart_01.prefab", c + V(-8f, 1.5f), 60f, 1f, 2f, 3.2f);
    Around(place, c, 2.6f, 3, 270f, 350f); Around(place, c + V(-4.2f, 0.6f), 2.2f, 2, 310f, 30f);
}
// Woodcutting: the dead trees of the old orchard, south-west corner
{
    var place = WorkPlace("Woodcutting");
    foreach (var at in new[] { V(-45f, -45f), V(-38.5f, -46f), V(-32.5f, -45.5f) })
    {
        WProp(DF + "Environment/SM_Env_Tree_Dead_0" + Pick(1, 2) + ".prefab", at, R() * 360f, 0.6f);
        Block(at, 1f, 1f, 0f);
        Around(place, at, 1.7f, 2, 330f, 60f);
    }
}
// Gathering: the planters of ghost flowers along the north wall
{
    var place = WorkPlace("Gathering");
    for (var i = 0; i < 4; i++)
    {
        var at = V(21f + i * 2.6f, 47.5f);
        WProp(FV + "Props/SM_Prop_Planter_0" + (4 + i % 2) + ".prefab", at, 0f, 1.5f, 1.2f);
        WProp(FV + "Environment/SM_Env_Flowers_0" + (1 + i % 3) + ".prefab", at + V(0f, -0.2f), R() * 360f, 0.7f, 0f, 0f, 0.5f);
        StandAt(place, at + V(0f, -1.7f), at);
    }
}
// Farming: cabbages and pumpkins in beds under the west wall, between the houses (a ghost still weeds them)
{
    var place = WorkPlace("Farming");
    for (var r = 0; r < 2; r++)
        for (var i = 0; i < 5; i++)
        {
            var at = V(-47.5f + r * 2f, -12f + i * 1.6f);
            WProp(FK + "Props/" + (i % 2 == 0 ? "SM_Prop_Cabbage_01" : "SM_Prop_Pumpkin_01") + ".prefab", at, R() * 360f, 1.5f);
        }
    Block(V(-46.5f, -8.8f), 3.4f, 8.4f, 0f, 0.6f);
    for (var i = 0; i < 4; i++) StandAt(place, V(-43.6f, -11.6f + i * 1.9f), V(-46.5f, -11.6f + i * 1.9f));
}
// Cooking: the inn's spit and pot, out in its yard
{
    var place = WorkPlace("Cooking"); var c = V(-17f, 21f);
    WProp(FK + "Props/BattleGround/SM_Prop_Spit_Roaster_01.prefab", c, 30f, 1.3f, 3f, 1f);
    WProp(FV + "Props/SM_Prop_Cauldron_01.prefab", c + V(3.2f, 1.6f), 0f, 1.5f, 1.2f);
    Lamp(c + UnityEngine.Vector3.up * 1.2f, warm, 7f, 1.6f);
    Around(place, c, 2.2f, 3, 90f, 210f); Around(place, c + V(3.2f, 1.6f), 1.6f, 1, 150f, 150f);
}
// Alchemy: a cauldron of ghostfire and a table of bottles by the apothecary's stall (north-west)
{
    var place = WorkPlace("Alchemy"); var c = V(-9f, 38f);
    WProp(DF + "Props/SM_Prop_Cauldron_02.prefab", c, 0f, 0.8f, 2.2f);
    WProp(DF + "Props/SM_Prop_Table_01.prefab", c + V(3.4f, 0.4f), 0f, 1.2f, 2.4f, 1.3f);
    for (var i = 0; i < 4; i++) WProp(DF + "Props/SM_Prop_Bottle_0" + (1 + i) + ".prefab", c + V(2.7f + i * 0.45f, 0.4f), R() * 360f, 1.3f, 0f, 0f, 1.2f);
    Lamp(c + UnityEngine.Vector3.up * 1.6f, teal, 7f, 1.8f);
    Around(place, c, 2.3f, 3, 130f, 230f);
}
// Fishing and Sailing: the soul pond in the south-east, with a little boat that has not moved in two hundred years
{
    var fish = WorkPlace("Fishing"); var sail = WorkPlace("Sailing"); var c = V(20f, -40f);
    WProp(DF + "Environment/SM_Env_Spirit_Pool_01.prefab", c, 0f, 1.25f, 0f, 0f, 0.04f);
    Block(c, 6.4f, 6.4f, 0f, 0.6f);
    Lamp(c + UnityEngine.Vector3.up * 1.5f, teal, 12f, 2.4f);
    WProp(FK + "Vehicles/SM_Veh_Boat_Dinghy_01.prefab", c + V(0.6f, 0.3f), 35f, 1f, 0f, 0f, 0.1f);
    for (var i = 0; i < 6; i++) WProp(DF + "Environment/SM_Env_Rubble_Brick_0" + (1 + rng.Next(4)) + ".prefab", c + UnityEngine.Quaternion.Euler(0f, i * 60f + 10f, 0f) * UnityEngine.Vector3.forward * 4.1f, R() * 360f, 1.1f);
    Around(fish, c, 4.9f, 4, 250f, 380f); Around(sail, c, 4.9f, 2, 150f, 200f);
}
// Taming: a pen for whatever follows a climber home, by the south wall
{
    var place = WorkPlace("Taming"); var c = V(-18f, -42f);
    for (var i = 0; i < 8; i++)
    {
        var a = i * 45f;
        if (i == 2) continue; // the way in
        WProp(FK + "Props/SM_Prop_Fence_01.prefab", c + UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * 3.1f, a, 1f);
    }
    WProp(FV + "Props/SM_Prop_Hay_Bale_01.prefab", c + V(0.8f, -1f), 30f, 1f, 1.6f, 1f);
    Around(place, c, 4.6f, 3, 20f, 80f);
}
log.AppendLine("work stands " + standCount);
{
    var trees = 0;
    foreach (var at in new[] { V(-26f, -12f), V(-14f, 28f), V(26f, 30f), (V(12f, -34f)), V(-30f, 18f), V(30f, -6f), V(-10f, -36f), V(14f, 40f), V(-28f, -36f), V(8f, 26f), V(-34f, -10f), V(34f, -34f), V(-12f, 12f), V(12f, 12f), V(-12f, -22f), V(24f, 36f), V(-24f, 40f), V(36f, 12f), V(-36f, 24f), V(10f, -44f), V(-8f, -24f), V(-20f, -30f) })
    {
        if (!Free(at, 3.2f)) continue;
        var tree = Put(FV + "Environment/SM_Env_Tree_0" + Pick(3, 4, 5) + ".prefab", at, R() * 360f, 0.9f, props);
        Violet(tree);
        Block(at, 1.3f, 1.3f, 0f);
        for (var k = 0; k < 5; k++) Put(FV + "Environment/SM_Env_Flowers_0" + Pick(1, 2, 3) + ".prefab", at + UnityEngine.Quaternion.Euler(0f, k * 72f + R() * 30f, 0f) * UnityEngine.Vector3.forward * (1.6f + R() * 0.8f), R() * 360f, 0.5f, props);
        trees++;
    }
    var clutter = new[] { (FV + "Props/SM_Prop_Barrel_01.prefab", 1.1f, 0.9f), (FV + "Props/SM_Prop_Crate_01.prefab", 1.3f, 1.2f), (FV + "Props/SM_Prop_Hay_Bale_01.prefab", 1.1f, 1.7f), (FV + "Vehicles/SM_Veh_Cart_01.prefab", 1f, 3.2f), (FK + "Props/SM_Prop_Barrel_Stack_01.prefab", 0.9f, 3.4f), (FV + "Props/SM_Prop_Sack_01.prefab", 1.2f, 0.8f), (FV + "Props/SM_Prop_Well_01.prefab", 1f, 2.6f) };
    var made = 0; var tries = 0;
    while (made < 44 && tries++ < 1200)
    {
        var at = V(X0 + 5f + R() * (X1 - X0 - 10f), Z0 + 5f + R() * (Z1 - Z0 - 10f));
        // near something that stands already (a house, a stall, a wall), not out in the open square
        var near = taken.Where(t => t.r > 2.5f).Select(t => (t.at - at).magnitude - t.r).DefaultIfEmpty(99f).Min();
        var c = clutter[rng.Next(clutter.Length)];
        if (near > 2.5f || !Free(at, c.Item3 * 0.5f + 0.6f) || UnityEngine.Mathf.Abs(at.x) < 4f) continue;
        Prop(c.Item1, at, R() * 360f, c.Item2, c.Item3, c.Item3 > 2f ? c.Item3 * 0.6f : 0f);
        made++;
    }
    log.AppendLine("trees " + trees + ", clutter " + made);
}

// ---- the resting place (!tower rest): the Last Rest's yard, a fire with benches to sit on and beds of hay to sleep on ----
{
    var rest = Group("Resting Place");
    var restSpots = new UnityEngine.GameObject("Rest Spots").transform; restSpots.SetParent(rest, false);
    town.RestSpots = restSpots;
    var c = V(-22f, 10f);
    Prop(DF + "Props/SM_Prop_Brazier_03.prefab", c, 0f, 1.5f, 1.4f);
    Put(DF + "FX/FX_Fire_01.prefab", c, 0f, 1f, fx, 1.6f);
    Lamp(c + UnityEngine.Vector3.up * 2.2f, warm, 11f, 2.6f);
    for (var i = 0; i < 8; i++)
    {
        var a = i * 45f + 20f;
        var at = c + UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * 3f;
        var sleep = i % 4 == 3;
        var yaw = Facing(at, c);
        var s = new UnityEngine.GameObject((sleep ? "Sleep " : "Sit ") + (i + 1)).transform; s.SetParent(restSpots, false);
        if (sleep)
        {
            var hay = Put(FV + "Props/SM_Prop_Hay_Bale_01.prefab", at, yaw, 1.3f, rest); taken.Add((at, 1.2f));
            s.SetPositionAndRotation(origin + at + UnityEngine.Vector3.up * (hay ? BoundsOf(hay).max.y - origin.y - 0.05f : 0f), UnityEngine.Quaternion.Euler(0f, yaw + 90f, 0f));
        }
        else
        {
            var seat = Put(FK + "Props/Furniture/SM_Prop_Bench_Seat_01.prefab", at, yaw + 90f, 0.9f, rest); taken.Add((at, 1.2f));
            s.SetPositionAndRotation(origin + at + UnityEngine.Vector3.up * (seat ? BoundsOf(seat).max.y - origin.y - 0.02f : 0.4f), UnityEngine.Quaternion.Euler(0f, yaw, 0f));
        }
    }
}

// ---- the people: the island's own, as ghosts ----
var allNpcs = UnityEngine.Object.FindObjectsByType<IslandNpc>(UnityEngine.FindObjectsInactive.Include);
var template = allNpcs.FirstOrDefault(n => n.Key == "cook" && n.gameObject.scene == main) ?? allNpcs.FirstOrDefault(n => n.gameObject.scene == main);
void Person(string key, string look, UnityEngine.Vector3 at, UnityEngine.Vector3 face, float scale)
{
    if (!template) { log.AppendLine("no npc template"); return; }
    var go = UnityEngine.Object.Instantiate(template.gameObject);
    go.name = key;
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
    go.transform.SetParent(people, false);
    go.transform.position = origin + at;
    go.transform.rotation = UnityEngine.Quaternion.Euler(0f, Facing(at, face), 0f);
    go.transform.localScale = UnityEngine.Vector3.one * scale;
    go.GetComponent<IslandNpc>().Key = key;
    var found = false;
    foreach (UnityEngine.Transform child in go.transform)
    {
        if (!child.name.StartsWith("SM_Chr_")) continue;
        child.gameObject.SetActive(child.name == look);
        found |= child.name == look;
        if (child.name == look) foreach (var r in child.GetComponentsInChildren<UnityEngine.Renderer>(true)) { var ms = r.sharedMaterials; for (var i = 0; i < ms.Length; i++) ms[i] = ghostMat; r.sharedMaterials = ms; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
    }
    if (!found) log.AppendLine("no look " + look + " for " + key);
    taken.Add((at, 1f));
    Lamp(at + UnityEngine.Vector3.up * 1.4f, teal, 4.5f, 1.2f);
}
Person("morrow", "SM_Chr_Merchant_01", V(2.5f, 12f), V(0f, -10f), 1.06f);          // before the citadel gate's road, minutes in hand
Person("wick", "SM_Chr_Peasant_Male_01", V(-7.5f, -19.5f), V(0f, -10f), 1f);          // by a lantern post he has just relit
Person("dot", "SM_Chr_Peasant_Female_01", V(5.5f, -5.5f), V(0f, -20f), 0.66f);        // by the fountain, looking for her cat
Person("barnaby", "SM_Chr_Bartender_01", V(-26f, 14.5f), V(0f, 0f), 1.08f);         // in the Last Rest's yard
Person("dave", "SM_Chr_Monk_01", V(25.8f, 6.2f), V(0f, 0f), 1f);                // Dusty Dave, the archivist (a tribute, 2026-12-03)
// the square's clock, which strikes midnight now and then and has lost count (MidnightClock; for 7midnights, a patron)
{ var clock = Put("Assets/Synty/PolygonHorrorMansion/Prefabs/Props/SM_Prop_Clock_01.prefab", V(-6.5f, -6.5f), 45f, 1f, props); if (clock) { clock.name = "Midnight Clock"; clock.AddComponent<MidnightClock>().Height = 2.9f; taken.Add((V(-6.5f, -6.5f), 1f)); } }

// ---- arrival and strolls ----
var spawn = new UnityEngine.GameObject("Spawn Point"); spawn.transform.SetParent(root.transform, false);
spawn.transform.position = origin + V(0f, -45f);
town.SpawnPoint = spawn.transform;
var strolls = Group("Strolls"); town.Strolls = strolls;
foreach (var (x, z) in new[] { (0f, -36f), (-3f, -22f), (3f, -21f), (-10f, -3f), (10f, 3f), (-8f, 9f), (8f, 10f), (0f, 16f), (0f, 34f), (-18f, -18f), (18f, -18f), (-24f, 2f), (24f, 8f), (-3f, 24f), (14f, 30f), (-26f, -34f), (30f, -32f), (12f, -30f), (-14f, 30f), (-28f, -8f) })
{
    var at = V(x, z);
    if (!Free(at, 0.6f)) { log.AppendLine("stroll moved off " + at); continue; }
    var s = new UnityEngine.GameObject("Stroll"); s.transform.SetParent(strolls, false); s.transform.position = origin + at;
}

// ---- the look of the concept (the owner, 2026-12-01: the quarter read thin beside it) ----
{

    // banners down the inside of the tall walls, in the quarter's purple, and ghost light between them
    var bannerPurple = new UnityEngine.Color(0.80f, 0.45f, 1.5f);
    var n = 0;
    void Banner(UnityEngine.Vector3 at, float yaw)
    {
        var b = Put(DF + "Props/SM_Prop_Banner_0" + (1 + n % 5) + ".prefab", at, yaw, 1.5f, props, 3.1f);
        TintAll(b, bannerPurple, "Banner");
        if (n % 3 == 0) Lamp(at + UnityEngine.Vector3.up * 4.2f + UnityEngine.Quaternion.Euler(0f, yaw, 0f) * UnityEngine.Vector3.forward * 1.2f, teal, 11f, 1.6f, false);
        n++;
    }
    for (var x = X0 + 7.5f; x < X1 - 5f; x += 10f) if (UnityEngine.Mathf.Abs(x) > 9f) Banner(V(x, Z1 - 0.75f), 180f);
    for (var z = Z0 + 7.5f; z < Z1 - 5f; z += 10f) { Banner(V(X0 + 0.75f, z), 90f); Banner(V(X1 - 0.75f, z), 270f); }

    // the citadel itself over the north wall: dark towers the quarter lies under
    var keepStone = new UnityEngine.Color(0.42f, 0.38f, 0.58f);
    foreach (var (x, z, sc, kind) in new[] { (-38f, 17f, 3.6f, 1), (-17f, 13f, 3.0f, 2), (0f, 30f, 5.2f, 3), (17f, 13f, 3.0f, 2), (38f, 17f, 3.6f, 1), (-62f, 4f, 3.2f, 3), (62f, 4f, 3.2f, 3) })
    {
        var t = Put(DF + "Buildings/SM_Bld_Corner_Tower_0" + kind + ".prefab", V(x, Z1 + z), 0f, sc, wallsRoot);
        TintAll(t, keepStone, "Keep");
    }

    // lanterns round the square with strings of pennants between them
    var bunting = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(FK + "Props/SM_Prop_Bunting_01.prefab");
    var ringR = 11.6f;
    UnityEngine.Vector3 RingAt(int i) => mid + UnityEngine.Quaternion.Euler(0f, i * 45f, 0f) * UnityEngine.Vector3.forward * ringR;
    for (var i = 0; i < 8; i++)
    {
        var at = RingAt(i);
        // the four ways through stay open: no post on a street's middle (the posts stand on the diagonals' sides)
        Prop(DF + "Props/SM_Prop_Candle_Stand_02.prefab", at, R() * 360f, 1.9f, 0.6f);
        Put(FV + "Props/SM_Prop_Lantern_03.prefab", at, 0f, 1f, props, 2.6f);
        Lamp(at + UnityEngine.Vector3.up * 3.0f, teal, 8f, 1.7f, false);
    }
    if (bunting)
    {
        for (var i = 0; i < 8; i++)
        {
            var a = RingAt(i); var b = RingAt(i + 1);
            var m = (a + b) * 0.5f;
            var go = Put(FK + "Props/SM_Prop_Bunting_0" + (1 + i % 4) + ".prefab", m, 0f, 1f, props, 3.0f);
            if (!go) continue;
            // along the line between the two posts, as long as that line
            var size = BoundsOf(go).size; var longX = size.x >= size.z; var len = UnityEngine.Mathf.Max(size.x, size.z);
            var dir = (b - a); var yaw = UnityEngine.Mathf.Atan2(dir.x, dir.z) * UnityEngine.Mathf.Rad2Deg + (longX ? 90f : 0f);
            go.transform.rotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
            var k = len > 0.1f ? dir.magnitude / len : 1f;
            go.transform.localScale = new UnityEngine.Vector3(go.transform.localScale.x * (longX ? k : 1f), go.transform.localScale.y, go.transform.localScale.z * (longX ? 1f : k));
            var bb = BoundsOf(go); go.transform.position += new UnityEngine.Vector3(origin.x + m.x - bb.center.x, 0f, origin.z + m.z - bb.center.z);
            TintAll(go, bannerPurple, "Banner");
        }
    }

    // hedges down both sides of the ways north and south of the square: an avenue, not a line on a slab
    foreach (var side in new[] { -1f, 1f })
        for (var z = 22f; z <= 44f; z += 4.4f)
            foreach (var zz in new[] { z, -z })
            {
                var at = V(side * 7.4f, zz);
                if (!Free(at, 1.3f)) continue;
                var h = Put(FV + "Environment/SM_Env_Hedge_0" + Pick(1, 2) + ".prefab", at, 90f, 1f, props);
                Violet(h);
                Block(at, 1.2f, 3.6f, 0f, 1.2f);
            }
    // tufts and wild flowers in the yards (never on the square or the four ways), in the dusk's violet
    var tufts = 0; var tries = 0;
    while (tufts < 90 && tries++ < 1500)
    {
        var at = V(X0 + 2f + R() * (X1 - X0 - 4f), Z0 + 2f + R() * (Z1 - Z0 - 4f));
        if (UnityEngine.Mathf.Abs(at.x) < 6f || UnityEngine.Mathf.Abs(at.z) < 6f || at.magnitude < 21f || !Free(at, 0.9f)) continue;
        var g = Put(FV + "Environment/" + Pick("SM_Env_Grass_Blob_01", "SM_Env_Grass_Blob_02", "SM_Env_Grass_Blob_03", "SM_Env_Grass_02", "SM_Env_Flowers_01", "SM_Env_Flowers_02", "SM_Env_Bush_01") + ".prefab", at, R() * 360f, 0.8f + R() * 0.6f, props);
        TintWhere(g, flowerViolet, "Violet", (r, m) => !m.HasProperty("_Leaf_Base_Color"));
        Violet(g);
        tufts++;
    }
    // candles in clusters at the foot of the walls and by the graves' side of the square
    for (var i = 0; i < 26; i++)
    {
        var onX = i % 2 == 0;
        var at = onX ? V(X0 + 5f + R() * (X1 - X0 - 10f), Z1 - 1.5f) : V(Pick(X0 + 1.5f, X1 - 1.5f), Z0 + 5f + R() * (Z1 - Z0 - 10f));
        if (UnityEngine.Mathf.Abs(at.x) < 9f || !Free(at, 0.6f)) continue;
        for (var k = 0; k < 3; k++) Put(FV + "Props/SM_Prop_Candle_0" + Pick(3, 4, 5) + ".prefab", at + V((R() - 0.5f) * 0.9f, (R() - 0.5f) * 0.9f), R() * 360f, 0.8f + R() * 0.5f, props);
        taken.Add((at, 0.6f));
        if (i % 3 == 0) Lamp(at + UnityEngine.Vector3.up * 0.8f, warm, 4f, 1f, false);
    }
    log.AppendLine("polish: banners " + n + ", tufts " + tufts + ", lights now " + lightCount);
}

// ---- navmesh: from the slab, the walls and the blockers ----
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
UnityEngine.AI.NavMesh.SamplePosition(origin + V(0f, -45f), out var startHit, 3f, -1);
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
    Pose(row, 1, 0f, 60f, -118f, 0f, 0f, 4f);
    Pose(row, 2, 28f, 24f, -56f, 0f, 3f, 0f);
    Pose(row, 3, 12f, 9f, -20f, -4f, 3f, 8f);
    Pose(row, 4, 3f, 7f, 6f, 0f, 9f, 50f);
}
town.Cutscene = cut;
town.TitleColor = new UnityEngine.Color(0.62f, 1f, 0.90f);
town.TitleOutline = new UnityEngine.Color(0.10f, 0.06f, 0.24f);

var scenePath = folder + "/Tower_Lingerwick.unity";
TowerPlaceEdits.AfterBuild(scene, scenePath, log);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath);
UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(main);
log.AppendLine("saved " + scenePath);
} catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-lingerwick-build.txt"), log.ToString());
return null;
