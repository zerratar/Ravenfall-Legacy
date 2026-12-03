// Builds Assets/Scenes/Tower/Tower_Mistwillow.unity: Mistwillow, the tower's sixth town (floor 6, the Moonblossom Keep;
// reached by beating part 50; concept docs/mockups/tower/band6/town-a-lantern-street.jpg, with the backdrop of
// town-b-terraced-pools.jpg). A hot spring town under a full moon: one lantern-lit street climbing in two short rises
// to the closed castle gate and its guard, the rice cake shop (with the cat) and the leaning tea house below, the
// steaming pool, the koi pond and the red bridge between them in the middle with the Sleeping Carp bathhouse across the
// street, the dojo court and the smithy under the gate wall. Behind the wall, scenery nobody walks on: bath huts on the
// hillside and the castle high above. Four people (IslandNpc): Gatekeeper Daigo, Tea Master Oolong, little Mochi and
// Madam Sumire. Stroll spots, a work place for every skill (TowerTown.Work), a resting place by the bath (!tower rest),
// the camera's way in (TowerCutscene), its own navmesh.
// The ground is a terrain (three terraces, the pools dug into it), walkable where it is not blocked by boxes under the
// props or marked off (the pools); the street and the lanes are painted into it. At (3600, 0, -6000), beside Bellowsend.
// Run with MainWorld active and the editor not playing. Writes %TEMP%/tower-mistwillow-build.txt.
var tmp = System.IO.Path.GetTempPath();
var log = new System.Text.StringBuilder();
try {
var origin = new UnityEngine.Vector3(3600f, 0f, -6000f);
var folder = "Assets/Scenes/Tower";
var dataFolder = folder + "/Tower_Mistwillow";
if (!UnityEditor.AssetDatabase.IsValidFolder(dataFolder)) UnityEditor.AssetDatabase.CreateFolder(folder, "Tower_Mistwillow");

var main = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive);
var root = new UnityEngine.GameObject("Tower Town - Mistwillow");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
root.transform.position = origin;
var town = root.AddComponent<TowerTown>();
town.Key = "mistwillow";
town.Radius = 95f;
// a moonlit night, bright enough that what faces away from the moon is never black; the lanterns do the rest
town.SkyAmbient = new UnityEngine.Color(0.54f, 0.60f, 0.88f);
town.EquatorAmbient = new UnityEngine.Color(0.48f, 0.50f, 0.68f);
town.GroundAmbient = new UnityEngine.Color(0.20f, 0.21f, 0.28f);
town.FogColor = new UnityEngine.Color(0.10f, 0.12f, 0.23f);
town.FogDensity = 0.0042f;
town.SunColor = new UnityEngine.Color(0.68f, 0.79f, 1f);
town.SunIntensity = 1.05f;
town.SunAngles = new UnityEngine.Vector3(52f, 200f, 0f);
town.Fireflies = 10f;
var skyDome = root.AddComponent<TowerSky>();
skyDome.Zenith = new UnityEngine.Color(0.03f, 0.045f, 0.12f);
skyDome.Horizon = new UnityEngine.Color(0.12f, 0.15f, 0.30f);

var SE = "Assets/Synty/PolygonSamuraiEmpire/Prefabs/";
var SEB = SE + "Buildings/SM_Bld_";
var SEP = SE + "Props/SM_Prop_";
var SEE = SE + "Environment/SM_Env_";
var SET = "Assets/Synty/PolygonSamuraiEmpire/Textures/";
var FK = "Assets/PolygonFantasyKingdom/Prefabs/";
var DFX = "Assets/Synty/PolygonDarkFortress/Prefabs/FX/";
var placed = 0;
var rng = new System.Random(61);
float R() => (float)rng.NextDouble();
T Pick<T>(params T[] of) => of[rng.Next(of.Length)];
UnityEngine.Vector3 V(float x, float z) => new UnityEngine.Vector3(x, 0f, z);
UnityEngine.Transform Group(string name) { var g = new UnityEngine.GameObject(name).transform; g.SetParent(root.transform, false); return g; }
float Facing(UnityEngine.Vector3 from, UnityEngine.Vector3 to) => UnityEngine.Mathf.Atan2(to.x - from.x, to.z - from.z) * UnityEngine.Mathf.Rad2Deg;
UnityEngine.Vector3 Polar(float deg, float r) => UnityEngine.Quaternion.Euler(0f, deg, 0f) * UnityEngine.Vector3.forward * r;
float S(float t) { t = UnityEngine.Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

// ---- the lie of the land: three terraces up the street, the pools, the hill behind the gate, banks all round ----
const float WL = -19.8f, EL = 21.2f;                     // the back lanes behind the houses, west and east
const float T1 = 1.6f, T2 = 3.4f;                        // the middle and the upper terrace's height
var hotWest = V(-12f, 2.6f); var koi = V(-12f, 13.4f); var hotEast = V(27.5f, 2.5f);
var pools = new[] { (c: hotWest, r: 4.8f), (c: koi, r: 4.6f), (c: hotEast, r: 4.2f) };
var bridgeAt = V(-12f, 8.1f);
float PoolDepth(float x, float z)
{
    var d = 0f;
    foreach (var p in pools) d = UnityEngine.Mathf.Max(d, S((p.r - new UnityEngine.Vector2(x - p.c.x, z - p.c.z).magnitude) / 1.3f));
    // the neck between the hot pool and the koi pond, under the red bridge
    if (z > 5f && z < 11f) d = UnityEngine.Mathf.Max(d, S((2.7f - UnityEngine.Mathf.Abs(x + 12f)) / 1.0f));
    return d;
}
float H(float x, float z)
{
    var h = T1 * S((z + 10f) / 6f) + (T2 - T1) * S((z - 18f) / 6f);
    h += 21f * S((z - 40.5f) / 38f);
    var ax = UnityEngine.Mathf.Abs(x);
    h += 7f * S((ax - 37f) / 20f);
    h += 6f * S((-40f - z) / 18f);
    var wild = UnityEngine.Mathf.Max(ax - 37f, UnityEngine.Mathf.Max(-40f - z, z - 41f));
    if (wild > 0f) h += (UnityEngine.Mathf.PerlinNoise(x * 0.07f + 50f, z * 0.07f + 50f) - 0.5f) * 2.2f * S(wild / 8f);
    h -= 1.15f * PoolDepth(x, z);
    return h;
}
UnityEngine.Vector3 G(UnityEngine.Vector3 at) => origin + new UnityEngine.Vector3(at.x, H(at.x, at.z) + at.y, at.z);

UnityEngine.Bounds BoundsOf(UnityEngine.GameObject go)
{
    var rs = go.GetComponentsInChildren<UnityEngine.Renderer>().Where(r => !(r is UnityEngine.ParticleSystemRenderer)).ToArray();
    if (rs.Length == 0) return new UnityEngine.Bounds(go.transform.position, UnityEngine.Vector3.zero);
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
}
// its footprint's middle at a place, its foot (or its pivot: the presets, whose footings go under the ground) on the land
void Seat(UnityEngine.GameObject go, UnityEngine.Vector3 local, float lift, bool pivot)
{
    var gy = origin.y + H(local.x, local.z) + lift;
    var b = BoundsOf(go);
    go.transform.position += new UnityEngine.Vector3(origin.x + local.x - b.center.x, pivot ? gy - go.transform.position.y : gy - b.min.y, origin.z + local.z - b.center.z);
}
UnityEngine.GameObject Put(string path, UnityEngine.Vector3 local, float yaw, float scale, UnityEngine.Transform parent, float lift = 0f, bool pivot = false)
{
    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
    if (!prefab) { log.AppendLine("missing " + path); return null; }
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
    go.transform.SetParent(parent, true);
    go.transform.localScale = prefab.transform.localScale * scale;
    go.transform.rotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f) * prefab.transform.localRotation;
    go.transform.position = origin + local;
    Seat(go, local, lift, pivot);
    placed++;
    return go;
}
// the same, made as tall as told (for things whose size is not known by heart)
UnityEngine.GameObject PutTall(string path, UnityEngine.Vector3 local, float yaw, float height, UnityEngine.Transform parent, float lift = 0f)
{
    var go = Put(path, local, yaw, 1f, parent, lift);
    if (!go) return null;
    var b = BoundsOf(go);
    if (b.size.y > 0.001f) { go.transform.localScale *= height / b.size.y; Seat(go, local, lift, false); }
    return go;
}

