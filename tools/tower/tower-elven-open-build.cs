// The Starfall Court's open places (floor 7, v0.9.9): built as the keep's are (tower-keep-open-build.cs: a terrain, a
// Spawns list, the boss's spot, the arrival, its own navmesh) from a short table of land (a disc, or a strip between two
// points that may climb), with the Elven Realm pack's things on it and its demo's buildings merged into prefabs by
// tower-elven-kit.cs (Assets/World/Tower/Elven). All at night under a starry sky (TowerSky.Stars, shooting stars), cool
// moonlight and warm lanterns, the court gone cold: silver-leaved trees (the pack's materials frosted, FrostOf), star crystals in frost.
//
// The layout's key in %TEMP%/tower-elven-open-layout.txt:
//   SilverStair  "The Silver Stair": white terraces climbing to an arched gate, wide stairs, waterfalls off each terrace
//                into pools and a canal, slim towers, fallen-star crystals in frost (concept floor-a-terraces.jpg)
//   Glade        "The Moonlit Glade": a moonlit ruined garden in a hollow of silver trees, reflecting pools (stepping
//                stones across one), statues, broken columns, falls off a cliff, a fallen star in its crater (floor-c)
//   BoughBridges "The Bough Bridges": long and narrow, stone platforms and bridges round a colossal silver tree's trunk,
//                a star crystal in its bark, mist far below (floor-b-canopy.jpg)
//   StarThrone   "The Starfall Throne": the queen's court on the crown of the highest tree under the open sky (floor boss)
// Land: each piece has a priority; where pieces of different heights meet, the higher priority wins and then the one
// whose edge is farther (so terraces meet in sheer walls and a stair rides over the terrace below it). Pools are cut into
// the land at their own water level (so a terrace can hold one); nothing below a water's level is walkable.
// Scene: Assets/Scenes/Tower/Tower_<key>.unity at (0, 0, -6000). Log: %TEMP%/tower-elven-open-build.txt. Also writes
// %TEMP%/tower-elven-open-shots.txt (tower-capture2.cs). Run with MainWorld active and the editor not playing; then
// tower-audit.cs on the scene. It saves its own scene only. The monster templates are one list near the end.
var tmp = System.IO.Path.GetTempPath();
var log = new System.Text.StringBuilder();
try {
var key = System.IO.File.ReadAllText(System.IO.Path.Combine(tmp, "tower-elven-open-layout.txt")).Trim();
var title = key == "SilverStair" ? "The Silver Stair" : key == "Glade" ? "The Moonlit Glade" : key == "BoughBridges" ? "The Bough Bridges" : key == "StarThrone" ? "The Starfall Throne" : null;
// the places were rebuilt by tower-astra-build.cs (2026-12-15): this would wipe them. Put any file at %TEMP%/tower-elven-open-force.txt to do it anyway
if (!System.IO.File.Exists(System.IO.Path.Combine(tmp, "tower-elven-open-force.txt"))) { System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-elven-open-build.txt"), "refused: the open places are made by tower-astra-build.cs now"); return null; }
if (title == null) { System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-elven-open-build.txt"), "unknown layout '" + key + "'"); return null; }
var stair = key == "SilverStair"; var glade = key == "Glade"; var bough = key == "BoughBridges"; var throne = key == "StarThrone";
var sky = bough || throne;   // high in the trees: the ground falls away into mist

var origin = new UnityEngine.Vector3(0f, 0f, -6000f);
var folder = "Assets/Scenes/Tower";
var sceneName = "Tower_" + key;
var dataFolder = folder + "/" + sceneName;
if (!UnityEditor.AssetDatabase.IsValidFolder(dataFolder)) UnityEditor.AssetDatabase.CreateFolder(folder, sceneName);
var kit = "Assets/World/Tower/Elven/";
var main = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive);
var root = new UnityEngine.GameObject("Tower Floor - " + title);
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
root.transform.position = origin;
var floor = root.AddComponent<TowerFloor>();
floor.Radius = 135f;
// a clear night, deep blue going violet, bright enough that what faces away from the moon is never black; high in the
// trees the air is paler (the mist below lights it)
floor.SkyAmbient = new UnityEngine.Color(0.50f, 0.54f, 0.88f);
floor.EquatorAmbient = new UnityEngine.Color(0.42f, 0.42f, 0.68f);
floor.GroundAmbient = new UnityEngine.Color(0.15f, 0.15f, 0.27f);
floor.FogColor = sky ? new UnityEngine.Color(0.22f, 0.21f, 0.40f) : new UnityEngine.Color(0.12f, 0.11f, 0.28f);
floor.FogDensity = sky ? 0.0042f : 0.0052f;
floor.SunColor = new UnityEngine.Color(0.70f, 0.80f, 1f);
floor.SunIntensity = 1.1f;
floor.SunAngles = new UnityEngine.Vector3(48f, 150f, 0f);
floor.HazeDepth = sky ? 48f : 3f;
if (glade) floor.Fireflies = 1.4f;
if (stair) floor.Fireflies = 0.5f;
if (sky)
{
    // the mist far below: the world's volumetric clouds as a sea under the boughs
    floor.CloudSea = true; floor.CloudSeaTop = -24f; floor.CloudSeaBottom = -70f; floor.CloudSeaCoverage = 0.58f;
    floor.CloudSeaPuff = 48f; floor.CloudSeaDark = 0.3f; floor.CloudSeaBrightness = 0.8f;
}
var skyDome = root.AddComponent<TowerSky>();
skyDome.Zenith = new UnityEngine.Color(0.03f, 0.03f, 0.11f);
skyDome.Horizon = floor.FogColor;
skyDome.Stars = throne ? 1.4f : 1.1f;
skyDome.ShootingStars = throne ? 6f : 3.5f;
var warm = new UnityEngine.Color(1f, 0.74f, 0.46f);
var starCol = new UnityEngine.Color(0.55f, 0.80f, 1f);

// ---- the layout: land, pools, falls, bridges (local to the root) ----
const float size = 300f, height = 130f, baseHeight = 80f;
var lavaY = sky ? -80f : glade ? -4f : -2.2f;    // the lake round the terraces (none in the glade or the trees)
var bed = sky ? -72f : glade ? -5f : -5f;
var craterAt = sky ? 999f : glade ? 104f : 112f;  // where the hills round the place start to rise
var wallRise = glade ? 30f : 34f;
var shore = sky ? 0.35f : glade ? 0.6f : 0.12f;
var land = new System.Collections.Generic.List<(UnityEngine.Vector3 a, UnityEngine.Vector3 b, float ra, float rb, float ha, float hb, float paved, int pri)>();
var pools = new System.Collections.Generic.List<(float x, float z, float hx, float hz, float y, bool stones)>();
var falls = new System.Collections.Generic.List<(float x, float z, float yaw, float width, float drop)>();   // drop: from the land behind it down to the water
var bridges = new System.Collections.Generic.List<(UnityEngine.Vector3 a, UnityEngine.Vector3 b, float ha, float hb)>();
var railRings = new System.Collections.Generic.List<(UnityEngine.Vector3 c, float r, float h, float outward)>();   // railings round the trees' platforms
var walls = new System.Collections.Generic.List<(float x1, float x2, float z, float low, float high)>();   // terrace fronts facing south
var rails = new System.Collections.Generic.List<(float x1, float z1, float x2, float z2, float h1, float h2)>();
var crystals = new System.Collections.Generic.List<(float x, float z, float scale, float frost)>();
UnityEngine.Vector3 V(float x, float z) => new UnityEngine.Vector3(x, 0f, z);
void Strip(float x1, float z1, float x2, float z2, float r, float h1, float h2, float paved = 0f, int pri = 1) => land.Add((V(x1, z1), V(x2, z2), r, r, h1, h2, paved, pri));
void Disc(float x, float z, float r, float h, float paved = 0f, int pri = 1) => land.Add((V(x, z), V(x, z), r, r, h, h, paved, pri));
// a bridge from one round platform's rim to another's (2 m in onto each)
void Bridge(float x1, float z1, float r1, float h1, float x2, float z2, float r2, float h2)
{
    var c1 = V(x1, z1); var c2 = V(x2, z2); var d = (c2 - c1).normalized;
    bridges.Add((c1 + d * (r1 - 2f), c2 - d * (r2 - 2f), h1, h2));
}
var spawnLocal = V(0f, -88f); var bossLocal = V(0f, 60f); var wantSpots = 20;
var craterC = V(0f, 0f); var craterR = 0f;

if (stair)
{
    // four terraces climbing north: the court (0), the canal terrace (8), the garden terrace (16), the gate (24)
    Disc(0f, -86f, 15f, 0f, 15f);
    Strip(-44f, -60f, 44f, -60f, 22f, 0f, 0f);
    Strip(-26f, -60f, 26f, -60f, 16f, 0f, 0f, 16f);
    Strip(-46f, -20f, 46f, -20f, 19f, 8f, 8f);
    Strip(-30f, -20f, 30f, -20f, 6f, 8f, 8f, 5f);
    Strip(-44f, 13f, 44f, 13f, 14f, 16f, 16f);
    Strip(0f, 0f, 0f, 20f, 9f, 16f, 16f, 7f);
    Strip(-30f, 46f, 30f, 46f, 18f, 24f, 24f);
    Strip(-34f, 74f, 34f, 74f, 12f, 24f, 24f);
    Disc(0f, 66f, 24f, 24f, 15f);
    // the stairs: one up the middle to the canal, two at the ends to the gardens, the wide one to the gate
    Strip(0f, -53f, 0f, -38.5f, 7f, 0f, 8f, 7f, 2);
    Strip(-52f, -24f, -52f, -1f, 5f, 8f, 16f, 5f, 2);
    Strip(52f, -24f, 52f, -1f, 5f, 8f, 16f, 5f, 2);
    Strip(0f, 11f, 0f, 27.5f, 8f, 16f, 24f, 8f, 2);
    walls.Add((-44f, 44f, -38.5f, 0f, 8f));
    walls.Add((-46f, 46f, -1f, 8f, 16f));
    walls.Add((-30f, 30f, 27.5f, 16f, 24f));
    // pools at the foot of each wall, falls off the wall's top into them
    pools.Add((-24f, -43.5f, 9f, 3.4f, -0.45f, false)); pools.Add((24f, -43.5f, 9f, 3.4f, -0.45f, false));
    pools.Add((0f, -5.2f, 38f, 2.7f, 7.6f, false));
    pools.Add((-19f, 23.4f, 7f, 2.5f, 15.6f, false)); pools.Add((19f, 23.4f, 7f, 2.5f, 15.6f, false));
    foreach (var x in new[] { -29f, -19f, 19f, 29f }) falls.Add((x, -38.5f, 180f, x < -20f || x > 20f ? 2.4f : 3.2f, 8.4f));
    foreach (var x in new[] { -30f, -12f, 12f, 30f }) falls.Add((x, -1f, 180f, 3f, 8.4f));
    foreach (var x in new[] { -19f, 19f }) falls.Add((x, 27.5f, 180f, 3.6f, 8.4f));
    crystals.Add((-17f, -70f, 1.1f, 7f)); crystals.Add((19f, -66f, 0.9f, 6f)); crystals.Add((-38f, -56f, 0.8f, 5f));
    crystals.Add((40f, -16f, 0.9f, 6f)); crystals.Add((-36f, 12f, 1.0f, 6f)); crystals.Add((24f, 60f, 1.0f, 6f)); crystals.Add((-22f, 74f, 0.8f, 5f));
    spawnLocal = V(0f, -92f); bossLocal = V(0f, 64f); wantSpots = 22;
}
else if (glade)
{
    // the hollow: one wide garden with gentle rises, the hills of silver trees all round
    Disc(0f, -6f, 118f, 0f);
    Disc(-48f, 34f, 18f, 0.9f); Disc(52f, 36f, 16f, 1.1f); Disc(58f, -52f, 14f, 0.7f);
    // the old garden's paths (ruined tiles): up from the arrival, round the crater, out to the pools and the terrace
    Strip(0f, -96f, 0f, -26f, 3.6f, 0f, 0f, 3.2f);
    for (var k = 0; k < 14; k++)
    {
        var a0 = k * 360f / 14f * UnityEngine.Mathf.Deg2Rad; var a1 = (k + 1) * 360f / 14f * UnityEngine.Mathf.Deg2Rad;
        Strip(UnityEngine.Mathf.Sin(a0) * 24f, -2f + UnityEngine.Mathf.Cos(a0) * 24f, UnityEngine.Mathf.Sin(a1) * 24f, -2f + UnityEngine.Mathf.Cos(a1) * 24f, 3f, 0f, 0f, 2.6f);
    }
    Strip(-24f, -2f, -58f, -14f, 3f, 0f, 0f, 2.4f);
    Strip(24f, -2f, 56f, 6f, 3f, 0f, 0f, 2.4f);
    Strip(0f, 22f, 0f, 41f, 3.6f, 0f, 0f, 3.2f);
    // the terrace at the back with its stair, the palace beyond on the hill
    Strip(-44f, 62f, 44f, 62f, 13f, 3.6f, 3.6f);
    Strip(-26f, 62f, 26f, 62f, 6f, 3.6f, 3.6f, 5f);
    Strip(0f, 41f, 0f, 49f, 6f, 0f, 3.6f, 6f, 2);
    walls.Add((-42f, 42f, 49f, 0f, 3.6f));
    // the old garden's paving round its pools and statues, broken up by the grass
    Disc(-42f, -32f, 24f, 0f, 21f); Disc(42f, -22f, 19f, 0f, 16f); Disc(-58f, -8f, 7f, 0f, 6f); Disc(60f, 0f, 7f, 0f, 6f);
    Strip(-30f, 37f, 30f, 37f, 9f, 0f, 0f, 8f);
    pools.Add((-42f, -32f, 17f, 10f, -0.45f, true));
    pools.Add((42f, -22f, 13f, 8f, -0.45f, false));
    pools.Add((-30f, 38f, 8f, 4f, -0.45f, false)); pools.Add((30f, 38f, 8f, 4f, -0.45f, false));
    // the falls off a cliff into the west pool (the Wishing Falls)
    falls.Add((-60f, -36f, 90f, 3.4f, 12.4f)); falls.Add((-60f, -27f, 90f, 2.6f, 12.4f));
    craterC = V(0f, -2f); craterR = 15f;
    crystals.Add((0f, -2f, 3.2f, 24f));
    crystals.Add((-16f, 14f, 0.7f, 4f)); crystals.Add((14f, -16f, 0.6f, 4f)); crystals.Add((21f, 9f, 0.5f, 3f)); crystals.Add((-12f, -20f, 0.5f, 3f));
    spawnLocal = V(0f, -90f); bossLocal = V(0f, -18f); wantSpots = 22;
}
else if (bough)
{
    // platforms round the great tree's trunk, long and narrow, the bridges between them; the trunk at (0, -6)
    Disc(0f, -94f, 14f, 0f, 9f);
    Disc(-14f, -60f, 11f, 2f, 7f);
    for (var k = 0; k < 16; k++)
    {
        var a0 = k * 22.5f * UnityEngine.Mathf.Deg2Rad; var a1 = (k + 1) * 22.5f * UnityEngine.Mathf.Deg2Rad;
        Strip(UnityEngine.Mathf.Sin(a0) * 23f, -6f + UnityEngine.Mathf.Cos(a0) * 23f, UnityEngine.Mathf.Sin(a1) * 23f, -6f + UnityEngine.Mathf.Cos(a1) * 23f, 7.5f, 4f, 4f, 5f);
    }
    Disc(-40f, 10f, 9f, 4f, 5f); Disc(38f, -28f, 8.5f, 3f, 5f);
    Disc(16f, 44f, 12f, 6f, 8f);
    Disc(0f, 86f, 16f, 8f, 11f);
    Bridge(0f, -94f, 14f, 0f, -14f, -60f, 11f, 2f);
    Bridge(-14f, -60f, 11f, 2f, 0f, -6f, 30.5f, 4f);
    Bridge(0f, -6f, 30.5f, 4f, -40f, 10f, 9f, 4f);
    Bridge(0f, -6f, 30.5f, 4f, 38f, -28f, 8.5f, 3f);
    Bridge(0f, -6f, 30.5f, 4f, 16f, 44f, 12f, 6f);
    Bridge(16f, 44f, 12f, 6f, 0f, 86f, 16f, 8f);
    railRings.Add((V(0f, -6f), 29.6f, 4f, 1f)); railRings.Add((V(0f, -6f), 16.4f, 4f, -1f));
    crystals.Add((0f, -24f, 2.2f, 7f)); crystals.Add((-12f, 82f, 0.8f, 4f)); crystals.Add((-42f, 12f, 0.7f, 3f));
    spawnLocal = V(0f, -98f); bossLocal = V(0f, 86f); wantSpots = 18;
}
else
{
    // the crown: a landing, a short bridge, the court of the queen with her dais at the north
    Disc(0f, -84f, 12f, 0f, 8f);
    Disc(0f, -2f, 34f, 3f, 20f);
    Strip(-20f, 22f, 20f, 22f, 7f, 3f, 3f, 5f);
    Disc(0f, 26f, 7f, 4.4f, 7f, 2);
    Strip(0f, 13f, 0f, 19f, 5f, 3f, 4.4f, 5f, 3);
    Bridge(0f, -84f, 12f, 0f, 0f, -2f, 34f, 3f);
    crystals.Add((-18f, 12f, 1.1f, 6f)); crystals.Add((18f, 12f, 1.1f, 6f)); crystals.Add((-22f, -16f, 0.9f, 5f)); crystals.Add((22f, -16f, 0.9f, 5f));
    spawnLocal = V(0f, -88f); bossLocal = V(0f, 4f); wantSpots = 16;
}

float Noise(float x, float z, float s) => UnityEngine.Mathf.PerlinNoise(x * s + 31.7f, z * s + 77.3f);
float Smooth(float t) { t = UnityEngine.Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
// how far inside the land a point is (metres; negative: that far out), the land's height there (the winning piece's:
// the highest priority the point is in, then the farthest from its edge), and how near the middle of a paved way it is
float Inside(float x, float z, out float h, out float paved)
{
    var p = V(x, z); var best = -999f; var bestKey = -99999f; paved = 0f; h = 0f;
    foreach (var s in land)
    {
        var ab = s.b - s.a; var t = ab.sqrMagnitude < 0.001f ? 0f : UnityEngine.Mathf.Clamp01(UnityEngine.Vector3.Dot(p - s.a, ab) / ab.sqrMagnitude);
        var d = (p - (s.a + ab * t)).magnitude;
        var ins = UnityEngine.Mathf.Lerp(s.ra, s.rb, t) - d;
        var k = ins > 0f ? s.pri * 1000f + ins : ins;
        if (k > bestKey) { bestKey = k; h = UnityEngine.Mathf.Lerp(s.ha, s.hb, t); }
        if (ins > best) best = ins;
        if (s.paved > 0f) paved = UnityEngine.Mathf.Max(paved, UnityEngine.Mathf.Clamp01((s.paved - d) / 1.2f));
    }
    best += ((Noise(x, z, 0.11f) - 0.5f) * 2.6f + (Noise(x + 50f, z, 0.31f) - 0.5f) * 1.0f) * shore;
    return best;
}
// a pool's signed distance (negative inside; a rounded rectangle) and its water's level
float PoolSd(float x, float z, out float wy, out int which)
{
    var best = 999f; wy = 0f; which = -1;
    for (var i = 0; i < pools.Count; i++)
    {
        var pl = pools[i];
        var qx = UnityEngine.Mathf.Abs(x - pl.x) - (pl.hx - 1.5f); var qz = UnityEngine.Mathf.Abs(z - pl.z) - (pl.hz - 1.5f);
        var sd = new UnityEngine.Vector2(UnityEngine.Mathf.Max(qx, 0f), UnityEngine.Mathf.Max(qz, 0f)).magnitude + UnityEngine.Mathf.Min(UnityEngine.Mathf.Max(qx, qz), 0f) - 1.5f;
        if (sd < best) { best = sd; wy = pl.y; which = i; }
    }
    return best;
}
float GroundAt(float x, float z)
{
    var ins = Inside(x, z, out var h, out _);
    float y;
    if (ins >= 0f) y = h + (Noise(x, z, 0.22f) - 0.5f) * (glade ? 0.5f : 0.16f) * UnityEngine.Mathf.Clamp01(ins / 3f) - (sky ? (1f - Smooth(ins / 1.2f)) * 0.3f : 0f);
    else y = UnityEngine.Mathf.Lerp(h - 0.3f, bed, Smooth(-ins / (sky ? 5f : 2.5f + UnityEngine.Mathf.Max(0f, h) * 0.3f)));
    if (glade) y += (Noise(x + 9f, z - 4f, 0.03f) - 0.5f) * 1.2f * UnityEngine.Mathf.Clamp01(ins / 6f);
    // the glade's crater: a bowl where the star fell, its rim thrown up
    if (craterR > 0f)
    {
        var d = (V(x, z) - craterC).magnitude + (Noise(x, z, 0.2f) - 0.5f) * 2.4f;
        y -= 2.8f * (1f - Smooth(d / craterR));
        y += 0.7f * UnityEngine.Mathf.Max(0f, 1f - UnityEngine.Mathf.Abs(d - craterR) / 3.5f);
    }
    var sd = PoolSd(x, z, out var wy, out _);
    if (sd < 0.6f) y = UnityEngine.Mathf.Min(y, UnityEngine.Mathf.Lerp(wy + 0.25f, wy - 1.5f, Smooth((0.6f - sd) / 1.4f)));
    if (!sky)
    {
        // the hollow's wall, rough and stepped
        var r = UnityEngine.Mathf.Sqrt(x * x + z * z) + (Noise(x, z, 0.035f) - 0.5f) * 22f;
        var wall = Smooth((r - craterAt) / 30f);
        if (wall > 0f) y = UnityEngine.Mathf.Max(y, bed + wall * wallRise + (Noise(x, z, 0.09f) - 0.5f) * 6f * wall);
    }
    return y;
}
UnityEngine.Vector3 OnGround(float x, float z) => origin + new UnityEngine.Vector3(x, GroundAt(x, z), z);
bool OnBridge(UnityEngine.Vector3 p, float margin)
{
    foreach (var b in bridges)
    {
        var ab = b.b - b.a; var t = UnityEngine.Mathf.Clamp01(UnityEngine.Vector3.Dot(p - b.a, ab) / ab.sqrMagnitude);
        if ((p - (b.a + ab * t)).magnitude < 3.2f + margin) return true;
    }
    return false;
}
// a bridge's ends: from the rim of the land at one end to the rim at the other (each end 2 m in onto its land)
(UnityEngine.Vector3 a, UnityEngine.Vector3 b) BridgeEnds((UnityEngine.Vector3 a, UnityEngine.Vector3 b, float ha, float hb) br) => (br.a, br.b);

// ---- terrain layers: the meadow pack's grass, flowers and moss (our grass grows on them), the pale paving, the pale
// rock of the walls and cliffs, the pools' mud, frost round the star crystals, and the glade's ruined tiles ----
UnityEngine.Texture2D Tex(string path) { var t = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(path); if (!t) log.AppendLine("missing texture " + path); return t; }
UnityEngine.TerrainLayer Meadow(string n) { var l = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.TerrainLayer>("Assets/PolygonNatureBiomes/PNB_Meadow_Forest/Terrain/Terrain_Meadow_" + n + ".terrainlayer"); if (!l) log.AppendLine("missing layer " + n); return l; }
UnityEngine.TerrainLayer Layer(string name, UnityEngine.Texture2D diffuse, UnityEngine.Texture2D normal, float tile, UnityEngine.Color tint)
{
    var path = dataFolder + "/" + name + ".terrainlayer";
    var l = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.TerrainLayer>(path);
    var made = !l;
    if (made) l = new UnityEngine.TerrainLayer();
    l.diffuseTexture = diffuse; l.normalMapTexture = normal; l.tileSize = new UnityEngine.Vector2(tile, tile); l.smoothness = 0.05f;
    l.diffuseRemapMin = UnityEngine.Vector4.zero;
    l.diffuseRemapMax = new UnityEngine.Vector4(tint.r, tint.g, tint.b, 1f);
    if (made) UnityEditor.AssetDatabase.CreateAsset(l, path); else UnityEditor.EditorUtility.SetDirty(l);
    return l;
}
var ERT = "Assets/PolygonElvenRealm/Textures/";
var lGrass = Meadow("Grass_01"); var lFlowers = Meadow("Grass_Flowers_01"); var lMoss = Meadow("Moss_01");
var lPave = Layer("Paving", Tex(ERT + "Walls/Brick_01.png"), Tex(ERT + "Walls/Brick_Normals_01.png"), 3.2f, new UnityEngine.Color(0.86f, 0.88f, 1f));
var lCliff = Layer("PaleRock", Tex(ERT + "Misc/RockWall_Texture_01.png"), Tex(ERT + "Misc/RockWall_Normals_01.png"), 10f, new UnityEngine.Color(0.92f, 0.94f, 1.05f));
var lBed = Meadow("Mud_01");
var lFrost = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.TerrainLayer>("Assets/Scenes/Tower/Tower_Glacier/Snow.terrainlayer");
var lRuins = Meadow("Ruin_Tiles_01");

// ---- the terrain ----
var res = 513;
var td = new UnityEngine.TerrainData();
td.heightmapResolution = res;
td.size = new UnityEngine.Vector3(size, height, size);
var tdPath = dataFolder + "/Terrain.asset";
UnityEditor.AssetDatabase.DeleteAsset(tdPath);
UnityEditor.AssetDatabase.CreateAsset(td, tdPath);
var heights = new float[res, res];
for (var zi = 0; zi < res; zi++)
    for (var xi = 0; xi < res; xi++)
    {
        var x = xi / (float)(res - 1) * size - size / 2f;
        var z = zi / (float)(res - 1) * size - size / 2f;
        heights[zi, xi] = UnityEngine.Mathf.Clamp01((GroundAt(x, z) + baseHeight) / height);
    }
td.SetHeights(0, 0, heights);
td.terrainLayers = new[] { lGrass, lFlowers, lMoss, lPave, lCliff, lBed, lFrost, lRuins };
var amRes = 512;
td.alphamapResolution = amRes;
var maps = new float[amRes, amRes, 8];
for (var zi = 0; zi < amRes; zi++)
    for (var xi = 0; xi < amRes; xi++)
    {
        var x = (xi + 0.5f) / amRes * size - size / 2f;
        var z = (zi + 0.5f) / amRes * size - size / 2f;
        var ins = Inside(x, z, out _, out var paved);
        var steep = td.GetSteepness((xi + 0.5f) / amRes, (zi + 0.5f) / amRes);
        var w = new float[8];
        w[0] = 0.8f + (Noise(x, z, 0.06f) - 0.5f) * 0.6f;
        w[1] = UnityEngine.Mathf.Clamp01((Noise(x + 19f, z + 7f, 0.07f) - 0.45f) * 3f) * (glade ? 1.6f : 0.7f);
        w[2] = UnityEngine.Mathf.Clamp01((Noise(x - 13f, z + 29f, 0.09f) - 0.5f) * 3f) * 0.8f;
        if (glade) { var pv = paved * 2.6f * UnityEngine.Mathf.Clamp01(0.25f + Noise(x, z, 0.4f) * 1.4f); w[7] = pv; w[3] = pv * 0.25f; }
        else w[3] = paved * 4f;
        w[4] = UnityEngine.Mathf.Clamp01((steep - 34f) / 10f) * 8f + (sky && ins < 0f ? 6f : 0f);
        if (ins < 0f && !sky) w[5] = 3f;
        var sd = PoolSd(x, z, out _, out _);
        if (sd < 0.3f) { w[5] = 8f; w[3] = 0f; w[7] = 0f; w[0] *= 0.1f; w[1] = 0f; }
        else if (sd < 1.6f) { w[3] = 6f; w[0] *= 0.2f; w[1] = 0f; }
        foreach (var c in crystals)
        {
            var d = UnityEngine.Mathf.Sqrt((x - c.x) * (x - c.x) + (z - c.z) * (z - c.z)) + (Noise(x * 2f, z * 2f, 0.25f) - 0.5f) * c.frost * 0.6f;
            if (d < c.frost) w[6] = UnityEngine.Mathf.Max(w[6], (1f - d / c.frost) * 9f);
        }
        if (!sky && ins < -1f && steep < 30f) { w[0] = UnityEngine.Mathf.Max(w[0], 1.2f); w[5] *= 0.6f; }
        var sum = w.Sum();
        for (var k = 0; k < w.Length; k++) maps[zi, xi, k] = w[k] / sum;
    }
td.SetAlphamaps(0, 0, maps);
UnityEditor.EditorUtility.SetDirty(td);
UnityEditor.AssetDatabase.SaveAssets();
var terrainGo = UnityEngine.Terrain.CreateTerrainGameObject(td);
terrainGo.name = "Terrain";
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(terrainGo, scene);
terrainGo.transform.SetParent(root.transform, false);
terrainGo.transform.localPosition = new UnityEngine.Vector3(-size / 2f, -baseHeight, -size / 2f);
var terrain = terrainGo.GetComponent<UnityEngine.Terrain>();
terrain.drawInstanced = true;
terrain.heightmapPixelError = 4f;
terrain.basemapDistance = 400f;

// ---- the water: still and dark, taking the moon; the lake round the terraces and each pool at its own level ----
UnityEngine.Material waterMat;
{
    var matPath = dataFolder + "/Water.mat";
    waterMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matPath);
    if (!waterMat) { waterMat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); UnityEditor.AssetDatabase.CreateAsset(waterMat, matPath); }
    waterMat.SetColor("_BaseColor", new UnityEngine.Color(0.05f, 0.08f, 0.17f));
    waterMat.SetFloat("_Smoothness", 0.7f); waterMat.SetFloat("_Metallic", 0f);
    waterMat.SetFloat("_SpecularHighlights", 0f); waterMat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
    waterMat.EnableKeyword("_EMISSION"); waterMat.SetColor("_EmissionColor", new UnityEngine.Color(0.02f, 0.045f, 0.09f));
    waterMat.globalIlluminationFlags = UnityEngine.MaterialGlobalIlluminationFlags.None;
    UnityEditor.EditorUtility.SetDirty(waterMat);
}
void WaterSheet(string name, float x, float z, float sx, float sz, float y)
{
    var water = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane);
    water.name = name; UnityEngine.Object.DestroyImmediate(water.GetComponent<UnityEngine.Collider>());
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(water, scene);
    water.transform.SetParent(root.transform, false);
    water.transform.localPosition = new UnityEngine.Vector3(x, y, z);
    water.transform.localScale = new UnityEngine.Vector3(sx / 10f, 1f, sz / 10f);
    var wr = water.GetComponent<UnityEngine.MeshRenderer>(); wr.sharedMaterial = waterMat; wr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
}
if (stair) WaterSheet("Water", 0f, 0f, size, size, lavaY);
foreach (var pl in pools) WaterSheet("Pool", pl.x, pl.z, pl.hx * 2f + 0.6f, pl.hz * 2f + 0.6f, pl.y);

