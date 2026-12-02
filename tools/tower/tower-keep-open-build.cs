// The keep's open places (floor 6, the Moonblossom Keep, v0.9.8): built as the forge's are (tower-forge-open-build.cs:
// a terrain, a Spawns list, the boss's spot, the arrival, its own navmesh) from a short table of land (a disc, or a
// strip between two points that may climb) and bridges, with the Samurai Empire pack's things on it. Where there is no
// land the ground falls to water: a canal or a pond near the land's level, or the moat far below a castle wall.
// Nothing is walkable below the water's level (a NavMeshModifierVolume).
//
// The layout's key in %TEMP%/tower-keep-open-layout.txt:
//   CastleTown   "The Castle Town": a bent street of shops and houses across two canals to the castle's gate
//   Gardens      "The Moon Gardens": a path round a pond, an island with a tea house in its middle, two red bridges
//   CastleWalls  "The Castle Walls": a narrow wall walk that climbs in switchbacks from yard to yard, the moat far below
//   Tenshu       "The Keep's Hall": a stair under a row of torii up to the keep's court (the floor boss's place)
// Scene: Assets/Scenes/Tower/Tower_<key>.unity at (0, 0, -6000). Log: %TEMP%/tower-keep-open-build.txt.
// Run with MainWorld active and the editor not playing; then tower-audit.cs on the scene. It saves its own scene only.
// The monster templates are one list near the end ("monster templates").
var tmp = System.IO.Path.GetTempPath();
var log = new System.Text.StringBuilder();
try {
var key = System.IO.File.ReadAllText(System.IO.Path.Combine(tmp, "tower-keep-open-layout.txt")).Trim();
var title = key == "CastleTown" ? "The Castle Town" : key == "Gardens" ? "The Moon Gardens" : key == "CastleWalls" ? "The Castle Walls" : key == "Tenshu" ? "The Keep's Hall" : null;
if (title == null) { System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-keep-open-build.txt"), "unknown layout '" + key + "'"); return null; }

var origin = new UnityEngine.Vector3(0f, 0f, -6000f);
var folder = "Assets/Scenes/Tower";
var sceneName = "Tower_" + key;
var dataFolder = folder + "/" + sceneName;
if (!UnityEditor.AssetDatabase.IsValidFolder(dataFolder)) UnityEditor.AssetDatabase.CreateFolder(folder, sceneName);
var main = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive);
var root = new UnityEngine.GameObject("Tower Floor - " + title);
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
root.transform.position = origin;
var floor = root.AddComponent<TowerFloor>();
floor.Radius = 135f;
// a moonlit night, bright enough that what faces away from the moon is never black (the citadel's lesson); the gardens
// a little green in the air (the floor's poison), the walls and the keep colder
var gardens = key == "Gardens"; var town = key == "CastleTown"; var high = key == "CastleWalls" || key == "Tenshu";
floor.SkyAmbient = gardens ? new UnityEngine.Color(0.50f, 0.66f, 0.80f) : new UnityEngine.Color(0.54f, 0.60f, 0.86f);
floor.EquatorAmbient = gardens ? new UnityEngine.Color(0.44f, 0.54f, 0.58f) : new UnityEngine.Color(0.46f, 0.48f, 0.64f);
floor.GroundAmbient = new UnityEngine.Color(0.16f, 0.18f, 0.24f);
floor.FogColor = gardens ? new UnityEngine.Color(0.10f, 0.17f, 0.19f) : new UnityEngine.Color(0.10f, 0.12f, 0.22f);
floor.FogDensity = gardens ? 0.0065f : 0.0055f;
floor.SunColor = new UnityEngine.Color(0.66f, 0.78f, 1f);
floor.SunIntensity = 1.05f;
floor.SunAngles = new UnityEngine.Vector3(54f, 160f, 0f);
floor.HazeDepth = 3f;
var skyDome = root.AddComponent<TowerSky>();
skyDome.Zenith = new UnityEngine.Color(0.03f, 0.045f, 0.11f);
skyDome.Horizon = floor.FogColor;
var fireCol = new UnityEngine.Color(1f, 0.62f, 0.30f);
var warm = new UnityEngine.Color(1f, 0.74f, 0.44f);
var mistCol = new UnityEngine.Color(0.50f, 0.95f, 0.72f);

// ---- the layout: land and bridges (local to the root) ----
const float size = 300f, height = 80f, baseHeight = 30f;
// the water's level and its bed: a canal or a pond just under the land, or the moat far below a wall
var lavaY = high ? -11f : -1.1f; var bed = high ? -14f : -3.0f;
const float craterAt = 112f;   // where the hills round the place start to rise
var wallRise = high ? 30f : 20f;
// how uneven the land's edge is: a garden's shore wanders, a built bank or wall hardly does
var shore = gardens ? 1f : 0.22f;
var land = new System.Collections.Generic.List<(UnityEngine.Vector3 a, UnityEngine.Vector3 b, float ra, float rb, float ha, float hb, float paved)>();
var bridges = new System.Collections.Generic.List<(UnityEngine.Vector3 a, UnityEngine.Vector3 b, float h)>();
UnityEngine.Vector3 V(float x, float z) => new UnityEngine.Vector3(x, 0f, z);
void Strip(float ax, float az, float bx, float bz, float ra, float rb, float ha, float hb, float paved = 0f) => land.Add((V(ax, az), V(bx, bz), ra, rb, ha, hb, paved));
void Disc(float x, float z, float r, float h, float paved = 0f) => land.Add((V(x, z), V(x, z), r, r, h, h, paved));
// a bridge from the edge of the land round a toward the edge of the land round b (2.5 m onto each)
void Span(float ax, float az, float ar, float bx, float bz, float br, float h)
{
    var a = V(ax, az); var b = V(bx, bz); var d = (b - a).normalized;
    bridges.Add((a + d * (ar - 2.5f), b - d * (br - 2.5f), h));
}
var spawnLocal = V(0f, -96f); var bossLocal = V(0f, 0f); var wantSpots = 26;
var camps = new System.Collections.Generic.List<UnityEngine.Vector3>();  // where the land widens: more of the monsters stand there
// the streets (CastleTown): strips houses stand along, by their index in the land list
var streets = new System.Collections.Generic.List<int>();
if (key == "CastleTown")
{
    // from the landing in the south up the first street, over a canal, east along the cross street (an alley off it to
    // the west ends at a shrine), north again, over the second canal, and west to the square before the castle's gate
    Disc(0f, -96f, 15f, 0f, 7f);
    streets.Add(land.Count); Strip(0f, -96f, 0f, -70f, 20f, 20f, 0f, 0f, 4.5f);
    Span(0f, -70f, 20f, 0f, -14f, 20f, 0f);
    streets.Add(land.Count); Strip(0f, -14f, 44f, -14f, 20f, 20f, 0f, 0f, 4.5f);
    Strip(0f, -14f, -40f, -14f, 13f, 12f, 0f, 0f, 3f);
    Disc(-46f, -14f, 14f, 0f); camps.Add(V(-46f, -14f));
    streets.Add(land.Count); Strip(44f, -14f, 44f, 18f, 20f, 20f, 0f, 0f, 4.5f);
    Span(44f, 18f, 20f, 44f, 78f, 20f, 0f);
    Disc(44f, 78f, 20f, 0f, 6f); camps.Add(V(44f, 78f));
    streets.Add(land.Count); Strip(44f, 78f, 6f, 82f, 18f, 18f, 0f, 0f, 4.5f);
    Disc(0f, 84f, 24f, 0f, 13f);
    camps.Add(V(22f, -14f));
    spawnLocal = V(0f, -98f); bossLocal = V(0f, 86f); wantSpots = 26;
}
else if (key == "Gardens")
{
    // a path all the way round a pond, an island in the pond's middle with a red bridge to it from the south and one on
    // from it to the north: round by the west, round by the east, or straight over the island
    Disc(0f, -94f, 13f, 0f, 5f);
    Strip(0f, -94f, 0f, -56f, 8f, 8f, 0f, 0f, 2.5f);
    var pond = V(0f, -10f); var ringR = 46f; var ringN = 12;
    for (var k = 0; k < ringN; k++)
    {
        var a0 = UnityEngine.Quaternion.Euler(0f, k * 360f / ringN, 0f) * UnityEngine.Vector3.forward * ringR + pond;
        var a1 = UnityEngine.Quaternion.Euler(0f, (k + 1) * 360f / ringN, 0f) * UnityEngine.Vector3.forward * ringR + pond;
        Strip(a0.x, a0.z, a1.x, a1.z, 9f, 9f, 0f, 0f, 2.5f);
    }
    Disc(-46f, -10f, 15f, 0f); camps.Add(V(-46f, -10f));
    Disc(46f, -10f, 15f, 0f); camps.Add(V(46f, -10f));
    Strip(46f, -10f, 70f, -10f, 8f, 8f, 0f, 0f, 2.5f); Disc(74f, -10f, 12f, 0f);
    Disc(0f, -10f, 15f, 0.4f); camps.Add(V(0f, -10f));
    Span(0f, -56f, 9f, 0f, -10f, 15f, 0.2f);
    Span(0f, -10f, 15f, 0f, 36f, 9f, 0.2f);
    Strip(0f, 36f, 0f, 70f, 8f, 8f, 0f, 0f, 2.5f);
    Disc(0f, 80f, 20f, 0f, 4f);
    spawnLocal = V(0f, -96f); bossLocal = V(0f, 82f); wantSpots = 26;
}
else if (key == "CastleWalls")
{
    // a wall walk that climbs 13 m in four switchbacks, a gate yard at every turn, one gap bridged with timber, the
    // top bailey at the end; the moat is far below on both sides
    Disc(-34f, -92f, 13f, 0f, 6f);
    Strip(-34f, -92f, 30f, -80f, 6f, 6f, 0f, 2.5f, 3.5f);
    Disc(36f, -72f, 13f, 3f, 5f); camps.Add(V(36f, -72f));
    Strip(36f, -72f, -28f, -46f, 6f, 6f, 3f, 5.5f, 3.5f);
    Disc(-34f, -38f, 13f, 6f, 5f); camps.Add(V(-34f, -38f));
    Strip(-34f, -38f, -8f, -24f, 6f, 6f, 6f, 7.5f, 3.5f);
    Span(-8f, -24f, 6f, 18f, -12f, 6f, 7.5f);
    Strip(18f, -12f, 32f, -4f, 6f, 6f, 7.5f, 9f, 3.5f);
    Disc(38f, 4f, 13f, 9.5f, 5f); camps.Add(V(38f, 4f));
    Strip(38f, 4f, -8f, 36f, 6f, 7f, 9.5f, 12.5f, 3.5f);
    Disc(-14f, 50f, 21f, 13f, 12f);
    spawnLocal = V(-36f, -94f); bossLocal = V(-14f, 52f); wantSpots = 24;
}
else
{
    // the keep's court: a landing, a long stair under torii, the court before the keep itself
    Disc(0f, -82f, 12f, 0f, 6f);
    Strip(0f, -82f, 0f, -30f, 8f, 9f, 0f, 6.5f, 5f);
    Disc(0f, 4f, 30f, 6.5f, 25f);
    Disc(0f, 46f, 22f, 6.5f);
    spawnLocal = V(0f, -84f); bossLocal = V(0f, 8f); wantSpots = 18;
}

float Noise(float x, float z, float s) => UnityEngine.Mathf.PerlinNoise(x * s + 31.7f, z * s + 77.3f);
float Smooth(float t) { t = UnityEngine.Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
// how far inside the land a point is (metres; negative: that far out in the lava), the land's height there, and how
// near the middle of a paved way it is (0 to 1)
float Inside(float x, float z, out float h, out float paved)
{
    var p = V(x, z); var best = -999f; var wsum = 0f; var hsum = 0f; paved = 0f; h = 0f;
    foreach (var s in land)
    {
        var ab = s.b - s.a; var t = ab.sqrMagnitude < 0.001f ? 0f : UnityEngine.Mathf.Clamp01(UnityEngine.Vector3.Dot(p - s.a, ab) / ab.sqrMagnitude);
        var d = (p - (s.a + ab * t)).magnitude;
        var ins = UnityEngine.Mathf.Lerp(s.ra, s.rb, t) - d;
        if (ins > best) best = ins;
        var wgt = UnityEngine.Mathf.Max(0f, ins + 5f); wgt *= wgt * wgt;
        wsum += wgt; hsum += wgt * UnityEngine.Mathf.Lerp(s.ha, s.hb, t);
        if (s.paved > 0f) paved = UnityEngine.Mathf.Max(paved, UnityEngine.Mathf.Clamp01((s.paved - d) / 1.5f));
    }
    if (wsum > 0f) h = hsum / wsum;
    // an uneven shore
    best += ((Noise(x, z, 0.11f) - 0.5f) * 2.6f + (Noise(x + 50f, z, 0.31f) - 0.5f) * 1.0f) * shore;
    return best;
}
float GroundAt(float x, float z)
{
    var ins = Inside(x, z, out var h, out _);
    float y;
    if (ins >= 0f) y = h + (Noise(x, z, 0.22f) - 0.5f) * 0.22f * UnityEngine.Mathf.Clamp01(ins / 3f) - (1f - Smooth(ins / 1.6f)) * 0.5f;
    else y = UnityEngine.Mathf.Lerp(h - 0.5f, bed, Smooth(-ins / (3.5f + h * 0.55f)));
    // the crater's wall, rough and stepped
    var r = UnityEngine.Mathf.Sqrt(x * x + z * z) + (Noise(x, z, 0.035f) - 0.5f) * 22f;
    var wall = Smooth((r - craterAt) / 30f);
    if (wall > 0f) y = UnityEngine.Mathf.Max(y, bed + wall * wallRise + (Noise(x, z, 0.09f) - 0.5f) * 6f * wall);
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

// ---- terrain layers: grass or gravel underfoot, moss or dirt in patches, the bank's earth (and the water's bed), the
// paved way, and the pack's fitted stone on anything steep (a castle wall's face) ----
UnityEngine.Texture2D Tex(string path) { var t = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(path); if (!t) log.AppendLine("missing texture " + path); return t; }
var PNB = "Assets/PolygonNatureBiomes/PNB_Meadow_Forest/Terrain/";
var SET = "Assets/Synty/PolygonSamuraiEmpire/Textures/";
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
// (the names are the forge's, whose terrain code this is: base, patches, shore, way, steep)
var lBasalt = gardens ? Layer("Grass", Tex(PNB + "Grass_Texture_01.png"), null, 8f, new UnityEngine.Color(0.62f, 0.80f, 0.70f))
    : town ? Layer("Earth", Tex(SET + "Env/Dirt_01.png"), Tex(SET + "Env/Dirt_01_Normals.png"), 7f, new UnityEngine.Color(0.78f, 0.74f, 0.76f))
    : Layer("Gravel", Tex(SET + "Env/Gravel_01.png"), Tex(SET + "Env/Gravel_01_Normals.png"), 6f, new UnityEngine.Color(0.80f, 0.80f, 0.86f));
var lAsh = gardens ? Layer("Moss", Tex(PNB + "Moss_Texture_01.png"), null, 7f, new UnityEngine.Color(0.60f, 0.78f, 0.66f))
    : Layer("Patches", Tex(SET + "Env/Gravel_02.png"), Tex(SET + "Env/Gravel_02_Normals.png"), 6f, new UnityEngine.Color(0.76f, 0.76f, 0.82f));
var lScorch = Layer("Bank", Tex(SET + "Env/Dirt_02.png"), Tex(SET + "Env/Dirt_02_Normals.png"), 7f, gardens ? new UnityEngine.Color(0.55f, 0.58f, 0.56f) : new UnityEngine.Color(0.60f, 0.60f, 0.66f));
var lRoad = gardens ? Layer("Path", Tex(SET + "Env/Gravel_01.png"), Tex(SET + "Env/Gravel_01_Normals.png"), 5f, new UnityEngine.Color(0.92f, 0.90f, 0.92f))
    : Layer("Cobbles", Tex(SET + "Env/Cobblestone_01.png"), Tex(SET + "Env/Cobblestone_01_Normals.png"), 6f, new UnityEngine.Color(0.84f, 0.84f, 0.92f));
var lCliff = Layer("StoneWall", Tex(SET + "Building/Stone_Wall_Texture_01.png"), Tex(SET + "Building/Stone_Wall_Normals_01.png"), 9f, new UnityEngine.Color(0.72f, 0.74f, 0.84f));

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
td.terrainLayers = new[] { lBasalt, lAsh, lScorch, lRoad, lCliff };
var amRes = 512;
td.alphamapResolution = amRes;
var maps = new float[amRes, amRes, 5];
for (var zi = 0; zi < amRes; zi++)
    for (var xi = 0; xi < amRes; xi++)
    {
        var x = (xi + 0.5f) / amRes * size - size / 2f;
        var z = (zi + 0.5f) / amRes * size - size / 2f;
        var ins = Inside(x, z, out _, out var paved);
        var steep = td.GetSteepness((xi + 0.5f) / amRes, (zi + 0.5f) / amRes);
        var w = new float[5];
        w[0] = 0.55f + (Noise(x, z, 0.06f) - 0.5f) * 0.6f;
        w[1] = UnityEngine.Mathf.Clamp01((Noise(x + 19f, z + 7f, 0.08f) - 0.42f) * 3f) * (ins > 0f ? 1f : 0.2f);
        // scorched and cracked toward the lava, and under it
        w[2] = UnityEngine.Mathf.Clamp01(1f - (ins - 0.5f) / 4.5f) * 1.6f + (ins < 0f ? 2f : 0f);
        w[3] = paved * 2.4f * UnityEngine.Mathf.Clamp01(0.35f + Noise(x, z, 0.35f) * 1.3f);
        w[4] = UnityEngine.Mathf.Clamp01((steep - 30f) / 12f) * 5f;
        if (key == "Tenshu")
        {
            // the Shogun's court: a ring of raked gravel to fight in, a band of fitted stone round it and a second
            // band inside the wall (it was one cobbled mound from rim to rim, and read as a hill in the fight)
            var d = UnityEngine.Vector2.Distance(new UnityEngine.Vector2(x, z), new UnityEngine.Vector2(0f, 4f));
            if (d < 11.2f) { w[0] = 3.2f; w[1] *= 0.3f; w[3] *= 0.12f; }
            else if (d < 12.8f || (d > 24.4f && d < 25.6f)) { w[4] = 4.5f; w[3] *= 0.15f; w[0] *= 0.2f; w[1] = 0f; }
        }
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

// ---- the water: one still, dark sheet that takes the moon (a canal or a pond); under a castle wall the moat's mist ----
{
    var matPath = dataFolder + "/Water.mat";
    var wm = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matPath);
    if (!wm) { wm = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); UnityEditor.AssetDatabase.CreateAsset(wm, matPath); }
    wm.SetColor("_BaseColor", high ? new UnityEngine.Color(0.07f, 0.09f, 0.16f) : gardens ? new UnityEngine.Color(0.035f, 0.10f, 0.11f) : new UnityEngine.Color(0.04f, 0.075f, 0.13f));
    wm.SetFloat("_Smoothness", high ? 0.2f : 0.62f); wm.SetFloat("_Metallic", 0f);
    // no highlight of the moon itself: on still water it was a white disc a third of the pond wide
    wm.SetFloat("_SpecularHighlights", 0f); wm.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
    wm.EnableKeyword("_EMISSION"); wm.SetColor("_EmissionColor", high ? new UnityEngine.Color(0.035f, 0.045f, 0.08f) : gardens ? new UnityEngine.Color(0.012f, 0.045f, 0.04f) : new UnityEngine.Color(0.012f, 0.025f, 0.05f));
    wm.globalIlluminationFlags = UnityEngine.MaterialGlobalIlluminationFlags.None;
    UnityEditor.EditorUtility.SetDirty(wm);
    var water = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane);
    water.name = "Water"; UnityEngine.Object.DestroyImmediate(water.GetComponent<UnityEngine.Collider>());
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(water, scene);
    water.transform.SetParent(root.transform, false);
    water.transform.localPosition = new UnityEngine.Vector3(0f, lavaY, 0f);
    water.transform.localScale = new UnityEngine.Vector3(size / 10f, 1f, size / 10f);
    var wr = water.GetComponent<UnityEngine.MeshRenderer>(); wr.sharedMaterial = wm; wr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
}

// ---- props ----
var rng = new System.Random(key.Length * 7 + 3);
float R() => (float)rng.NextDouble();
T Pick<T>(params T[] of) => of[rng.Next(of.Length)];
var placed = 0;
var SE = "Assets/Synty/PolygonSamuraiEmpire/Prefabs/";
var SEB = SE + "Buildings/SM_Bld_";
var SEP = SE + "Props/SM_Prop_";
var SEE = SE + "Environment/SM_Env_";
var DF = "Assets/Synty/PolygonDarkFortress/Prefabs/";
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
// a prefab with its footprint's middle over a place and its foot at a height (no colliders: what blocks gets a box)
UnityEngine.GameObject Put(string path, float x, float z, float foot, float yaw, UnityEngine.Vector3 scale, UnityEngine.Transform parent, float pitch = 0f, float roll = 0f)
{
    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
    if (!prefab) { log.AppendLine("missing " + path); return null; }
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
    go.transform.SetParent(parent, true);
    go.transform.localScale = UnityEngine.Vector3.Scale(prefab.transform.localScale, scale);
    go.transform.rotation = UnityEngine.Quaternion.Euler(pitch, yaw, roll) * prefab.transform.localRotation;
    go.transform.position = origin + new UnityEngine.Vector3(x, 0f, z);
    foreach (var col in go.GetComponentsInChildren<UnityEngine.Collider>(true)) UnityEngine.Object.DestroyImmediate(col);
    var b = BoundsOf(go);
    if (b.size != UnityEngine.Vector3.zero) go.transform.position += new UnityEngine.Vector3(origin.x + x - b.center.x, origin.y + foot - b.min.y, origin.z + z - b.center.z);
    else go.transform.position += UnityEngine.Vector3.up * foot;
    placed++;
    return go;
}
UnityEngine.Vector3 One(float s) => UnityEngine.Vector3.one * s;
// the pack's pale rock in the place's dark basalt
var tinted = new System.Collections.Generic.Dictionary<string, UnityEngine.Material>();
void Tint(UnityEngine.GameObject go, UnityEngine.Color tint, string tag)
{
    if (!go) return;
    foreach (var r in go.GetComponentsInChildren<UnityEngine.MeshRenderer>(true))
    {
        var ms = r.sharedMaterials;
        for (var i = 0; i < ms.Length; i++)
        {
            var m0 = ms[i]; if (!m0) continue;
            var k = m0.name + tag;
            if (!tinted.TryGetValue(k, out var dm))
            {
                var path = dataFolder + "/" + m0.name.Replace(" ", "_") + "_" + tag + ".mat";
                dm = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
                if (!dm) { dm = new UnityEngine.Material(m0); UnityEditor.AssetDatabase.CreateAsset(dm, path); } else dm.CopyPropertiesFromMaterial(m0);
                var col = dm.HasProperty("_BaseColor") ? dm.GetColor("_BaseColor") : dm.color;
                col = new UnityEngine.Color(col.r * tint.r, col.g * tint.g, col.b * tint.b, col.a);
                if (dm.HasProperty("_BaseColor")) dm.SetColor("_BaseColor", col);
                if (dm.HasProperty("_Color")) dm.SetColor("_Color", col);
                UnityEditor.EditorUtility.SetDirty(dm);
                tinted[k] = dm;
            }
            ms[i] = dm;
        }
        r.sharedMaterials = ms;
    }
}
var basalt = new UnityEngine.Color(0.50f, 0.44f, 0.44f);
var darkRock = new UnityEngine.Color(0.36f, 0.31f, 0.31f);
var blockers = new System.Collections.Generic.List<(UnityEngine.Vector3 at, float r)>();
void Block(float x, float z, float w, float d, float yaw, float h = 2f)
{
    var c = new UnityEngine.GameObject("Blocker"); c.transform.SetParent(nav, false);
    c.transform.position = OnGround(x, z) + UnityEngine.Vector3.up * (h / 2f - 0.3f); c.transform.rotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
    c.AddComponent<UnityEngine.BoxCollider>().size = new UnityEngine.Vector3(w, h, d);
    blockers.Add((V(x, z), UnityEngine.Mathf.Max(w, d) * 0.6f + 1f));
}
var taken = new System.Collections.Generic.List<(UnityEngine.Vector3 at, float r)>();
bool Free(float x, float z, float r, float inside, float lane = 3.2f)
{
    var p = V(x, z);
    var ins = Inside(x, z, out _, out var paved);
    if (ins < inside) return false;
    if (lane > 0f && paved > 0.05f) return false;                      // never on the paved way
    if (OnBridge(p, r)) return false;
    if ((p - spawnLocal).magnitude < 7f + r || (p - bossLocal).magnitude < 9f + r) return false;
    foreach (var t in taken) if ((t.at - p).magnitude < t.r + r) return false;
    return true;
}
// a thing on the land with its footprint blocked
UnityEngine.GameObject Stand(string path, float x, float z, float yaw, float scale, float radius, float blockW, float blockD = 0f, float sink = 0f, float inside = 2.5f)
{
    if (!Free(x, z, radius, inside)) return null;
    var go = Put(path, x, z, GroundAt(x, z) - sink, yaw, One(scale), props);
    if (!go) return null;
    taken.Add((V(x, z), radius));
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
string P(string name) => SEP + name + ".prefab";
string En(string name) => SEE + name + ".prefab";
string Bd(string name) => SEB + name + ".prefab";
// a thing put where it is told to stand, whatever is there (a paved court's own furniture), with its blocker
UnityEngine.GameObject Set(string path, float x, float z, float yaw, float scale, float blockW, float blockD = 0f, float sink = 0f)
{
    var go = Put(path, x, z, GroundAt(x, z) - sink, yaw, One(scale), props);
    if (!go) return null;
    taken.Add((V(x, z), UnityEngine.Mathf.Max(blockW, blockD) * 0.5f + 0.6f));
    if (blockW > 0f) Block(x, z, blockW, blockD > 0f ? blockD : blockW, yaw);
    return go;
}
// a brazier with its fire
bool Brazier(float x, float z, bool big, bool force = false)
{
    var path = P(big ? "Brazier_02" : "Brazier_01");
    var go = force ? Set(path, x, z, R() * 360f, big ? 2.0f : 1.6f, big ? 1.8f : 1.3f) : Stand(path, x, z, R() * 360f, big ? 2.0f : 1.6f, big ? 1.6f : 1.2f, big ? 1.8f : 1.3f, 0f, 0f, 1.5f);
    if (!go) return false;
    var y = GroundAt(x, z);
    var f = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(DF + "FX/FX_Fire_01.prefab");
    if (f) { var fg = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(f, scene); fg.transform.SetParent(fxRoot, true); fg.transform.position = origin + new UnityEngine.Vector3(x, y + (big ? 1.9f : 1.5f), z); fg.transform.localScale = One(big ? 1.0f : 0.7f); }
    Lamp(new UnityEngine.Vector3(x, y + 2.9f, z), fireCol, big ? 15f : 11f, big ? 3.0f : 2.3f, true);
    return true;
}
// a lantern with its glow: a stone one, or a paper one on a post
bool Lantern(float x, float z, bool post, bool force = false, float inside = 1.0f)
{
    var path = P(post ? "Lantern_Post_0" + Pick(1, 2, 3, 4) : "Lantern_Stone_0" + Pick(1, 2, 3, 4));
    var go = force ? Set(path, x, z, R() * 360f, post ? 1.5f : 1.9f, 1.1f) : Stand(path, x, z, R() * 360f, post ? 1.5f : 1.9f, 1f, 1.1f, 0f, 0f, inside);
    if (!go) return false;
    Lamp(new UnityEngine.Vector3(x, GroundAt(x, z) + (post ? 3.3f : 2.2f), z), warm, post ? 11f : 9f, post ? 2.1f : 1.8f, true);
    return true;
}
// a torii over a way: the gate itself, and its two posts blocked
void Torii(float x, float z, float yaw, float scale, int kind = 1)
{
    var go = Put(P("Torii_Gate_0" + kind), x, z, GroundAt(x, z) - 0.1f, yaw, One(scale), props);
    if (!go) return;
    var across = UnityEngine.Quaternion.Euler(0f, yaw, 0f) * UnityEngine.Vector3.right * (2.45f * scale);
    foreach (var sd in new[] { -1f, 1f }) { Block(x + across.x * sd, z + across.z * sd, 0.9f, 0.9f, yaw, 3f); taken.Add((V(x + across.x * sd, z + across.z * sd), 1.2f)); }
}
UnityEngine.GameObject Tree(string name, float x, float z, float scale, float inside = 2.2f)
    => Stand(En(name), x, z, R() * 360f, scale, 2.2f, 1.4f, 0f, 0.35f, inside);
// a building beside a street: its blocker by its own size, turned to the street
UnityEngine.GameObject House(string name, float x, float z, float yaw, float scale = 1f)
{
    // (never at a bridge's head: a house there shut the way over it)
    if (!Free(x, z, 6.2f, 3f) || OnBridge(V(x, z), 10f)) return null;
    var go = Put(SE + "Buildings/Presets/" + name + ".prefab", x, z, GroundAt(x, z) - 0.15f, yaw, One(scale), props);
    if (!go) return null;
    var b = BoundsOf(go);
    Block(x, z, b.size.x - 0.6f, b.size.z - 0.6f, 0f, 4f);
    taken.Add((V(x, z), UnityEngine.Mathf.Max(b.size.x, b.size.z) * 0.5f + 0.8f));
    return go;
}

// ---- the bridges: the pack's arched bridge (15.8 m along its own x; the short timber one 7.6 m), as long as its gap and
// wide enough for a crowd. It is walked on as it is built: its own mesh carries the navmesh over the arch. ----
foreach (var b in bridges)
{
    var dir = (b.b - b.a); var len = dir.magnitude; dir /= len;
    var yaw = UnityEngine.Mathf.Atan2(dir.x, dir.z) * UnityEngine.Mathf.Rad2Deg;
    var mid = (b.a + b.b) * 0.5f;
    var timber = key == "CastleWalls";
    if (timber)
    {
        // over a gap in a castle wall: a flat deck of planks on posts, railed (the pack's short arched bridge, drawn
        // out to the gap's length, could not be walked on)
        var planks = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(SE.Replace("Prefabs/", "Materials/") + "Building/Planks_01.mat");
        var deck = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);
        deck.name = "Bridge Deck"; UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(deck, scene);
        deck.transform.SetParent(nav, false);
        deck.transform.position = origin + new UnityEngine.Vector3(mid.x, b.h - 0.2f, mid.z); deck.transform.rotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
        deck.transform.localScale = new UnityEngine.Vector3(5.6f, 0.4f, len + 3f);
        if (planks) deck.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = planks;
        var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, dir);
        foreach (var sd in new[] { -1f, 1f })
        {
            for (var t = -1.5f + 1.25f; t < len + 1.5f; t += 2.5f)
            {
                var rp = b.a + dir * t + side * sd * 2.7f;
                Put(Bd("Railing_0" + (1 + ((int)t & 1))), rp.x, rp.z, b.h, yaw - 90f, One(1f), props);
            }
            var wall = new UnityEngine.GameObject("Bridge Rail"); wall.transform.SetParent(nav, false);
            wall.transform.position = origin + new UnityEngine.Vector3(mid.x, b.h + 0.6f, mid.z) + side * sd * 2.85f; wall.transform.rotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
            wall.AddComponent<UnityEngine.BoxCollider>().size = new UnityEngine.Vector3(0.4f, 1.4f, len - 2f);
        }
        for (var t = 2f; t < len - 1f; t += 6f)
            foreach (var sd in new[] { -1f, 1f })
            {
                var pp = b.a + dir * t + side * sd * 2.3f;
                Put(Bd("Bridge_Pillar_01"), pp.x, pp.z, b.h - 12.5f, 0f, new UnityEngine.Vector3(1.4f, 3.9f, 1.4f), props);
            }
    }
    else
    {
        var go = Put(Bd("Bridge_01"), mid.x, mid.z, b.h - 0.12f, yaw - 90f, new UnityEngine.Vector3((len + 2.4f) / 15.8f, 0.8f, 1.3f), props);
        if (go)
            foreach (var mf in go.GetComponentsInChildren<UnityEngine.MeshFilter>())
            {
                var mc = mf.gameObject.AddComponent<UnityEngine.MeshCollider>(); mc.sharedMesh = mf.sharedMesh;
            }
    }
    foreach (var (end, sgn) in new[] { (b.a, -1f), (b.b, 1f) })
    {
        var across = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, dir);
        foreach (var sd in new[] { -1f, 1f }) { var at = end + dir * sgn * 1.6f + across * sd * (timber ? 4.6f : 5.2f); Lantern(at.x, at.z, false, false, 0.6f); }
    }
}

