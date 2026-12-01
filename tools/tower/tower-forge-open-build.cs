// The forge's open places (floor 5, the forge in the volcano, v0.9.8): rock in a lake of lava inside a crater, built as
// the open places of floors 1 to 3 are (a terrain, a Spawns list, the boss's spot, the arrival, its own navmesh), from a
// short table: pieces of land (a disc, or a strip between two points that may climb) and bridges between them. The
// terrain is rock where there is land and falls to the lake's bed everywhere else; the lava is one glowing sheet over
// the bed; the crater's wall rises all round. Nothing is walkable below the lava's level (a NavMeshModifierVolume).
//
// The layout's key in %TEMP%/tower-forge-open-layout.txt:
//   AshRoad   "The Ash Road": a road that winds up a lava field, two bridges on the way, the guardian on the height
//   SlagPits  "The Slag Pits": islands of rock in slag, joined by bridges into two ways round and a dead end
//   Crucible  "The Crucible": a round arena over the lava at the end of a long causeway (the floor boss's place)
// Scene: Assets/Scenes/Tower/Tower_<key>.unity at (0, 0, -6000). Log: %TEMP%/tower-forge-open-build.txt.
// Run with MainWorld active and the editor not playing; then tower-audit.cs on the scene.
// The monster templates are one list near the end ("monster templates").
var tmp = System.IO.Path.GetTempPath();
var log = new System.Text.StringBuilder();
try {
var key = System.IO.File.ReadAllText(System.IO.Path.Combine(tmp, "tower-forge-open-layout.txt")).Trim();
var title = key == "AshRoad" ? "The Ash Road" : key == "SlagPits" ? "The Slag Pits" : key == "Crucible" ? "The Crucible" : null;
if (title == null) { System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-forge-open-build.txt"), "unknown layout '" + key + "'"); return null; }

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
// firelit from below: the ground's ambient is the lava's glow; kept bright enough that rock facing away from the sun is
// never black (the citadel's lesson)
var slag = key == "SlagPits";
floor.SkyAmbient = slag ? new UnityEngine.Color(0.52f, 0.44f, 0.42f) : new UnityEngine.Color(0.60f, 0.42f, 0.36f);
floor.EquatorAmbient = slag ? new UnityEngine.Color(0.46f, 0.38f, 0.34f) : new UnityEngine.Color(0.52f, 0.36f, 0.30f);
floor.GroundAmbient = new UnityEngine.Color(0.34f, 0.15f, 0.07f);
floor.FogColor = slag ? new UnityEngine.Color(0.17f, 0.10f, 0.08f) : new UnityEngine.Color(0.22f, 0.09f, 0.05f);
floor.FogDensity = 0.0055f;
floor.SunColor = new UnityEngine.Color(1f, 0.66f, 0.44f);
floor.SunIntensity = 0.95f;
floor.SunAngles = new UnityEngine.Vector3(52f, 30f, 0f);
floor.HazeDepth = 3f;
var skyDome = root.AddComponent<TowerSky>();
skyDome.Zenith = new UnityEngine.Color(0.09f, 0.04f, 0.035f);
skyDome.Horizon = floor.FogColor;
var fireCol = new UnityEngine.Color(1f, 0.52f, 0.20f);

// ---- the layout: land and bridges (local to the root) ----
const float size = 300f, height = 80f, baseHeight = 30f;
const float lavaY = -1.5f, bed = -4.2f;
const float craterAt = 112f;   // where the crater's wall starts to rise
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
if (key == "AshRoad")
{
    // up from the arrival in the south to the height in the north-east: the road climbs 9 m and crosses the lava twice
    Disc(0f, -96f, 11f, 0f, 5f);
    Strip(0f, -96f, -20f, -74f, 9f, 9f, 0f, 1f, 3f);
    Strip(-20f, -74f, 8f, -56f, 9f, 9f, 1f, 2.5f, 3f);
    Disc(8f, -56f, 13f, 2.5f); camps.Add(V(8f, -56f));
    Strip(8f, -56f, 16f, -45f, 8f, 7f, 2.5f, 3f, 3f);
    Span(16f, -45f, 7f, 16f, -17f, 7f, 3f);
    Strip(16f, -17f, -18f, -2f, 7f, 9f, 3f, 4.5f, 3f);
    Disc(-18f, -2f, 13f, 4.5f); camps.Add(V(-18f, -2f));
    Strip(-18f, -2f, -30f, 18f, 9f, 7f, 4.5f, 6f, 3f);
    Span(-30f, 18f, 7f, -6f, 36f, 7f, 6f);
    Strip(-6f, 36f, 20f, 50f, 7f, 9f, 6f, 7.5f, 3f);
    Strip(20f, 50f, 30f, 74f, 9f, 12f, 7.5f, 9f, 3f);
    Disc(30f, 76f, 18f, 9f, 9f);
    spawnLocal = V(0f, -96f); bossLocal = V(30f, 78f); wantSpots = 26;
}
else if (key == "SlagPits")
{
    // seven islands: two ways round from the arrival (south) to the guardian's island (north), a bridge across between
    // them, and one island off to the east that leads nowhere
    var isl = new[] { (0f, -84f, 12f), (-30f, -54f, 14f), (8f, -40f, 13f), (40f, -56f, 10f), (-22f, -6f, 15f), (24f, 6f, 13f), (0f, 46f, 20f) };
    foreach (var (x, z, r) in isl) { Disc(x, z, r, 0f); camps.Add(V(x, z)); }
    foreach (var (i, j) in new[] { (0, 1), (0, 2), (1, 4), (2, 3), (2, 5), (4, 5), (4, 6), (5, 6) })
        Span(isl[i].Item1, isl[i].Item2, isl[i].Item3, isl[j].Item1, isl[j].Item2, isl[j].Item3, 0f);
    camps.RemoveAt(0);
    spawnLocal = V(0f, -84f); bossLocal = V(0f, 48f); wantSpots = 26;
}
else
{
    // the crucible: a ledge at the crater's south side, a long causeway, the arena in the middle of the lake
    Disc(0f, -74f, 12f, 0f, 6f);
    Disc(0f, 0f, 27f, 0f, 23f);
    Span(0f, -74f, 12f, 0f, 0f, 27f, 0f);
    spawnLocal = V(0f, -74f); bossLocal = V(0f, 2f); wantSpots = 20;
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
    best += (Noise(x, z, 0.11f) - 0.5f) * 2.6f + (Noise(x + 50f, z, 0.31f) - 0.5f) * 1.0f;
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
    if (wall > 0f) y = UnityEngine.Mathf.Max(y, bed + wall * 44f + (Noise(x, z, 0.09f) - 0.5f) * 6f * wall);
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

// ---- terrain layers: the meadow pack's rock, gravel, cracked earth and tiles, tinted to basalt, ash and scorched rock ----
UnityEngine.Texture2D Tex(string name) { var t = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>("Assets/PolygonNatureBiomes/PNB_Meadow_Forest/Terrain/" + name + ".png"); if (!t) log.AppendLine("missing texture " + name); return t; }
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
var lBasalt = Layer("Basalt", Tex("Rock_Rough_Texture_01"), Tex("Rock_Rough_Normals_01"), 9f, new UnityEngine.Color(0.46f, 0.40f, 0.40f));
var lAsh = Layer("Ash", Tex("Gravel_Texture_01"), Tex("Gravel_Normals_01"), 7f, new UnityEngine.Color(0.52f, 0.47f, 0.46f));
var lScorch = Layer("Scorch", Tex("Dirt_Cracked_Texture_01"), Tex("Dirt_Cracked_Normals_01"), 8f, new UnityEngine.Color(0.52f, 0.27f, 0.17f));
// (the ruin tiles have green moss in their joints: cobbles for the old road)
var lRoad = Layer("Road", Tex("Cobblestone_Texture_01"), Tex("Cobblestone_Normals_01"), 6f, new UnityEngine.Color(0.62f, 0.52f, 0.50f));
var lCliff = Layer("Cliff", Tex("Rock_Texture_01"), Tex("Rock_Normals_01"), 14f, new UnityEngine.Color(0.36f, 0.30f, 0.30f));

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

// ---- the lava: one sheet over the lake's bed, a texture of its own (dark plates, bright cracks), glowing ----
{
    var texPath = dataFolder + "/Lava.png";
    var n = 256; var cells = 7;
    var px = new UnityEngine.Color[n * n];
    var crng = new System.Random(slag ? 5 : 11);
    var pts = new UnityEngine.Vector2[cells * cells];
    for (var i = 0; i < pts.Length; i++) pts[i] = new UnityEngine.Vector2((float)crng.NextDouble(), (float)crng.NextDouble());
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
            var crack = 1f - Smooth((f2 - f1) / (slag ? 0.10f : 0.22f));     // 1 in the cracks between plates
            var heat = UnityEngine.Mathf.PerlinNoise(x / (float)n * 5f + 3f, y / (float)n * 5f + 9f);
            var plate = slag ? UnityEngine.Color.Lerp(new UnityEngine.Color(0.06f, 0.035f, 0.03f), new UnityEngine.Color(0.30f, 0.07f, 0.02f), Smooth((heat - 0.45f) * 3f))
                : UnityEngine.Color.Lerp(new UnityEngine.Color(0.35f, 0.06f, 0.015f), new UnityEngine.Color(0.95f, 0.30f, 0.04f), Smooth((heat - 0.25f) * 1.8f));
            px[y * n + x] = UnityEngine.Color.Lerp(plate, new UnityEngine.Color(1f, 0.78f, 0.25f), crack);
        }
    var tex = new UnityEngine.Texture2D(n, n, UnityEngine.TextureFormat.RGB24, false);
    tex.SetPixels(px); tex.Apply();
    System.IO.File.WriteAllBytes(texPath, UnityEngine.ImageConversion.EncodeToPNG(tex));
    UnityEngine.Object.DestroyImmediate(tex);
    UnityEditor.AssetDatabase.ImportAsset(texPath);
    var lavaTex = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texPath);
    var matPath = dataFolder + "/Lava.mat";
    var lm = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matPath);
    if (!lm) { lm = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); UnityEditor.AssetDatabase.CreateAsset(lm, matPath); }
    lm.SetTexture("_BaseMap", lavaTex); lm.SetTextureScale("_BaseMap", new UnityEngine.Vector2(11f, 11f));
    lm.SetColor("_BaseColor", new UnityEngine.Color(0.5f, 0.5f, 0.5f)); lm.SetFloat("_Smoothness", 0.15f);
    lm.EnableKeyword("_EMISSION"); lm.SetTexture("_EmissionMap", lavaTex); // just over 1 where the cracks are: a glow, not a white bloom over the whole lake (2.0 was, in play)
    lm.SetColor("_EmissionColor", slag ? new UnityEngine.Color(1.25f, 1.05f, 0.95f) : new UnityEngine.Color(1.15f, 0.95f, 0.85f));
    lm.globalIlluminationFlags = UnityEngine.MaterialGlobalIlluminationFlags.None;
    UnityEditor.EditorUtility.SetDirty(lm);
    var lava = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane);
    lava.name = "Lava"; UnityEngine.Object.DestroyImmediate(lava.GetComponent<UnityEngine.Collider>());
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lava, scene);
    lava.transform.SetParent(root.transform, false);
    lava.transform.localPosition = new UnityEngine.Vector3(0f, lavaY, 0f);
    lava.transform.localScale = new UnityEngine.Vector3(size / 10f, 1f, size / 10f);
    var lr = lava.GetComponent<UnityEngine.MeshRenderer>(); lr.sharedMaterial = lm; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false;
}