var ground = Group("Ground");
var backdrop = Group("Backdrop");
var buildings = Group("Buildings");
var props = Group("Props");
var green = Group("Green");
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
UnityEngine.GameObject Leaves(UnityEngine.GameObject go, UnityEngine.Color leaf, string tag, string leafTexture = null)
{
    if (!go) return go;
    foreach (var r in go.GetComponentsInChildren<UnityEngine.MeshRenderer>(true))
    {
        var ms = r.sharedMaterials;
        for (var i = 0; i < ms.Length; i++)
        {
            var m0 = ms[i];
            if (!m0 || !m0.HasProperty("_Leaf_Base_Color") || m0.name.Contains("Branches")) continue;
            var k = m0.name + tag;
            if (!tinted.TryGetValue(k, out var dm))
            {
                var path = dataFolder + "/" + m0.name.Replace(" ", "_") + "_" + tag + ".mat";
                dm = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
                if (!dm) { dm = new UnityEngine.Material(m0); UnityEditor.AssetDatabase.CreateAsset(dm, path); } else dm.CopyPropertiesFromMaterial(m0);
                var sh = dm.shader;
                for (var pi = 0; pi < sh.GetPropertyCount(); pi++)
                {
                    var pn = sh.GetPropertyName(pi);
                    if (sh.GetPropertyType(pi) != UnityEngine.Rendering.ShaderPropertyType.Color || !pn.StartsWith("_Leaf")) continue;
                    var old = dm.GetColor(pn);
                    var shade = pn == "_Leaf_Base_Color" ? 1f : 0.82f;
                    dm.SetColor(pn, new UnityEngine.Color(leaf.r * shade, leaf.g * shade, leaf.b * shade, old.a));
                }
                // (the blossom's pink is also the shader's "frosting" on what faces up)
                if (dm.HasProperty("_Frosting_Color")) { var fc = dm.GetColor("_Frosting_Color"); dm.SetColor("_Frosting_Color", new UnityEngine.Color(UnityEngine.Mathf.Min(1f, leaf.r * 1.1f), UnityEngine.Mathf.Min(1f, leaf.g * 1.06f), leaf.b * 0.9f, fc.a)); }
                if (leafTexture != null)
                {
                    var lt = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(leafTexture);
                    if (lt) { dm.SetTexture("_Leaf_Texture", lt); if (dm.HasProperty("_Enable_Leaf_Normal")) dm.SetFloat("_Enable_Leaf_Normal", 0f); } else log.AppendLine("missing texture " + leafTexture);
                }
                UnityEditor.EditorUtility.SetDirty(dm);
                tinted[k] = dm;
            }
            ms[i] = dm;
        }
        r.sharedMaterials = ms;
    }
    return go;
}
var fire = new UnityEngine.Color(1f, 0.58f, 0.24f);
var warm = new UnityEngine.Color(1f, 0.74f, 0.44f);
var paper = new UnityEngine.Color(1f, 0.66f, 0.40f);
var cool = new UnityEngine.Color(0.55f, 0.85f, 1f);
var hotWater = Own("HotWater", new UnityEngine.Color(0.36f, 0.62f, 0.66f), new UnityEngine.Color(0.05f, 0.13f, 0.15f), 0.85f);
var koiWater = Own("KoiWater", new UnityEngine.Color(0.08f, 0.22f, 0.26f), new UnityEngine.Color(0.012f, 0.04f, 0.05f), 0.92f);

UnityEngine.Material steamMat;
{
    var texPath = dataFolder + "/Steam.png";
    var n = 64; var px = new UnityEngine.Color[n * n];
    for (var y = 0; y < n; y++)
        for (var x = 0; x < n; x++)
        {
            var d = new UnityEngine.Vector2(x - n / 2f + 0.5f, y - n / 2f + 0.5f).magnitude / (n / 2f);
            var a = S(1f - d); px[y * n + x] = new UnityEngine.Color(1f, 1f, 1f, a * a);
        }
    var tex = new UnityEngine.Texture2D(n, n, UnityEngine.TextureFormat.RGBA32, false);
    tex.SetPixels(px); tex.Apply();
    System.IO.File.WriteAllBytes(texPath, UnityEngine.ImageConversion.EncodeToPNG(tex));
    UnityEngine.Object.DestroyImmediate(tex);
    UnityEditor.AssetDatabase.ImportAsset(texPath);
    var ti = UnityEditor.AssetImporter.GetAtPath(texPath) as UnityEditor.TextureImporter;
    if (ti && (!ti.alphaIsTransparency || ti.wrapMode != UnityEngine.TextureWrapMode.Clamp)) { ti.alphaIsTransparency = true; ti.wrapMode = UnityEngine.TextureWrapMode.Clamp; ti.SaveAndReimport(); }
    var matPath = dataFolder + "/Steam.mat";
    steamMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matPath);
    if (!steamMat) { steamMat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Particles/Unlit")); UnityEditor.AssetDatabase.CreateAsset(steamMat, matPath); }
    steamMat.SetFloat("_Surface", 1f); steamMat.SetFloat("_Blend", 0f); steamMat.SetOverrideTag("RenderType", "Transparent");
    steamMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); steamMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); steamMat.SetInt("_ZWrite", 0);
    steamMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); steamMat.DisableKeyword("_ALPHATEST_ON");
    steamMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    steamMat.SetTexture("_BaseMap", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texPath)); steamMat.SetColor("_BaseColor", UnityEngine.Color.white);
    UnityEditor.EditorUtility.SetDirty(steamMat);
}
// a few slow puffs of steam rising off hot water
void Steam(UnityEngine.Vector3 at, float y, float r, float rate)
{
    var go = new UnityEngine.GameObject("Steam"); go.transform.SetParent(fx, false);
    go.transform.position = origin + new UnityEngine.Vector3(at.x, y, at.z); go.transform.rotation = UnityEngine.Quaternion.Euler(-90f, 0f, 0f);
    var ps = go.AddComponent<UnityEngine.ParticleSystem>();
    var mm = ps.main; mm.loop = true; mm.prewarm = true; mm.maxParticles = 24; mm.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
    mm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(5f, 7.5f); mm.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(0.22f, 0.45f);
    mm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(1.5f, 2.6f); mm.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.28f);
    mm.startColor = new UnityEngine.Color(0.86f, 0.93f, 1f, 0.27f);
    var em = ps.emission; em.rateOverTime = rate;
    var sh = ps.shape; sh.shapeType = UnityEngine.ParticleSystemShapeType.Box; sh.scale = new UnityEngine.Vector3(r * 1.3f, r * 1.3f, 0.1f);
    var col = ps.colorOverLifetime; col.enabled = true;
    var gr = new UnityEngine.Gradient();
    gr.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0f), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(0f, 0f), new UnityEngine.GradientAlphaKey(1f, 0.25f), new UnityEngine.GradientAlphaKey(0.6f, 0.6f), new UnityEngine.GradientAlphaKey(0f, 1f) });
    col.color = new UnityEngine.ParticleSystem.MinMaxGradient(gr);
    var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0f, 0.6f, 1f, 1.7f));
    var pr = go.GetComponent<UnityEngine.ParticleSystemRenderer>(); pr.sharedMaterial = steamMat; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; pr.receiveShadows = false;
}