// ---- what stands on the land ----
if (town)
{
    // houses and shops down both sides of the streets, their fronts to the way
    var kinds = new[] { "Building_Shop_01", "Building_House_ Small_01", "Building_Shop_03", "Building_House_ Small_03", "Building_Shop_02", "Building_House_ Large_01", "Building_House_ Small_02", "Building_House_ Small_04", "Building_House_ Large_02", "Building_House_ Small_05" };
    var hk = 0;
    foreach (var si in streets)
    {
        var s = land[si]; var ab = s.b - s.a; var len = ab.magnitude; var dir = ab / len; var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, dir);
        for (var t = 4f; t < len + 6f; t += 14.5f)
            foreach (var sd in new[] { -1f, 1f })
            {
                var at = s.a + dir * t + side * sd * 13.2f;
                var toStreet = -side * sd;
                House(kinds[hk++ % kinds.Length], at.x, at.z, UnityEngine.Mathf.Atan2(toStreet.x, toStreet.z) * UnityEngine.Mathf.Rad2Deg);
            }
        // paper lanterns on posts down the street, a stall or a heap of goods before some of the houses
        var n = 0;
        for (var t = 2f; t < len; t += 9f)
        {
            var sd = n++ % 2 == 0 ? 1f : -1f;
            var at = s.a + dir * t + side * sd * 5.4f;
            Lantern(at.x, at.z, true);
            var stallAt = s.a + dir * (t + 4.5f) - side * sd * 6.6f;
            if (rng.Next(2) == 0) Stand(P("Market_Stand_01"), stallAt.x, stallAt.z, UnityEngine.Mathf.Atan2((side * sd).x, (side * sd).z) * UnityEngine.Mathf.Rad2Deg, 1.8f, 1.8f, 4.4f, 1.9f, 0f, 2f);
            else Stand(P(Pick("Sake_Barrel_Stack_01", "StrawBag_Pile_01", "Barrel_01", "Umbrella_01", "Bench_03", "Sign_01", "Sign_03")), stallAt.x, stallAt.z, R() * 360f, 1.8f, 1.2f, 1.6f, 0f, 0f, 2f);
        }
    }
    // the landing, and the alley's end: a little shrine behind its torii, its lanterns, a cherry tree
    Torii(0f, -84f, 0f, 1.9f, 1);
    Lantern(-8f, -100f, false); Lantern(8f, -100f, false);
    Torii(-36f, -14f, 90f, 1.5f, 3);
    Set(Bd("Shrine_01"), -52f, -14f, 90f, 1.9f, 5f, 5.6f);
    Lantern(-46f, -22f, false); Lantern(-46f, -6f, false);
    Tree("Tree_Cherry_Blossom_02", -44f, -24f, 0.9f); Tree("Tree_Cherry_Blossom_01", -50f, -3f, 0.8f);
    Stand(P("Chest_02"), -55f, -20f, 120f, 1.9f, 1.2f, 1.6f, 1.2f);
    // the square before the gate: the castle's gate and its wall across the north, great lanterns, fires
    Put(Bd("Gate_Dobei_03"), 0f, 106f, GroundAt(0f, 106f) - 0.2f, 0f, One(2.6f), far);
    foreach (var sd in new[] { -1f, 1f })
        for (var k = 0; k < 4; k++) Put(Bd("Fence_Dobei_Double_01"), sd * (11.5f + k * 10.4f), 106f, GroundAt(sd * (11.5f + k * 10.4f), 106f) - 0.3f, 0f, One(2.1f), far);
    Block(0f, 105.5f, 110f, 3f, 0f, 4f);
    foreach (var sd in new[] { -1f, 1f })
    {
        Put(SE + "Buildings/Presets/Building_Castle_Tower_0" + (sd < 0 ? 1 : 2) + ".prefab", sd * 30f, 116f, GroundAt(sd * 30f, 116f) - 2f, 180f, One(1.25f), far);
        Brazier(sd * 14f, 98f, true, true); Brazier(sd * 20f, 76f, true, true);
        Lantern(sd * 7f, 100f, false, true);
    }
    Put(SE + "Buildings/Presets/Building_Castle_01.prefab", 0f, 150f, GroundAt(0f, 150f) - 3f, 180f, One(1.5f), far);
    for (var k = 0; k < 7; k++) { var a = k * 51f + 20f; var at = V(0f, 84f) + UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * 20.5f; if (at.z < 98f) Tree("Tree_Cherry_Blossom_0" + Pick(1, 2, 3), at.x, at.z, 0.85f, 1.5f); }
    foreach (var cp in camps) { Brazier(cp.x + 5f, cp.z + 5f, false); Tree("Tree_Maple_01", cp.x - 6f, cp.z + 7f, 0.36f); }
}
else if (gardens)
{
    var gc = V(0f, -10f);
    Torii(0f, -78f, 0f, 1.6f, 1);
    Torii(0f, 60f, 0f, 1.6f, 1);
    // the tea house on the island, to one side of the way over it; its lanterns; a basin
    Set(Bd("Pagola_01"), 8.2f, -10f, 270f, 0.85f, 6.4f, 6.2f, 0.1f);
    Lamp(new UnityEngine.Vector3(8.2f, GroundAt(8.2f, -10f) + 3f, -10f), warm, 13f, 2.6f, true);
    Lantern(-6f, -16f, false, true); Lantern(-6f, -4f, false, true);
    Stand(P("Water_Basin_01"), -8f, -10f, 90f, 2f, 1.1f, 1.4f, 0f, 0f, 1.5f);
    // round the pond: stone lanterns either side of the path, cherry trees on the outer bank, maples and pines inside
    for (var k = 0; k < 12; k++)
    {
        var a = k * 30f + 15f; var q = UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward;
        var o = gc + q * 52.5f; var i2 = gc + q * 40f;
        if (k % 2 == 0) Tree("Tree_Cherry_Blossom_0" + Pick(1, 2, 3), o.x, o.z, 0.9f + R() * 0.25f, 0.8f);
        else Tree(Pick("Tree_Pine_01", "Tree_Pine_02", "Tree_Ginko_01"), o.x, o.z, 1.0f, 0.8f);
        if (k % 3 == 0) Tree("Tree_Maple_0" + Pick(1, 2), i2.x, i2.z, 0.34f, 0.6f);
        var l = gc + UnityEngine.Quaternion.Euler(0f, k * 30f, 0f) * UnityEngine.Vector3.forward * (k % 2 == 0 ? 49.6f : 42.4f);
        Lantern(l.x, l.z, false, false, 0.8f);
    }
    foreach (var cp in camps.Take(2)) { Stand(P("Bench_03"), cp.x + (cp.x < 0 ? -7f : 7f), cp.z + 5f, 90f, 2f, 1.4f, 4.4f, 1.3f); Tree("Tree_Cherry_Blossom_03", cp.x + (cp.x < 0 ? -8f : 8f), cp.z - 7f, 1.0f); }
    // the viewing place out east: a small shrine behind its torii
    Torii(60f, -10f, 90f, 1.4f, 3);
    Set(Bd("Shrine_01"), 78f, -10f, 270f, 1.8f, 4.8f, 5.4f);
    Lantern(72f, -17f, false); Lantern(72f, -3f, false);
    // the lawn where the guardian waits: a ring of lanterns, blossom behind
    for (var k = 0; k < 8; k++) { var at = V(0f, 80f) + UnityEngine.Quaternion.Euler(0f, k * 45f + 22.5f, 0f) * UnityEngine.Vector3.forward * 16.5f; Lantern(at.x, at.z, false, true); }
    for (var k = 0; k < 5; k++) { var at = V(0f, 80f) + UnityEngine.Quaternion.Euler(0f, -70f + k * 35f, 0f) * UnityEngine.Vector3.forward * 19.6f; Tree("Tree_Cherry_Blossom_0" + Pick(1, 2, 3), at.x, at.z, 1.05f, 0.3f); }
    // on the water: lily pads round the island and along the banks, and the pond's own green light (the floor's poison)
    var pads = 0; var tries = 0;
    while (pads < 26 && tries++ < 3000)
    {
        var x = (R() - 0.5f) * 150f; var z = -10f + (R() - 0.5f) * 150f;
        var ins = Inside(x, z, out _, out _);
        if (ins > -2.5f || ins < -12f || OnBridge(V(x, z), 4f)) continue;
        var lp = Put(En("Lillies_0" + Pick(1, 2, 3)), x, z, lavaY + 0.03f, R() * 360f, One(1.3f + R() * 0.8f), props);
        if (lp) foreach (var r in lp.GetComponentsInChildren<UnityEngine.Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (pads % 4 == 0) Lamp(new UnityEngine.Vector3(x, lavaY + 1.3f, z), mistCol, 13f, 1.5f, pads < 9);
        pads++;
    }
    // rocks on the banks
    var rocks = 0; tries = 0;
    while (rocks < 14 && tries++ < 3000)
    {
        var x = (R() - 0.5f) * 190f; var z = (R() - 0.5f) * 200f;
        var ins = Inside(x, z, out _, out _);
        if (ins < 1.4f || ins > 4.5f) continue;
        if (Stand(En(Pick("Rock_Basalt_01", "Rock_Basalt_02", "Rock_Basalt_03", "Rock_Basalt_04")), x, z, R() * 360f, 0.45f + R() * 0.25f, 1.8f, 2.2f, 0f, 0.3f, 1.4f)) rocks++;
    }
}
else if (key == "CastleWalls")
{
    // parapets down both sides of every wall walk, and lanterns on posts along its inner side
    foreach (var s in land.Where(w => w.paved > 0f && w.ra <= 7.5f && (w.b - w.a).magnitude > 5f))
    {
        var ab = s.b - s.a; var len = ab.magnitude; var dir = ab / len; var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, dir);
        var yaw = UnityEngine.Mathf.Atan2(dir.x, dir.z) * UnityEngine.Mathf.Rad2Deg;
        var n = 0;
        for (var t = 2.5f; t < len - 1f; t += 5f)
        {
            foreach (var sd in new[] { -1f, 1f })
            {
                var at = s.a + dir * t + side * sd * (UnityEngine.Mathf.Lerp(s.ra, s.rb, t / len) - 1.1f);
                if (land.Any(o => o.ra > 9f && (o.a - at).magnitude < o.ra + 1f)) continue;   // a yard: open
                if (OnBridge(at, 1f)) continue;
                var pw = Put(Bd(n % 4 == 3 ? "Wall_Block_Window_01" : "Wall_Block_01"), at.x, at.z, GroundAt(at.x, at.z) - 0.2f, yaw - 90f, new UnityEngine.Vector3(2.02f, 1f, 2.2f), props);
                Block(at.x, at.z, 0.7f, 5.1f, yaw, 2f);
            }
            if (n % 3 == 1) { var lp = s.a + dir * t + side * (UnityEngine.Mathf.Lerp(s.ra, s.rb, t / len) - 2.2f); Lantern(lp.x, lp.z, true, true); }
            n++;
        }
    }
    // the yards: a torii where the next walk leaves, fires, what the garrison keeps there, a tower rising from the wall
    var yards = land.Where(w => (w.b - w.a).sqrMagnitude < 0.01f && w.ra >= 12f).ToList();
    for (var yi = 0; yi < yards.Count; yi++)
    {
        var yd = yards[yi]; var cx = yd.a.x;
        foreach (var a in new[] { 40f, 220f }) { var at = yd.a + UnityEngine.Quaternion.Euler(0f, a + yi * 37f, 0f) * UnityEngine.Vector3.forward * (yd.ra - 3.4f); Brazier(at.x, at.z, yi == yards.Count - 1, true); }
        for (var k = 0; k < 5; k++)
        {
            var at = yd.a + UnityEngine.Quaternion.Euler(0f, R() * 360f, 0f) * UnityEngine.Vector3.forward * (yd.ra - 2.6f - R() * 1.5f);
            Stand(P(Pick("Ammo_Crate_01", "Ammo_Crate_02", "Barrel_01", "Rack_01", "Armor_Stand_01", "Shield_01", "StrawBag_Pile_01", "Bamboo_Stand_01")), at.x, at.z, R() * 360f, 1.8f, 1.1f, 1.5f, 0f, 0f, 1.2f);
        }
        if (yi < yards.Count - 1)
        {
            // out from the place's middle: the tower stands on the wall's face, beyond the yard
            var outward = new UnityEngine.Vector3(UnityEngine.Mathf.Sign(cx), 0f, 0f);
            var tp = yd.a + outward * (yd.ra + 6.5f);
            Put(SE + "Buildings/Presets/Building_Castle_Tower_0" + (1 + yi % 2) + ".prefab", tp.x, tp.z, yd.ha - 7f, outward.x > 0 ? 270f : 90f, One(1.15f), far);
        }
    }
    Torii(-14f, 32f, 25f, 1.8f, 1);
    Tree("Tree_Cherry_Blossom_01", -29f, 58f, 1.0f, 1.2f); Tree("Tree_Cherry_Blossom_03", 0f, 62f, 0.95f, 1.2f);
    Put(SE + "Buildings/Presets/Building_Castle_01.prefab", -14f, 100f, 9f, 180f, One(1.35f), far);
}
else
{
    // the stair: a row of torii over it, stone lanterns between them on both sides
    for (var z = -72f; z <= -30f; z += 8.4f)
    {
        Torii(0f, z, 0f, 2.2f, 1);
        foreach (var sd in new[] { -1f, 1f }) Lantern(sd * 6.6f, z + 4.2f, false, true);
    }
    Lantern(-8f, -88f, false); Lantern(8f, -88f, false);
    // the court: lanterns round its rim, four great fires, the keep's drums at its steps
    for (var k = 0; k < 12; k++) { var at = V(0f, 4f) + UnityEngine.Quaternion.Euler(0f, k * 30f + 15f, 0f) * UnityEngine.Vector3.forward * 26.2f; if (at.z > -20f) Lantern(at.x, at.z, false, true); }
    // the court's wall: plaster under tiles round its rim, open at the stair and before the keep, a pillar at each
    // end; with it the court is a court (seen from the fight's camera it was a mound with the night all round it)
    for (var k = 0; k < 36; k++)
    {
        var a = k * 10f + 5f;
        if (UnityEngine.Mathf.Abs(UnityEngine.Mathf.DeltaAngle(a, 180f)) < 20f || UnityEngine.Mathf.Abs(UnityEngine.Mathf.DeltaAngle(a, 0f)) < 30f) continue;
        var at = V(0f, 4f) + UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * 28.6f;
        Put(SEB + "Fence_Dobei_Double_01.prefab", at.x, at.z, GroundAt(at.x, at.z) - 0.3f, a, One(1f), props);
        Block(at.x, at.z, 5f, 1.5f, a, 3f);
    }
    foreach (var a in new[] { 160f, 200f, 30f, 330f })
    {
        var at = V(0f, 4f) + UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * 28.6f;
        Set(SEB + "Fence_Dobei_Pillar_01.prefab", at.x, at.z, a, 1.15f, 2.6f, 2.2f, 0.3f);
    }
    // the Shogun's banners between the lanterns, their cloth to the court
    foreach (var a in new[] { 60f, 90f, 120f, 150f, 210f, 240f, 270f, 300f })
    {
        var at = V(0f, 4f) + UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * 26.6f;
        Set(P(a % 60f == 0f ? "Banner_03" : "Banner_09"), at.x, at.z, a - 90f, a % 60f == 0f ? 1.35f : 1.5f, 0.6f);
    }
    // two tall ones by the keep's steps, and stone guardians where the stair comes up
    foreach (var sd in new[] { -1f, 1f })
    {
        Set(P("Banner_10"), sd * 14.5f, 29.5f, sd < 0 ? 90f : -90f, 1.1f, 0.6f);
        Set(P("Statue_01"), sd * 7.4f, -19.5f, 180f, 2.6f, 2.2f, 1.6f);
    }
    foreach (var a in new[] { 50f, 130f, 230f, 310f }) { var at = V(0f, 4f) + UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * 22.5f; Brazier(at.x, at.z, true, true); }
    // the keep itself, the court's north side
    Put(SE + "Buildings/Presets/Building_Castle_01.prefab", 0f, 56f, GroundAt(0f, 46f) - 0.6f, 180f, One(1.2f), far);
    Block(0f, 50f, 48f, 30f, 0f, 5f);
    foreach (var sd in new[] { -1f, 1f })
    {
        Set(P("Drum_Stand_01"), sd * 9f, 31f, 180f, 4.2f, 4f, 4.6f); Put(P("Drum_01"), sd * 9f, 31f, GroundAt(sd * 9f, 31f) + 1.5f, 180f, One(4.2f), props);
        Put(SE + "Buildings/Presets/Building_Castle_Tower_0" + (sd < 0 ? 1 : 2) + ".prefab", sd * 40f, 22f, -1f, sd < 0 ? 90f : 270f, One(1.2f), far);
        for (var k = 0; k < 3; k++) { var at = V(0f, 4f) + UnityEngine.Quaternion.Euler(0f, sd * (70f + k * 28f), 0f) * UnityEngine.Vector3.forward * 33f; Put(En("Tree_Cherry_Blossom_0" + (1 + k)), at.x, at.z, GroundAt(at.x, at.z) - 0.6f, R() * 360f, One(1.15f), far); }
    }
}

