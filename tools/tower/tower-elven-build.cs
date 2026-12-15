// The elven rooms kit: builds a floor 7 (the Starfall Court, elves at night, v0.9.8) place of rooms from a table, on the
// keep kit's method (tower-keep-build.cs, from the forge and citadel kits): a layout is a list of rooms in route order, a
// room may be several rectangles, doors are put where two rooms that follow each other share a wall, the dressing is by
// room kind. The look is the Elven Realm pack's, frosted like the open places (tower-elven-open-build.cs): white stone
// walls 2.5 m wide and 3 m high, two to a 5 m piece and raised, tall windows on the rooms that are looked through, carved
// double doors for gates sealed with a rune of light, shelves and desks of books, telescopes and an orrery. No roofs: the
// rooms stand in the night over a sea of cloud, a starry sky above (TowerSky), cool moonlight and warm lanterns.
//
// The layout's key in %TEMP%/tower-elven-layout.txt: StarLibrary or Observatory.
// Scene: Assets/Scenes/Tower/Tower_<key>.unity at (0, 0, -6000) like every floor. Log: %TEMP%/tower-elven-build.txt.
// Run with MainWorld active and the editor not playing; then tower-audit.cs on the scene. It saves its own scene only.
// The monster templates are one list near the end ("monster templates").
var tmp = System.IO.Path.GetTempPath();
var log = new System.Text.StringBuilder();
try {
var key = System.IO.File.ReadAllText(System.IO.Path.Combine(tmp, "tower-elven-layout.txt")).Trim();

// ---- the layouts ----
// a room: name, kind of dressing, monster spots, then its rectangles (x0, z0, x1, z1 each, multiples of 5): the first is
// its main one (where its middle and its centerpiece are), the others belong to it with no wall between
var rooms = new System.Collections.Generic.List<(string name, float x0, float z0, float x1, float z1, string kind, int spots, bool open)>();
var extras = new System.Collections.Generic.List<System.Collections.Generic.List<(float x0, float z0, float x1, float z1)>>();
void Room(string name, string kind, int spots, params float[] r)
{
    rooms.Add((name, r[0], r[1], r[2], r[3], kind, spots, false));
    var more = new System.Collections.Generic.List<(float x0, float z0, float x1, float z1)>();
    for (var k = 4; k + 3 < r.Length; k += 4) more.Add((r[k], r[k + 1], r[k + 2], r[k + 3]));
    extras.Add(more);
}
var title = ""; var light = "library"; var seed = 1;
if (key == "StarLibrary")
{
    // in by a moonlit porch to the reading hall, east through the stacks, north into the map room, west through the old
    // stacks and out north into the Hall of Stars, the guardian's
    title = "The Star Library"; light = "library"; seed = 71;
    Room("The Moonlit Porch", "entry", 2, -10f, -100f, 10f, -80f);
    Room("The Reading Hall", "reading", 6, -20f, -80f, 20f, -55f);
    Room("The East Stacks", "stacks", 6, 20f, -80f, 40f, -40f);
    Room("The Map Room", "archive", 5, 5f, -40f, 40f, -20f);
    Room("The West Stacks", "stacks", 6, -30f, -40f, 5f, -15f);
    Room("The Hall of Stars", "master", 0, -25f, -15f, 15f, 15f);
}
else if (key == "Observatory")
{
    // up the stargazers' stair into the hall of lenses, north into the orrery under its open sky, east to the chart
    // room, north along the telescope gallery and back west into the great telescope's hall
    title = "The Observatory"; light = "observatory"; seed = 73;
    Room("The Stargazers' Stair", "entry", 2, -10f, -100f, 10f, -85f);
    Room("The Hall of Lenses", "scope", 6, -15f, -85f, 15f, -60f);
    Room("The Orrery", "dome", 6, -15f, -60f, 25f, -25f);
    Room("The Chart Room", "reading", 5, 25f, -55f, 45f, -25f);
    Room("The Telescope Gallery", "scope", 6, 25f, -25f, 45f, 10f);
    Room("The Great Telescope", "top", 0, -15f, -25f, 25f, 10f);
}
else { System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-elven-build.txt"), "unknown layout '" + key + "'"); return null; }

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
floor.Radius = 120f;
floor.Fireflies = 0f;
// The place's light: the open places' night (cool moonlight, a deep blue-violet fog), lanterns warm; the ambient kept
// high, the citadel's lesson (a wall that faces away from the moon came out black in play).
var warm = new UnityEngine.Color(1f, 0.74f, 0.46f);
var moonCol = new UnityEngine.Color(0.70f, 0.80f, 1f);
var mistCol = new UnityEngine.Color(0.55f, 0.80f, 1f);   // the stars' light: runes, the orrery, the guardian's statue
// the pack's walls are 3 m: raised to this share of that, so a hall reads as a hall from the game's camera
var wallH = 1.4f;
floor.SkyAmbient = new UnityEngine.Color(0.52f, 0.56f, 0.86f); floor.EquatorAmbient = new UnityEngine.Color(0.46f, 0.46f, 0.68f); floor.GroundAmbient = new UnityEngine.Color(0.14f, 0.14f, 0.24f);
floor.FogColor = new UnityEngine.Color(0.16f, 0.15f, 0.34f); floor.FogDensity = 0.0045f;
floor.SunColor = moonCol; floor.SunIntensity = 1.05f; floor.SunAngles = new UnityEngine.Vector3(52f, light == "library" ? 150f : 210f, 0f);
// a sea of cloud far under the rooms, the night sky over them
floor.CloudSea = true; floor.CloudSeaTop = -22f; floor.CloudSeaBottom = -70f; floor.CloudSeaCoverage = 0.6f;
floor.CloudSeaPuff = 48f; floor.CloudSeaDark = 0.3f; floor.CloudSeaBrightness = 0.8f;
var skyDome = root.AddComponent<TowerSky>();
skyDome.Zenith = new UnityEngine.Color(0.03f, 0.03f, 0.11f);
skyDome.Horizon = floor.FogColor;
skyDome.Stars = light == "observatory" ? 1.5f : 1.1f;
skyDome.ShootingStars = light == "observatory" ? 6f : 3f;

var ER = "Assets/PolygonElvenRealm/Prefabs/";
var ERB = ER + "Buildings/SM_Bld_";
var ERP = ER + "Props/SM_Prop_";
var ERE = ER + "Environment/SM_Env_";
var ERI = ER + "Items/SM_Item_";
var ERF = ER + "FX/";
var ERT = "Assets/PolygonElvenRealm/Textures/";
var kit = "Assets/World/Tower/Elven/";
var placed = 0;
UnityEngine.GameObject Put(string path, UnityEngine.Vector3 local, float yaw, UnityEngine.Vector3 scale, UnityEngine.Transform parent, bool centre = true)
{
    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
    if (!prefab) { log.AppendLine("missing " + path); return null; }
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
    go.transform.SetParent(parent, true);
    go.transform.localScale = UnityEngine.Vector3.Scale(prefab.transform.localScale, scale);
    go.transform.rotation = root.transform.rotation * UnityEngine.Quaternion.Euler(0f, yaw, 0f) * prefab.transform.localRotation;
    go.transform.position = root.transform.TransformPoint(local);
    if (centre)
    {
        var rs = go.GetComponentsInChildren<UnityEngine.Renderer>().Where(r => !(r is UnityEngine.ParticleSystemRenderer)).ToArray();
        if (rs.Length > 0)
        {
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var want = root.transform.TransformPoint(local);
            var off = want - b.center; off.y = 0f;
            go.transform.position += off;
        }
    }
    if (path.StartsWith(ER) && !path.StartsWith(ERF)) Frost(go);
    placed++;
    return go;
}
UnityEngine.Vector3 V(float x, float z) => new UnityEngine.Vector3(x, 0f, z);
UnityEngine.Vector3 V3(float x, float y, float z) => new UnityEngine.Vector3(x, y, z);
UnityEngine.Vector3 One(float s) => UnityEngine.Vector3.one * s;
UnityEngine.Transform Group(string name, UnityEngine.Transform parent) { var g = new UnityEngine.GameObject(name).transform; g.SetParent(parent, false); return g; }
UnityEngine.Bounds BoundsOf(UnityEngine.GameObject go)
{
    var rs = go.GetComponentsInChildren<UnityEngine.Renderer>().Where(r => !(r is UnityEngine.ParticleSystemRenderer)).ToArray();
    if (rs.Length == 0) return new UnityEngine.Bounds(go.transform.position, UnityEngine.Vector3.zero);
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
}
// the lowest point of a placed thing on the floor (a pack's pivot is not always at its foot)
void Ground(UnityEngine.GameObject go, float y = 0f)
{
    if (!go) return;
    var b = BoundsOf(go); if (b.size == UnityEngine.Vector3.zero) return;
    go.transform.position += UnityEngine.Vector3.up * (origin.y + y - b.min.y);
}

var geo = Group("Floors", root.transform);
var walls = Group("Walls", root.transform);
var props = Group("Props", root.transform);
var lights = Group("Lights", root.transform);
var fxRoot = Group("Fx", root.transform); fxRoot.gameObject.AddComponent<TowerFx>();
var nav = Group("Walkable", root.transform);
var zonesRoot = Group("Zones", root.transform);

// ---- materials: the pack's stone tinted (its lava and runes keep their own glow); one set per place ----
var darkened = new System.Collections.Generic.Dictionary<string, UnityEngine.Material>();
UnityEngine.Material Dark(UnityEngine.Material m0, UnityEngine.Color tint, string tag)
{
    if (!m0) return m0;
    var k = m0.name + tag;
    if (darkened.TryGetValue(k, out var dm)) return dm;
    var path = dataFolder + "/" + m0.name.Replace(" ", "_") + "_" + tag + ".mat";
    dm = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (!dm) { dm = new UnityEngine.Material(m0); UnityEditor.AssetDatabase.CreateAsset(dm, path); }
    else dm.CopyPropertiesFromMaterial(m0);
    dm.name = m0.name + "_" + tag;
    var col = dm.HasProperty("_BaseColor") ? dm.GetColor("_BaseColor") : dm.color;
    col = new UnityEngine.Color(col.r * tint.r, col.g * tint.g, col.b * tint.b, col.a);
    if (dm.HasProperty("_BaseColor")) dm.SetColor("_BaseColor", col);
    if (dm.HasProperty("_Color")) dm.SetColor("_Color", col);
    UnityEditor.EditorUtility.SetDirty(dm);
    darkened[k] = dm;
    return dm;
}
void DarkenAll(UnityEngine.GameObject go, UnityEngine.Color tint, string tag)
{
    if (!go) return;
    foreach (var r in go.GetComponentsInChildren<UnityEngine.MeshRenderer>(true))
    {
        var ms = r.sharedMaterials;
        for (var i = 0; i < ms.Length; i++) ms[i] = Dark(ms[i], tint, tag);
        r.sharedMaterials = ms;
    }
}
UnityEngine.Material OwnMat(string name, UnityEngine.Color color, UnityEngine.Color glow, float smooth = 0.1f, bool unlit = false)
{
    var path = dataFolder + "/" + name + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (!m) { m = new UnityEngine.Material(UnityEngine.Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit")); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    m.SetColor("_BaseColor", color);
    if (!unlit)
    {
        m.SetFloat("_Smoothness", smooth);
        if (glow.maxColorComponent > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow); m.globalIlluminationFlags = UnityEngine.MaterialGlobalIlluminationFlags.None; }
        else m.DisableKeyword("_EMISSION");
    }
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
}
// ---- rooms and doors ----
// every rectangle with the room it belongs to
var rects = new System.Collections.Generic.List<(int zone, float x0, float z0, float x1, float z1)>();
for (var i = 0; i < rooms.Count; i++)
{
    rects.Add((i, rooms[i].x0, rooms[i].z0, rooms[i].x1, rooms[i].z1));
    foreach (var e in extras[i]) rects.Add((i, e.x0, e.z0, e.x1, e.z1));
}
System.Collections.Generic.List<(float x0, float z0, float x1, float z1)> RectsOf(int i) => rects.Where(q => q.zone == i).Select(q => (q.x0, q.z0, q.x1, q.z1)).ToList();
int RoomAt(float x, float z, float m = 0f) { foreach (var q in rects) if (x > q.x0 + m && x < q.x1 - m && z > q.z0 + m && z < q.z1 - m) return q.zone; return -1; }
string Key(float x, float z) => UnityEngine.Mathf.RoundToInt(x * 2f) + "," + UnityEngine.Mathf.RoundToInt(z * 2f);
// room i's door into room i + 1: on the longest wall any of their rectangles share, the piece nearest its middle
var doors = new UnityEngine.Vector3[rooms.Count - 1];
for (var i = 0; i < rooms.Count - 1; i++)
{
    var best = 0f; var found = false;
    foreach (var a in RectsOf(i))
        foreach (var b in RectsOf(i + 1))
        {
            foreach (var (ax, bx) in new[] { (a.x1, b.x0), (a.x0, b.x1) })
                if (UnityEngine.Mathf.Abs(ax - bx) < 0.1f)
                {
                    var lo = UnityEngine.Mathf.Max(a.z0, b.z0); var hi = UnityEngine.Mathf.Min(a.z1, b.z1);
                    if (hi - lo >= 5f && hi - lo > best) { var n = UnityEngine.Mathf.FloorToInt((hi - lo) / 5f); doors[i] = V(ax, lo + 2.5f + 5f * ((n - 1) / 2)); found = true; best = hi - lo; }
                }
            foreach (var (az, bz) in new[] { (a.z1, b.z0), (a.z0, b.z1) })
                if (UnityEngine.Mathf.Abs(az - bz) < 0.1f)
                {
                    var lo = UnityEngine.Mathf.Max(a.x0, b.x0); var hi = UnityEngine.Mathf.Min(a.x1, b.x1);
                    if (hi - lo >= 5f && hi - lo > best) { var n = UnityEngine.Mathf.FloorToInt((hi - lo) / 5f); doors[i] = V(lo + 2.5f + 5f * ((n - 1) / 2), az); found = true; best = hi - lo; }
                }
        }
    if (!found) log.AppendLine("NO SHARED WALL between " + rooms[i].name + " and " + rooms[i + 1].name);
}
// from door d, the unit step that leads into room i (the door's wall's normal on that side)
UnityEngine.Vector3 Into(UnityEngine.Vector3 d, int i)
{
    foreach (var ax in new[] { new UnityEngine.Vector3(1f, 0f, 0f), new UnityEngine.Vector3(-1f, 0f, 0f), new UnityEngine.Vector3(0f, 0f, 1f), new UnityEngine.Vector3(0f, 0f, -1f) })
        if (RoomAt(d.x + ax.x * 1.5f, d.z + ax.z * 1.5f) == i) return ax;
    return UnityEngine.Vector3.forward;
}
int DoorAt(float x, float z) { for (var i = 0; i < doors.Length; i++) if (UnityEngine.Mathf.Abs(doors[i].x - x) < 0.1f && UnityEngine.Mathf.Abs(doors[i].z - z) < 0.1f) return i; return -1; }
UnityEngine.Vector3 Mid(int i) => V((rooms[i].x0 + rooms[i].x1) / 2f, (rooms[i].z0 + rooms[i].z1) / 2f);
// where a room is come into: the first by its far wall from its exit, the others by the door before
UnityEngine.Vector3 EntryOf(int i)
{
    if (i > 0) return doors[i - 1] + Into(doors[i - 1], i) * 3.5f;
    var r = rooms[0]; var ex = doors.Length > 0 ? doors[0] : Mid(0); var mid = Mid(0);
    var away = mid - ex; away.y = 0f;
    if (UnityEngine.Mathf.Abs(away.x) > UnityEngine.Mathf.Abs(away.z)) return V(away.x > 0 ? r.x1 - 4f : r.x0 + 4f, mid.z);
    return V(mid.x, away.z > 0 ? r.z1 - 4f : r.z0 + 4f);
}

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

// ---- floors: the pack's boards in the library's rooms, its marble in the observatory's, its paving at a porch; one
// square to the 5 m cell, the texture repeated across it ----
var tiled = new System.Collections.Generic.HashSet<string>();
UnityEngine.Material FloorMat(string name, string tex, string normals, UnityEngine.Color tint, float tile = 2f)
{
    var path = dataFolder + "/" + name + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (!m) { m = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    var t = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(ERT + tex);
    if (!t) log.AppendLine("missing texture " + tex);
    m.SetTexture("_BaseMap", t); m.SetTextureScale("_BaseMap", new UnityEngine.Vector2(tile, tile));
    var n = normals != null ? UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(ERT + normals) : null;
    if (n) { m.SetTexture("_BumpMap", n); m.SetTextureScale("_BumpMap", new UnityEngine.Vector2(tile, tile)); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 0.6f); }
    m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", 0.25f);
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
}
var boardsMat = FloorMat("FloorBoards", "Misc/Wood_FloorBoards_01_Diffuse.png", "Misc/Wood_FloorBoards_01_Normals.png", new UnityEngine.Color(0.80f, 0.76f, 0.84f));
var marbleMat = FloorMat("FloorMarble", "Walls/Marble_White_01.png", null, new UnityEngine.Color(0.86f, 0.88f, 1f), 1.5f);
var starMat = FloorMat("FloorStarMarble", "Walls/Marble_Black_01.png", null, new UnityEngine.Color(0.62f, 0.66f, 0.95f), 1.5f);
var paveMat = FloorMat("FloorPaving", "Walls/Brick_01.png", "Walls/Brick_Normals_01.png", new UnityEngine.Color(0.86f, 0.88f, 1f), 1.6f);
UnityEngine.Material FloorFor(string kind) => kind == "entry" ? paveMat : kind == "dome" || kind == "top" ? starMat : light == "observatory" || kind == "master" ? marbleMat : boardsMat;
foreach (var q in rects)
{
    var fm = FloorFor(rooms[q.zone].kind);
    for (var x = q.x0; x < q.x1 - 0.1f; x += 5)
        for (var z = q.z0; z < q.z1 - 0.1f; z += 5)
        {
            var cx = x + 2.5f; var cz = z + 2.5f;
            if (!tiled.Add(Key(cx, cz))) continue;
            var gq = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(gq.GetComponent<UnityEngine.Collider>());
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(gq, scene);
            gq.name = "Floor"; gq.transform.SetParent(geo, false);
            gq.transform.localPosition = new UnityEngine.Vector3(cx, 0.02f, cz);
            // boards run the other way in every other cell
            gq.transform.localRotation = UnityEngine.Quaternion.Euler(90f, fm == boardsMat ? 90f * ((UnityEngine.Mathf.RoundToInt(cx / 5f) + UnityEngine.Mathf.RoundToInt(cz / 5f)) & 1) : 0f, 0f);
            gq.transform.localScale = new UnityEngine.Vector3(5f, 5f, 1f);
            var mr = gq.GetComponent<UnityEngine.MeshRenderer>(); mr.sharedMaterial = fm; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    var slab = new UnityEngine.GameObject("Floor " + rooms[q.zone].name); slab.transform.SetParent(nav, false);
    slab.transform.localPosition = new UnityEngine.Vector3((q.x0 + q.x1) / 2f, -0.25f, (q.z0 + q.z1) / 2f);
    var bc = slab.AddComponent<UnityEngine.BoxCollider>(); bc.size = new UnityEngine.Vector3(q.x1 - q.x0, 0.5f, q.z1 - q.z0);
    // the stone the room stands on, seen round its walls and from under it over the cloud
    var fd = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);
    UnityEngine.Object.DestroyImmediate(fd.GetComponent<UnityEngine.Collider>());
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(fd, scene);
    fd.name = "Foundation"; fd.transform.SetParent(geo, false);
    fd.transform.localPosition = new UnityEngine.Vector3((q.x0 + q.x1) / 2f, -2.52f, (q.z0 + q.z1) / 2f);
    fd.transform.localScale = new UnityEngine.Vector3(q.x1 - q.x0 + 1.2f, 5f, q.z1 - q.z0 + 1.2f);
    fd.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = paveMat;
}
foreach (var d in doors)
{
    var s = new UnityEngine.GameObject("Doorway"); s.transform.SetParent(nav, false); s.transform.localPosition = new UnityEngine.Vector3(d.x, -0.25f, d.z);
    var b = s.AddComponent<UnityEngine.BoxCollider>(); b.size = new UnityEngine.Vector3(4f, 0.5f, 4f);
}

// ---- walls: full height, each with a low foot for the cut-away (TowerCutaway) ----
var wallRng = new System.Random(7 + seed);
var done = new System.Collections.Generic.HashSet<string>();
// every wall piece: where, the side its first room is on, is there nothing behind it, its door (-1 none)
var pieces = new System.Collections.Generic.List<(UnityEngine.Transform piece, UnityEngine.Vector3 mid, UnityEngine.Vector3 inward, bool outer, int door, int zone, int behind)>();
var gates = new TowerGate[doors.Length];
var last = rooms.Count - 1;
foreach (var q in rects)
{
    var ri = q.zone;
    void Edge(float ax, float az, float bx, float bz)
    {
        var len = UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(bx - ax), UnityEngine.Mathf.Abs(bz - az));
        var alongX = UnityEngine.Mathf.Abs(bx - ax) > 0.1f;
        for (var t = 0f; t < len - 0.1f; t += 5f)
        {
            var mx = ax + (bx - ax) * (t + 2.5f) / len; var mz = az + (bz - az) * (t + 2.5f) / len;
            var n = alongX ? new UnityEngine.Vector3(0f, 0f, 1f) : new UnityEngine.Vector3(1f, 0f, 0f);
            if (RoomAt(mx + n.x * 1.5f, mz + n.z * 1.5f) != ri) n = -n;
            var behind = RoomAt(mx - n.x * 1.5f, mz - n.z * 1.5f);
            // between two parts of one room: no wall
            if (behind == ri) continue;
            if (!done.Add(Key(mx, mz))) continue;
            var outer = behind < 0;
            var door = DoorAt(mx, mz);
            var yaw = alongX ? 0f : 90f;
            var piece = new UnityEngine.GameObject((door >= 0 ? "Door " : "Wall ") + mx + "," + mz).transform;
            piece.SetParent(walls, false);
            piece.localPosition = V(mx, mz);
            piece.localRotation = UnityEngine.Quaternion.LookRotation(n);
            var full = Group("Full", piece);
            var run = alongX ? new UnityEngine.Vector3(1f, 0f, 0f) : new UnityEngine.Vector3(0f, 0f, 1f);
            if (door >= 0)
            {
                // the doorway: two of the pack's round pillars and a stone lintel over them (its own doorways are too
                // narrow for a crowd)
                foreach (var sd in new[] { -2.25f, 2.25f })
                {
                    var post = Put(ERB + "Pillar_05.prefab", V(mx, mz) + run * sd, yaw, new UnityEngine.Vector3(1.5f, wallH, 1.5f), full);
                    Ground(post, 0f);
                }
                var beam = Put(ERB + "Wall_Small_01.prefab", V(mx, mz), yaw, new UnityEngine.Vector3(2.08f, 0.5f, 2f), full);
                if (beam) Ground(beam, 3f * wallH - 0.75f);
            }
            else
            {
                // two of the pack's 2.5 m walls to the piece: plain, a window now and then; tall windows on the
                // rooms that are looked through (the orrery's, the guardian's)
                var seen = rooms[ri].kind == "dome" || ri == last || (behind >= 0 && (rooms[behind].kind == "dome" || behind == last));
                foreach (var sd in new[] { -1.25f, 1.25f })
                {
                    string kind; var tall = false;
                    if (seen && wallRng.Next(3) != 0) { kind = "Window_Tall_01"; tall = true; }
                    else if (outer) kind = wallRng.Next(3) == 0 ? "Wall_Window_0" + (1 + wallRng.Next(2)) : "Wall_01";
                    else kind = wallRng.Next(5) == 0 ? "Wall_Window_0" + (1 + wallRng.Next(2)) : "Wall_01";
                    var w = Put(ERB + kind + ".prefab", V(mx, mz) + run * sd, yaw, new UnityEngine.Vector3(1f, tall ? wallH / 2f : wallH, 1f), full);
                    Ground(w, 0f);
                }
            }
            var low = Group("LowRoot", piece);
            if (door < 0)
            {
                // what is left of it while it is cut: the pack's low wall, under a metre high
                var foot = Put(ERB + "Wall_Small_01.prefab", V(mx, mz), yaw, new UnityEngine.Vector3(2f, 0.6f, 1f), low);
                Ground(foot, 0f);
                if (foot) foreach (var r in foot.GetComponentsInChildren<UnityEngine.Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.enabled = false; }
            }
            var wp = piece.gameObject.AddComponent<TowerWallPiece>();
            wp.Full = full.gameObject; wp.Low = low.gameObject; wp.HalfLength = 2.5f;
            if (door < 0)
            {
                var col = new UnityEngine.GameObject("Wall"); col.transform.SetParent(nav, false);
                col.transform.localPosition = new UnityEngine.Vector3(mx, 1.5f, mz);
                col.transform.localRotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
                var bc = col.AddComponent<UnityEngine.BoxCollider>(); bc.size = new UnityEngine.Vector3(5.2f, 3f, 0.9f);
            }
            else
            {
                foreach (var side in new[] { -2.1f, 2.1f })
                {
                    var col = new UnityEngine.GameObject("Door Pier"); col.transform.SetParent(nav, false);
                    var along = alongX ? new UnityEngine.Vector3(1f, 0f, 0f) : new UnityEngine.Vector3(0f, 0f, 1f);
                    col.transform.localPosition = new UnityEngine.Vector3(mx, 1.5f, mz) + along * side * 0.88f;
                    col.transform.localRotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
                    var bc = col.AddComponent<UnityEngine.BoxCollider>(); bc.size = new UnityEngine.Vector3(0.9f, 3f, 0.9f);
                }
            }
            pieces.Add((piece, V(mx, mz), n, outer, door, ri, behind));
        }
    }
    Edge(q.x0, q.z0, q.x1, q.z0);
    Edge(q.x0, q.z1, q.x1, q.z1);
    Edge(q.x0, q.z0, q.x0, q.z1);
    Edge(q.x1, q.z0, q.x1, q.z1);
}
log.AppendLine("wall pieces " + pieces.Count);

// pillars at the joints of walls, each its own cut-away piece
var joints = new System.Collections.Generic.Dictionary<string, (UnityEngine.Vector3 at, UnityEngine.Vector3 n)>();
foreach (var p in pieces)
{
    var along = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, p.inward).normalized;
    foreach (var e in new[] { -2.5f, 2.5f })
    {
        var at = p.mid + along * e;
        var k = Key(at.x, at.z);
        if (!joints.ContainsKey(k)) joints[k] = (at, p.inward);
    }
}
foreach (var j in joints.Values)
{
    var piece = new UnityEngine.GameObject("Pillar " + j.at.x + "," + j.at.z).transform;
    piece.SetParent(walls, false);
    piece.localPosition = j.at;
    piece.localRotation = UnityEngine.Quaternion.LookRotation(j.n);
    var full = Group("Full", piece);
    var pg = Put(ERB + "Pillar_04.prefab", j.at, 0f, new UnityEngine.Vector3(1.4f, wallH * 1.06f, 1.4f), full);
    Ground(pg, 0f);
    var low = Group("LowRoot", piece);
    var foot = Put(ERB + "Pillar_04.prefab", j.at, 0f, new UnityEngine.Vector3(1.4f, 0.32f, 1.4f), low);
    Ground(foot, 0f);
    if (foot) foreach (var r in foot.GetComponentsInChildren<UnityEngine.Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.enabled = false; }
    var wp = piece.gameObject.AddComponent<TowerWallPiece>();
    wp.Full = full.gameObject; wp.Low = low.gameObject; wp.HalfLength = 0.6f;
}
log.AppendLine("pillars " + joints.Count);

// ---- fire and light ----
var lightCount = 0;
UnityEngine.Light PointLight(UnityEngine.Vector3 local, UnityEngine.Color color, float range, float intensity, UnityEngine.Transform parent)
{
    var l = new UnityEngine.GameObject("Light"); l.transform.SetParent(parent, false); l.transform.localPosition = local;
    var pl = l.AddComponent<UnityEngine.Light>(); pl.type = UnityEngine.LightType.Point; pl.color = color; pl.range = range; pl.intensity = intensity; pl.shadows = UnityEngine.LightShadows.None;
    lightCount++;
    return pl;
}

// ---- the gates: the pack's carved double doors in the doorway, sealed with a rune of starlight ----
for (var i = 0; i < doors.Length; i++)
{
    var d = doors[i];
    var next = rooms[i + 1];
    var toNext = Into(d, i + 1);
    var gateGo = new UnityEngine.GameObject("Gate " + i + " (" + rooms[i].name + " to " + next.name + ")");
    gateGo.transform.SetParent(props, false);
    gateGo.transform.localPosition = d;
    gateGo.transform.localRotation = UnityEngine.Quaternion.LookRotation(toNext);
    var gate = gateGo.AddComponent<TowerGate>();
    var leaves = new System.Collections.Generic.List<UnityEngine.Transform>();
    var yaws = new System.Collections.Generic.List<float>();
    foreach (var side in new[] { -1f, 1f })
    {
        var hinge = new UnityEngine.GameObject(side < 0 ? "Left Leaf" : "Right Leaf").transform;
        hinge.SetParent(gateGo.transform, false);
        hinge.localPosition = new UnityEngine.Vector3(side * 1.8f, 0f, 0f);
        var leaf = Put(ERB + "Double_Door_Left_01.prefab", UnityEngine.Vector3.zero, 0f, new UnityEngine.Vector3(1.8f, 1.5f, 1.4f), hinge, false);
        if (leaf)
        {
            leaf.transform.SetParent(hinge, false);
            var leafRoot = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(ERB + "Double_Door_Left_01.prefab").transform.localRotation;
            leaf.transform.localRotation = UnityEngine.Quaternion.Euler(0f, side > 0 ? 0f : 180f, 0f) * leafRoot;
            leaf.transform.localPosition = UnityEngine.Vector3.zero;
            leaf.transform.localScale = new UnityEngine.Vector3(1.8f, 1.5f, 1.4f);
        }
        leaves.Add(hinge);
        yaws.Add(side > 0 ? 100f : -100f);
    }
    gate.Leaves = leaves.ToArray();
    gate.OpenYaw = yaws.ToArray();
    var seal = new UnityEngine.GameObject("Seal"); seal.transform.SetParent(gateGo.transform, false);
    var rune = Put(ERF + "FX_Rune_Doorway_01.prefab", root.transform.InverseTransformPoint(gateGo.transform.TransformPoint(new UnityEngine.Vector3(0f, 0f, -0.5f))), UnityEngine.Quaternion.LookRotation(toNext).eulerAngles.y, new UnityEngine.Vector3(1.45f, 0.92f, 1f), seal.transform, false);
    if (rune) rune.transform.position += UnityEngine.Vector3.up * 0.1f;
    var sl = new UnityEngine.GameObject("Seal Light"); sl.transform.SetParent(gateGo.transform, false); sl.transform.localPosition = new UnityEngine.Vector3(0f, 2f, -1.2f);
    var gl = sl.AddComponent<UnityEngine.Light>(); gl.type = UnityEngine.LightType.Point; gl.color = mistCol; gl.range = 9f; gl.intensity = 3f; gl.shadows = UnityEngine.LightShadows.None;
    gate.Seal = seal;
    gate.SealLight = gl;
    var obstacle = gateGo.AddComponent<UnityEngine.AI.NavMeshObstacle>();
    obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
    obstacle.size = new UnityEngine.Vector3(3.6f, 3f, 1.2f);
    obstacle.center = new UnityEngine.Vector3(0f, 1.5f, 0f);
    obstacle.carving = true;
    obstacle.carveOnlyStationary = false;
    gates[i] = gate;
}

// ---- dressing ----
var propRng = new System.Random(13 + seed);
float PR() => (float)propRng.NextDouble();
T Pick<T>(params T[] of) => of[propRng.Next(of.Length)];
// what stands where (so nothing is put into something else, a doorway or the way through the room)
var taken = new System.Collections.Generic.List<(UnityEngine.Vector3 at, float r)>();
var blockers = new System.Collections.Generic.List<(UnityEngine.Vector3 at, float r)>();
void Block(UnityEngine.Vector3 at, UnityEngine.Vector3 size, float yaw)
{
    var c = new UnityEngine.GameObject("Prop Blocker"); c.transform.SetParent(nav, false);
    c.transform.localPosition = at + UnityEngine.Vector3.up * size.y / 2f;
    c.transform.localRotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
    var bc = c.AddComponent<UnityEngine.BoxCollider>(); bc.size = size;
    blockers.Add((at, UnityEngine.Mathf.Max(size.x, size.z) * 0.6f + 1f));
}
float SegDist(UnityEngine.Vector3 p, UnityEngine.Vector3 a, UnityEngine.Vector3 b)
{
    var ab = b - a; var t = ab.sqrMagnitude < 0.001f ? 0f : UnityEngine.Mathf.Clamp01(UnityEngine.Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
    return (p - (a + ab * t)).magnitude;
}
// the way through room i: in by its entry, across its middle, out by its exit
float Lane(int i, UnityEngine.Vector3 p)
{
    var m = Mid(i); var d = float.MaxValue;
    if (i > 0) d = UnityEngine.Mathf.Min(d, SegDist(p, doors[i - 1], m));
    else d = UnityEngine.Mathf.Min(d, SegDist(p, EntryOf(0), m));
    if (i < doors.Length) d = UnityEngine.Mathf.Min(d, SegDist(p, m, doors[i]));
    return d;
}
bool Free(int i, UnityEngine.Vector3 at, float r, float lane = 1.6f)
{
    if (RoomAt(at.x, at.z, 0.7f) != i) return false;
    foreach (var d in doors) if ((d - at).magnitude < 3.6f + r) return false;
    if (lane > 0f && Lane(i, at) < lane + r) return false;
    foreach (var t in taken) if ((t.at - at).magnitude < t.r + r) return false;
    return true;
}
void Take(UnityEngine.Vector3 at, float r) => taken.Add((at, r));
UnityEngine.GameObject Prop(string path, UnityEngine.Vector3 at, float yaw, float scale, float lift = 0f)
{
    var go = Put(path, at, yaw, One(scale), props);
    Ground(go, lift);
    return go;
}
// a lamp post with its light (the pack's are 5.7 m: a little smaller here)
bool Fire(int i, float x, float z, bool big, bool force = false)
{
    var at = V(x, z);
    if (!force && !Free(i, at, 0.9f)) return false;
    Prop(ERP + "Lamp_Post_0" + (big ? Pick(1, 2) : Pick(1, 4)) + ".prefab", at, PR() * 360f, big ? 0.85f : 0.7f);
    PointLight(V3(x, big ? 4.4f : 3.6f, z), warm, big ? 13f : 10f, big ? 2.6f : 2.0f, lights);
    Block(at, new UnityEngine.Vector3(1.1f, 1.5f, 1.1f), 0f);
    Take(at, 1.0f);
    return true;
}
// a thing with a foot print, put down if its place is free: path, where, turn, size, its blocker (0: none), how near the lane it may stand
UnityEngine.GameObject Stand(int i, string path, UnityEngine.Vector3 at, float yaw, float scale, float radius, float blockW = 0f, float blockD = 0f, float lane = 1.6f, float lift = 0f)
{
    if (!Free(i, at, radius, lane)) return null;
    var go = Prop(path, at, yaw, scale, lift);
    if (!go) return null;
    Take(at, radius);
    if (blockW > 0f) Block(at, new UnityEngine.Vector3(blockW, 1.5f, blockD > 0f ? blockD : blockW), yaw);
    return go;
}
// the places along a room's walls: the middle of every piece that is no door and not beside one, with the way into the room
System.Collections.Generic.List<(UnityEngine.Vector3 at, UnityEngine.Vector3 n, float yaw)> WallSlots(int i)
{
    var list = new System.Collections.Generic.List<(UnityEngine.Vector3 at, UnityEngine.Vector3 n, float yaw)>();
    foreach (var r in RectsOf(i))
    {
        void Side(float ax, float az, float bx, float bz, UnityEngine.Vector3 n)
        {
            var len = UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(bx - ax), UnityEngine.Mathf.Abs(bz - az));
            for (var t = 0f; t < len - 0.1f; t += 5f)
            {
                var m = V(ax + (bx - ax) * (t + 2.5f) / len, az + (bz - az) * (t + 2.5f) / len);
                if (doors.Any(d => (d - m).magnitude < 5.1f)) continue;
                if (RoomAt(m.x - n.x * 1.5f, m.z - n.z * 1.5f) == i) continue; // the room goes on there: no wall
                list.Add((m, n, UnityEngine.Quaternion.LookRotation(n).eulerAngles.y));
            }
        }
        Side(r.x0, r.z0, r.x1, r.z0, new UnityEngine.Vector3(0f, 0f, 1f));
        Side(r.x0, r.z1, r.x1, r.z1, new UnityEngine.Vector3(0f, 0f, -1f));
        Side(r.x0, r.z0, r.x0, r.z1, new UnityEngine.Vector3(1f, 0f, 0f));
        Side(r.x1, r.z0, r.x1, r.z1, new UnityEngine.Vector3(-1f, 0f, 0f));
    }
    return list;
}
// a place anywhere in a room (any of its parts, by their size)
UnityEngine.Vector3 Anywhere(int i, float margin = 1.5f)
{
    var rs = RectsOf(i); var total = rs.Sum(r => (r.x1 - r.x0) * (r.z1 - r.z0)); var pick = PR() * total;
    foreach (var r in rs)
    {
        pick -= (r.x1 - r.x0) * (r.z1 - r.z0);
        if (pick <= 0f) return V(r.x0 + margin + PR() * (r.x1 - r.x0 - 2f * margin), r.z0 + margin + PR() * (r.z1 - r.z0 - 2f * margin));
    }
    var l = rs[rs.Count - 1]; return V((l.x0 + l.x1) / 2f, (l.z0 + l.z1) / 2f);
}
// loose things anywhere free in a room
void Scatter(int i, int n, System.Func<string> pick, float scale, float radius, float block = 0f, float lane = 1.6f)
{
    var made = 0; var tries = 0;
    while (made < n && tries++ < 200)
        if (Stand(i, pick(), Anywhere(i), PR() * 360f, scale * (0.9f + PR() * 0.25f), radius, block, block, lane)) made++;
}
// fires in a room's corners (its main part)
void Corners(int i, bool big)
{
    var r = rooms[i];
    foreach (var (x, z) in new[] { (r.x0 + 2.6f, r.z0 + 2.6f), (r.x1 - 2.6f, r.z0 + 2.6f), (r.x0 + 2.6f, r.z1 - 2.6f), (r.x1 - 2.6f, r.z1 - 2.6f) }) Fire(i, x, z, big);
}
// fires either side of the door out of a room
void FlankExit(int i)
{
    if (i >= doors.Length) return;
    var d = doors[i]; var inn = Into(d, i); var cross = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, inn);
    foreach (var sd in new[] { -1f, 1f })
    {
        var at = d + inn * 2.2f + cross * sd * 3.3f;
        if (RoomAt(at.x, at.z, 1.4f) != i) continue;
        if (taken.Any(t => (t.at - at).magnitude < t.r + 0.9f)) continue;
        Fire(i, at.x, at.z, false, true);
    }
}
// a lantern on the wall with its light (the light is always on: the room's own)
void Torches(int i, int every = 2, bool lantern = false)
{
    var k = 0;
    foreach (var s in WallSlots(i))
    {
        if (k++ % every != 0) continue;
        var t = Put(ERP + "Lantern_0" + Pick(1, 3) + ".prefab", s.at + s.n * 0.45f, s.yaw, One(1.7f), props);
        if (t) t.transform.position += UnityEngine.Vector3.up * (origin.y + 2.6f - BoundsOf(t).min.y);
        PointLight(s.at + s.n * 0.9f + UnityEngine.Vector3.up * 3.0f, warm, 8f, 1.5f, lights);
    }
}
string P(string name) => ERP + name + ".prefab";
string En(string name) => ERE + name + ".prefab";
string It(string name) => ERI + name + ".prefab";
string Bd(string name) => ERB + name + ".prefab";
// the pack's things are a person's size: a little larger here, so they read from the game's camera
const float S = 1.6f;
// one of some things every so many places along a room's walls, a step out from the wall, facing the room
void AlongWalls(int i, int every, System.Func<string> pick, float scale, float radius, float block, float outBy = 1.2f, int from = 0)
{
    var k = from;
    foreach (var s in WallSlots(i)) { if (k++ % every != 0) continue; Stand(i, pick(), s.at + s.n * outBy, s.yaw, scale, radius, block, block, 1.6f); }
}
// a flat thing on the floor (a rug, a raked pattern, fallen petals): walked over, no blocker
UnityEngine.GameObject Flat(string path, UnityEngine.Vector3 at, float yaw, float scale, float lift = 0.05f)
{
    var go = Put(path, at, yaw, One(scale), props);
    if (go) { go.transform.position += UnityEngine.Vector3.up * (origin.y + lift - BoundsOf(go).min.y); foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
    return go;
}
// a lantern on its stand with its glow
bool StoneLantern(int i, UnityEngine.Vector3 at, bool force = false)
{
    if (!force && !Free(i, at, 0.8f)) return false;
    Prop(P("LanternStand_01"), at, PR() * 360f, 1.5f);
    PointLight(at + UnityEngine.Vector3.up * 2.8f, warm, 9f, 1.8f, lights);
    Block(at, new UnityEngine.Vector3(1.1f, 1.5f, 1.1f), 0f); Take(at, 0.9f);
    return true;
}
var stairs = 0;
// books: a few on a table or desk's top, or a pile on the floor
void Books(UnityEngine.Vector3 at, float top, int n)
{
    for (var k = 0; k < n; k++)
    {
        var b = Put(It(propRng.Next(3) == 0 ? "Spellbook_Open_0" + (1 + propRng.Next(6)) : "Spellbook_0" + (1 + propRng.Next(6))), at + V((PR() - 0.5f) * 1.2f, (PR() - 0.5f) * 0.7f), PR() * 360f, One(1.7f), props, false);
        if (b) b.transform.position += UnityEngine.Vector3.up * (origin.y + top + k * 0.02f - BoundsOf(b).min.y);
    }
}
// a chandelier hung over a place, with its light
void Chandelier(UnityEngine.Vector3 at)
{
    var c = Put(P("Chandelier_01"), at, PR() * 360f, One(1.5f), props, false);
    if (c) c.transform.position += UnityEngine.Vector3.up * (origin.y + 7.2f - BoundsOf(c).max.y);
    PointLight(at + UnityEngine.Vector3.up * 4.6f, warm, 14f, 2.0f, lights);
}
// a telescope on its base, pointed up at the sky
UnityEngine.GameObject Telescope(int i, UnityEngine.Vector3 at, float yaw, float scale, float lane = 1.6f)
{
    if (!Free(i, at, 2.2f * scale, lane)) return null;
    Prop(P("Telescope_Base_02"), at, yaw, scale);
    var t = Put(P("Telescope_01"), at, yaw, One(scale), props, false);
    if (t) t.transform.position = root.transform.TransformPoint(at) + UnityEngine.Vector3.up * 2.1f * scale;
    Block(at, new UnityEngine.Vector3(3f * scale, 2f, 3f * scale), yaw); Take(at, 2.2f * scale);
    return t;
}
var shelves = new[] { "Shelf_01", "Cabinet_01", "Cupboard_01", "Shelf_01", "Cabinet_02" };
var small = new[] { "Vase_01", "Vase_03", "Vase_05", "Pot_Plant_01", "Pot_Plant_02", "Pot_Plant_03", "Stool_01", "Bundle_01", "Potion_Stand_02", "Candle_Stand_02", "Lamp_01" };
string Of(string[] of) => P(of[propRng.Next(of.Length)]);
for (var i = 0; i < rooms.Count; i++)
{
    var r = rooms[i]; var mid = Mid(i); var entry = EntryOf(i);
    var w = r.x1 - r.x0; var dz = r.z1 - r.z0;
    var slots = WallSlots(i);
    var before = placed;
    // the wall the room is come in by is behind the players; the one across from it is where a room's centerpiece stands
    var ahead = (mid - entry); ahead.y = 0f; ahead = ahead.sqrMagnitude > 0.01f ? ahead.normalized : UnityEngine.Vector3.forward;
    if (UnityEngine.Mathf.Abs(ahead.x) > UnityEngine.Mathf.Abs(ahead.z)) ahead = new UnityEngine.Vector3(UnityEngine.Mathf.Sign(ahead.x), 0f, 0f); else ahead = new UnityEngine.Vector3(0f, 0f, UnityEngine.Mathf.Sign(ahead.z));
    var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, ahead);
    var depth = UnityEngine.Mathf.Abs(ahead.x) > 0.5f ? w : dz;      // the room's length the way it is walked
    var across = UnityEngine.Mathf.Abs(ahead.x) > 0.5f ? dz : w;
    var yawIn = UnityEngine.Quaternion.LookRotation(-ahead).eulerAngles.y; // facing the players as they come in

    switch (r.kind)
    {
        case "entry":
        {
            // the porch: lamp posts at the way in, statues on their plinths and flowers along the walls
            foreach (var sd in new[] { -1f, 1f })
            {
                var at = entry + side * sd * (across / 2f - 1.8f) - ahead * 1.0f;
                Fire(i, at.x, at.z, true, true);
            }
            var k3 = 0;
            foreach (var s in slots)
            {
                var at = s.at + s.n * 1.4f;
                if (k3++ % 2 == 0)
                {
                    if (Free(i, at, 1.1f, 1.4f)) { Prop(P("Statue_Plinth_03"), at, s.yaw, 1.3f); Prop(P("Statue_0" + (1 + propRng.Next(8))), at, s.yaw, 1.4f, 1.15f); Block(at, new UnityEngine.Vector3(1.6f, 2f, 1.6f), s.yaw); Take(at, 1.2f); }
                }
                else Stand(i, P("Flowerbed_0" + Pick(1, 3, 4)), at, s.yaw, 1.3f, 1f, 1.2f, 1.2f, 1.4f);
            }
            Torches(i, 2, true);
            FlankExit(i);
            break;
        }
        case "reading":
        {
            // a reading hall: rows of desks down both sides of the way with their chairs and open books, shelves along
            // the walls, rugs down the middle, a chandelier over every other desk
            AlongWalls(i, 1, () => Of(shelves), S, 1.3f, 1.4f, 0.9f);
            var rows = UnityEngine.Mathf.Max(2, UnityEngine.Mathf.RoundToInt(depth / 6f));
            for (var u = -1; u <= 1; u += 2)
                for (var t = 0; t < rows; t++)
                {
                    var at = mid + side * (u * across * 0.27f) + ahead * (-depth / 2f + (t + 0.6f) * depth / (rows + 0.2f));
                    var desk = Stand(i, P(Pick("Desk_01", "Table_03", "Desk_03")), at, yawIn + 90f, S, 1.8f, 3.2f, 1.6f, 1.2f);
                    if (!desk) continue;
                    var top = BoundsOf(desk).max.y - origin.y;
                    Books(at, top, 2 + propRng.Next(2));
                    foreach (var sd in new[] { -1f, 1f }) Prop(P(Pick("Chair_01", "Chair_03")), at + ahead * sd * 1.5f, yawIn + (sd > 0 ? 180f : 0f), S);
                    if (t % 2 == 0) Chandelier(at);
                    if (propRng.Next(2) == 0) Prop(P("Candle_Stand_02"), at + side * 0.6f, 0f, S, top);
                }
            for (var k = 0; k < rows; k++) Flat(P("Rug_01"), mid + ahead * (-depth / 2f + (k + 0.5f) * depth / rows), yawIn, 1.9f);
            Torches(i, 2, true);
            Corners(i, false);
            Scatter(i, 3, () => Of(small), S, 0.5f, 0f, 1.2f);
            break;
        }
        case "stacks":
        {
            // the stacks: shelves in rows out from both side walls, the way between them, books in piles on the floor
            var rows = UnityEngine.Mathf.Max(2, UnityEngine.Mathf.FloorToInt(depth / 4.2f));
            for (var u = -1; u <= 1; u += 2)
                for (var t = 0; t < rows; t++)
                {
                    var along = -depth / 2f + (t + 0.6f) * depth / (rows + 0.2f);
                    var reach = across / 2f - 3.2f;
                    var made = 0;
                    for (var c = 0; c < 2 && 1.2f + c * 2.5f < reach; c++)
                    {
                        var at = mid + ahead * along + side * u * (across / 2f - 1.6f - c * 2.5f);
                        if (Stand(i, P("Shelf_01"), at, yawIn, S, 1.2f, 2.6f, 0.9f, 1.4f)) made++;
                    }
                    if (made > 0 && propRng.Next(3) == 0) Books(mid + ahead * (along + 1.4f) + side * u * (across / 2f - 4.6f), 0f, 3);
                }
            AlongWalls(i, 3, () => P(Pick("Cupboard_01", "Cabinet_02", "Drawer_01")), S, 1f, 1.2f, 0.9f, 1);
            Torches(i, 2, true);
            Corners(i, false);
            Scatter(i, 2, () => P(Pick("Stool_01", "Stool_02", "Bundle_01", "Bundle_02")), S, 0.6f, 0f, 1.3f);
            break;
        }
        case "archive":
        {
            // the map room: a great table of charts, star globes on pedestals, cabinets of maps, framed charts on the walls
            var tAt = mid + side * (across * 0.22f);
            var table = Stand(i, P("Table_01"), tAt, yawIn, 1.9f, 2.6f, 4.6f, 4.6f, 1.2f);
            if (table) { var top = BoundsOf(table).max.y - origin.y; Books(tAt, top, 4); Prop(P("Constellation_Rings_01"), tAt + side * 0.8f, PR() * 360f, 1.3f, top); Chandelier(tAt); }
            for (var k = 0; k < 4; k++)
            {
                var at = Anywhere(i, 3f);
                if (!Free(i, at, 1f, 1.6f)) continue;
                Prop(P("Pedestal_02"), at, PR() * 360f, 1.3f);
                Prop(P(Pick("Constellation_Rings_01", "Scales_01", "Ornament_01")), at, PR() * 360f, 1.2f, 1.3f * 1.3f);
                Block(at, new UnityEngine.Vector3(1f, 1.5f, 1f), 0f); Take(at, 1f);
            }
            AlongWalls(i, 2, () => P(Pick("Cupboard_01", "Cabinet_01", "Shelf_01", "Desk_02")), S, 1.3f, 1.4f, 0.9f);
            var k4 = 0;
            foreach (var s in slots)
            {
                if (k4++ % 3 != 1) continue;
                var fr = Put(P("Frame_0" + (1 + propRng.Next(3))), s.at + s.n * 0.25f, s.yaw, One(1.6f), props);
                if (fr) fr.transform.position += UnityEngine.Vector3.up * (origin.y + 2.2f - BoundsOf(fr).min.y);
            }
            Torches(i, 3, true);
            Corners(i, false);
            FlankExit(i);
            break;
        }
        case "scope":
        {
            // a hall of lenses or a gallery: telescopes along both sides pointed at the sky, scopes between them, desks
            // of charts
            var n = UnityEngine.Mathf.Max(2, UnityEngine.Mathf.FloorToInt(depth / 9f));
            for (var u = -1; u <= 1; u += 2)
                for (var t = 0; t < n; t++)
                {
                    var at = mid + side * u * (across / 2f - 3.4f) + ahead * (-depth / 2f + (t + 0.5f) * depth / n);
                    if (!Telescope(i, at, yawIn + (u > 0 ? -60f : 60f) + 180f, 0.8f, 1.2f))
                        Stand(i, P("Viewing_Scope_01"), at, yawIn + 90f * u, S, 0.8f, 0.8f, 0.8f, 1.2f);
                }
            AlongWalls(i, 2, () => P(Pick("Viewing_Scope_01", "Desk_02", "Cabinet_02", "Pedestal_01")), S, 1f, 1.2f, 1f, 1);
            Torches(i, 2, true);
            Corners(i, false);
            Scatter(i, 2, () => P(Pick("Stool_02", "Chair_03", "Lamp_01")), S, 0.6f, 0f, 1.3f);
            break;
        }
        case "dome":
        {
            // the orrery: the pack's great orrery in the middle under the open sky, lit from within; lamps round it
            var oAt = mid + ahead * (depth * 0.06f);
            var orrery = Put(Bd("Planetarium_01"), oAt, yawIn, One(0.9f), props);
            Ground(orrery, 0f);
            // only its foot blocks (the middle's column); the ring round it is walked under
            Block(oAt, new UnityEngine.Vector3(3.2f, 2.5f, 3.2f), 0f); Take(oAt, 7.4f);
            PointLight(oAt + UnityEngine.Vector3.up * 5f, mistCol, 18f, 3.0f, lights);
            for (var k = 0; k < 8; k++)
            {
                var at = oAt + UnityEngine.Quaternion.Euler(0f, k * 45f + 22.5f, 0f) * UnityEngine.Vector3.forward * 9.4f;
                if (k % 2 == 0) Fire(i, at.x, at.z, false); else StoneLantern(i, at);
            }
            AlongWalls(i, 2, () => P(Pick("Statue_Plinth_02", "Pedestal_01", "Pot_Plant_02", "Bench_Seat_01")), S, 1f, 1.2f, 1.1f);
            Torches(i, 2, true);
            FlankExit(i);
            break;
        }
        case "master":
        case "top":
        {
            // a guardian's room: kept clear for the fight; what stands in it stands at the walls
            Corners(i, true);
            var seat = mid + ahead * (depth / 2f - 3.4f);
            if (r.kind == "master")
            {
                // the Hall of Stars: a star-reader's statue on a high plinth at the far wall, shelves either side,
                // star globes on pedestals, the old astronomers on their plinths down the sides, chandeliers
                Prop(P("Statue_Plinth_03"), seat, yawIn, 2.4f); Prop(P("Statue_0" + Pick(2, 5)), seat, yawIn, 2.6f, 2.4f * 1.15f);
                Block(seat, new UnityEngine.Vector3(3.2f, 3f, 3.2f), yawIn); Take(seat, 2.6f);
                PointLight(seat - ahead * 2.2f + UnityEngine.Vector3.up * 3.2f, mistCol, 14f, 2.6f, lights);
                foreach (var sd in new[] { -1f, 1f })
                {
                    for (var k = 1; k <= 2; k++) Stand(i, P("Shelf_01"), seat + side * sd * (3.4f + k * 2.6f) + ahead * 1.6f, yawIn, S, 1.2f, 2.6f, 0.9f, 0f);
                    var pAt = seat + side * sd * 11.5f - ahead * 1.2f;
                    if (Free(i, pAt, 1f, 0f)) { Prop(P("Pedestal_01"), pAt, yawIn, 1.3f); Prop(P("Constellation_Rings_01"), pAt, yawIn, 1.3f, 1.8f * 1.3f); Block(pAt, new UnityEngine.Vector3(1f, 2f, 1f), 0f); Take(pAt, 1f); }
                }
                foreach (var s in slots) if (UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(s.n, side)) > 0.5f && propRng.Next(2) == 0)
                {
                    var at = s.at + s.n * 1.3f;
                    if (Free(i, at, 1f, 0f)) { Prop(P("Statue_Plinth_03"), at, s.yaw, 1.3f); Prop(P("Statue_0" + (1 + propRng.Next(8))), at, s.yaw, 1.4f, 1.15f); Block(at, new UnityEngine.Vector3(1.6f, 2f, 1.6f), s.yaw); Take(at, 1.2f); }
                }
                Chandelier(mid - ahead * 6f); Chandelier(mid + ahead * 4f);
                Flat(P("Rug_03"), mid, yawIn, 3.2f);
            }
            else
            {
                // the Great Telescope: the pack's telescope made great on its base at the far wall, pointed at the
                // moon; star globes on pedestals along the sides
                Telescope(i, seat - ahead * 1.0f, yawIn + 90f, 1.9f, 0f);   // along the far wall, its eye at the window
                PointLight(seat - ahead * 3.2f + UnityEngine.Vector3.up * 4f, mistCol, 16f, 2.6f, lights);
                foreach (var s in slots) if (UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(s.n, side)) > 0.5f && propRng.Next(2) == 0)
                {
                    var at = s.at + s.n * 1.3f;
                    if (Free(i, at, 1f, 0f)) { Prop(P("Pedestal_01"), at, s.yaw, 1.3f); Prop(P(Pick("Constellation_Rings_01", "Ornament_02")), at, s.yaw, 1.3f, 1.8f * 1.3f); Block(at, new UnityEngine.Vector3(1f, 2f, 1f), 0f); Take(at, 1f); }
                }
                Flat(P("Rug_04"), mid, yawIn, 3.2f);
            }
            Torches(i, 2, true);
            break;
        }
    }
    log.AppendLine("room " + i + " " + r.name + " (" + r.kind + ") placed " + (placed - before));
}