// ---- what stands where: the land is blocked by boxes under what stands on it, and nothing is put into something else ----
var taken = new System.Collections.Generic.List<(UnityEngine.Vector3 at, float r)>();
void BlockBox(UnityEngine.Vector3 at, float w, float d, float yaw, float h = 2f)
{
    var c = new UnityEngine.GameObject("Blocker"); c.transform.SetParent(nav, false);
    c.transform.localPosition = at + UnityEngine.Vector3.up * (H(at.x, at.z) + h / 2f - 0.4f); c.transform.localRotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
    c.AddComponent<UnityEngine.BoxCollider>().size = new UnityEngine.Vector3(w, h + 0.8f, d);
}
void Block(UnityEngine.Vector3 at, float w, float d, float yaw, float h = 2f)
{
    BlockBox(at, w, d, yaw, h);
    taken.Add((at, UnityEngine.Mathf.Max(w, d) * 0.55f + 0.6f));
}
// a place nobody walks (a pool): the navmesh is cut there, and nothing is built on it
void NoWalk(UnityEngine.Vector3 at, float w, float d, float yaw)
{
    var c = new UnityEngine.GameObject("No Walk"); c.transform.SetParent(nav, false);
    c.transform.localPosition = at + UnityEngine.Vector3.up * T1; c.transform.localRotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
    var mv = c.AddComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
    mv.size = new UnityEngine.Vector3(w, 8f, d); mv.center = UnityEngine.Vector3.zero; mv.area = 1;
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
// a light at a place, its height counted from the land
void Lamp(UnityEngine.Vector3 local, UnityEngine.Color color, float range, float intensity, bool always = true)
{
    var l = new UnityEngine.GameObject("Light"); l.transform.SetParent(always ? lights : fx, false); l.transform.position = G(local);
    var pl = l.AddComponent<UnityEngine.Light>(); pl.type = UnityEngine.LightType.Point; pl.color = color; pl.range = range; pl.intensity = intensity; pl.shadows = UnityEngine.LightShadows.None;
    lightCount++;
}
void Fire(UnityEngine.Vector3 at, float height, float scale, float range, float intensity, bool always = true)
{
    Put(DFX + "FX_Fire_01.prefab", at, 0f, scale, fx, height);
    Lamp(at + UnityEngine.Vector3.up * (height + 0.8f), fire, range, intensity, always);
}
// a paper lantern on its post, a stone lantern, a paper lantern hung under an eave
void PostLantern(UnityEngine.Vector3 at, bool always = true)
{
    Prop(SEP + "Lantern_Post_0" + Pick(1, 2, 3, 4) + ".prefab", at, R() * 360f, 1.6f, 0.8f);
    Lamp(at + UnityEngine.Vector3.up * 3.5f, paper, 12f, 2.6f, always);
}
void StoneLantern(UnityEngine.Vector3 at, bool always = false)
{
    Prop(SEP + "Lantern_Stone_0" + Pick(1, 2, 3, 4) + ".prefab", at, R() * 360f, 1.7f, 0.9f);
    Lamp(at + UnityEngine.Vector3.up * 1.9f, warm, 7f, 1.9f, always);
}
void HungLantern(UnityEngine.Vector3 at, float height, bool lit = true)
{
    Put(SEP + "Lantern_0" + Pick(4, 7) + ".prefab", at, R() * 360f, 2.3f, props, height);
    if (lit) Lamp(at + UnityEngine.Vector3.up * (height + 0.4f), paper, 9f, 2.2f, false);
}

// ---- the ways: cobbles on the street and the lanes, gravel in the courts ----
float Band(float d, float half) => 1f - S((d - half) / 0.9f);
float Paved(float x, float z)
{
    var p = 0f;
    if (z > -39f && z < 37.5f) p = UnityEngine.Mathf.Max(p, Band(UnityEngine.Mathf.Abs(x), 4.8f));
    if (z > -31f && z < 28f) { p = UnityEngine.Mathf.Max(p, Band(UnityEngine.Mathf.Abs(x - WL), 1.4f)); p = UnityEngine.Mathf.Max(p, Band(UnityEngine.Mathf.Abs(x - EL), 1.4f)); }
    if (x > WL - 1.4f && x < EL + 1.4f)
    {
        p = UnityEngine.Mathf.Max(p, Band(UnityEngine.Mathf.Abs(z + 29.5f), 1.4f));
        p = UnityEngine.Mathf.Max(p, Band(UnityEngine.Mathf.Abs(z + 11.8f), 1.3f));
        p = UnityEngine.Mathf.Max(p, Band(UnityEngine.Mathf.Abs(z - 26.5f), 1.7f));
    }
    if (x > WL - 1.4f && x < 0f) p = UnityEngine.Mathf.Max(p, Band(UnityEngine.Mathf.Abs(z - 8.1f), 1.5f));
    if (x > 0f && x < EL + 1.4f) p = UnityEngine.Mathf.Max(p, Band(UnityEngine.Mathf.Abs(z - 15.2f), 1.3f));
    return p;
}
bool OnWay(UnityEngine.Vector3 p) => Paved(p.x, p.z) > 0.5f;
float Court(float x, float z) => (z > 24.5f && z < 36.5f && UnityEngine.Mathf.Abs(x) > 5.5f && UnityEngine.Mathf.Abs(x) < 34.5f) || (x > 22.8f && x < 34.5f && z > -3.5f && z < 17.5f) ? 1f : 0f;

// ---- the terrain ----
UnityEngine.Texture2D Tex(string path) { var t = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(path); if (!t) log.AppendLine("missing texture " + path); return t; }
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
{
    const float size = 280f, height = 70f, baseHeight = 10f;
    var lGrass = Layer("Grass", Tex("Assets/PolygonNatureBiomes/PNB_Meadow_Forest/Terrain/Grass_Texture_01.png"), null, 8f, new UnityEngine.Color(0.56f, 0.74f, 0.62f));
    var lMoss = Layer("Moss", Tex(SET + "Env/Moss_01.png"), Tex(SET + "Env/Moss_01_Normals.png"), 7f, new UnityEngine.Color(0.62f, 0.78f, 0.66f));
    var lEarth = Layer("Earth", Tex(SET + "Env/Dirt_02.png"), Tex(SET + "Env/Dirt_02_Normals.png"), 7f, new UnityEngine.Color(0.62f, 0.62f, 0.68f));
    var lCobbles = Layer("Cobbles", Tex(SET + "Env/Cobblestone_01.png"), Tex(SET + "Env/Cobblestone_01_Normals.png"), 6f, new UnityEngine.Color(0.86f, 0.86f, 0.94f));
    var lGravel = Layer("Gravel", Tex(SET + "Env/Gravel_01.png"), Tex(SET + "Env/Gravel_01_Normals.png"), 6f, new UnityEngine.Color(0.84f, 0.84f, 0.90f));
    var lStone = Layer("Stone", Tex(SET + "Building/Stone_Wall_Half_Texture_01.png"), Tex(SET + "Building/Stone_Wall_Half_01_Normals.png"), 9f, new UnityEngine.Color(0.72f, 0.74f, 0.84f));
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
            heights[zi, xi] = UnityEngine.Mathf.Clamp01((H(x, z) + baseHeight) / height);
        }
    td.SetHeights(0, 0, heights);
    td.terrainLayers = new[] { lGrass, lMoss, lEarth, lCobbles, lGravel, lStone };
    var amRes = 1024;
    td.alphamapResolution = amRes;
    var maps = new float[amRes, amRes, 6];
    for (var zi = 0; zi < amRes; zi++)
        for (var xi = 0; xi < amRes; xi++)
        {
            var x = (xi + 0.5f) / amRes * size - size / 2f;
            var z = (zi + 0.5f) / amRes * size - size / 2f;
            var steep = td.GetSteepness((xi + 0.5f) / amRes, (zi + 0.5f) / amRes);
            var paved = Paved(x, z); var court = Court(x, z); var wet = PoolDepth(x, z);
            var w = new float[6];
            w[0] = 0.6f + (UnityEngine.Mathf.PerlinNoise(x * 0.06f + 11f, z * 0.06f + 3f) - 0.5f) * 0.6f;
            w[1] = UnityEngine.Mathf.Clamp01((UnityEngine.Mathf.PerlinNoise(x * 0.09f + 19f, z * 0.09f + 7f) - 0.42f) * 3f);
            w[2] = wet * 4f + UnityEngine.Mathf.Clamp01((UnityEngine.Mathf.PerlinNoise(x * 0.11f + 5f, z * 0.11f + 31f) - 0.62f) * 4f);
            w[3] = paved * 5f * UnityEngine.Mathf.Clamp01(0.5f + UnityEngine.Mathf.PerlinNoise(x * 0.35f, z * 0.35f) * 1.2f);
            w[4] = court * 3f * (1f - paved);
            w[5] = UnityEngine.Mathf.Clamp01((steep - 34f) / 10f) * 5f * (1f - wet);
            var sum = w.Sum();
            for (var k = 0; k < w.Length; k++) maps[zi, xi, k] = w[k] / sum;
        }
    td.SetAlphamaps(0, 0, maps);
    UnityEditor.EditorUtility.SetDirty(td);
    UnityEditor.AssetDatabase.SaveAssets();
    var terrainGo = UnityEngine.Terrain.CreateTerrainGameObject(td);
    terrainGo.name = "Terrain";
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(terrainGo, scene);
    terrainGo.transform.SetParent(nav, false);
    terrainGo.transform.localPosition = new UnityEngine.Vector3(-size / 2f, -baseHeight, -size / 2f);
    var terrain = terrainGo.GetComponent<UnityEngine.Terrain>();
    terrain.drawInstanced = true;
    terrain.heightmapPixelError = 3f;
    terrain.basemapDistance = 400f;
    terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
}
// the town's edges: nobody walks past the fences, the gate wall or the way in
BlockBox(V(0f, -39.2f), 84f, 1.2f, 0f, 5f); BlockBox(V(0f, 36.6f), 84f, 1.2f, 0f, 5f);
BlockBox(V(-35.6f, 0f), 1.2f, 84f, 0f, 9f); BlockBox(V(35.6f, 0f), 1.2f, 84f, 0f, 9f);