// ---- small things underfoot and the hills round the place ----
{
    // grass, ferns and fallen leaves on the land, off the ways (no blocker: underfoot)
    var made = 0; var tries = 0;
    var want = gardens ? 90 : high ? 26 : 40;
    while (made < want && tries++ < 4000)
    {
        var x = (R() - 0.5f) * 220f; var z = (R() - 0.5f) * 220f;
        if (!Free(x, z, 0.5f, 1.2f)) continue;
        var roll = rng.Next(10);
        var path = roll < 4 ? En("Grass_Clump_0" + Pick(1, 2, 3)) : roll < 6 ? En("Fern_0" + Pick(1, 2)) : roll < 8 ? En("CherryBlossom_Small_0" + (1 + rng.Next(8))) : En("Maple_Small_0" + Pick(1, 2, 3, 4));
        var go = Put(path, x, z, GroundAt(x, z) + (roll >= 6 ? 0.04f : -0.05f), R() * 360f, One(roll >= 6 ? 1.6f + R() : 1.3f + R() * 0.6f), props);
        if (go && roll >= 6) foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        made++;
    }
    // the hills: pines, bamboo and maples on the slopes all round, so the place lies in a wooded valley
    for (var k = 0; k < 46; k++)
    {
        var a = k * (360f / 46f) + R() * 5f; var rr = craterAt + 2f + R() * 26f;
        var at = UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * rr;
        if (!gardens && at.z > 96f && UnityEngine.Mathf.Abs(at.x - (key == "CastleWalls" ? -14f : 0f)) < 50f) continue;   // the keep stands there
        var roll = rng.Next(6);
        var name = roll < 2 ? "Tree_Pine_0" + Pick(1, 2, 3) : roll < 4 ? "Bamboo_Wall_0" + Pick(1, 2) : roll == 4 ? "Tree_Cherry_Blossom_0" + Pick(1, 2, 3) : "Tree_Ginko_01";
        Put(En(name), at.x, at.z, GroundAt(at.x, at.z) - 0.8f, R() * 360f, One(roll < 2 ? 1.9f + R() : roll < 4 ? 1.7f + R() * 0.6f : 1.5f + R() * 0.5f), far);
    }
}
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
    if (OnBridge(p, 2f)) continue;
    if ((p - spawnLocal).magnitude < 13f) continue;
    if (key != "Crucible" && (p - bossLocal).magnitude < 7f) continue;
    if (blockers.Any(b => (b.at - p).magnitude < b.r)) continue;
    if (spots.Any(s => (s - p).magnitude < (st > 12000 ? 5f : 7f))) continue;
    spots.Add(p);
}
foreach (var s in spots)
{
    var go = new UnityEngine.GameObject("Spot"); go.transform.SetParent(spawns, false);
    go.transform.position = OnGround(s.x, s.z);
    go.transform.rotation = UnityEngine.Quaternion.Euler(0f, R() * 360f, 0f);
}
log.AppendLine("spots " + spots.Count + (spots.Count < wantSpots ? " (WANTED " + wantSpots + ")" : ""));