// ---- props ----
var rng = new System.Random(key.Length * 7 + 3);
float R() => (float)rng.NextDouble();
T Pick<T>(params T[] of) => of[rng.Next(of.Length)];
var placed = 0;
var ER = "Assets/PolygonElvenRealm/Prefabs/";
string B(string n) => ER + "Buildings/SM_Bld_" + n + ".prefab";
string En(string n) => ER + "Environment/SM_Env_" + n + ".prefab";
string P(string n) => ER + "Props/SM_Prop_" + n + ".prefab";
string Kit(string n) => kit + n + ".prefab";
var props = new UnityEngine.GameObject("Props").transform; props.SetParent(root.transform, false);
var far = new UnityEngine.GameObject("Backdrop").transform; far.SetParent(root.transform, false);
var lights = new UnityEngine.GameObject("Lights").transform; lights.SetParent(root.transform, false);
var fxRoot = new UnityEngine.GameObject("Fx").transform; fxRoot.SetParent(root.transform, false); fxRoot.gameObject.AddComponent<TowerFx>();
var nav = new UnityEngine.GameObject("Walkable").transform; nav.SetParent(root.transform, false);
UnityEngine.Bounds BoundsOf(UnityEngine.GameObject go)
{
    var rs = go.GetComponentsInChildren<UnityEngine.Renderer>().Where(r => !(r is UnityEngine.ParticleSystemRenderer)).ToArray();
    if (rs.Length == 0) return new UnityEngine.Bounds(go.transform.position, UnityEngine.Vector3.zero);
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
}
// a prefab with its footprint's middle over a place and its foot at a height (no colliders unless asked: what blocks
// gets a box)
UnityEngine.GameObject Put(string path, float x, float z, float foot, float yaw, UnityEngine.Vector3 scale, UnityEngine.Transform parent, float pitch = 0f, float roll = 0f, bool keepColliders = false, bool centre = true)
{
    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
    if (!prefab) { log.AppendLine("missing " + path); return null; }
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
    go.transform.SetParent(parent, true);
    go.transform.localScale = UnityEngine.Vector3.Scale(prefab.transform.localScale, scale);
    go.transform.rotation = UnityEngine.Quaternion.Euler(pitch, yaw, roll) * prefab.transform.localRotation;
    go.transform.position = origin + new UnityEngine.Vector3(x, 0f, z);
    if (!keepColliders) foreach (var col in go.GetComponentsInChildren<UnityEngine.Collider>(true)) UnityEngine.Object.DestroyImmediate(col);
    // the court's stone, wood and leaves gone cold
    if (path.Contains("/Buildings/") || path.StartsWith(kit) || path.Contains("SM_Env_Tree")) Frost(go);
    var b = BoundsOf(go);
    if (b.size != UnityEngine.Vector3.zero) go.transform.position += new UnityEngine.Vector3(centre ? origin.x + x - b.center.x : 0f, origin.y + foot - b.min.y, centre ? origin.z + z - b.center.z : 0f);
    else go.transform.position += UnityEngine.Vector3.up * foot;
    placed++;
    return go;
}
UnityEngine.Vector3 One(float s) => UnityEngine.Vector3.one * s;
// the court gone cold: any of the pack's materials (but roofs, glass and flowers) swapped for a frosted copy, made once
// into Assets/World/Tower/Elven/Frost: its texture's greens turned a frosted lilac-white, its woods silver-grey and its
// warm pale stone a cool white (the texture read through a render texture, so its import settings do not matter)
var frostFolder = kit + "Frost";
if (!UnityEditor.AssetDatabase.IsValidFolder(frostFolder)) UnityEditor.AssetDatabase.CreateFolder(kit.TrimEnd('/'), "Frost");
var frosted = new System.Collections.Generic.Dictionary<UnityEngine.Material, UnityEngine.Material>();
UnityEngine.Material FrostOf(UnityEngine.Material m)
{
    if (!m) return m;
    if (frosted.TryGetValue(m, out var done)) return done;
    var n = m.name;
    var roof = n.Contains("Roof");
    if (n.Contains("Glass") || n.Contains("Flower") || n.Contains("Emiss") || n.StartsWith("Frost_") || !m.HasProperty("_BaseMap") || !m.GetTexture("_BaseMap")) { frosted[m] = m; return m; }
    var matPath = frostFolder + "/Frost_" + n.Replace(" ", "_") + ".mat";
    var fm = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matPath);
    if (!fm)
    {
        var src = m.GetTexture("_BaseMap");
        var texPath = frostFolder + "/Frost_" + src.name.Replace(" ", "_") + ".png";
        if (!System.IO.File.Exists(texPath))
        {
            var rt = UnityEngine.RenderTexture.GetTemporary(src.width, src.height, 0, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB);
            UnityEngine.Graphics.Blit(src, rt);
            var prev = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt;
            var tex = new UnityEngine.Texture2D(src.width, src.height, UnityEngine.TextureFormat.RGBA32, false);
            tex.ReadPixels(new UnityEngine.Rect(0, 0, src.width, src.height), 0, 0);
            UnityEngine.RenderTexture.active = prev; UnityEngine.RenderTexture.ReleaseTemporary(rt);
            var px = tex.GetPixels();
            for (var i = 0; i < px.Length; i++)
            {
                var c = px[i];
                UnityEngine.Color.RGBToHSV(c, out var h, out var sat, out var v);
                // roofs: the pack's reds and purples turned the court's teal (the concepts' roofs)
                if (roof) { if (sat > 0.12f) px[i] = UnityEngine.Color.HSVToRGB(0.47f, UnityEngine.Mathf.Min(0.55f, sat * 0.8f), v * 0.92f); }
                else if (h > 0.18f && h < 0.5f && sat > 0.18f) px[i] = UnityEngine.Color.HSVToRGB(0.69f, 0.05f + sat * 0.07f, UnityEngine.Mathf.Lerp(0.70f, 1f, v));
                else if ((h < 0.16f || h > 0.92f) && sat > 0.3f && v < 0.8f) px[i] = UnityEngine.Color.HSVToRGB(0.62f, 0.08f, UnityEngine.Mathf.Lerp(0.42f, 0.86f, v));
                else if ((h < 0.17f || h > 0.92f) && sat <= 0.3f) px[i] = UnityEngine.Color.HSVToRGB(0.63f, sat * 0.3f, UnityEngine.Mathf.Min(1f, v * 1.06f + 0.04f));
                px[i].a = c.a;
            }
            tex.SetPixels(px); tex.Apply();
            System.IO.File.WriteAllBytes(texPath, UnityEngine.ImageConversion.EncodeToPNG(tex));
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEditor.AssetDatabase.ImportAsset(texPath);
            var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texPath);
            imp.filterMode = src.filterMode; imp.mipmapEnabled = true; imp.SaveAndReimport();
        }
        fm = new UnityEngine.Material(m);
        UnityEditor.AssetDatabase.CreateAsset(fm, matPath);
    }
    // the pack's shader reads _MainTex as well as _BaseMap: both
    var ft = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(frostFolder + "/Frost_" + m.GetTexture("_BaseMap").name.Replace(" ", "_") + ".png");
    fm.SetTexture("_BaseMap", ft); if (fm.HasProperty("_MainTex")) fm.SetTexture("_MainTex", ft);
    UnityEditor.EditorUtility.SetDirty(fm);
    frosted[m] = fm;
    return fm;
}
void Frost(UnityEngine.GameObject go)
{
    if (!go) return;
    foreach (var r in go.GetComponentsInChildren<UnityEngine.MeshRenderer>(true))
    {
        var ms = r.sharedMaterials;
        for (var i = 0; i < ms.Length; i++) ms[i] = FrostOf(ms[i]);
        r.sharedMaterials = ms;
    }
}
// the star crystals' ice: pale blue, glowing a little
var crystalMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(kit + "Star_Crystal.mat");
if (!crystalMat)
{
    crystalMat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));
    UnityEditor.AssetDatabase.CreateAsset(crystalMat, kit + "Star_Crystal.mat");
}
crystalMat.SetColor("_BaseColor", new UnityEngine.Color(0.62f, 0.84f, 1f));
crystalMat.SetFloat("_Smoothness", 0.92f); crystalMat.SetFloat("_Metallic", 0.1f);
crystalMat.EnableKeyword("_EMISSION"); crystalMat.SetColor("_EmissionColor", new UnityEngine.Color(0.22f, 0.50f, 0.95f) * 1.6f);
crystalMat.globalIlluminationFlags = UnityEngine.MaterialGlobalIlluminationFlags.None;
UnityEditor.EditorUtility.SetDirty(crystalMat);
// the stairs' stone (made once, shared)
var stepMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(kit + "Elven_Steps.mat");
if (!stepMat)
{
    stepMat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));
    UnityEditor.AssetDatabase.CreateAsset(stepMat, kit + "Elven_Steps.mat");
}
stepMat.SetTexture("_BaseMap", Tex(ERT + "Walls/Brick_01.png"));
stepMat.SetTexture("_BumpMap", Tex(ERT + "Walls/Brick_Normals_01.png")); stepMat.EnableKeyword("_NORMALMAP");
stepMat.SetColor("_BaseColor", new UnityEngine.Color(0.90f, 0.92f, 1.04f)); stepMat.SetFloat("_Smoothness", 0.12f);
UnityEditor.EditorUtility.SetDirty(stepMat);