// ---- the water: the steaming pool and the koi pond west of the street with their neck, the bath's pool in the east ----
void Water(UnityEngine.Vector3 c, float r, UnityEngine.Material m, float level)
{
    var w = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cylinder);
    w.name = "Water"; UnityEngine.Object.DestroyImmediate(w.GetComponent<UnityEngine.Collider>());
    w.transform.SetParent(ground, false); w.transform.localPosition = c + UnityEngine.Vector3.up * level; w.transform.localScale = new UnityEngine.Vector3(r * 2f, 0.01f, r * 2f);
    var mr = w.GetComponent<UnityEngine.MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
}
{
    var level = T1 - 0.3f;
    Water(hotWest, 4.9f, hotWater, level); Water(koi, 4.7f, koiWater, level - 0.01f); Water(hotEast, 4.3f, hotWater, level);
    var neck = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);
    neck.name = "Water Neck"; UnityEngine.Object.DestroyImmediate(neck.GetComponent<UnityEngine.Collider>());
    neck.transform.SetParent(ground, false); neck.transform.localPosition = V(-12f, 8f) + UnityEngine.Vector3.up * (level - 0.012f); neck.transform.localScale = new UnityEngine.Vector3(5.6f, 0.01f, 5f);
    neck.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = koiWater; neck.GetComponent<UnityEngine.MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    // nobody walks in the pools (the bridge's strip between the two is left alone)
    NoWalk(V(-12f, 1.9f), 8f, 8.2f, 0f); NoWalk(V(-12f, 2.4f), 7.4f, 7.4f, 45f); NoWalk(V(-12f, 13.9f), 7.6f, 7.4f, 0f); NoWalk(V(-12f, 13.6f), 7.2f, 7.2f, 45f);
    NoWalk(hotEast, 9.4f, 9.4f, 0f); NoWalk(hotEast, 9.4f, 9.4f, 45f);
    foreach (var p in pools) taken.Add((p.c, p.r + 0.4f));
    taken.Add((bridgeAt, 4.4f));
    // stones round each pool's rim, a stone lantern or two by each
    foreach (var p in pools)
        for (var k = 0; k < 15; k++)
        {
            var a = k * 24f + R() * 10f;
            var at = p.c + Polar(a, p.r + 0.1f + R() * 0.5f);
            if (UnityEngine.Mathf.Abs(at.x + 12f) < 4.6f && at.z > 5.6f && at.z < 10.6f) continue;   // the neck and the bridge
            PutTall(SEE + "Rock_Small_" + Pick("09", "10") + ".prefab", at, R() * 360f, 0.5f + R() * 0.5f, props, -0.12f);
        }
    StoneLantern(V(-17.4f, -1.2f), true); StoneLantern(V(-6.6f, 5.9f)); StoneLantern(V(-17.2f, 17.6f)); StoneLantern(V(-6.8f, 10.4f), true);
    StoneLantern(V(22.8f, -1.4f)); StoneLantern(V(32.2f, 5.4f), true);
    Lamp(hotWest + UnityEngine.Vector3.up * 1.4f, cool, 9f, 1.3f); Lamp(hotEast + UnityEngine.Vector3.up * 1.4f, cool, 9f, 1.3f);
    Steam(hotWest, level + 0.2f, 3.4f, 2.6f); Steam(hotEast, level + 0.2f, 3f, 2.4f);
    // lilies and a little boat on the koi pond
    for (var k = 0; k < 5; k++) { var at = koi + Polar(k * 72f + 20f, 1.4f + R() * 2f); var lil = Put(SEE + "Lillies_0" + Pick(1, 2, 3) + ".prefab", at, R() * 360f, 1.2f, props); if (lil) lil.transform.position = new UnityEngine.Vector3(lil.transform.position.x, origin.y + level + 0.02f, lil.transform.position.z); }
    var boat = Put(FK + "Vehicles/SM_Veh_Boat_Dinghy_01.prefab", koi + V(0.6f, -0.4f), 70f, 0.7f, props);
    if (boat) boat.transform.position += UnityEngine.Vector3.up * (origin.y + level - 0.1f - BoundsOf(boat).min.y);
    // the red bridge over the neck, on the side path from the street to the west lane; its own shape is walked on
    var bridge = Put(SEB + "Bridge_02.prefab", bridgeAt, 0f, 1f, nav);
    if (bridge)
    {
        bridge.transform.localScale = UnityEngine.Vector3.Scale(bridge.transform.localScale, new UnityEngine.Vector3(1.12f, 0.5f, 1.45f));
        Seat(bridge, bridgeAt, T1 - H(bridgeAt.x, bridgeAt.z) - 0.1f, false);
        foreach (var mf in bridge.GetComponentsInChildren<UnityEngine.MeshFilter>()) { var mc = mf.gameObject.AddComponent<UnityEngine.MeshCollider>(); mc.sharedMesh = mf.sharedMesh; }
        var bb = BoundsOf(bridge);
        log.AppendLine("bridge " + bb.size.ToString("F1") + " top " + (bb.max.y - origin.y).ToString("F2"));
    }
}