// banners on some of the outer walls' inner faces (hung from their tops)
var bannerRng = new System.Random(19 + seed);
foreach (var p in pieces.Where(p => p.door < 0 && p.outer))
{
    if (bannerRng.Next(5) != 0) continue;
    var full = p.piece.Find("Full"); if (!full) continue;
    var b = Put(ERB + "Flag_Wall_0" + (1 + bannerRng.Next(3)) + ".prefab", p.mid + p.inward * 0.3f, UnityEngine.Quaternion.LookRotation(p.inward).eulerAngles.y, One(1.4f), full, true);
    if (b) b.transform.position += UnityEngine.Vector3.up * (origin.y + 4.0f - BoundsOf(b).max.y);
}
log.AppendLine("stairs " + stairs);

// ---- what is under and round the rooms: the night, the cloud sea, the court's towers rising out of it far off ----
float minX = rects.Min(r => r.x0), maxX = rects.Max(r => r.x1), minZ = rects.Min(r => r.z0), maxZ = rects.Max(r => r.z1);
var far = Group("Far", root.transform);
{
    var farRng = new System.Random(5 + seed);
    var cx = (minX + maxX) / 2f; var cz = (minZ + maxZ) / 2f;
    var kits = new[] { "Tower_Slim", "Tower_Low", "Tower_Slim", "House_01", "Tower_Slim", "Tower_Low" };
    for (var k = 0; k < kits.Length; k++)
    {
        var a = (k * 60f + 25f + (float)farRng.NextDouble() * 20f) * UnityEngine.Mathf.Deg2Rad;
        var d = 110f + (float)farRng.NextDouble() * 40f;
        var at = V(cx + UnityEngine.Mathf.Sin(a) * d, cz + UnityEngine.Mathf.Cos(a) * d);
        var t = Put(kit + kits[k] + ".prefab", at, (float)farRng.NextDouble() * 360f, One(1.2f + (float)farRng.NextDouble() * 0.4f), far);
        if (t) { Frost(t); Ground(t, -26f - (float)farRng.NextDouble() * 6f); }
        // the rock it stands on, going down into the cloud
        var rock = Put(ERE + "Rock_Cliff_0" + (1 + farRng.Next(3)) + ".prefab", at, (float)farRng.NextDouble() * 360f, new UnityEngine.Vector3(1.4f, 1.6f, 1.4f), far);
        if (rock) { var rb = BoundsOf(rock); rock.transform.position += UnityEngine.Vector3.up * (origin.y - 24f - rb.max.y); }
    }
}
log.AppendLine("lights " + lightCount + ", placed " + placed);