var blockers = new System.Collections.Generic.List<(UnityEngine.Vector3 at, float r)>();
void Block(float x, float z, float w, float d, float yaw, float h = 2f, float y = float.NaN)
{
    var c = new UnityEngine.GameObject("Blocker"); c.transform.SetParent(nav, false);
    c.transform.position = (float.IsNaN(y) ? OnGround(x, z) : origin + new UnityEngine.Vector3(x, y, z)) + UnityEngine.Vector3.up * (h / 2f - 0.3f); c.transform.rotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
    c.AddComponent<UnityEngine.BoxCollider>().size = new UnityEngine.Vector3(w, h, d);
    blockers.Add((V(x, z), UnityEngine.Mathf.Max(w, d) * 0.6f + 1f));
}
var taken = new System.Collections.Generic.List<(UnityEngine.Vector3 at, float r)>();
bool Free(float x, float z, float r, float inside, bool onPaving = false)
{
    var p = V(x, z);
    var ins = Inside(x, z, out _, out var paved);
    if (ins < inside) return false;
    if (!onPaving && paved > 0.05f) return false;
    if (PoolSd(x, z, out _, out _) < r + 0.8f) return false;
    if (OnBridge(p, r)) return false;
    if ((p - spawnLocal).magnitude < 7f + r || (p - bossLocal).magnitude < 9f + r) return false;
    foreach (var t in taken) if ((t.at - p).magnitude < t.r + r) return false;
    return true;
}
UnityEngine.GameObject Stand(string path, float x, float z, float yaw, float scale, float radius, float blockW, float blockD = 0f, float sink = 0f, float inside = 2.5f, bool onPaving = false)
{
    if (!Free(x, z, radius, inside, onPaving)) return null;
    var go = Put(path, x, z, GroundAt(x, z) - sink, yaw, One(scale), props);
    if (!go) return null;
    taken.Add((V(x, z), radius));
    if (blockW > 0f) Block(x, z, blockW, blockD > 0f ? blockD : blockW, yaw);
    return go;
}
UnityEngine.GameObject Set(string path, float x, float z, float yaw, float scale, float blockW, float blockD = 0f, float sink = 0f)
{
    var go = Put(path, x, z, GroundAt(x, z) - sink, yaw, One(scale), props);
    if (!go) return null;
    taken.Add((V(x, z), UnityEngine.Mathf.Max(blockW, blockD) * 0.5f + 0.6f));
    if (blockW > 0f) Block(x, z, blockW, blockD > 0f ? blockD : blockW, yaw);
    return go;
}
var lightCount = 0;
void Lamp(UnityEngine.Vector3 local, UnityEngine.Color color, float range, float intensity, bool always)
{
    var l = new UnityEngine.GameObject("Light"); l.transform.SetParent(always ? lights : fxRoot, false); l.transform.position = origin + local;
    var pl = l.AddComponent<UnityEngine.Light>(); pl.type = UnityEngine.LightType.Point; pl.color = color; pl.range = range; pl.intensity = intensity; pl.shadows = UnityEngine.LightShadows.None;
    lightCount++;
}
// an elven lamp post (one lantern or two) with its warm light
bool LampPost(float x, float z, bool force = false, float inside = 1.2f, bool light = true)
{
    var dbl = rng.Next(3) == 0;
    var path = P("Lamp_Post_0" + (dbl ? Pick(3, 4) : Pick(1, 2)));
    var go = force ? Set(path, x, z, R() * 360f, 1.15f, 0.6f) : Stand(path, x, z, R() * 360f, 1.15f, 0.8f, 0.6f, 0f, 0f, inside, true);
    if (!go) return false;
    if (light) Lamp(new UnityEngine.Vector3(x, GroundAt(x, z) + 5.6f, z), warm, 12f, 2.2f, true);
    return true;
}
// a fallen star's shard: a cluster of ice, its light, frost painted round it (the terrain did that)
void Crystal(float x, float z, float scale, bool big = false)
{
    var go = Put("Assets/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Crystals_Cluster_Large_0" + Pick(1, 2, 3, 4) + ".prefab", x, z, GroundAt(x, z) - 0.4f * scale, R() * 360f, One(scale), props, big ? 24f : (R() - 0.5f) * 16f, big ? 8f : (R() - 0.5f) * 16f);
    if (!go) return;
    foreach (var r in go.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) { var ms = r.sharedMaterials; for (var i = 0; i < ms.Length; i++) ms[i] = crystalMat; r.sharedMaterials = ms; }
    taken.Add((V(x, z), 2.2f * scale + 0.6f));
    Block(x, z, 2.6f * scale, 2.6f * scale, 0f);
    Lamp(new UnityEngine.Vector3(x, GroundAt(x, z) + 2.5f * scale, z), starCol, 10f + 6f * scale, big ? 4f : 2.2f, true);
    for (var k = 0; k < 3 + (int)(scale * 2f); k++)
    {
        var a = R() * 360f; var d = (1.6f + R() * 1.6f) * scale;
        var at = V(x, z) + UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * d;
        var s = Put("Assets/PolygonDungeonRealms/Prefabs/Props/SM_Prop_Crystal_0" + Pick(1, 2, 3, 4, 5) + ".prefab", at.x, at.z, GroundAt(at.x, at.z) - 0.15f, R() * 360f, One(0.6f + R() * 0.6f * scale), props, (R() - 0.5f) * 40f, (R() - 0.5f) * 40f);
        if (s) foreach (var r in s.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) { var ms = r.sharedMaterials; for (var i = 0; i < ms.Length; i++) ms[i] = crystalMat; r.sharedMaterials = ms; }
    }
}
UnityEngine.GameObject SilverTree(float x, float z, float scale, float inside = 2.2f, bool force = false)
{
    var name = "Tree_0" + Pick(1, 1, 2, 3);
    var go = force ? Put(En(name), x, z, GroundAt(x, z) - 0.4f, R() * 360f, One(scale), props) : Stand(En(name), x, z, R() * 360f, scale, 1.8f * scale, 1.2f, 0f, 0.4f, inside);
    Frost(go);
    if (go && force) taken.Add((V(x, z), 1.8f * scale));
    return go;
}
// a stair of real steps over a climbing strip (the terrain under it is the slope that is walked; the steps sit half a
// step lower, so feet are never more than a few centimetres off)
UnityEngine.Mesh StepsMesh(float width, float length, float rise, int n)
{
    var vs = new System.Collections.Generic.List<UnityEngine.Vector3>(); var uvs = new System.Collections.Generic.List<UnityEngine.Vector2>(); var ts = new System.Collections.Generic.List<int>();
    void Quad(UnityEngine.Vector3 a, UnityEngine.Vector3 b, UnityEngine.Vector3 c, UnityEngine.Vector3 d, UnityEngine.Vector2 ua, UnityEngine.Vector2 ub, UnityEngine.Vector2 uc, UnityEngine.Vector2 ud)
    {
        var i = vs.Count; vs.Add(a); vs.Add(b); vs.Add(c); vs.Add(d); uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
        ts.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
    }
    var run = length / n; var step = rise / n; var w = width / 2f; const float U = 0.4f;
    for (var i = 0; i < n; i++)
    {
        var z0 = i * run; var z1 = (i + 1) * run; var top = (i + 1) * step;
        var under = UnityEngine.Mathf.Max(-0.8f, top - step - 0.8f);
        // the tread
        Quad(new UnityEngine.Vector3(-w, top, z0), new UnityEngine.Vector3(-w, top, z1), new UnityEngine.Vector3(w, top, z1), new UnityEngine.Vector3(w, top, z0),
            new UnityEngine.Vector2(-w * U, z0 * U), new UnityEngine.Vector2(-w * U, z1 * U), new UnityEngine.Vector2(w * U, z1 * U), new UnityEngine.Vector2(w * U, z0 * U));
        // the riser
        Quad(new UnityEngine.Vector3(-w, under, z0), new UnityEngine.Vector3(-w, top, z0), new UnityEngine.Vector3(w, top, z0), new UnityEngine.Vector3(w, under, z0),
            new UnityEngine.Vector2(-w * U, under * U), new UnityEngine.Vector2(-w * U, top * U), new UnityEngine.Vector2(w * U, top * U), new UnityEngine.Vector2(w * U, under * U));
        // the ends
        Quad(new UnityEngine.Vector3(w, under, z0), new UnityEngine.Vector3(w, top, z0), new UnityEngine.Vector3(w, top, z1), new UnityEngine.Vector3(w, under, z1),
            new UnityEngine.Vector2(z0 * U, under * U), new UnityEngine.Vector2(z0 * U, top * U), new UnityEngine.Vector2(z1 * U, top * U), new UnityEngine.Vector2(z1 * U, under * U));
        Quad(new UnityEngine.Vector3(-w, under, z1), new UnityEngine.Vector3(-w, top, z1), new UnityEngine.Vector3(-w, top, z0), new UnityEngine.Vector3(-w, under, z0),
            new UnityEngine.Vector2(z1 * U, under * U), new UnityEngine.Vector2(z1 * U, top * U), new UnityEngine.Vector2(z0 * U, top * U), new UnityEngine.Vector2(z0 * U, under * U));
    }
    var m = new UnityEngine.Mesh { name = "Steps" };
    m.SetVertices(vs); m.SetUVs(0, uvs); m.SetTriangles(ts, 0); m.RecalculateNormals(); m.RecalculateBounds();
    return m;
}
var stepsAsset = dataFolder + "/Steps.asset";
UnityEditor.AssetDatabase.DeleteAsset(stepsAsset);
UnityEngine.Mesh stepsHolder = null;
foreach (var s in land.Where(s => s.pri >= 2 && UnityEngine.Mathf.Abs(s.hb - s.ha) > 0.5f))
{
    var dir = s.b - s.a; var len = dir.magnitude; dir /= len;
    var rise = s.hb - s.ha; var n = UnityEngine.Mathf.Max(3, UnityEngine.Mathf.RoundToInt(rise / 0.32f));
    var m = StepsMesh(s.ra * 2f - 0.4f, len, rise, n);
    m.name = "Steps " + land.IndexOf(s);
    if (stepsHolder == null) { UnityEditor.AssetDatabase.CreateAsset(m, stepsAsset); stepsHolder = m; } else UnityEditor.AssetDatabase.AddObjectToAsset(m, stepsHolder);
    var go = new UnityEngine.GameObject("Stair"); go.transform.SetParent(props, false);
    go.transform.position = origin + new UnityEngine.Vector3(s.a.x, s.ha - rise / n * 0.5f, s.a.z);
    go.transform.rotation = UnityEngine.Quaternion.LookRotation(dir);
    go.AddComponent<UnityEngine.MeshFilter>().sharedMesh = m;
    go.AddComponent<UnityEngine.MeshRenderer>().sharedMaterial = stepMat;
    // balustrades up both sides, a lamp post at the foot and the top of each side
    var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, dir);
    var pitch = -UnityEngine.Mathf.Atan2(rise, len) * UnityEngine.Mathf.Rad2Deg;
    var yaw = UnityEngine.Mathf.Atan2(dir.x, dir.z) * UnityEngine.Mathf.Rad2Deg;
    foreach (var sd in new[] { -1f, 1f })
    {
        var sloped = len / UnityEngine.Mathf.Cos(pitch * UnityEngine.Mathf.Deg2Rad);
        var pieces = UnityEngine.Mathf.Max(1, UnityEngine.Mathf.RoundToInt(sloped / 2.5f));
        for (var k = 0; k < pieces; k++)
        {
            var t = (k + 0.5f) / pieces;
            var at = s.a + dir * (len * t) + side * sd * (s.ra - 0.15f);
            var y = s.ha + rise * t;
            var rp = Put(B("Railing_01"), at.x, at.z, 0f, yaw + 90f, new UnityEngine.Vector3(sloped / pieces / 2.5f, 1f, 1f), props, 0f, -pitch * (yaw + 90f > 0f ? 1f : 1f));
            if (rp)
            {
                // the railing's length runs along its local x: tilt it about the stair's side axis
                rp.transform.rotation = UnityEngine.Quaternion.LookRotation(dir) * UnityEngine.Quaternion.Euler(pitch, 0f, 0f) * UnityEngine.Quaternion.Euler(0f, 90f, 0f);
                var bb = BoundsOf(rp); rp.transform.position += new UnityEngine.Vector3(origin.x + at.x - bb.center.x, origin.y + y + 0.55f - bb.center.y, origin.z + at.z - bb.center.z);
            }
        }
        var bot = s.a + side * sd * (s.ra + 0.9f) - dir * 0.5f; var topAt = s.b + side * sd * (s.ra + 0.9f) + dir * 1.2f;
        LampPost(bot.x, bot.z, true, 0f);
        LampPost(topAt.x, topAt.z, true, 0f);
    }
}
UnityEditor.AssetDatabase.SaveAssets();