// ---- props ----
var rng = new System.Random(key.Length * 7 + 3);
float R() => (float)rng.NextDouble();
T Pick<T>(params T[] of) => of[rng.Next(of.Length)];
var placed = 0;
var DR = "Assets/PolygonDungeonRealms/Prefabs/";
var DRE = DR + "Environments/SM_Env_";
var DRP = DR + "Props/SM_Prop_";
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
// a brazier with its fire
bool Brazier(float x, float z, bool big)
{
    var go = Stand(DRP + (big ? "Hell_Brazier_02" : "Hell_Brazier_01") + ".prefab", x, z, R() * 360f, big ? 0.75f : 0.7f, big ? 2f : 1.5f, big ? 2.8f : 2f, 0f, 0f, 1.5f);
    if (!go) return false;
    Tint(go, basalt, "Rock");
    var y = GroundAt(x, z);
    var f = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(DF + "FX/FX_Fire_01.prefab");
    if (f) { var fg = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(f, scene); fg.transform.SetParent(fxRoot, true); fg.transform.position = origin + new UnityEngine.Vector3(x, y + (big ? 1.3f : 1.1f), z); fg.transform.localScale = One(big ? 1.5f : 1.1f); }
    Lamp(new UnityEngine.Vector3(x, y + 2.8f, z), fireCol, big ? 15f : 11f, big ? 3.2f : 2.4f, true);
    return true;
}