// ---- monster templates, hidden ----
// Floor 6's models (docs/tower-floor6-handoff.md, "Monster templates each scene needs"), every place with all of them so
// a gate can mix parts: the world's enemies by their id (copied from MainWorld), the Dark Fortress prefabs, and the
// floor's four new ones (Assets/World/Enemies/Samurai/<id>.prefab, tools/tower/tower-monsters.cs). Band 1's too, so any
// part can be tried in the place.
var templates = new UnityEngine.GameObject("Templates").transform; templates.SetParent(root.transform, false);
templates.gameObject.SetActive(false);
floor.Templates = templates;
var models = new[] { "home-bunny", "home-cow", "home-metalon-red", "ravebridge-goblin", "ravebridge-skeleton", "ravebridge-tormented-soul", "kyojin-ninja", "kyojin-samurai", "ironhill-lord-quackers" };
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
foreach (var (folderName, ids) in new[] { ("DarkFortress", new[] { "df-wraith", "df-undead", "df-grave-knight" }), ("Samurai", new[] { "sam-ashigaru", "sam-kunoichi", "sam-tengu", "sam-oni" }) })
    foreach (var id in ids)
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/World/Enemies/" + folderName + "/" + id + ".prefab");
        if (!prefab) { log.AppendLine("no prefab for " + id); continue; }
        var pc = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
        pc.name = id;
        pc.transform.SetParent(templates, false);
        pc.transform.localPosition = UnityEngine.Vector3.zero;
        pc.transform.localRotation = UnityEngine.Quaternion.identity;
    }