// the terraces' fronts: the pack's arched wall pieces along each, its rail on top
foreach (var wl in walls)
{
    var hgt = wl.high - wl.low;
    for (var x = wl.x1 + 1.25f; x < wl.x2; x += 2.5f)
    {
        // gaps where a stair comes up through the wall
        if (land.Any(s => s.pri >= 2 && UnityEngine.Mathf.Abs(s.b.z - wl.z) < 3f && UnityEngine.Mathf.Abs(s.b.x - x) < s.ra + 0.6f)) continue;
        var piece = Put(B(rng.Next(5) == 0 ? "Wall_Arch_02" : "Wall_Arch_01"), x, wl.z - 0.25f, wl.low - 0.6f, 180f, new UnityEngine.Vector3(1.01f, (hgt + 0.6f) / 6f, 1.2f), props);
        if (piece) foreach (var r in piece.GetComponentsInChildren<UnityEngine.MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        Put(B("Railing_01"), x, wl.z + 0.35f, wl.high, 0f, One(1f), props);
        Block(x, wl.z + 0.35f, 2.5f, 0.5f, 0f, 1.6f, wl.high);
    }
}

// the waterfalls: our own (Synty's does not draw here), off the wall's top into the pool below, foam where it lands
foreach (var f in falls)
{
    var dirF = UnityEngine.Quaternion.Euler(0f, f.yaw, 0f) * UnityEngine.Vector3.forward;
    PoolSd(f.x + dirF.x * 2f, f.z + dirF.z * 2f, out var landWater, out _);
    var top = landWater + f.drop;
    var fallGo = new UnityEngine.GameObject("Waterfall"); fallGo.transform.SetParent(props, false);
    fallGo.transform.SetPositionAndRotation(origin + new UnityEngine.Vector3(f.x, top + 0.05f, f.z), UnityEngine.Quaternion.Euler(0f, f.yaw, 0f));
    var wf = fallGo.AddComponent<TowerWaterfall>(); wf.Width = f.width; wf.Height = f.drop + 0.4f; wf.Reach = 0.9f; wf.Tint = new UnityEngine.Color(0.78f, 0.88f, 1f, 0.8f);
    var foam = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(ER + "FX/FX_Waterfall_Foam_01.prefab");
    if (foam) { var fg = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(foam, scene); fg.transform.SetParent(fxRoot, true); fg.transform.position = origin + new UnityEngine.Vector3(f.x, top - f.drop + 0.1f, f.z) + dirF * 1.2f; fg.transform.localScale = One(f.width / 3f); }
}

// the bridges in the trees: the pack's stone bridge, end pieces and middle ones, rails both sides (and walls the
// walkers cannot step through), a lamp post at each end
foreach (var br in bridges)
{
    var (ea, eb) = BridgeEnds(br);
    var dir = eb - ea; var len = dir.magnitude; dir /= len;
    var yaw = UnityEngine.Mathf.Atan2(dir.x, dir.z) * UnityEngine.Mathf.Rad2Deg;
    var rise = br.hb - br.ha; var pitch = -UnityEngine.Mathf.Atan2(rise, len) * UnityEngine.Mathf.Rad2Deg;
    var n = UnityEngine.Mathf.Max(2, UnityEngine.Mathf.CeilToInt(len / 5f));
    var piece = len / n;
    var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, dir);
    for (var k = 0; k < n; k++)
    {
        var t0 = k * piece; var tm = t0 + piece / 2f;
        var at = ea + dir * tm; var y = br.ha + rise * (tm / len);
        var sc = new UnityEngine.Vector3(1.05f, 1f, (piece + 0.1f) / 5f);
        var go = Put(En("Rock_Bridge_01"), at.x, at.z, 0f, yaw, sc, props, 0f, 0f, true);
        if (go)
        {
            // the piece's deck top is at y 0.2 and runs z 0 to 5: put its middle at the bridge's line
            var q = UnityEngine.Quaternion.LookRotation(dir) * UnityEngine.Quaternion.Euler(pitch, 0f, 0f);
            go.transform.rotation = q;
            go.transform.position = origin + new UnityEngine.Vector3(at.x, y, at.z) - q * UnityEngine.Vector3.Scale(new UnityEngine.Vector3(0f, 0.2f, 2.5f), sc);
        }
    }
    foreach (var sd in new[] { -1f, 1f })
    {
        var pieces = UnityEngine.Mathf.Max(1, UnityEngine.Mathf.RoundToInt(len / 2.5f));
        for (var k = 0; k < pieces; k++)
        {
            var t = (k + 0.5f) / pieces;
            var at = ea + dir * (len * t) + side * sd * 2.35f; var y = br.ha + rise * t;
            var rp = Put(B("Railing_01"), at.x, at.z, 0f, yaw + 90f, new UnityEngine.Vector3(len / pieces / 2.5f, 1f, 1f), props);
            if (rp) { rp.transform.rotation = UnityEngine.Quaternion.LookRotation(dir) * UnityEngine.Quaternion.Euler(pitch, 0f, 0f) * UnityEngine.Quaternion.Euler(0f, 90f, 0f); var bb = BoundsOf(rp); rp.transform.position += new UnityEngine.Vector3(origin.x + at.x - bb.center.x, origin.y + y + 0.55f - bb.center.y, origin.z + at.z - bb.center.z); }
        }
        var wall = new UnityEngine.GameObject("Bridge Rail"); wall.transform.SetParent(nav, false);
        var mid = (ea + eb) * 0.5f;
        wall.transform.position = origin + new UnityEngine.Vector3(mid.x, (br.ha + br.hb) * 0.5f + 0.7f, mid.z) + side * sd * 2.6f;
        wall.transform.rotation = UnityEngine.Quaternion.LookRotation(dir) * UnityEngine.Quaternion.Euler(pitch, 0f, 0f);
        wall.AddComponent<UnityEngine.BoxCollider>().size = new UnityEngine.Vector3(0.4f, 1.6f, len - 3f);
        var lp = ea - dir * 0.6f + side * sd * 3.4f; LampPost(lp.x, lp.z, true, 0f);
        lp = eb + dir * 0.6f + side * sd * 3.4f; LampPost(lp.x, lp.z, true, 0f);
    }
}