// ---- the houses: the rice cake shop and the leaning tea house below, the Sleeping Carp in the middle ----
UnityEngine.GameObject House(string name, UnityEngine.Vector3 at, float yaw, float scale, float sink = 0.12f)
{
    var go = Put(SE + "Buildings/Presets/" + name + ".prefab", at, yaw, scale, buildings, -sink, true);
    if (!go) return null;
    var b = BoundsOf(go);
    Block(at, b.size.x + 0.4f, b.size.z + 0.4f, 0f, 3f);
    log.AppendLine("house " + name + " at " + at + " size " + b.size.ToString("F1"));
    return go;
}
var riceAt = V(-12.2f, -20f); var teaAt = V(12.8f, -21f); var bathAt = V(13.4f, 7f);
{
    // the rice cake shop, west of the street: paper lanterns, a door curtain, a counter of rice cakes, the cat on a barrel
    House("Building_Shop_01", riceAt, 90f, 1f);
    HungLantern(V(-7.2f, -24f), 2.7f); HungLantern(V(-7.2f, -16f), 2.7f);
    Put(SEP + "Sign_04.prefab", V(-7.5f, -20f), 90f, 2f, props, 2.9f);
    Prop(SEP + "Market_Stand_01.prefab", V(-6.4f, -18.2f), 90f, 1.7f, 2f, 4.4f);
    for (var k = 0; k < 4; k++) Put(SEP + Pick("Food_Ricecake_01", "Food_Dango_01", "Food_Ricecake_01") + ".prefab", V(-6.4f, -19.6f + k * 0.9f), R() * 360f, 2f, props, 1.72f);
    PutTall(SEP + "Barrel_01.prefab", V(-6.6f, -14.6f), 0f, 1.25f, props); taken.Add((V(-6.6f, -14.6f), 0.9f));
    var cat = PutTall("Assets/Low Poly Animated Animals/- Prefabs/Animals/Cat_Orange.prefab", V(-6.6f, -14.6f), 100f, 0.8f, props, 1.25f);
    if (cat)
    {
        cat.name = "The Cat";
        foreach (var mb in cat.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(mb);
        foreach (var a in cat.GetComponentsInChildren<UnityEngine.Animator>(true)) UnityEngine.Object.DestroyImmediate(a);
        foreach (var c in cat.GetComponentsInChildren<UnityEngine.Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        foreach (var rb in cat.GetComponentsInChildren<UnityEngine.Rigidbody>(true)) UnityEngine.Object.DestroyImmediate(rb);
        foreach (var ag in cat.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true)) UnityEngine.Object.DestroyImmediate(ag);
    }
    Prop(SEP + "Sign_01.prefab", V(-6.4f, -26.6f), 90f, 1.8f, 1f);
    // the tea house, east of the street: it leans (a pole holds it up), benches under a paper umbrella, a great teapot for a sign
    var tea = House("Building_Shop_02", teaAt, 270f, 1f);
    if (tea) tea.transform.RotateAround(G(teaAt), UnityEngine.Vector3.right, 3.6f);
    HungLantern(V(7.6f, -25f), 2.7f); HungLantern(V(7.6f, -17f), 2.7f);
    Put(SEP + "Sign_04.prefab", V(7.8f, -21f), 270f, 2f, props, 2.9f);
    PutTall(SEP + "Teapot_01.prefab", V(7.2f, -21f), 200f, 1.5f, props, 4.3f);
    Prop(SEP + "Umbrella_01.prefab", V(6.6f, -26.4f), 0f, 2.3f, 0.6f);
    Prop(SEP + "Bench_03.prefab", V(6.6f, -24.8f), 0f, 1.5f, 3.2f, 1f); Prop(SEP + "Bench_03.prefab", V(6.4f, -28f), 0f, 1.5f, 3.2f, 1f);
    PutTall(SEP + "Tea_Set_01.prefab", V(6.6f, -24.8f), 90f, 0.55f, props, 0.74f);
    Prop(SEP + "Sign_03.prefab", V(6.2f, -15f), 270f, 1.8f, 1f);
    // the Sleeping Carp, the bathhouse: the carp on its board over the door, the curtain, lanterns, tubs and buckets by its side
    House("Building_House_ Large_01", bathAt, 270f, 1.15f);
    Put(SEP + "Sign_02.prefab", V(7.1f, 7f), 270f, 3f, props, 4.3f);
    Lamp(V(6.2f, 7f) + UnityEngine.Vector3.up * 5.2f, paper, 9f, 2.4f);
    Put(SEP + "Sign_04.prefab", V(7.2f, 7f), 270f, 2f, props, 2.9f);
    HungLantern(V(7f, 3.4f), 2.7f); HungLantern(V(7f, 10.6f), 2.7f);
    Prop(SEP + "Bath_01.prefab", V(21.4f, -2.4f), 20f, 1.3f, 3.2f);
    Prop(SEP + "Bath_01.prefab", V(33f, 0.4f), 0f, 1.3f, 3.2f);
    foreach (var (x, z) in new[] { (23.4f, 7.6f), (31.8f, -2.2f) }) Prop(SEP + "Bucket_0" + Pick(1, 2, 3) + ".prefab", V(x, z), R() * 360f, 1.7f, 0.7f);
    Prop(SEP + "Folding_Screen_01.prefab", V(32.8f, 8.4f), 250f, 1.8f, 3.4f, 0.8f);
    Prop(SEP + "Drying_Rack_01.prefab", V(22.6f, 16.6f), 90f, 1.3f, 3.6f, 1.6f);
}

// ---- the gate at the street's top: the castle's closed gate in its wall, towers behind it, banners, braziers ----
{
    var gate = Put(SEB + "Gate_Dobei_03.prefab", V(0f, 39f), 180f, 2.4f, backdrop, -0.1f);
    foreach (var x in new[] { -12f, -24f, -36f, -48f, 12f, 24f, 36f, 48f })
        Put(SEB + "Fence_Dobei_Double_01.prefab", V(x, 39f), 0f, 2.4f, backdrop, -0.3f);
    foreach (var x in new[] { -21f, 21f }) Put(SE + "Buildings/Presets/Building_Castle_Tower_0" + (x < 0f ? 1 : 2) + ".prefab", V(x, 47.5f), 180f, 1f, backdrop, -0.5f, true);
    foreach (var x in new[] { -12.6f, 12.6f, -24.6f, 24.6f }) PutTall(SEP + "Banner_0" + Pick(6, 7) + ".prefab", V(x, 36.7f), 0f, 4.2f, backdrop, 2.2f);
    foreach (var x in new[] { -6.4f, 6.4f })
    {
        Prop(SEP + "Brazier_02.prefab", V(x, 34.6f), 0f, 1.9f, 1.6f);
        Fire(V(x, 34.6f), 1.9f, 0.9f, 14f, 2.8f);
    }
    Prop(SEP + "Lantern_Feature_01.prefab", V(-7.2f, 31.2f), 0f, 1.7f, 1.4f); Lamp(V(-7.2f, 31.2f) + UnityEngine.Vector3.up * 1.4f, warm, 8f, 2f, false);
    if (gate) log.AppendLine("gate " + BoundsOf(gate).size.ToString("F1"));
}

// ---- work places (docs/tower-design.md, section 16): every skill has one; stands face the work ----
var work = Group("Work"); town.Work = work;
var workProps = Group("Work Props");
var standCount = 0;
UnityEngine.Transform WorkPlace(string kind) { var t = new UnityEngine.GameObject(kind).transform; t.SetParent(work, false); return t; }
void StandAt(UnityEngine.Transform place, UnityEngine.Vector3 at, UnityEngine.Vector3 toward)
{
    var s = new UnityEngine.GameObject("Stand " + (place.childCount + 1)).transform; s.SetParent(place, false);
    s.position = G(at); s.rotation = UnityEngine.Quaternion.Euler(0f, Facing(at, toward), 0f);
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
    else if (go) taken.Add((at, 0.5f));
    return go;
}
// Magic: the wayside shrine by the way in, behind its little gate
{
    var place = WorkPlace("Magic"); var c = V(-11f, -35.4f);
    WProp(SEP + "Shrine_01.prefab", c, 0f, 2f, 2.6f, 2.2f);
    Lamp(c + V(0f, 1.4f) + UnityEngine.Vector3.up * 2.4f, cool, 8f, 2.2f);
    foreach (var x in new[] { -2.6f, 2.6f }) StoneLantern(c + V(x, 1f));
    for (var i = 0; i < 3; i++) StandAt(place, c + V(-2f + i * 2f, 2.9f), c);
}
// Farming: the rice paddy in the lower west yard
{
    var place = WorkPlace("Farming");
    for (var ix = 0; ix < 5; ix++)
        for (var iz = 0; iz < 5; iz++)
            WProp(SEE + "Rice_01.prefab", V(-31.4f + ix * 1.9f + R() * 0.3f, -26.6f + iz * 1.9f + R() * 0.3f), R() * 360f, 1.25f);
    taken.Add((V(-27.6f, -22.8f), 5.4f));
    for (var i = 0; i < 4; i++) StandAt(place, V(-22.3f, -26f + i * 2.3f), V(-27f, -26f + i * 2.3f));
    WProp(SEP + "Tool_Hoe_01.prefab", V(-22.6f, -28.4f), 30f, 1.6f);
    WProp(SEP + "WinnowingBasket_01.prefab", V(-23f, -17f), 0f, 1.7f);
}
// Gathering: the tea bushes along the yard's north side
{
    var place = WorkPlace("Gathering");
    for (var i = 0; i < 4; i++)
    {
        var at = V(-31.2f + i * 2.5f, -15f);
        TintAll(WProp(SEE + "Bush_0" + Pick(1, 2) + ".prefab", at, R() * 360f, 0.42f, 1.6f), new UnityEngine.Color(0.8f, 1.1f, 0.8f), "Tea");
        if (i < 3) StandAt(place, at + V(0.6f, 2f), at);
    }
    WProp(SEP + "Basket_0" + Pick(1, 2, 3) + ".prefab", V(-23.4f, -13.4f), 0f, 1.7f, 0.8f);
}
// Cooking: the fire pit behind the tea house, a kettle hung over it, steamers on a table
{
    var place = WorkPlace("Cooking"); var c = V(26.2f, -15.6f);
    WProp(SEP + "Firepit_01.prefab", c, 0f, 1.5f, 2.6f);
    WProp(SEP + "Hearth_Hanging_01.prefab", c, 30f, 1.5f);
    Fire(c, 0.25f, 0.7f, 12f, 2.6f);
    var table = WProp(SEP + "Table_01.prefab", c + V(3.6f, 2.4f), 20f, 2.2f, 2.2f, 3.2f);
    var top = table ? BoundsOf(table).max.y - origin.y - H(c.x + 3.6f, c.z + 2.4f) : 0.7f;
    for (var k = 0; k < 3; k++) Put(SEP + Pick("Steam_Pot_01", "Food_Noodles_01", "Food_Sushi_01", "Bowl_01") + ".prefab", c + V(3.3f + k * 0.5f, 1.6f + k * 0.8f), R() * 360f, 2f, workProps, top);
    Around(place, c, 2.5f, 3, 200f, 320f); StandAt(place, c + V(1.6f, 2.6f), c + V(3.6f, 2.4f));
}
// Alchemy: the vats and crocks in the lower east yard
{
    var place = WorkPlace("Alchemy"); var c = V(27.4f, -27.4f);
    WProp(SEP + "Vat_01.prefab", c + V(-1.6f, 1.6f), 0f, 1.25f, 2.3f);
    WProp(SEP + "Vat_01.prefab", c + V(1.8f, 1.9f), 40f, 1.25f, 2.3f);
    WProp(SEP + "Fermentation_Crock_01.prefab", c + V(4.4f, 0.4f), 0f, 1.3f, 1.6f);
    WProp(SEP + "Fermentation_Crock_01.prefab", c + V(-4.2f, 0.6f), 0f, 1.3f, 1.6f);
    foreach (var x in new[] { -2.6f, 0.2f, 3f }) WProp(SEP + "Dye_Pot_0" + Pick(1, 2) + ".prefab", c + V(x, -0.4f), R() * 360f, 1.8f, 0.9f);
    for (var i = 0; i < 3; i++) StandAt(place, c + V(-2.4f + i * 2.6f, -2.2f), c + V(-2.4f + i * 2.6f, 1f));
    Lamp(c + UnityEngine.Vector3.up * 2.4f, new UnityEngine.Color(0.6f, 1f, 0.7f), 8f, 1.6f, false);
}
// Fishing and Sailing: the koi pond
{
    var fish = WorkPlace("Fishing"); var sail = WorkPlace("Sailing");
    Around(fish, koi, 5.9f, 4, 262f, 372f);
    Around(sail, koi, 5.9f, 2, 62f, 100f);
}
// Woodcutting: the bamboo grove by the west fence
{
    var place = WorkPlace("Woodcutting");
    foreach (var (x, z, n) in new[] { (-31f, -1.4f, 1), (-27.6f, -2.4f, 3), (-31.2f, 3.6f, 4), (-27f, 2.8f, 2) })
    {
        var at = V(x, z);
        WProp(SEE + "Bamboo_0" + n + ".prefab", at, R() * 360f, 1.0f);
        Block(at, 1.3f, 1.3f, 0f);
        Around(place, at, 1.8f, 1, 80f, 110f);
    }
    WProp(SEP + "Bamboo_Pile_01.prefab", V(-24.4f, 4.8f), 80f, 1.5f, 2.2f, 1.4f);
}
// Taming: the pen by the bamboo, nests in its straw
{
    var place = WorkPlace("Taming"); var c = V(-28.6f, 13.2f);
    for (var k = 0; k < 3; k++)
    {
        var o = -2.6f + k * 2.6f;
        Put(SEB + "Fence_01.prefab", c + V(o, 3.9f), 0f, 1f, workProps); Put(SEB + "Fence_01.prefab", c + V(o, -3.9f), 0f, 1f, workProps);
        Put(SEB + "Fence_01.prefab", c + V(-3.9f, o), 90f, 1f, workProps); if (k != 1) Put(SEB + "Fence_01.prefab", c + V(3.9f, o), 90f, 1f, workProps);
    }
    Block(c + V(0f, 3.9f), 7.8f, 0.4f, 0f); Block(c + V(0f, -3.9f), 7.8f, 0.4f, 0f); Block(c + V(-3.9f, 0f), 0.4f, 7.8f, 0f);
    taken.Add((c, 4.4f));
    WProp(SEP + "Nest_01.prefab", c + V(-1.6f, 1.4f), 0f, 2.2f); WProp(SEP + "Nest_01.prefab", c + V(-1.4f, -1.8f), 40f, 2.2f);
    WProp(SEP + "StrawBag_Pile_01.prefab", c + V(-2.4f, -0.2f), 0f, 1.3f);
    WProp(SEP + "Water_Basin_01.prefab", c + V(1f, 2.6f), 0f, 1.4f);
    for (var i = 0; i < 3; i++) StandAt(place, c + V(4.9f, -2.4f + i * 2.4f), c);
}
// Melee and Healing: the dojo court under the gate wall, armour on stands
{
    var melee = WorkPlace("Melee"); var heal = WorkPlace("Healing");
    for (var i = 0; i < 6; i++)
    {
        var at = V(-28.4f + i * 3.6f, 34.4f);
        var kind = Pick(1, 2);
        var stand = WProp(SEP + "Armor_Stand_0" + kind + ".prefab", at, 180f, 1.5f, 1.2f);
        var armour = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(SEP + "Armor_Stand_0" + kind + "_Insert_0" + Pick(1, 2) + ".prefab");
        if (stand && armour) { var ag = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(armour, scene); ag.transform.SetParent(stand.transform, false); ag.transform.localPosition = UnityEngine.Vector3.zero; ag.transform.localRotation = UnityEngine.Quaternion.identity; ag.transform.localScale = UnityEngine.Vector3.one; }
        StandAt(i < 4 ? melee : heal, at + V(0f, -1.7f), at);
    }
    StandAt(heal, V(-12f, 30.4f), V(-12f, 34.4f));
    WProp(SEP + "Katana_Stand_01.prefab", V(-7.4f, 34.6f), 180f, 1.7f, 1.4f);
}
// Ranged: targets at the west bank, shot from the court
{
    var place = WorkPlace("Ranged");
    for (var i = 0; i < 3; i++)
    {
        var at = V(-33.6f, 25.4f + i * 2.3f);
        WProp(SEP + "Target_01.prefab", at, 90f, 1.4f, 1.4f);
        StandAt(place, at + V(9f, 0f), at);
    }
}
// Crafting: the smithy under the gate wall, east of the street
{
    var place = WorkPlace("Crafting");
    WProp(SEP + "Furnace_01.prefab", V(13f, 34.2f), 90f, 1.8f, 4.2f, 2.2f);
    Fire(V(13f, 34.2f), 1.2f, 0.55f, 11f, 2.4f);
    foreach (var x in new[] { 9.8f, 15.6f })
    {
        var at = V(x, 31.2f);
        PutTall(SEP + "Wood_01.prefab", at, 0f, 0.7f, workProps);
        PutTall(SEP + "Anvil_01.prefab", at, 0f, 0.75f, workProps, 0.68f);
        Block(at, 1.6f, 1f, 0f);
        StandAt(place, at + V(0f, -1.6f), at);
    }
    WProp(SEP + "Workbench_01.prefab", V(19f, 34f), 0f, 1.6f, 3.2f, 1.8f);
    StandAt(place, V(19f, 32.2f), V(19f, 34f));
    WProp(SEP + "Grinding_Stone_01.prefab", V(7.6f, 33.6f), 0f, 1.6f, 1.2f);
}
// Mining: the basalt at the east bank
{
    var place = WorkPlace("Mining"); var c = V(29.4f, 33f);
    foreach (var (x, z, h, n) in new[] { (-2.6f, 1.2f, 3.6f, 1), (0f, 1.9f, 4.6f, 2), (2.6f, 1.4f, 3.9f, 3), (4.6f, -0.6f, 3f, 4) })
        PutTall(SEE + "Rock_Basalt_0" + n + ".prefab", c + V(x, z), R() * 360f, h, workProps, -0.3f);
    Block(c + V(0.6f, 1.6f), 9f, 2.6f, 0f); Block(c + V(4.8f, -0.6f), 2.2f, 2.6f, 0f);
    for (var i = 0; i < 4; i++) StandAt(place, c + V(-3.6f + i * 2.1f, -1.4f), c + V(-3f + i * 2f, 1.6f));
    WProp(SEP + "Metal_Block_01.prefab", c + V(-5.6f, 0.6f), 20f, 2.2f, 1f);
    Lamp(c + V(0f, -0.6f) + UnityEngine.Vector3.up * 2.6f, cool, 9f, 1.8f, false);
}
log.AppendLine("work stands " + standCount);

// ---- the resting place (!tower rest): the bath's yard beside the east pool, benches to sit on and beds to sleep in ----
{
    var rest = Group("Resting Place");
    var restSpots = new UnityEngine.GameObject("Rest Spots").transform; restSpots.SetParent(rest, false);
    town.RestSpots = restSpots;
    var c = V(28f, 12.4f);
    Prop(SEP + "Lantern_Feature_01.prefab", c, 0f, 1.8f, 1.5f);
    Lamp(c + UnityEngine.Vector3.up * 1.6f, warm, 11f, 2.8f);
    for (var i = 0; i < 8; i++)
    {
        var a = i * 45f + 20f;
        var at = c + Polar(a, 3.5f);
        var sleep = i % 4 == 3;
        var yaw = Facing(at, c);
        var s = new UnityEngine.GameObject((sleep ? "Sleep " : "Sit ") + (i + 1)).transform; s.SetParent(restSpots, false);
        var piece = sleep ? Put(SEP + "Bed_02.prefab", at, yaw, 1.15f, rest) : Put(SEP + "Bench_03.prefab", at, yaw + 90f, 1.4f, rest);
        taken.Add((at, sleep ? 1.6f : 1.3f));
        s.SetPositionAndRotation(new UnityEngine.Vector3(origin.x + at.x, piece ? BoundsOf(piece).max.y - (sleep ? 0.06f : 0.02f) : origin.y + T1 + 0.4f, origin.z + at.z), UnityEngine.Quaternion.Euler(0f, yaw, 0f));
    }
}

// ---- the people, with the islands' own standing idle ----
{
    var idle = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.RuntimeAnimatorController>("Assets/Animations/Barkeep.controller");
    void Person(string key, string model, UnityEngine.Vector3 at, UnityEngine.Vector3 face, float scale)
    {
        var go = Put(SE + "Characters/" + model + ".prefab", at, Facing(at, face), scale, people);
        if (!go) { log.AppendLine("no model " + model + " for " + key); return; }
        go.name = key;
        go.transform.position = G(at);
        foreach (var a in go.GetComponentsInChildren<UnityEngine.Animator>(true)) { a.runtimeAnimatorController = idle; a.applyRootMotion = false; }
        var npc = go.AddComponent<IslandNpc>();
        npc.Key = key; npc.HeadHeight = BoundsOf(go).size.y + 0.1f; npc.TalkDistance = 3.5f;
        taken.Add((at, 1f));
        Lamp(at + UnityEngine.Vector3.up * 2.4f, warm, 5f, 1.3f, false);
        log.AppendLine("person " + key + " height " + BoundsOf(go).size.y.ToString("F2"));
    }
    Person("daigo", "SM_Chr_Soldier_Male_01", V(2.8f, 33.2f), V(0f, 0f), 1.12f);           // before the closed gate
    Prop(SEP + "Stool_01.prefab", V(4.3f, 34.4f), 20f, 1.6f, 0.9f);                         // Sumire's stool for him (he has not sat down in forty years)
    Person("oolong", "SM_Chr_Nobility_Male_01", V(5.8f, -20f), V(-4f, -20f), 0.95f);       // at his leaning tea house's door
    Person("mochi", "SM_Chr_Generic_Female_01", V(-5.6f, -21.8f), V(4f, -21.8f), 0.72f);   // by her grandmother's counter
    Person("sumire", "SM_Chr_Geisha_01", V(5.9f, 9.2f), V(-4f, 9.2f), 1.02f);              // at the Sleeping Carp's door
    Person("judge", "SM_Chr_Generic_Male_01", V(-19.8f, 8.1f), V(-7f, 8f), 1f);          // RavenMMO, the Retired Judge (a tribute, 2026-12-03)
}

// ---- arrival and strolls ----
var spawn = new UnityEngine.GameObject("Spawn Point"); spawn.transform.SetParent(root.transform, false);
spawn.transform.position = G(V(0f, -33.5f));
town.SpawnPoint = spawn.transform;
var strolls = Group("Strolls"); town.Strolls = strolls;
foreach (var (x, z) in new[] { (0f, -27f), (-2.6f, -19f), (2.4f, -14f), (0f, -7f), (-2f, 0f), (2.6f, 5f), (0f, 12f), (-3f, 16f), (0f, 21f), (-2.6f, 28f), (3f, 30.4f), (WL - 0.6f, -27.5f), (EL, -22f), (WL, 8.1f), (-6.6f, 8.1f), (-17.6f, 8.1f), (18.2f, 15.2f), (12f, 26.5f), (-12f, 26.5f), (10f, -29.5f), (-8f, -29.5f), (WL, 20f) })
{
    var at = V(x, z);
    if (!Free(at, 0.5f)) { log.AppendLine("stroll moved off " + at); continue; }
    var s = new UnityEngine.GameObject("Stroll"); s.transform.SetParent(strolls, false); s.transform.position = G(at);
}

// ---- the street's own things: the way in, lanterns on posts, willows and cherry trees, fences, what the houses keep outside ----
{
    // the way in: a great red gate over the street's foot, stone lanterns by it
    Put(SEP + "Torii_Gate_02.prefab", V(0f, -37.6f), 0f, 1.9f, props);
    Block(V(-5.6f, -37.6f), 1.2f, 1.6f, 0f); Block(V(5.6f, -37.6f), 1.2f, 1.6f, 0f);
    StoneLantern(V(-6.4f, -34.6f), true); StoneLantern(V(6.4f, -34.6f), true);
    // lanterns on posts up the street, either side by turns, and at the lanes' corners
    var n = 0;
    for (var z = -30f; z <= 30f; z += 7.5f) { var sd = n++ % 2 == 0 ? -1f : 1f; var at = V(sd * 5.5f, z); if (Free(at, 0.6f)) PostLantern(at); }
    foreach (var (x, z) in new[] { (WL - 1.8f, -29.5f), (EL + 1.8f, -11.8f), (WL - 1.8f, 8.1f), (EL + 1.8f, 15.2f), (WL - 1.8f, 26.5f), (EL + 1.6f, 26.5f), (WL + 1.9f, -11.8f), (EL - 1.9f, -29.5f) })
        if (Free(V(x, z), 0.6f)) PostLantern(V(x, z), false);
    // willows by the water and the street, cherry trees at the corners
    void Tree(string path, UnityEngine.Vector3 at, float height, UnityEngine.Transform parent, bool blocks = true)
    {
        var go = PutTall(path, at, R() * 360f, height, parent, -0.35f);
        if (go && blocks) Block(at, 1.3f, 1.3f, 0f);
    }
    var willowGreen = new UnityEngine.Color(0.74f, 0.96f, 0.56f);
    // (the packs with willows in them do not draw here, their shaders are not this pipeline's: a cherry tree's shape in a willow's green, drawn out tall)
    void Willow(UnityEngine.Vector3 at, float height)
    {
        var go = PutTall(SEE + "Tree_Cherry_Blossom_0" + Pick(1, 2) + ".prefab", at, R() * 360f, height * 0.78f, green, -0.35f);
        if (!go) return;
        go.transform.localScale = UnityEngine.Vector3.Scale(go.transform.localScale, new UnityEngine.Vector3(1f, 1.28f, 1f));
        Seat(go, at, -0.4f, false);
        Leaves(go, willowGreen, "Willow", SET + "Env/Leaves/BambooLeaf_01.tga");
        Block(at, 1.3f, 1.3f, 0f);
    }
    foreach (var (x, z, h) in new[] { (-18f, 2f, 9.5f), (-17f, 20.4f, 9f), (33f, -4.6f, 9f), (7f, -9.4f, 8.5f), (-7.2f, -8.6f, 9f), (-33f, -10f, 9.5f), (22.6f, 21.4f, 8.5f) })
        if (Free(V(x, z), 0.8f)) Willow(V(x, z), h);
    foreach (var (x, z, h) in new[] { (-24f, -8.4f, 8f), (31f, -9f, 8.5f), (-32.6f, 21f, 8.5f), (15f, -32.6f, 7.5f), (-22.6f, -33.6f, 8f), (32.6f, 21f, 8f) })
        if (Free(V(x, z), 0.8f)) Tree(SEE + "Tree_Cherry_Blossom_0" + Pick(1, 2) + ".prefab", V(x, z), h, green);
    // the bamboo fence round the town
    for (var z = -38.2f; z <= 36f; z += 2.5f) foreach (var x in new[] { -36.3f, 36.3f }) Put(SEB + "Fence_Bamboo_0" + Pick(1, 2) + ".prefab", V(x, z), 90f, 1f, backdrop, -0.2f);
    for (var x = -35f; x <= 35.1f; x += 2.5f) if (UnityEngine.Mathf.Abs(x) > 6.4f) Put(SEB + "Fence_Bamboo_0" + Pick(1, 2) + ".prefab", V(x, -39.8f), 0f, 1f, backdrop, -0.2f);
    // what the houses keep outside: barrels, straw bags, baskets, pots, a cart; never on a way
    var stores = new (string path, float scale, float block)[]
    {
        (SEP + "Sake_Barrel_Stack_01.prefab", 1.5f, 2.2f), (SEP + "StrawBag_Pile_01.prefab", 1.4f, 2f), (SEP + "Barrel_01.prefab", 1.6f, 1.1f), (SEP + "Barrel_02.prefab", 1.6f, 1.1f),
        (SEP + "Basket_01.prefab", 1.7f, 0.9f), (SEP + "Pot_01.prefab", 1.7f, 0.9f), (SEP + "Pot_02.prefab", 1.7f, 0.9f), (SEP + "Vase_03.prefab", 1.8f, 0.8f), (SEP + "Bucket_02.prefab", 1.7f, 0.7f),
        (SEP + "Plant_Pot_01.prefab", 1.8f, 0.9f), (SEP + "Plant_Pot_02.prefab", 1.8f, 0.9f), (SEP + "Bench_03.prefab", 1.4f, 2.6f), (SEP + "Chest_02.prefab", 1.5f, 1.4f),
    };
    var made = 0;
    foreach (var (x, z) in new[] { (-17.4f, -25f), (-17.6f, -15.4f), (-6.6f, -12.8f), (18.6f, -17.4f), (18.4f, -26f), (6.4f, -12.9f), (6.3f, 1.2f), (6.5f, 13f), (17.4f, 13.8f), (-6.4f, -3f), (-6.6f, 23.6f), (7f, 24f), (23.4f, 23f), (-23f, 22.6f), (-24.6f, -29.6f), (24f, -32f), (33f, -20f), (-33f, -32.6f), (33.2f, 14f), (-22.8f, 8.4f), (16.6f, -13f), (-15.6f, -11.8f), (-33.4f, 6.6f), (24.4f, 29.6f), (-6.6f, 27.6f), (6.6f, 28f), (-33.2f, -12.4f), (33.4f, -11f), (13.4f, 15.4f), (-23.4f, 18.4f) })
    {
        var at = V(x, z); var c = stores[rng.Next(stores.Length)];
        if (!Free(at, c.block * 0.5f + 0.5f) || OnWay(at)) continue;
        Prop(c.path, at, R() * 360f, c.scale, c.block);
        made++;
    }
    // the green underfoot: grass, ferns and flowers off the ways, fallen petals under the trees
    var bits = 0;
    for (var k = 0; k < 420 && bits < 130; k++)
    {
        var at = V(-35f + R() * 70f, -38f + R() * 74f);
        if (!Free(at, 0.5f) || Paved(at.x, at.z) > 0.05f || Court(at.x, at.z) > 0f || PoolDepth(at.x, at.z) > 0f) continue;
        Put(SEE + Pick("Grass_Clump_01", "Grass_Clump_02", "Grass_Clump_03", "Fern_01", "Fern_02", "Flower_01", "Flower_02", "Flower_03", "Flower_04", "Grass_Tall_Clump_01", "CherryBlossom_Pile_01", "CherryBlossom_Pile_02", "Moss_01", "Rock_Small_09") + ".prefab", at, R() * 360f, 0.9f + R() * 0.6f, green, -0.04f);
        bits++;
    }
    log.AppendLine("stores " + made + ", green " + bits + ", lights " + lightCount);
}

// ---- behind the gate, where nobody walks: bath huts on the hillside, the castle high above, pines, the moon ----
{
    foreach (var (x, z, n, sc) in new[] { (-27f, 53f, 1, 0.9f), (-12f, 60f, 4, 0.85f), (15f, 57f, 1, 0.85f), (29f, 52f, 4, 0.9f), (-36f, 67f, 3, 0.8f), (36f, 66f, 5, 0.8f), (0f, 68f, 3, 0.8f) })
    {
        var at = V(x, z);
        Put(SE + "Buildings/Presets/Building_House_ Small_0" + n + ".prefab", at, 180f, sc, backdrop, 0.3f, true);
        PutTall(SEE + "Rock_0" + Pick(1, 2, 3, 4) + ".prefab", at + V(0f, -4.6f), R() * 360f, 3.4f, backdrop, -2.2f);
        Lamp(at + V(0f, -5.4f) + UnityEngine.Vector3.up * 2.6f, paper, 13f, 3.2f, false);
        Put(SEP + "Lantern_Post_0" + Pick(1, 2, 3, 4) + ".prefab", at + V(3.6f, -5.8f), 0f, 1.6f, backdrop);
        // a little pool by each hut, lit from below
        var pond = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cylinder);
        pond.name = "Hill Pool"; UnityEngine.Object.DestroyImmediate(pond.GetComponent<UnityEngine.Collider>());
        pond.transform.SetParent(backdrop, false); pond.transform.position = G(at + V(-5.4f, -5.6f)) + UnityEngine.Vector3.up * 0.5f; pond.transform.localScale = new UnityEngine.Vector3(5f, 0.3f, 5f);
        pond.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = hotWater;
        for (var k = 0; k < 7; k++) PutTall(SEE + "Rock_Small_" + Pick("09", "10") + ".prefab", at + V(-5.4f, -5.6f) + Polar(k * 51f, 2.6f), R() * 360f, 1.1f, backdrop, 0.1f);
    }
    Put(SE + "Buildings/Presets/Building_Castle_01.prefab", V(0f, 92f), 180f, 1f, backdrop, -0.6f, true);
    foreach (var x in new[] { -30f, 30f }) Put(SE + "Buildings/Presets/Building_Castle_Tower_02.prefab", V(x, 86f), 180f, 1.1f, backdrop, -0.6f, true);
    foreach (var x in new[] { -18f, 18f }) Lamp(V(x, 80f) + UnityEngine.Vector3.up * 6f, paper, 24f, 3.4f, false);
    // pines and cherry trees up the hill and on the banks all round
    for (var k = 0; k < 150; k++)
    {
        var at = V(-78f + R() * 156f, -62f + R() * 150f);
        var inside = UnityEngine.Mathf.Abs(at.x) < 38.6f && at.z > -42f && at.z < 43f;
        if (inside || (at - V(0f, 92f)).magnitude < 26f) continue;
        if (taken.Any(t => (t.at - at).magnitude < 4.5f)) continue;
        taken.Add((at, 2f));
        var roll = rng.Next(8);
        if (roll < 3) PutTall(SEE + "Tree_Pine_0" + Pick(1, 2, 3) + ".prefab", at, R() * 360f, 9f + R() * 4f, backdrop, -0.5f);
        else if (roll < 5) PutTall(SEE + "Tree_Cherry_Blossom_0" + Pick(1, 2) + ".prefab", at, R() * 360f, 8f + R() * 3f, backdrop, -0.5f);
        else if (roll < 7) Put(SEE + "Bamboo_Wall_0" + Pick(1, 2) + ".prefab", at, R() * 360f, 1.3f, backdrop, -0.4f);
        else PutTall(SEE + "Rock_0" + Pick(1, 2, 3, 4, 5, 6) + ".prefab", at, R() * 360f, 3f + R() * 3f, backdrop, -1.2f);
    }
    foreach (var (x, z, sc) in new[] { (-120f, 170f, 1.3f), (110f, 185f, 1.5f), (0f, 215f, 1.8f), (-190f, 60f, 1.2f), (190f, 40f, 1.3f) })
    {
        var m = Put(SEE + "Mountain_0" + Pick(1, 2, 3) + ".prefab", V(0f, 0f), R() * 360f, sc, backdrop);
        if (m) { var b = BoundsOf(m); m.transform.position += new UnityEngine.Vector3(origin.x + x - b.center.x, origin.y - 4f - b.min.y, origin.z + z - b.center.z); }
    }
    // the full moon over the castle's shoulder
    var moon = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Sphere);
    moon.name = "Moon"; UnityEngine.Object.DestroyImmediate(moon.GetComponent<UnityEngine.Collider>());
    moon.transform.SetParent(backdrop, false); moon.transform.localPosition = new UnityEngine.Vector3(-58f, 92f, 150f); moon.transform.localScale = new UnityEngine.Vector3(30f, 30f, 2f);
    moon.transform.LookAt(origin + new UnityEngine.Vector3(0f, 6f, -20f));
    // (unlit: it shines by itself, whatever the night's light is)
    var moonPath = dataFolder + "/MoonDisc.mat";
    var moonMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(moonPath);
    if (!moonMat) { moonMat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Unlit")); UnityEditor.AssetDatabase.CreateAsset(moonMat, moonPath); }
    moonMat.SetColor("_BaseColor", new UnityEngine.Color(1.9f, 1.8f, 1.5f)); UnityEditor.EditorUtility.SetDirty(moonMat);
    var mmr = moon.GetComponent<UnityEngine.MeshRenderer>(); mmr.sharedMaterial = moonMat; mmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
}