// ---- navmesh: the terrain, the bridge decks and the blockers; nothing below the lava's level, nothing on the crater's wall ----
{
    var low = new UnityEngine.GameObject("Water Not Walkable"); low.transform.SetParent(root.transform, false);
    low.transform.localPosition = new UnityEngine.Vector3(0f, (lavaY + 0.9f + bed - 6f) / 2f, 0f);
    var lv = low.AddComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
    lv.size = new UnityEngine.Vector3(size + 20f, lavaY + 0.9f - (bed - 6f), size + 20f); lv.center = UnityEngine.Vector3.zero; lv.area = 1;
    foreach (var (x, z, w, d) in new[] { (0f, craterAt + 20f, size + 20f, 60f), (0f, -craterAt - 20f, size + 20f, 60f), (craterAt + 20f, 0f, 60f, size + 20f), (-craterAt - 20f, 0f, 60f, size + 20f) })
    {
        var rim = new UnityEngine.GameObject("Hills Not Walkable"); rim.transform.SetParent(root.transform, false);
        rim.transform.localPosition = new UnityEngine.Vector3(x, 20f, z);
        var rv = rim.AddComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
        rv.size = new UnityEngine.Vector3(w, 120f, d); rv.center = UnityEngine.Vector3.zero; rv.area = 1;
    }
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
        if (!UnityEngine.AI.NavMesh.SamplePosition(target, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas) || !UnityEngine.AI.NavMesh.CalculatePath(startHit.position, hit.position, UnityEngine.AI.NavMesh.AllAreas, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) bad++;
    }
    log.AppendLine("spots and boss not reachable from the arrival: " + bad);
}