// railings round the trees' platforms (gaps where a bridge comes in), so nothing reads as a cliff edge to walk off
if (sky)
{
    foreach (var s in land.Where(s => (s.b - s.a).sqrMagnitude < 0.01f && s.pri == 1)) railRings.Add((s.a, s.ra - 0.9f, s.ha, 1f));
    var bridgeEnds = bridges.SelectMany(b => new[] { b.a, b.b }).ToList();
    foreach (var ring in railRings)
    {
        var c = ring.c; var r = ring.r;
        var count = UnityEngine.Mathf.RoundToInt(2f * UnityEngine.Mathf.PI * r / 2.6f);
        for (var k = 0; k < count; k++)
        {
            var a = k * 360f / count;
            var at = c + UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * r;
            var outv = (at - c) / r * ring.outward;
            if (Inside(at.x + outv.x * 2.5f, at.z + outv.z * 2.5f, out _, out _) > -0.5f) continue;   // more land on: open
            if (bridgeEnds.Any(e => (e - at).magnitude < 4.2f)) continue;
            Put(B("Railing_01"), at.x, at.z, ring.h - 0.05f, a + 90f, One(1.02f), props);
            Block(at.x, at.z, 2.6f, 0.5f, a + 90f, 1.6f, ring.h);
            if (k % 5 == 0) LampPost(at.x - outv.x * 0.9f, at.z - outv.z * 0.9f, true, 0f, k % 10 == 0);
        }
    }
}