// ---- the bridges: the dwarven span, as long as its gap, a walkable deck, rails, a brazier at each head ----
foreach (var b in bridges)
{
    var dir = (b.b - b.a); var len = dir.magnitude; dir /= len;
    var yaw = UnityEngine.Mathf.Atan2(dir.x, dir.z) * UnityEngine.Mathf.Rad2Deg;
    var n = UnityEngine.Mathf.Max(1, UnityEngine.Mathf.RoundToInt(len / 5f)); var step = len / n;
    for (var k = 0; k < n; k++)
    {
        var m = b.a + dir * (step * (k + 0.5f));
        var go = Put(DRE + "Dwarf_Bridge_0" + (k % 2 == 0 ? 2 : 3) + ".prefab", m.x, m.z, 0f, yaw, new UnityEngine.Vector3(1f, 1f, step / 5f * 1.02f), props);
        if (go) { go.transform.position += UnityEngine.Vector3.up * (origin.y + b.h + 0.03f - BoundsOf(go).max.y); Tint(go, basalt, "Rock"); }
        var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, dir);
        foreach (var sd in new[] { -1f, 1f })
            foreach (var half in new[] { -0.25f, 0.25f })
            {
                var rp = m + dir * (step * half) + side * sd * 2.85f;
                var rail = Put(DRE + "Dwarf_Balustrade_0" + (1 + (k % 3)) + ".prefab", rp.x, rp.z, b.h, yaw + 90f, new UnityEngine.Vector3(step / 5f, 1f, 1f), props);
                Tint(rail, basalt, "Rock");
            }
    }
    var deck = new UnityEngine.GameObject("Bridge Deck"); deck.transform.SetParent(nav, false);
    var mid = (b.a + b.b) * 0.5f;
    deck.transform.position = origin + new UnityEngine.Vector3(mid.x, b.h - 0.25f, mid.z); deck.transform.rotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
    deck.AddComponent<UnityEngine.BoxCollider>().size = new UnityEngine.Vector3(5.2f, 0.5f, len + 3f);
    // rails as walls for the navmesh: nobody walks off the side
    foreach (var sd in new[] { -1f, 1f })
    {
        var wall = new UnityEngine.GameObject("Bridge Rail"); wall.transform.SetParent(nav, false);
        var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, dir);
        wall.transform.position = origin + new UnityEngine.Vector3(mid.x, b.h + 0.6f, mid.z) + side * sd * 2.95f; wall.transform.rotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
        wall.AddComponent<UnityEngine.BoxCollider>().size = new UnityEngine.Vector3(0.5f, 1.4f, len - 3f);
    }
    foreach (var (end, sgn) in new[] { (b.a, -1f), (b.b, 1f) })
    {
        var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, dir);
        // both sides of a bridge's head, but one on an island where many bridges meet (it was a ring of braziers)
        foreach (var sd in slag ? new[] { sgn } : new[] { -1f, 1f }) { var at = end + dir * sgn * 1.8f + side * sd * 4.6f; Brazier(at.x, at.z, false); }
    }
}