// ---- the route: rooms with their arrival, monster spots and exit gate ----
UnityEngine.Vector3 W(UnityEngine.Vector3 local) => origin + local;
var route = root.AddComponent<TowerRoute>();
var spotRng = new System.Random(29 + seed);
var zoneList = new System.Collections.Generic.List<TowerZone>();
var allSpots = new System.Collections.Generic.List<UnityEngine.Vector3>();
var entries = new System.Collections.Generic.List<UnityEngine.Vector3>();
for (var i = 0; i < rooms.Count; i++)
{
    var r = rooms[i];
    var zgo = new UnityEngine.GameObject("Zone " + i + " - " + r.name); zgo.transform.SetParent(zonesRoot, false);
    var zone = zgo.AddComponent<TowerZone>();
    zone.Title = r.name;
    var e = EntryOf(i); entries.Add(e);
    var entry = new UnityEngine.GameObject("Entry"); entry.transform.SetParent(zgo.transform, false);
    entry.transform.position = root.transform.TransformPoint(e);
    var mid = Mid(i);
    entry.transform.rotation = UnityEngine.Quaternion.LookRotation((mid - e).sqrMagnitude > 0.1f ? (mid - e) : UnityEngine.Vector3.forward);
    zone.Entry = entry.transform;
    var spawns = new UnityEngine.GameObject("Spawns"); spawns.transform.SetParent(zgo.transform, false);
    zone.Spawns = spawns.transform;
    zone.Exit = i < gates.Length ? gates[i] : null;
    var made = 0; var tries = 0;
    var rs = RectsOf(i); var total = rs.Sum(q => (q.x1 - q.x0) * (q.z1 - q.z0));
    while (made < r.spots && tries++ < 1500)
    {
        // anywhere in the room, its side branches too (monsters wait in the dead ends)
        var pick = (float)spotRng.NextDouble() * total; var q = rs[0];
        foreach (var c in rs) { pick -= (c.x1 - c.x0) * (c.z1 - c.z0); if (pick <= 0f) { q = c; break; } }
        var m = UnityEngine.Mathf.Min(2.5f, UnityEngine.Mathf.Min(q.x1 - q.x0, q.z1 - q.z0) / 2f - 0.6f);
        var x = q.x0 + m + (float)spotRng.NextDouble() * (q.x1 - q.x0 - 2f * m);
        var z = q.z0 + m + (float)spotRng.NextDouble() * (q.z1 - q.z0 - 2f * m);
        var at = V(x, z);
        if (blockers.Any(b => (b.at - at).magnitude < b.r)) continue;
        if ((at - e).magnitude < 6f) continue;
        if (allSpots.Any(s => (s - at).magnitude < (tries > 800 ? 3f : 4.5f))) continue;
        allSpots.Add(at); made++;
        var spot = new UnityEngine.GameObject("Spot"); spot.transform.SetParent(spawns.transform, false);
        spot.transform.position = root.transform.TransformPoint(at);
        spot.transform.rotation = UnityEngine.Quaternion.Euler(0f, (float)spotRng.NextDouble() * 360f, 0f);
    }
    log.AppendLine("zone " + i + " " + r.name + " spots " + made + (made < r.spots ? " (WANTED " + r.spots + ")" : ""));
    zoneList.Add(zone);
}
route.Zones = zoneList.ToArray();
floor.Route = route;
var spawn = new UnityEngine.GameObject("Spawn Point"); spawn.transform.SetParent(root.transform, false);
spawn.transform.position = W(entries[0]);
floor.SpawnPoint = spawn.transform;
var allSpawns = new UnityEngine.GameObject("Spawns"); allSpawns.transform.SetParent(root.transform, false);
floor.Spawns = allSpawns.transform;
// the guardian: in its room's middle, a little toward the far wall, facing the way the players come in by
var bossAt = Mid(last) + (Mid(last) - entries[last]).normalized * UnityEngine.Mathf.Min(4f, (Mid(last) - entries[last]).magnitude * 0.3f);
var bossPoint = new UnityEngine.GameObject("Boss Point"); bossPoint.transform.SetParent(root.transform, false);
bossPoint.transform.position = W(bossAt);
bossPoint.transform.rotation = UnityEngine.Quaternion.LookRotation((entries[last] - bossAt).normalized);
floor.BossPoint = bossPoint.transform;
root.AddComponent<TowerCutaway>();