// ---- each place's own things ----
if (stair)
{
    // the arched gate at the top, two tall towers flanking it, the palace behind on the hill
    Set(B("Arch_01"), 0f, 88f, 0f, 2.3f, 0f);
    Block(-6.5f, 88f, 2.2f, 4.6f, 0f, 4f); Block(6.5f, 88f, 2.2f, 4.6f, 0f, 4f); Block(0f, 89.5f, 12f, 1f, 0f, 3f);
    var fx = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(ER + "FX/FX_Rune_Doorway_01.prefab");
    if (fx) { var g = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(fx, scene); g.transform.SetParent(fxRoot, true); g.transform.position = OnGround(0f, 88f) + UnityEngine.Vector3.up * 0.1f; g.transform.localScale = One(2.3f); }
    Lamp(new UnityEngine.Vector3(0f, 31f, 86f), starCol, 18f, 2.4f, true);
    foreach (var sd in new[] { -1f, 1f })
    {
        Set(Kit("Tower_Tall2"), sd * 36f, 78f, sd < 0 ? 90f : 270f, 1f, 9f, 9f);
        Set(Kit("Tower_Slim"), sd * 60f, -26f, sd < 0 ? 45f : 315f, 1f, 8f, 8f);
        Set(Kit("Tower_Low"), sd * 50f, 16f, sd < 0 ? 90f : 270f, 1f, 9f, 9f);
    }
    Put(Kit("Palace"), 0f, 134f, GroundAt(0f, 120f) - 4f, 180f, One(1.15f), far);
    // banners down the gate's towers
    foreach (var sd in new[] { -1f, 1f }) Set(B("Flag_Wall_01"), sd * 11f, 86f, 0f, 1.6f, 0f);
    // gardens on the terraces' ends and edges: silver trees, hedges, flowerbeds, benches
    foreach (var (x, z, sc) in new[] { (-36f, -64f, 1.5f), (36f, -58f, 1.4f), (-56f, -10f, 1.3f), (-38f, 20f, 1.6f), (36f, 18f, 1.5f), (-30f, 62f, 1.4f), (32f, 54f, 1.3f), (-50f, -64f, 1.2f), (52f, -64f, 1.25f) })
        SilverTree(x, z, sc, 1.6f);
    var beds = 0; var tries = 0;
    while (beds < 30 && tries++ < 4000)
    {
        var x = (R() - 0.5f) * 140f; var z = -90f + R() * 180f;
        if (Stand(Pick(P("Flowerbed_0" + Pick(1, 2, 3, 4, 5)), En("Hedge_Bush_0" + Pick(1, 2, 3, 4)), En("Bushes_0" + Pick(1, 2)), P("Bench_Seat_01"), P("Pot_Plant_0" + Pick(1, 2, 3)), P("Vase_0" + Pick(1, 3, 5))), x, z, R() * 360f, 1.4f, 1.4f, 1.2f, 0f, 0f, 1.6f)) beds++;
    }
    // lamp posts along each terrace
    foreach (var (x1, x2, z) in new[] { (-40f, 40f, -76f), (-56f, 56f, -32f), (-54f, 54f, 6f), (-38f, 38f, 36f), (-30f, 30f, 72f) })
        for (var x = x1; x <= x2; x += 13f) LampPost(x, z + (R() - 0.5f) * 3f, false, 1.2f);
    // the gate's court: silver trees down its sides, statues by the gate
    foreach (var (x, z) in new[] { (-20f, 44f), (20f, 44f), (-24f, 58f), (24f, 54f), (-42f, 74f), (42f, 74f) }) SilverTree(x, z, 1.3f, 1f, true);
    foreach (var sd in new[] { -1f, 1f })
    {
        Set(P("Statue_Plinth_03"), sd * 11f, 80f, 180f, 2f, 3f, 3.2f);
        Put(P("Statue_0" + (sd < 0 ? 3 : 7)), sd * 11f, 80f, GroundAt(sd * 11f, 80f) + 1.7f, 180f, One(2.2f), props);
    }
    // the court's fountain and a star dial
    Set(P("Fountain_01"), 0f, -70f, 0f, 1.1f, 6.4f, 6.4f, 0.2f);
    Lamp(new UnityEngine.Vector3(0f, 3f, -70f), starCol, 12f, 1.6f, true);
    Set(P("Sun_Dial_01"), -26f, 6f, 30f, 1.6f, 1.6f);
    Set(B("Gazebo_02"), 26f, 6f, 0f, 1.0f, 6f, 6f);
}
else if (glade)
{
    // statues on plinths: two flanking the stair, two by the pools
    foreach (var (x, z, yaw, which) in new[] { (-14f, 42f, 180f, 3), (14f, 42f, 180f, 7), (-58f, -8f, 120f, 1), (60f, 0f, 240f, 5) })
    {
        Set(P("Statue_Plinth_03"), x, z, yaw, 2.4f, 3.6f, 3.8f);
        Put(P("Statue_0" + which), x, z, GroundAt(x, z) + 0.9f * 2.4f - 0.1f, yaw, One(2.6f), props);
        Lamp(new UnityEngine.Vector3(x, GroundAt(x, z) + 1.5f, z) + UnityEngine.Quaternion.Euler(0f, yaw, 0f) * UnityEngine.Vector3.forward * 3f, warm, 9f, 1.4f, false);
    }
    // the fallen star in its crater, rubble round it
    Crystal(0f, -2f, 3.2f, true);
    for (var k = 0; k < 18; k++)
    {
        var a = R() * 360f; var d = craterR * (0.55f + R() * 0.6f);
        var at = craterC + UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * d;
        if ((at - bossLocal).magnitude < 6f) continue;
        // what the star broke: white stone of the old garden, column drums and blocks thrown about
        var rock = rng.Next(2) == 0
            ? Put(B(Pick("Pillar_01b", "Pillar_01c", "Pillar_04")), at.x, at.z, GroundAt(at.x, at.z) - 0.3f, R() * 360f, new UnityEngine.Vector3(1.5f, 0.25f + R() * 0.35f, 1.5f), props, 70f + R() * 30f, (R() - 0.5f) * 40f)
            : Put(B("Wall_Small_01"), at.x, at.z, GroundAt(at.x, at.z) - 0.4f, R() * 360f, new UnityEngine.Vector3(0.35f + R() * 0.3f, 0.5f + R() * 0.4f, 2.5f), props, (R() - 0.5f) * 40f, (R() - 0.5f) * 40f);
        if (rock) Frost(rock);
        if (rock && rng.Next(3) == 0) Block(at.x, at.z, 1.4f, 1.4f, 0f);
    }
    // the cliff at the west the falls come off, and rocks under it
    Put(En("Rock_Cliff_03"), -66f, -31f, GroundAt(-60f, -31f) - 4f, 90f, new UnityEngine.Vector3(1.1f, 1.05f, 1.1f), props);
    Block(-64f, -31f, 9f, 24f, 0f, 6f);
    // ruined arches and walls, broken columns lying in the grass
    foreach (var (x, z, yaw) in new[] { (-30f, -66f, 20f), (32f, -70f, -15f), (-70f, 20f, 70f), (72f, -36f, 100f), (-22f, 76f, 0f), (22f, 76f, 0f) })
        Stand(B(Pick("Arch_02", "Arch_03", "Wall_Arch_Large_01")), x, z, yaw, 1.6f, 3.2f, 0f, 0f, 0f, 1f);
    for (var k = 0; k < 14; k++)
    {
        var x = (R() - 0.5f) * 150f; var z = (R() - 0.5f) * 150f;
        if (!Free(x, z, 2.2f, 3f)) continue;
        var lying = rng.Next(2) == 0;
        var col = Put(B("Pillar_01a"), x, z, GroundAt(x, z) - (lying ? 0.35f : 0.1f), R() * 360f, new UnityEngine.Vector3(1.7f, lying ? 1.8f : 0.6f + R() * 0.9f, 1.7f), props, lying ? 88f : 0f);
        taken.Add((V(x, z), 2.2f)); Block(x, z, lying ? 1.4f : 1.4f, lying ? 5f : 1.4f, col ? col.transform.eulerAngles.y : 0f);
    }
    // the terrace's colonnade of arches at the back, the palace on the hill behind
    for (var x = -36f; x <= 36f; x += 9f) if (UnityEngine.Mathf.Abs(x) > 8f) Set(B("Arch_01"), x, 72f, 0f, 1.15f, 1.2f);
    Put(Kit("Palace"), 0f, 118f, GroundAt(0f, 108f) - 6f, 180f, One(1.25f), far);
    foreach (var sd in new[] { -1f, 1f }) Put(Kit("Tower_Tall"), sd * 56f, 104f, GroundAt(sd * 56f, 104f) - 4f, 180f, One(1.1f), far);
    Set(B("Gazebo_02"), 52f, 38f, 200f, 1.15f, 6.4f, 6.4f);
    Lamp(new UnityEngine.Vector3(52f, GroundAt(52f, 38f) + 4f, 38f), warm, 12f, 2f, true);
    // the stepping stones across the west pool
    {
        var pl = pools[0];
        for (var z = pl.z - pl.hz - 0.6f; z <= pl.z + pl.hz + 0.6f; z += 1.35f)
        {
            var x = pl.x + UnityEngine.Mathf.Sin(z * 0.35f) * 1.2f;
            var stone = new UnityEngine.GameObject("Stepping Stone"); stone.transform.SetParent(nav, false);
            stone.transform.position = origin + new UnityEngine.Vector3(x, pl.y + 0.1f, z);
            stone.AddComponent<UnityEngine.BoxCollider>().size = new UnityEngine.Vector3(1.9f, 0.2f, 1.25f);
            Put(En("Footpath_Stone_0" + Pick(2, 4, 5)), x, z, pl.y - 0.05f, R() * 20f - 10f + 90f, new UnityEngine.Vector3(1.6f, 1.5f, 2.3f), props);
        }
    }
    // columns at the corners of the two big pools, some of them broken, a lantern's glow at their feet
    foreach (var pl in pools.Take(2))
        foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
        {
            var x = pl.x + sx * (pl.hx + 2.2f); var z = pl.z + sz * (pl.hz + 2.2f);
            if (!Free(x, z, 1.2f, 0f)) continue;
            var col = Put(B(Pick("Pillar_04", "Pillar_01b", "Pillar_01c", "Pillar_05")), x, z, GroundAt(x, z) - 0.1f, R() * 360f, new UnityEngine.Vector3(1.6f, 1.3f + R() * 0.5f, 1.6f), props);
            if (col) Frost(col);
            taken.Add((V(x, z), 1.4f)); Block(x, z, 1.3f, 1.3f, 0f);
            if (rng.Next(2) == 0) Lamp(new UnityEngine.Vector3(x, GroundAt(x, z) + 1.2f, z), warm, 7f, 1.1f, false);
        }
    // lily pads and lanterns floating in the pools
    // a ring of silver trees round the hollow, more by the pools; hedges and flowers along the paths
    for (var k = 0; k < 34; k++)
    {
        var a = k * (360f / 34f) + R() * 6f; var rr = 82f + R() * 20f;
        var at = UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * rr;
        if (at.z > 70f && UnityEngine.Mathf.Abs(at.x) < 50f) continue;
        SilverTree(at.x, at.z - 6f, 1.3f + R() * 0.6f, 0.5f);
    }
    foreach (var (x, z) in new[] { (-30f, -50f), (-54f, -46f), (28f, -40f), (58f, -12f), (-40f, 18f), (40f, 22f), (-62f, 40f), (66f, 50f) }) SilverTree(x, z, 1.2f + R() * 0.4f, 1.5f);
    var beds = 0; var tries = 0;
    while (beds < 46 && tries++ < 5000)
    {
        var x = (R() - 0.5f) * 170f; var z = (R() - 0.5f) * 170f;
        if (Inside(x, z, out _, out var pv) < 3f || pv > 0.01f) continue;
        if (Inside(x + 4f, z, out _, out var pv2) < 0f) continue;
        var near = pv2 > 0f || land.Any(s => s.paved > 0f && UnityEngine.Mathf.Abs((V(x, z) - (s.a + (s.b - s.a) * UnityEngine.Mathf.Clamp01(UnityEngine.Vector3.Dot(V(x, z) - s.a, s.b - s.a) / UnityEngine.Mathf.Max(0.01f, (s.b - s.a).sqrMagnitude)))).magnitude) < s.paved + 3f);
        if (!near && rng.Next(3) != 0) continue;
        if (Stand(Pick(En("Hedge_Bush_0" + Pick(1, 2, 3, 4, 5, 6)), En("Hedge_Shrub_0" + Pick(1, 2, 3, 4)), En("Bushes_0" + Pick(1, 2, 3)), P("Flowerbed_0" + Pick(1, 3, 4)), En("Flowers_Clump_0" + Pick(1, 2, 3))), x, z, R() * 360f, 1.3f + R() * 0.3f, 1.3f, 1f, 0f, 0.05f, 2f)) beds++;
    }
    for (var k = 0; k < 16; k++) { var a = k * 22.5f; var at = craterC + UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * 28.6f; if (k % 2 == 0) LampPost(at.x, at.z, false, 1f); }
    foreach (var (x, z) in new[] { (-4.5f, -80f), (4.5f, -64f), (-4.5f, -48f), (4.5f, -34f), (-4.5f, 30f), (4.5f, 36f), (-40f, -9f), (40f, 2f) }) LampPost(x, z, true, 0f);
}
else if (bough)
{
    // the great tree: the pack's twisted tree, frosted and made colossal, its foot in the mist; a star in its bark
    // made broad as well as tall (the pack's trunk is slim for a tree a city stands in)
    var tree = Put(En("Tree_Glowing_01"), 0f, -6f, -64f, 200f, new UnityEngine.Vector3(12.5f, 10.5f, 12.5f), far);
    // its bark in the pack's atlas is a dark blue too: silver here, like the concept's
    var barkMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(kit + "Silver_Bark.mat");
    if (!barkMat) { barkMat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); UnityEditor.AssetDatabase.CreateAsset(barkMat, kit + "Silver_Bark.mat"); }
    barkMat.SetColor("_BaseColor", new UnityEngine.Color(0.74f, 0.74f, 0.86f)); barkMat.SetFloat("_Smoothness", 0.15f);
    UnityEditor.EditorUtility.SetDirty(barkMat);
    if (tree) foreach (var r in tree.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(_ => barkMat).ToArray();
    var canopy = Put(En("Tree_Glowing_Canopy_01"), 0f, -6f, 0f, 200f, new UnityEngine.Vector3(12.5f, 10.5f, 12.5f), far, 0f, 0f, false, false);
    if (canopy && tree)
    {
        canopy.transform.position = tree.transform.position;
        // its leaves in the pack's atlas are a dark blue: a pale frosted lilac of its own here, glowing a little
        var leafMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(kit + "Silver_Canopy.mat");
        if (!leafMat) { leafMat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); UnityEditor.AssetDatabase.CreateAsset(leafMat, kit + "Silver_Canopy.mat"); }
        leafMat.SetColor("_BaseColor", new UnityEngine.Color(0.84f, 0.84f, 0.98f)); leafMat.SetFloat("_Smoothness", 0.2f);
        leafMat.EnableKeyword("_EMISSION"); leafMat.SetColor("_EmissionColor", new UnityEngine.Color(0.10f, 0.12f, 0.24f));
        leafMat.globalIlluminationFlags = UnityEngine.MaterialGlobalIlluminationFlags.None;
        UnityEditor.EditorUtility.SetDirty(leafMat);
        foreach (var r in canopy.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(_ => leafMat).ToArray();
    }
    Block(0f, -6f, 26f, 26f, 0f, 8f, 4f);
    Crystal(0f, -24f, 2.2f, true);
    // on the platforms: a gazebo, a telescope, benches, flowerbeds, banners, elven houses at the far ends
    Set(B("Gazebo_01"), -42f, 11f, 30f, 1.2f, 5.6f, 5.6f);
    Lamp(new UnityEngine.Vector3(-42f, 7f, 11f), warm, 10f, 1.8f, true);
    Set(P("Telescope_01"), 40f, -30f, 210f, 1.2f, 2.6f, 4f);
    Set(Kit("House_02"), 10f, 98f, 180f, 0.8f, 9f, 9f);
    Set(Kit("Tower_Slim"), -11f, 96f, 160f, 0.9f, 8f, 8f);
    var beds = 0; var tries = 0;
    while (beds < 18 && tries++ < 4000)
    {
        var x = (R() - 0.5f) * 90f; var z = -100f + R() * 200f;
        if (Stand(Pick(P("Flowerbed_0" + Pick(1, 2, 3, 4, 5)), P("Bench_Seat_01"), P("Pot_Plant_0" + Pick(1, 2, 3)), P("Vase_0" + Pick(1, 3, 5)), En("Hedge_Bush_0" + Pick(1, 2))), x, z, R() * 360f, 1.4f, 1.3f, 1.2f, 0f, 0f, 1.8f, true)) beds++;
    }
    // more great trees in the mist, platforms and towers on them; the canopy overhead
    foreach (var (x, z, sc) in new[] { (-120f, 40f, 7.5f), (118f, -50f, 7f), (-96f, -110f, 6.2f), (110f, 96f, 7.8f), (-60f, 150f, 6.5f), (40f, -160f, 6f) })
    {
        var t = Put(En("Tree_Glowing_01"), x, z, -82f, R() * 360f, One(sc), far);
        if (t) foreach (var r in t.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(_ => barkMat).ToArray();
        Put(Kit(Pick("Tower_Slim", "Tower_Low", "House_06")), x + 10f, z, -82f + sc * 9f, R() * 360f, One(1f), far);
    }
    for (var k = 0; k < 10; k++)
    {
        var a = k * 36f + R() * 12f; var at = V(0f, -6f) + UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * (150f + R() * 40f);
        var t = Put(En("Tree_0" + Pick(1, 2)), at.x, at.z, -90f, R() * 360f, One(6f + R() * 2f), far); Frost(t);
    }
}
else
{
    // the queen's dais and throne: the pack's tall chair made a throne, a great arched window behind it
    Set(P("Chair_0" + 2), 0f, 27f, 180f, 2.6f, 2.2f, 2.2f);
    Set(B("Wall_Arch_Large_01"), 0f, 31.5f, 180f, 1.8f, 9f, 1f);
    foreach (var sd in new[] { -1f, 1f })
    {
        Set(P("Pedestal_01"), sd * 5.5f, 26f, 0f, 1.6f, 1f);
        Put(P("Constellation_Rings_01"), sd * 5.5f, 26f, GroundAt(sd * 5.5f, 26f) + 2.8f, R() * 360f, One(1.4f), props);
        Set(B("Flag_Wall_01"), sd * 9f, 31f, 180f, 1.6f, 0f);
    }
    Lamp(new UnityEngine.Vector3(0f, 9f, 24f), starCol, 18f, 3f, true);
    // a ring of arches round the court (open at the bridge), crystals at the four corners of the fight
    for (var a = 22.5f; a < 360f; a += 22.5f)
    {
        if (UnityEngine.Mathf.Abs(UnityEngine.Mathf.DeltaAngle(a, 180f)) < 20f) continue;
        var at = V(0f, -2f) + UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * 31.5f;
        if (at.z > 20f && UnityEngine.Mathf.Abs(at.x) < 14f) continue;
        var arch = Put(B("Arch_01"), at.x, at.z, 2.9f, a, One(1.25f), props);
        Block(at.x, at.z, 8f, 1.4f, a, 3f);
        if (((int)(a / 22.5f)) % 2 == 0) LampPost(at.x * 0.93f, (at.z + 2f) * 0.93f - 2f, true, 0f);
    }
    // the crown's own leaves: great silver trees whose tops ring the court just below it
    for (var k = 0; k < 14; k++)
    {
        var a = k * (360f / 14f) + R() * 8f; var at = V(0f, -2f) + UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * (50f + R() * 16f);
        var t = Put(En("Tree_0" + Pick(1, 2)), at.x, at.z, -6f - 15f * 4.4f + R() * 6f, R() * 360f, One(4.2f + R() * 0.8f), far); Frost(t);
    }
    // the landing's own two lamp posts and a gate
    Set(B("Arch_01"), 0f, -76f, 0f, 1.3f, 0f);
    Block(-3.6f, -76f, 1.4f, 2f, 0f, 3f); Block(3.6f, -76f, 1.4f, 2f, 0f, 3f);
    // the moon and an aurora far off
    var moon = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(ER + "FX/FX_Moon_Plane_01.prefab");
    if (moon) { var g = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(moon, scene); g.transform.SetParent(far, true); g.transform.position = origin + UnityEngine.Quaternion.Euler(-30f, 150f + 180f, 0f) * UnityEngine.Vector3.forward * 420f; g.transform.LookAt(origin); }
}

// round the hollow (not in the trees): silver trees up the hills, elven houses and towers among them
if (!sky)
{
    for (var k = 0; k < 44; k++)
    {
        var a = k * (360f / 44f) + R() * 5f; var rr = craterAt + 6f + R() * 30f;
        var at = UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * rr;
        if (at.z > 90f && UnityEngine.Mathf.Abs(at.x) < 46f) continue;   // the palace stands there
        var t = Put(En("Tree_0" + Pick(1, 1, 2, 3)), at.x, at.z, GroundAt(at.x, at.z) - 0.6f, R() * 360f, One(1.7f + R() * 0.9f), far);
    }
    var homes = new[] { "House_01", "House_02", "House_06", "House_09", "House_11", "Tower_Slim", "Tower_Low" };
    var hk = 0;
    foreach (var a in new[] { 120f, 150f, 210f, 240f, 280f, 75f, 300f, 45f })
    {
        var at = UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * (craterAt + 22f + R() * 14f);
        Put(Kit(homes[hk++ % homes.Length]), at.x, at.z, GroundAt(at.x, at.z) - 1.5f, a + 180f, One(1f), far);
    }
}

// star crystals (all but the glade's and the trunk's big ones, placed above)
foreach (var c in crystals) if (c.scale < 2f) Crystal(c.x, c.z, c.scale);
log.AppendLine("placed " + placed + ", lights " + lightCount + ", blockers " + blockers.Count);

// ---- arrival, boss and monster spots ----
var spawn = new UnityEngine.GameObject("Spawn Point"); spawn.transform.SetParent(root.transform, false);
spawn.transform.position = OnGround(spawnLocal.x, spawnLocal.z);
floor.SpawnPoint = spawn.transform;
var bossPoint = new UnityEngine.GameObject("Boss Point"); bossPoint.transform.SetParent(root.transform, false);
bossPoint.transform.position = OnGround(bossLocal.x, bossLocal.z);
bossPoint.transform.rotation = UnityEngine.Quaternion.LookRotation((spawnLocal - bossLocal).normalized);
floor.BossPoint = bossPoint.transform;
var spawns = new UnityEngine.GameObject("Spawns").transform; spawns.SetParent(root.transform, false);
floor.Spawns = spawns;
var spots = new System.Collections.Generic.List<UnityEngine.Vector3>();
var st = 0;
while (spots.Count < wantSpots && st++ < 20000)
{
    var x = (R() - 0.5f) * 220f; var z = (R() - 0.5f) * 220f; var p = V(x, z);
    if (Inside(x, z, out _, out _) < 3.6f) continue;
    if (PoolSd(x, z, out _, out _) < 2f) continue;
    if (land.Any(s => s.pri >= 2 && UnityEngine.Mathf.Abs(s.hb - s.ha) > 0.5f && (p - (s.a + (s.b - s.a) * UnityEngine.Mathf.Clamp01(UnityEngine.Vector3.Dot(p - s.a, s.b - s.a) / (s.b - s.a).sqrMagnitude))).magnitude < s.ra + 2.5f)) continue;
    if (walls.Any(w => x > w.x1 - 2f && x < w.x2 + 2f && UnityEngine.Mathf.Abs(z - w.z) < 3f)) continue;
    if (craterR > 0f && (p - craterC).magnitude < craterR * 0.45f) continue;
    if (!sky && p.magnitude > craterAt - 14f) continue;   // the hills round the place are not walked
    if (OnBridge(p, 2f)) continue;
    if ((p - spawnLocal).magnitude < 13f) continue;
    if ((p - bossLocal).magnitude < 7f) continue;
    if (blockers.Any(b => (b.at - p).magnitude < b.r)) continue;
    if (taken.Any(t => (t.at - p).magnitude < t.r + 0.5f)) continue;
    if (spots.Any(s => (s - p).magnitude < (st > 12000 ? 5f : 8f))) continue;
    spots.Add(p);
}
foreach (var s in spots)
{
    var go = new UnityEngine.GameObject("Spot"); go.transform.SetParent(spawns, false);
    go.transform.position = OnGround(s.x, s.z);
    go.transform.rotation = UnityEngine.Quaternion.Euler(0f, R() * 360f, 0f);
}
log.AppendLine("spots " + spots.Count + (spots.Count < wantSpots ? " (WANTED " + wantSpots + ")" : ""));

// ---- monster templates, hidden: every model of the floor in every place (the parts' and the gates' needs are in
// docs/tower-floor7-handoff.md; the floor's four new ones are Assets/World/Enemies/Elven/<id>.prefab, tower-monsters.cs)
var templates = new UnityEngine.GameObject("Templates").transform; templates.SetParent(root.transform, false);
templates.gameObject.SetActive(false);
floor.Templates = templates;
var models = new[] { "eldara-elven-soldier", "ravebridge-tormented-soul", "home-cow", "home-bunny", "ironhill-lord-quackers", "ironhill-dragon-white" };
var allEnemies = UnityEngine.Object.FindObjectsByType<EnemyController>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
foreach (var m in models)
{
    var source = allEnemies.FirstOrDefault(x => x.gameObject.scene == main && x.Definition && x.Definition.Definition != null && x.Definition.Definition.Id == m && !x.IsRaidBoss && !x.IsDungeonBoss);
    if (!source) { log.AppendLine("no enemy for " + m); continue; }
    var copy = UnityEngine.Object.Instantiate(source.gameObject);
    copy.name = m;
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(copy, scene);
    copy.transform.SetParent(templates, false);
    copy.transform.localPosition = UnityEngine.Vector3.zero;
    copy.transform.localRotation = UnityEngine.Quaternion.identity;
    copy.SetActive(true);
    copy.GetComponent<EnemyController>().Island = null;
}
foreach (var id in new[] { "elf-knight", "elf-rogue", "elf-oracle", "elf-queen" })
{
    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/World/Enemies/Elven/" + id + ".prefab");
    if (!prefab) { log.AppendLine("no prefab for " + id); continue; }
    var pc = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
    pc.name = id;
    pc.transform.SetParent(templates, false);
    pc.transform.localPosition = UnityEngine.Vector3.zero;
    pc.transform.localRotation = UnityEngine.Quaternion.identity;
}

// ---- navmesh: nothing under a water's level, nothing in the mist, nothing on the hills ----
void NotWalkable(string name, UnityEngine.Vector3 centre, UnityEngine.Vector3 sizeV)
{
    var go = new UnityEngine.GameObject(name); go.transform.SetParent(root.transform, false);
    go.transform.localPosition = centre;
    var v = go.AddComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
    v.size = sizeV; v.center = UnityEngine.Vector3.zero; v.area = 1;
}
if (sky) NotWalkable("Mist Not Walkable", new UnityEngine.Vector3(0f, (bed - 8f - 1.2f) / 2f, 0f), new UnityEngine.Vector3(size + 20f, -1.2f - (bed - 8f), size + 20f));
else
{
    NotWalkable("Water Not Walkable", new UnityEngine.Vector3(0f, (lavaY + 0.9f + bed - 6f) / 2f, 0f), new UnityEngine.Vector3(size + 20f, lavaY + 0.9f - (bed - 6f), size + 20f));
    foreach (var (x, z, w, d) in new[] { (0f, craterAt + 20f, size + 20f, 60f), (0f, -craterAt - 20f, size + 20f, 60f), (craterAt + 20f, 0f, 60f, size + 20f), (-craterAt - 20f, 0f, 60f, size + 20f) })
        NotWalkable("Hills Not Walkable", new UnityEngine.Vector3(x, 30f, z), new UnityEngine.Vector3(w, 140f, d));
}
foreach (var pl in pools)
{
    // a pool with stepping stones only up to its water (the stones stand just above it)
    var top = pl.y + (pl.stones ? 0.05f : 0.35f);
    NotWalkable("Pool Not Walkable", new UnityEngine.Vector3(pl.x, (top + pl.y - 3f) / 2f, pl.z), new UnityEngine.Vector3(pl.hx * 2f - 0.4f, top - (pl.y - 3f), pl.hz * 2f - 0.4f));
}
var surface = root.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
surface.agentTypeID = 0;
surface.collectObjects = Unity.AI.Navigation.CollectObjects.Children;
surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
surface.layerMask = ~0;
surface.defaultArea = 0;
surface.BuildNavMesh();
var navPath = dataFolder + "/NavMesh.asset";
if (surface.navMeshData)
{
    UnityEditor.AssetDatabase.DeleteAsset(navPath);
    UnityEditor.AssetDatabase.CreateAsset(surface.navMeshData, navPath);
    log.AppendLine("navmesh bounds " + surface.navMeshData.sourceBounds);
}
else log.AppendLine("navmesh build gave nothing");
{
    UnityEngine.AI.NavMesh.SamplePosition(spawn.transform.position, out var startHit, 3f, UnityEngine.AI.NavMesh.AllAreas);
    var bad = 0;
    foreach (var target in spots.Select(s => OnGround(s.x, s.z)).Concat(new[] { bossPoint.transform.position }))
    {
        var path = new UnityEngine.AI.NavMeshPath();
        if (!UnityEngine.AI.NavMesh.SamplePosition(target, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas) || !UnityEngine.AI.NavMesh.CalculatePath(startHit.position, hit.position, UnityEngine.AI.NavMesh.AllAreas, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) { bad++; log.AppendLine("  unreachable " + (target - origin)); }
    }
    log.AppendLine("spots and boss not reachable from the arrival: " + bad);
}

// ---- camera spots for the render sheets (tower-capture2.cs) ----
{
    var shots = new System.Text.StringBuilder();
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    string F(float v) => v.ToString("0.#", inv);
    var k = key.ToLowerInvariant();
    shots.AppendLine(k + "-all 0 170 -170 0 0 -5");
    shots.AppendLine(k + "-arrival " + F(spawnLocal.x) + " " + F(GroundAt(spawnLocal.x, spawnLocal.z) + 12f) + " " + F(spawnLocal.z - 16f) + " " + F(spawnLocal.x) + " " + F(GroundAt(spawnLocal.x, spawnLocal.z) + 6f) + " " + F(spawnLocal.z + 30f));
    var mid = (spawnLocal + bossLocal) * 0.5f;
    if (bough) shots.AppendLine(k + "-middle -58 26 -52 0 4 -6");
    else if (throne) shots.AppendLine(k + "-middle 0 16 -72 0 4 -8");
    else shots.AppendLine(k + "-middle " + F(mid.x + 24f) + " " + F(GroundAt(mid.x, mid.z) + 18f) + " " + F(mid.z - 30f) + " " + F(mid.x) + " " + F(GroundAt(mid.x, mid.z) + 2f) + " " + F(mid.z + 6f));
    shots.AppendLine(k + "-boss " + F(bossLocal.x - 6f) + " " + F(GroundAt(bossLocal.x, bossLocal.z) + 16f) + " " + F(bossLocal.z - 30f) + " " + F(bossLocal.x) + " " + F(GroundAt(bossLocal.x, bossLocal.z) + 2f) + " " + F(bossLocal.z));
    shots.AppendLine(k + "-close " + F(bossLocal.x - 4f) + " " + F(GroundAt(bossLocal.x, bossLocal.z) + 3f) + " " + F(bossLocal.z - 14f) + " " + F(bossLocal.x + 4f) + " " + F(GroundAt(bossLocal.x, bossLocal.z) + 3f) + " " + F(bossLocal.z + 10f));
    System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-elven-open-shots.txt"), shots.ToString());
}

// our grass (GrassField with Assets/World/Grass/Tower Grass Profile.asset): the islands' blades, tufts and flowers on
// the meadow layers; its own setting, off in potato mode. Never Synty grass clumps (the owner's GPU rule).
{
    var grassProfile = UnityEditor.AssetDatabase.LoadAssetAtPath<GrassProfile>("Assets/World/Grass/Tower Grass Profile.asset");
    var grassFields = 0;
    if (!grassProfile) log.AppendLine("missing tower grass profile (run tools/tower/tower-grass-profile.cs)");
    else foreach (var go in scene.GetRootGameObjects()) foreach (var t in go.GetComponentsInChildren<UnityEngine.Terrain>(true))
    {
        if (!t.TryGetComponent<GrassField>(out var gf)) gf = t.gameObject.AddComponent<GrassField>();
        gf.Profile = grassProfile;
        grassFields++;
    }
    log.AppendLine("grass fields " + grassFields);
}
var scenePath = folder + "/" + sceneName + ".unity";
TowerPlaceEdits.AfterBuild(scene, scenePath, log);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath);
UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(main);
log.AppendLine("saved " + scenePath);
} catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-elven-open-build.txt"), log.ToString());
return null;