// ---- what stands on the land ----
if (key == "AshRoad")
{
    // the old road's markers: broken pillars and obelisks along its sides, a cart left where it stopped
    foreach (var s in land.Where(s => s.paved > 0f && (s.b - s.a).magnitude > 5f))
    {
        var ab = s.b - s.a; var len = ab.magnitude; var dir = ab / len; var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, dir);
        for (var t = 5f; t < len - 3f; t += 9f)
            foreach (var sd in new[] { -1f, 1f })
            {
                var at = s.a + dir * (t + (R() - 0.5f) * 2f) + side * sd * (4.6f + R() * 0.8f);
                var kind = Pick("Bld_Ruin_Pillar_Broken_01", "Bld_Ruin_Pillar_Broken_02", "Bld_Ruin_Pillar_Broken_03", "Bld_Ruin_Pillar_01", "Dwarf_Obelisk_02_Broken_01", "Dwarf_Obelisk_01");
                var path = kind.StartsWith("Bld") ? DR + "Buildings/SM_" + kind + ".prefab" : DRE + kind + ".prefab";
                Tint(Stand(path, at.x, at.z, R() * 360f, kind.StartsWith("Bld") ? 0.8f : 0.7f, 1.3f, 1.8f, 0f, 0.1f, 1.2f), basalt, "Rock");
            }
    }
    foreach (var c in camps)
    {
        Tint(Stand(DRP + "Dwarf_Cart_03.prefab", c.x + 6f, c.z - 5f, R() * 360f, 1.3f, 1.4f, 1.6f, 2.8f), basalt, "Rock");
        Brazier(c.x - 7f, c.z + 6f, true);
    }
    Brazier(bossLocal.x - 12f, bossLocal.z + 6f, true); Brazier(bossLocal.x + 12f, bossLocal.z + 6f, true);
    Brazier(spawnLocal.x - 7f, spawnLocal.z - 4f, false); Brazier(spawnLocal.x + 7f, spawnLocal.z - 4f, false);
}
else if (key == "SlagPits")
{
    // the pits' works: a crane over the slag, carts, heaps of slag and cogs, a brazier on every island
    foreach (var c in camps) Brazier(c.x + (R() - 0.5f) * 6f, c.z + (R() - 0.5f) * 6f, true);
    Tint(Stand(DRP + "Dwarf_Crane_01.prefab", -30f, -48f, 200f, 0.55f, 3f, 4.6f, 4.6f), basalt, "Rock");
    Tint(Stand(DRP + "Dwarf_TreasureChest_01.prefab", 42f, -58f, 300f, 0.8f, 1.6f, 3f, 1.6f), new UnityEngine.Color(0.8f, 0.75f, 0.72f), "Chest");
    Lamp(V(42f, -58f) + UnityEngine.Vector3.up * 1.6f, new UnityEngine.Color(1f, 0.72f, 0.42f), 8f, 1.8f, false);
    foreach (var c in camps)
    {
        for (var k = 0; k < 2; k++)
        {
            var at = c + UnityEngine.Quaternion.Euler(0f, R() * 360f, 0f) * UnityEngine.Vector3.forward * (4f + R() * 5f);
            Tint(Stand(DRE + "Ore_Pile_0" + Pick(1, 2) + ".prefab", at.x, at.z, R() * 360f, 0.55f + R() * 0.2f, 2.2f, 3f), darkRock, "Slag");
        }
        var cart = c + UnityEngine.Quaternion.Euler(0f, R() * 360f, 0f) * UnityEngine.Vector3.forward * 6f;
        Tint(Stand(DRP + Pick("Dwarf_Cart_03", "Dwarf_Cog_Box_01", "Crate_Stack_01", "Barrel_Stack_01") + ".prefab", cart.x, cart.z, R() * 360f, 1.2f, 1.5f, 1.8f, 2.6f), basalt, "Rock");
    }
}
else
{
    // the crucible: four great braziers on the arena's rim, a ring of hell's pillars standing in the lava round it
    foreach (var a in new[] { 45f, 135f, 225f, 315f }) { var at = UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * 22f; Brazier(at.x, at.z, true); }
    Brazier(-8f, -80f, false); Brazier(8f, -80f, false);
    for (var k = 0; k < 10; k++)
    {
        var a = k * 36f + 18f; var at = UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * (36f + (k % 2) * 4f);
        if (UnityEngine.Mathf.Abs(at.x) < 8f && at.z < 0f) continue; // the causeway's side stays open
        Tint(Put(DRP + "Hell_Pillar_0" + (1 + k % 3) + ".prefab", at.x, at.z, lavaY - 1.5f, R() * 360f, One(1.6f), far), darkRock, "Slag");
        if (k % 2 == 0) Lamp(new UnityEngine.Vector3(at.x, 3f, at.z), fireCol, 16f, 2.6f, false);
    }
    // the floor's old ring, flush in the arena's middle
    var ring = Put(DRE + "Dwarf_Floor_Round_01.prefab", 0f, 0f, 0f, 0f, new UnityEngine.Vector3(3.2f, 0.45f, 3.2f), props);
    if (ring) { ring.transform.position += UnityEngine.Vector3.up * (origin.y + GroundAt(0f, 0f) + 0.07f - BoundsOf(ring).max.y); Tint(ring, basalt, "Rock"); }
}