// ---- monster templates, hidden ----
// Floor 7's models (docs/tower-floor7-handoff.md, "Monster templates each scene needs"), every place with all of them so
// a gate can mix parts: the world's enemies by their id (copied from MainWorld) and the floor's four new ones
// (Assets/World/Enemies/Elven/<id>.prefab, tools/tower/tower-monsters.cs).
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
foreach (var (folderName, ids) in new[] { ("Elven", new[] { "elf-knight", "elf-rogue", "elf-oracle", "elf-queen" }) })
    foreach (var id in ids)
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/World/Enemies/" + folderName + "/" + id + ".prefab");
        if (!prefab) { log.AppendLine("no prefab for " + id); continue; }
        var copy = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
        copy.name = id;
        copy.transform.SetParent(templates, false);
        copy.transform.localPosition = UnityEngine.Vector3.zero;
        copy.transform.localRotation = UnityEngine.Quaternion.identity;
    }

// ---- navmesh: from the invisible slabs, walls and blockers only ----
var surface = nav.gameObject.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
surface.agentTypeID = 0;
surface.collectObjects = Unity.AI.Navigation.CollectObjects.Children;
surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
surface.layerMask = ~0;
surface.defaultArea = 0;
foreach (var g in gates) if (g) g.GetComponent<UnityEngine.AI.NavMeshObstacle>().enabled = false;
surface.BuildNavMesh();
var navPath = dataFolder + "/NavMesh.asset";
if (surface.navMeshData)
{
    UnityEditor.AssetDatabase.DeleteAsset(navPath);
    UnityEditor.AssetDatabase.CreateAsset(surface.navMeshData, navPath);
    log.AppendLine("navmesh bounds " + surface.navMeshData.sourceBounds);
}
else log.AppendLine("navmesh build gave nothing");
UnityEngine.AI.NavMesh.SamplePosition(W(entries[0]), out var startHit, 3f, UnityEngine.AI.NavMesh.AllAreas);
foreach (var target in entries.Concat(new[] { bossAt }))
{
    var path = new UnityEngine.AI.NavMeshPath();
    UnityEngine.AI.NavMesh.SamplePosition(origin + target, out var b, 3f, UnityEngine.AI.NavMesh.AllAreas);
    UnityEngine.AI.NavMesh.CalculatePath(startHit.position, b.position, UnityEngine.AI.NavMesh.AllAreas, path);
    log.AppendLine("path to " + target + ": " + path.status);
}
var unreachable = 0;
foreach (var z in zoneList) foreach (UnityEngine.Transform s in z.Spawns)
{
    var c = new UnityEngine.GameObject("Spot " + z.Title); c.transform.SetParent(allSpawns.transform, false); c.transform.position = s.position;
    var path = new UnityEngine.AI.NavMeshPath();
    if (!UnityEngine.AI.NavMesh.SamplePosition(s.position, out var sb, 1.5f, UnityEngine.AI.NavMesh.AllAreas) || !UnityEngine.AI.NavMesh.CalculatePath(startHit.position, sb.position, UnityEngine.AI.NavMesh.AllAreas, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) unreachable++;
}
log.AppendLine("spots " + allSpots.Count + ", not reachable " + unreachable);

// a render of every room for tower-capture2.cs: from above its near side, looking at its middle; and one of the whole place
{
    var shots = new System.Text.StringBuilder();
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    var cx = (minX + maxX) / 2f; var span = UnityEngine.Mathf.Max(maxX - minX, maxZ - minZ);
    shots.AppendLine(key.ToLowerInvariant() + "-all " + cx.ToString(inv) + " " + (span * 1.0f).ToString(inv) + " " + (minZ - span * 0.45f).ToString(inv) + " " + cx.ToString(inv) + " 0 " + ((minZ + maxZ) / 2f).ToString(inv));
    for (var i = 0; i < rooms.Count; i++)
    {
        var rs = RectsOf(i);
        float ax = rs.Min(q => q.x0), bx = rs.Max(q => q.x1), az = rs.Min(q => q.z0), bz = rs.Max(q => q.z1);
        var mx = (ax + bx) / 2f; var mz = (az + bz) / 2f; var d = bz - az; var size = UnityEngine.Mathf.Max(d, bx - ax);
        shots.AppendLine(key.ToLowerInvariant() + "-" + i + " " + mx.ToString(inv) + " " + (12f + size * 0.75f).ToString(inv) + " " + (az - 3f - size * 0.12f).ToString(inv) + " " + mx.ToString(inv) + " 0 " + (mz - d * 0.1f).ToString(inv));
    }
    System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-elven-shots.txt"), shots.ToString());
}
var scenePath = folder + "/" + sceneName + ".unity";
TowerPlaceEdits.AfterBuild(scene, scenePath, log);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath);
UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(main);
log.AppendLine("saved " + scenePath);
} catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-elven-build.txt"), log.ToString());
return null;