// renders for tower-capture2.cs: the whole place, the arrival, each bridge's head, the boss's place
{
    var shots = new System.Text.StringBuilder();
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    string F(float v) => v.ToString("0.#", inv);
    var k = key.ToLowerInvariant();
    shots.AppendLine(k + "-all 0 150 -150 0 0 -5");
    shots.AppendLine(k + "-arrival " + F(spawnLocal.x) + " " + F(GroundAt(spawnLocal.x, spawnLocal.z) + 16f) + " " + F(spawnLocal.z - 20f) + " " + F(spawnLocal.x) + " " + F(GroundAt(spawnLocal.x, spawnLocal.z)) + " " + F(spawnLocal.z + 14f));
    var bi = 0;
    foreach (var b in bridges.Take(3))
    {
        var m = (b.a + b.b) * 0.5f; var d = (b.b - b.a).normalized;
        shots.AppendLine(k + "-bridge" + (bi++) + " " + F(b.a.x - d.x * 16f) + " " + F(b.h + 11f) + " " + F(b.a.z - d.z * 16f) + " " + F(m.x) + " " + F(b.h) + " " + F(m.z));
    }
    shots.AppendLine(k + "-boss " + F(bossLocal.x - 6f) + " " + F(GroundAt(bossLocal.x, bossLocal.z) + 22f) + " " + F(bossLocal.z - 34f) + " " + F(bossLocal.x) + " " + F(GroundAt(bossLocal.x, bossLocal.z)) + " " + F(bossLocal.z));
    shots.AppendLine(k + "-close " + F(bossLocal.x - 4f) + " " + F(GroundAt(bossLocal.x, bossLocal.z) + 4f) + " " + F(bossLocal.z - 12f) + " " + F(bossLocal.x + 6f) + " " + F(GroundAt(bossLocal.x, bossLocal.z) + 1f) + " " + F(bossLocal.z + 6f));
    System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-keep-open-shots.txt"), shots.ToString());
}
var scenePath = folder + "/" + sceneName + ".unity";
TowerPlaceEdits.AfterBuild(scene, scenePath, log);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath);
UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(main);
log.AppendLine("saved " + scenePath);
} catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-keep-open-build.txt"), log.ToString());
return null;