// ---- rock on the land (out of the ways) and in the lava ----
{
    var boulders = new[] { "Rock_Round_01", "Rock_Round_04", "Rock_Round_05", "Rock_Round_06", "Rock_Flat_01", "Rock_Medium_07", "Rock_Angle_01" };
    var made = 0; var tries = 0;
    while (made < (key == "Crucible" ? 6 : 22) && tries++ < 3000)
    {
        var x = (R() - 0.5f) * 220f; var z = (R() - 0.5f) * 220f;
        var s = 0.45f + R() * 0.45f;
        // near the land's edge, where a boulder frames the way and leaves its middle free
        var ins = Inside(x, z, out _, out _);
        if (ins < 2.2f || ins > 6.5f) continue;
        var go = Stand(DRE + boulders[rng.Next(boulders.Length)] + ".prefab", x, z, R() * 360f, s, 2.4f, 3.2f * s / 0.6f, 0f, 0.35f, 2.2f);
        if (!go) continue;
        Tint(go, basalt, "Rock"); made++;
    }
    // spikes of dark rock, small ones on the land's edge
    made = 0; tries = 0;
    while (made < (key == "Crucible" ? 8 : 34) && tries++ < 3000)
    {
        var x = (R() - 0.5f) * 220f; var z = (R() - 0.5f) * 220f;
        var ins = Inside(x, z, out _, out _);
        if (ins < 1.2f || ins > 4f) continue;
        var go = Stand(DRE + "Hell_Rock_0" + Pick(1, 2, 3, 4, 5) + ".prefab", x, z, R() * 360f, 0.7f + R() * 0.5f, 1.1f, 1.2f, 0f, 0.9f, 1.2f);
        if (!go) continue;
        Tint(go, darkRock, "Slag"); made++;
    }
    // loose stones anywhere on the land (no blocker: underfoot)
    made = 0; tries = 0;
    while (made < (key == "Crucible" ? 30 : 70) && tries++ < 3000)
    {
        var x = (R() - 0.5f) * 220f; var z = (R() - 0.5f) * 220f;
        if (!Free(x, z, 0.5f, 1.5f, 0f)) continue;
        Tint(Put(DRE + Pick("Rock_Small_02", "Rock_Small_03", "Rock_Small_04", "Rock_Small_05", "Rubble_Rocks_01", "Rubble_Rocks_02", "Rubble_Rocks_03", "Rock_Medium_02", "Rock_Medium_03") + ".prefab", x, z, GroundAt(x, z) - 0.05f, R() * 360f, One(0.9f + R() * 0.8f), props), basalt, "Rock");
        made++;
    }
    // in the lava: great spikes and pillars, dark against the glow, and the lake's own light near the shores
    made = 0; tries = 0;
    while (made < 26 && tries++ < 4000)
    {
        var x = (R() - 0.5f) * 210f; var z = (R() - 0.5f) * 210f;
        var ins = Inside(x, z, out _, out _);
        if (ins > -7f || ins < -45f || UnityEngine.Mathf.Sqrt(x * x + z * z) > craterAt - 6f || OnBridge(V(x, z), 6f)) continue;
        if (taken.Any(t => (t.at - V(x, z)).magnitude < 9f)) continue;
        var big = rng.Next(4) == 0;
        var go = Put(DRE + (big ? "Hell_Obelisk_0" + Pick(1, 2, 3) : "Hell_Rock_0" + Pick(6, 7, 8)) + ".prefab", x, z, lavaY - (big ? 2f : 3f), R() * 360f, One(big ? 0.9f : 1.2f), far, (R() - 0.5f) * 14f, (R() - 0.5f) * 14f);
        Tint(go, darkRock, "Slag");
        taken.Add((V(x, z), 4f)); made++;
    }
    made = 0; tries = 0;
    while (made < 22 && tries++ < 4000)
    {
        var x = (R() - 0.5f) * 210f; var z = (R() - 0.5f) * 210f;
        var ins = Inside(x, z, out _, out _);
        if (ins > -2.5f || ins < -7f || OnBridge(V(x, z), 3f)) continue;
        Lamp(new UnityEngine.Vector3(x, lavaY + 1.6f, z), fireCol, 13f, 2.3f, made < 8);
        // (the pack's lava steam and rock effects are not used: in play the steam was sheets of yellow across the whole
        // place and the rocks dark red blobs in the air; the lake's light and its own glow carry it)
        made++;
    }
    // the crater's wall: cliffs set into it all round, so it is rock and not a smooth bank
    for (var k = 0; k < 20; k++)
    {
        var a = k * 18f + R() * 8f; var rr = craterAt + 8f + R() * 10f;
        var at = UnityEngine.Quaternion.Euler(0f, a, 0f) * UnityEngine.Vector3.forward * rr;
        Tint(Put(DRE + "Rock_Cliff_0" + Pick(1, 2, 3) + ".prefab", at.x, at.z, GroundAt(at.x, at.z) - 6f, a + 180f + (R() - 0.5f) * 40f, One(1.1f + R() * 0.5f), far), darkRock, "Slag");
    }
    if (key == "Crucible")
    {
        // the forge giant nobody finished, sunk to its chest in the lake behind the arena
        Tint(Put(DRE + "GiantGolem_Chest_01.prefab", 0f, 82f, lavaY - 9f, 180f, One(1f), far), basalt, "Rock");
        Tint(Put(DRE + "GiantGolem_Head_01.prefab", 0f, 80f, lavaY + 15f, 180f, One(1f), far), basalt, "Rock");
        Lamp(new UnityEngine.Vector3(0f, 12f, 66f), fireCol, 40f, 3.2f, true);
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
// Floor 5's models (docs/tower-floor5-handoff.md, "Monster templates each scene needs"), every place with all of them so
// a gate can mix parts: the world's enemies by their id (copied from MainWorld), the Dark Fortress prefabs, and the
// floor's four new ones (forge-imp, forge-rock, forge-automaton, forge-golem) from Assets/World/Enemies/Forge/<id>.prefab
// once they are made (until then the log says which are missing, and a part that needs one has no monsters of it).
// Band 1's too, so any part can be tried in the place.
var templates = new UnityEngine.GameObject("Templates").transform; templates.SetParent(root.transform, false);
templates.gameObject.SetActive(false);
floor.Templates = templates;
var models = new[] { "home-bunny", "home-cow", "home-metalon-red", "ravebridge-goblin", "ravebridge-skeleton", "ravebridge-tormented-soul", "kyojin-ninja", "ironhill-lord-quackers", "ironhill-dragon-red", "ironhill-dragon-green", "ironhill-dragon-purple", "ironhill-dragon-white", "ironhill-dragon-blue", "atria-gladiator", "eldara-elven-soldier" };
var allEnemies = UnityEngine.Object.FindObjectsByType<EnemyController>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
foreach (var m in models)
{
    var source = allEnemies.FirstOrDefault(e => e.gameObject.scene == main && e.Definition && e.Definition.Definition != null && e.Definition.Definition.Id == m && !e.IsRaidBoss && !e.IsDungeonBoss);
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
foreach (var dfId in new[] { "df-undead", "df-undead-soldier", "df-corpse", "df-wraith", "df-grave-knight", "df-behemoth", "df-inquisitor", "df-necromancer", "df-colossus", "df-plague", "df-plague-lord", "df-apothecary", "df-barbarian" })
{
    var dfPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/World/Enemies/DarkFortress/" + dfId + ".prefab");
    if (!dfPrefab) { log.AppendLine("no prefab for " + dfId); continue; }
    var dfCopy = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(dfPrefab, scene);
    dfCopy.name = dfId;
    dfCopy.transform.SetParent(templates, false);
    dfCopy.transform.localPosition = UnityEngine.Vector3.zero;
    dfCopy.transform.localRotation = UnityEngine.Quaternion.identity;
}

foreach (var forgeId in new[] { "forge-imp", "forge-rock", "forge-automaton", "forge-golem" })
{
    var fp = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/World/Enemies/Forge/" + forgeId + ".prefab");
    if (!fp) { log.AppendLine("not made yet: " + forgeId); continue; }
    var fc = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(fp, scene);
    fc.name = forgeId;
    fc.transform.SetParent(templates, false);
    fc.transform.localPosition = UnityEngine.Vector3.zero;
    fc.transform.localRotation = UnityEngine.Quaternion.identity;
}

// ---- navmesh: the terrain, the bridge decks and the blockers; nothing below the lava's level, nothing on the crater's wall ----
{
    var low = new UnityEngine.GameObject("Lava Not Walkable"); low.transform.SetParent(root.transform, false);
    low.transform.localPosition = new UnityEngine.Vector3(0f, (lavaY + 0.9f + bed - 6f) / 2f, 0f);
    var lv = low.AddComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
    lv.size = new UnityEngine.Vector3(size + 20f, lavaY + 0.9f - (bed - 6f), size + 20f); lv.center = UnityEngine.Vector3.zero; lv.area = 1;
    foreach (var (x, z, w, d) in new[] { (0f, craterAt + 20f, size + 20f, 60f), (0f, -craterAt - 20f, size + 20f, 60f), (craterAt + 20f, 0f, 60f, size + 20f), (-craterAt - 20f, 0f, 60f, size + 20f) })
    {
        var rim = new UnityEngine.GameObject("Crater Not Walkable"); rim.transform.SetParent(root.transform, false);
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
    System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-forge-open-shots.txt"), shots.ToString());
}
var scenePath = folder + "/" + sceneName + ".unity";
TowerPlaceEdits.AfterBuild(scene, scenePath, log);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath);
UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(main);
log.AppendLine("saved " + scenePath);
} catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-forge-open-build.txt"), log.ToString());
return null;