// ---- navmesh: from the terrain, the bridge and the blockers ----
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
UnityEngine.AI.NavMesh.SamplePosition(G(V(0f, -33.5f)), out var startHit, 3f, -1);
var unreachable = 0;
foreach (var st in root.GetComponentsInChildren<UnityEngine.Transform>())
{
    if (!st.name.StartsWith("Stand") && st.name != "Stroll" && !st.name.StartsWith("Sit") && !st.name.StartsWith("Sleep")) continue;
    var path = new UnityEngine.AI.NavMeshPath();
    if (!UnityEngine.AI.NavMesh.SamplePosition(st.position, out var b, 1.5f, -1)) { unreachable++; log.AppendLine("off navmesh " + st.parent.name + "/" + st.name + " " + (st.position - origin).ToString("F1")); continue; }
    UnityEngine.AI.NavMesh.CalculatePath(startHit.position, b.position, -1, path);
    if (path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) { unreachable++; log.AppendLine("no path to " + st.parent.name + "/" + st.name + " " + (st.position - origin).ToString("F1")); }
}
// is the red bridge walked over, or only round?
{
    var mid = origin + new UnityEngine.Vector3(bridgeAt.x, T1 + 0.5f, bridgeAt.z);
    var on = UnityEngine.AI.NavMesh.SamplePosition(mid, out var bh, 0.9f, -1);
    log.AppendLine("bridge walkable " + on + (on ? " at y " + (bh.position.y - origin.y).ToString("F2") : ""));
    var water = UnityEngine.AI.NavMesh.SamplePosition(G(hotWest), out var wh, 1.2f, -1);
    log.AppendLine("pool walkable " + water);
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
    Pose(row, 1, 0f, 34f, -82f, 0f, 8f, 20f);
    Pose(row, 2, 14f, 14f, -46f, 0f, 4f, 0f);
    Pose(row, 3, -6f, 6f, -22f, -6f, 3f, 8f);
    Pose(row, 4, 2f, 8f, 8f, 0f, 12f, 46f);
}
town.Cutscene = cut;
town.TitleColor = new UnityEngine.Color(1f, 0.78f, 0.86f);
town.TitleOutline = new UnityEngine.Color(0.14f, 0.08f, 0.26f);

var scenePath = folder + "/Tower_Mistwillow.unity";
TowerPlaceEdits.AfterBuild(scene, scenePath, log);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath);
UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(main);
log.AppendLine("saved " + scenePath);
} catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-mistwillow-build.txt"), log.ToString());
return null;
