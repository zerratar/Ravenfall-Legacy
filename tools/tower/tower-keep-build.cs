// The keep kit: builds a floor 6 (the Moonblossom Keep, a Japanese castle, v0.9.8) place of rooms from a table, on the
// forge kit's method (tower-forge-build.cs, from tower-citadel-build.cs): a layout is a list of rooms in route order, a
// room may be several rectangles, doors are put where two rooms that follow each other share a wall, the dressing is by
// room kind. The look is the Samurai Empire pack's: plank floors, papered walls and screens (its pieces are 2.5 m wide
// and 3 m high: two to a 5 m piece, raised a little), sliding screens for gates, paper lanterns, and a court of raked
// gravel under a cherry tree. A moonlit night; the floor's element is poison, which is a little green in the pagoda's
// air and nothing heavier. The owner (2026-12-01): floors must not repeat the same layouts over and over.
//
// The layout's key in %TEMP%/tower-keep-layout.txt: Dojo or Pagoda.
// Scene: Assets/Scenes/Tower/Tower_<key>.unity at (0, 0, -6000) like every floor. Log: %TEMP%/tower-keep-build.txt.
// Run with MainWorld active and the editor not playing; then tower-audit.cs on the scene. It saves its own scene only.
// The monster templates are one list near the end ("monster templates").
var tmp = System.IO.Path.GetTempPath();
var log = new System.Text.StringBuilder();
try {
var key = System.IO.File.ReadAllText(System.IO.Path.Combine(tmp, "tower-keep-layout.txt")).Trim();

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
var title = ""; var light = "dojo"; var seed = 1;
if (key == "Dojo")
{
    // training halls round an inner court: in by the gatehouse straight into the court, then round it by the west, the
    // north and the east halls (the court is seen through their screens all the way), and out east to the sensei's hall
    title = "The Dojo"; light = "dojo"; seed = 11;
    Room("The Gatehouse", "gate", 2, -5f, -85f, 5f, -70f);
    Room("The Inner Court", "court", 6, -15f, -70f, 15f, -40f);
    Room("The Hall of Wooden Swords", "hall", 5, -35f, -70f, -15f, -40f);
    Room("The Long Hall", "hall", 6, -35f, -40f, 15f, -25f);
    Room("The Armory", "armory", 6, 15f, -70f, 35f, -25f);
    Room("The Sensei's Hall", "master", 0, 35f, -65f, 65f, -35f);
}
else if (key == "Pagoda")
{
    // five storeys, one small square hall after another, turning as a stair does: north, east, north, and back west
    // into the fifth floor. Every hall has the stair it is come up by and the stair that goes on, for the eye only.
    title = "The Pagoda"; light = "pagoda"; seed = 13;
    Room("The Ground Floor", "storey", 3, -10f, -100f, 10f, -80f);
    Room("The Second Floor", "storey", 5, -10f, -80f, 15f, -55f);
    Room("The Third Floor", "storey", 5, 15f, -70f, 40f, -45f);
    Room("The Fourth Floor", "storey", 6, 15f, -45f, 40f, -20f);
    Room("The Fifth Floor", "top", 0, -15f, -45f, 15f, -15f);
}
else { System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-keep-build.txt"), "unknown layout '" + key + "'"); return null; }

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
// The place's light: a moonlit night with warm paper lanterns. The citadel's lesson: a wall that faces away from the
// light is lit by the equator's ambient alone, and came out black in play; so the ambient is kept high.
var fireCol = new UnityEngine.Color(1f, 0.62f, 0.30f);
var warm = new UnityEngine.Color(1f, 0.74f, 0.44f);
var moonCol = new UnityEngine.Color(0.62f, 0.76f, 1f);
var mistCol = new UnityEngine.Color(0.55f, 0.95f, 0.70f);
var stoneTint = new UnityEngine.Color(0.92f, 0.90f, 0.96f);
var floorTint = new UnityEngine.Color(1.25f, 1.02f, 0.86f);
var woodTint = new UnityEngine.Color(0.70f, 0.62f, 0.66f);
// the pack's walls are 3 m: raised to this share of that, so a hall reads as a hall from the game's camera
var wallH = 1.35f;
if (light == "dojo")
{
    floor.SkyAmbient = new UnityEngine.Color(0.56f, 0.60f, 0.82f); floor.EquatorAmbient = new UnityEngine.Color(0.50f, 0.48f, 0.60f); floor.GroundAmbient = new UnityEngine.Color(0.12f, 0.11f, 0.15f);
    floor.FogColor = new UnityEngine.Color(0.07f, 0.08f, 0.15f); floor.FogDensity = 0.006f;
    floor.SunColor = moonCol; floor.SunIntensity = 1.0f; floor.SunAngles = new UnityEngine.Vector3(56f, 150f, 0f);
}
else
{
    // the pagoda: older, dimmer, and the air a little green (the floor's poison)
    floor.SkyAmbient = new UnityEngine.Color(0.50f, 0.62f, 0.72f); floor.EquatorAmbient = new UnityEngine.Color(0.44f, 0.50f, 0.54f); floor.GroundAmbient = new UnityEngine.Color(0.10f, 0.13f, 0.13f);
    floor.FogColor = new UnityEngine.Color(0.06f, 0.11f, 0.11f); floor.FogDensity = 0.009f;
    floor.SunColor = new UnityEngine.Color(0.66f, 0.86f, 0.90f); floor.SunIntensity = 0.95f; floor.SunAngles = new UnityEngine.Vector3(60f, 205f, 0f);
    stoneTint = new UnityEngine.Color(0.84f, 0.90f, 0.88f); floorTint = new UnityEngine.Color(1.0f, 0.95f, 0.86f); woodTint = new UnityEngine.Color(0.62f, 0.62f, 0.60f);
}

var SE = "Assets/Synty/PolygonSamuraiEmpire/Prefabs/";
var SEB = SE + "Buildings/SM_Bld_";
var SEP = SE + "Props/SM_Prop_";
var SEE = SE + "Environment/SM_Env_";
var DF = "Assets/Synty/PolygonDarkFortress/Prefabs/";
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

// ---- floors: the pack's planks, and raked gravel in a court, as one square to the 5 m cell with the pack's own
// materials repeated twice across it (its floor pieces have a hatch in the middle of each, and are painted red) ----
var tileRng = new System.Random(41 + seed);
var tiled = new System.Collections.Generic.HashSet<string>();
UnityEngine.Material FloorMat(string name, string source, UnityEngine.Color tint)
{
    var path = dataFolder + "/" + name + ".mat";
    var m0 = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(SE.Replace("Prefabs/", "Materials/") + source + ".mat");
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (!m0) { log.AppendLine("missing material " + source); return m; }
    if (!m) { m = new UnityEngine.Material(m0); UnityEditor.AssetDatabase.CreateAsset(m, path); } else m.CopyPropertiesFromMaterial(m0);
    foreach (var tex in new[] { "_Albedo_Map", "_Normal_Map" }) if (m.HasProperty(tex)) m.SetTextureScale(tex, new UnityEngine.Vector2(2f, 2f));
    foreach (var col in new[] { "_Color_Tint", "_BaseColor", "_Color" }) if (m.HasProperty(col)) { var c = m.GetColor(col); m.SetColor(col, new UnityEngine.Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a)); }
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
}
var planksMat = FloorMat("FloorPlanks", "Building/Planks_01", floorTint);
var gravelMat = FloorMat("FloorGravel", "Env/Gravel_01", UnityEngine.Color.white);
foreach (var q in rects)
{
    var court = rooms[q.zone].kind == "court";
    for (var x = q.x0; x < q.x1 - 0.1f; x += 5)
        for (var z = q.z0; z < q.z1 - 0.1f; z += 5)
        {
            var cx = x + 2.5f; var cz = z + 2.5f;
            if (!tiled.Add(Key(cx, cz))) continue;
            var gq = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(gq.GetComponent<UnityEngine.Collider>());
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(gq, scene);
            gq.name = court ? "Gravel" : "Planks"; gq.transform.SetParent(geo, false);
            gq.transform.localPosition = new UnityEngine.Vector3(cx, 0.02f, cz);
            // the planks run the other way in every other cell, as mats are laid
            gq.transform.localRotation = UnityEngine.Quaternion.Euler(90f, court ? 0f : 90f * ((UnityEngine.Mathf.RoundToInt(cx / 5f) + UnityEngine.Mathf.RoundToInt(cz / 5f)) & 1), 0f);
            gq.transform.localScale = new UnityEngine.Vector3(5f, 5f, 1f);
            var mr = gq.GetComponent<UnityEngine.MeshRenderer>(); mr.sharedMaterial = court ? gravelMat : planksMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    var slab = new UnityEngine.GameObject("Floor " + rooms[q.zone].name); slab.transform.SetParent(nav, false);
    slab.transform.localPosition = new UnityEngine.Vector3((q.x0 + q.x1) / 2f, -0.25f, (q.z0 + q.z1) / 2f);
    var bc = slab.AddComponent<UnityEngine.BoxCollider>(); bc.size = new UnityEngine.Vector3(q.x1 - q.x0, 0.5f, q.z1 - q.z0);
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
                // the doorway: two posts and a beam over them (the pack's own doorways are 2.5 m, too narrow for a crowd)
                foreach (var sd in new[] { -2.25f, 2.25f })
                {
                    var post = Put(SEB + "Wall_Pillar_01.prefab", V(mx, mz) + run * sd, yaw, new UnityEngine.Vector3(1.5f, wallH, 1.5f), full);
                    DarkenAll(post, woodTint, "Wood"); Ground(post, 0f);
                }
                var beam = Put(SEB + "Wall_Block_01.prefab", V(mx, mz), yaw, new UnityEngine.Vector3(2f, 0.42f, 1.4f), full);
                if (beam) { DarkenAll(beam, woodTint, "Wood"); Ground(beam, 3f * wallH - 0.63f); }
            }
            else
            {
                // two of the pack's 2.5 m walls to the piece: the outer walls plain with a window now and then, the
                // walls between rooms papered, and the ones on a court or the last room mostly screens to see through
                var seen = !outer && (rooms[ri].kind == "court" || (behind >= 0 && rooms[behind].kind == "court") || ri == last || behind == last);
                foreach (var sd in new[] { -1.25f, 1.25f })
                {
                    string kind;
                    if (outer) kind = wallRng.Next(5) == 0 ? "Wall_Window_0" + (1 + wallRng.Next(4)) : "Wall_02";
                    else if (seen) kind = wallRng.Next(3) == 0 ? "Wall_01" : "Wall_Window_0" + (5 + wallRng.Next(4));
                    else kind = wallRng.Next(4) == 0 ? "Wall_Window_0" + (5 + wallRng.Next(4)) : "Wall_01";
                    var w = Put(SEB + kind + ".prefab", V(mx, mz) + run * sd, yaw, new UnityEngine.Vector3(1f, wallH, 1f), full);
                    DarkenAll(w, stoneTint, "Wall"); Ground(w, 0f);
                }
            }
            var low = Group("LowRoot", piece);
            if (door < 0)
            {
                // what is left of it while it is cut: the pack's low wall, a metre high
                var foot = Put(SEB + "Wall_Block_01.prefab", V(mx, mz), yaw, new UnityEngine.Vector3(2f, 0.7f, 1f), low);
                DarkenAll(foot, stoneTint, "Wall"); Ground(foot, 0f);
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
    var pg = Put(SEB + "Wall_Pillar_01.prefab", j.at, 0f, new UnityEngine.Vector3(1.4f, wallH * 1.04f, 1.4f), full);
    DarkenAll(pg, woodTint, "Wood"); Ground(pg, 0f);
    var low = Group("LowRoot", piece);
    var foot = Put(SEB + "Wall_Pillar_01.prefab", j.at, 0f, new UnityEngine.Vector3(1.4f, 0.38f, 1.4f), low);
    DarkenAll(foot, woodTint, "Wood"); Ground(foot, 0f);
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
UnityEngine.GameObject Flames(UnityEngine.Vector3 local, float scale, UnityEngine.Transform parent) => Put(DF + "FX/FX_Fire_01.prefab", local, 0f, One(scale), parent, false);

// ---- the gates: two sliding screens in the doorway, sealed with a wall of fire ----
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
        var leaf = Put(SEB + "Sliding_Door_Single_01.prefab", UnityEngine.Vector3.zero, 0f, new UnityEngine.Vector3(1.06f, 1.3f, 1.4f), hinge, false);
        if (leaf)
        {
            leaf.transform.SetParent(hinge, false);
            var leafRoot = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(SEB + "Sliding_Door_Single_01.prefab").transform.localRotation;
            leaf.transform.localRotation = UnityEngine.Quaternion.Euler(0f, side > 0 ? 0f : 180f, 0f) * leafRoot;
            leaf.transform.localPosition = UnityEngine.Vector3.zero;
            leaf.transform.localScale = new UnityEngine.Vector3(1.06f, 1.3f, 1.4f);
        }
        leaves.Add(hinge);
        yaws.Add(side > 0 ? 100f : -100f);
    }
    gate.Leaves = leaves.ToArray();
    gate.OpenYaw = yaws.ToArray();
    var seal = new UnityEngine.GameObject("Seal"); seal.transform.SetParent(gateGo.transform, false);
    for (var k = -1; k <= 1; k++) Flames(root.transform.InverseTransformPoint(gateGo.transform.TransformPoint(new UnityEngine.Vector3(k * 1.1f, 0.1f, -0.6f))), 0.9f, seal.transform);
    var sl = new UnityEngine.GameObject("Seal Light"); sl.transform.SetParent(gateGo.transform, false); sl.transform.localPosition = new UnityEngine.Vector3(0f, 2f, -1.2f);
    var gl = sl.AddComponent<UnityEngine.Light>(); gl.type = UnityEngine.LightType.Point; gl.color = fireCol; gl.range = 9f; gl.intensity = 3f; gl.shadows = UnityEngine.LightShadows.None;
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
// a brazier with its fire and light
bool Fire(int i, float x, float z, bool big, bool force = false)
{
    var at = V(x, z);
    if (!force && !Free(i, at, 0.9f)) return false;
    Prop(SEP + "Brazier_0" + (big ? 2 : 1) + ".prefab", at, PR() * 360f, big ? 1.7f : 1.4f);
    Flames(V3(x, big ? 1.5f : 1.3f, z), big ? 1.0f : 0.7f, fxRoot);
    PointLight(V3(x, 2.4f, z), fireCol, big ? 13f : 10f, big ? 3.0f : 2.2f, lights);
    Block(at, new UnityEngine.Vector3(big ? 1.9f : 1.4f, 1.5f, big ? 1.9f : 1.4f), 0f);
    Take(at, big ? 1.4f : 1.1f);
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
// a torch on the wall with its light (the light is always on: the room's own)
void Torches(int i, int every = 2, bool lantern = false)
{
    var k = 0;
    foreach (var s in WallSlots(i))
    {
        if (k++ % every != 0) continue;
        // a paper lantern on the wall with its glow
        var t = Put(SEP + "Lantern_0" + Pick(1, 2, 3, 6) + ".prefab", s.at + s.n * 0.5f, s.yaw, One(1.8f), props);
        if (t) t.transform.position += UnityEngine.Vector3.up * (origin.y + 2.3f - BoundsOf(t).min.y);
        PointLight(s.at + s.n * 0.9f + UnityEngine.Vector3.up * 2.7f, warm, 8f, 1.5f, lights);
    }
}
string P(string name) => SEP + name + ".prefab";
string En(string name) => SEE + name + ".prefab";
// the pack's things are a person's size: a little larger here, so they read from the game's camera
const float S = 1.9f;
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
// a stone lantern with its glow
bool StoneLantern(int i, UnityEngine.Vector3 at, bool force = false)
{
    if (!force && !Free(i, at, 0.8f)) return false;
    Prop(P("Lantern_Stone_0" + Pick(1, 2, 3, 4)), at, PR() * 360f, 1.9f);
    PointLight(at + UnityEngine.Vector3.up * 2.1f, warm, 9f, 1.9f, lights);
    Block(at, new UnityEngine.Vector3(1.1f, 1.5f, 1.1f), 0f); Take(at, 0.9f);
    return true;
}
// a stair against the wall beside a door, with its rail: the way a pagoda's storey is come up by, or goes on by. For the
// eye only: the place is flat for walking, and the stair is blocked.
var stairs = 0;
void StairBy(int i, UnityEngine.Vector3 door, bool up)
{
    var inn = Into(door, i); var cross = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, inn);
    foreach (var sd in new[] { 1f, -1f })
    {
        var at = door + inn * 2.4f + cross * sd * 5.6f;
        if (RoomAt(at.x, at.z, 2.2f) != i || taken.Any(t => (t.at - at).magnitude < t.r + 2.2f)) continue;
        // it climbs along the wall, away from the door when it goes up and toward it when it is come up by
        var yaw = UnityEngine.Quaternion.LookRotation(cross * sd * (up ? 1f : -1f)).eulerAngles.y;
        var st = Prop(SEB + "Stairs_Wide_02.prefab", at, yaw, 1.7f);
        DarkenAll(st, woodTint, "Wood");
        var rail = Prop(SEB + "Railing_02.prefab", at + inn * 2.2f, UnityEngine.Quaternion.LookRotation(inn).eulerAngles.y, 1.7f);
        DarkenAll(rail, woodTint, "Wood");
        Block(at, new UnityEngine.Vector3(4.4f, 2.5f, 4.8f), yaw); Take(at, 3.2f);
        PointLight(at + UnityEngine.Vector3.up * 3.2f, up ? warm : mistCol, 8f, 1.3f, fxRoot);
        stairs++;
        return;
    }
}
var weapons = new[] { "Rack_01", "Armor_Stand_01", "Armor_Stand_02", "Target_01", "Katana_Stand_02", "Shield_01", "Bamboo_Stand_01" };
var stores = new[] { "Barrel_01", "Barrel_02", "Sake_Barrel_Stack_01", "StrawBag_Pile_01", "Chest_01", "Chest_02", "Cabinet_01", "Shelf_01", "Basket_01" };
var small = new[] { "Vase_01", "Vase_03", "Vase_05", "Pot_01", "Pot_02", "Bucket_01", "Basket_02", "Stool_01", "Pillow_01", "Pillow_03", "Plant_Pot_01", "Box_01" };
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
        case "gate":
        {
            // the gatehouse: lanterns, the guards' armor on its stands, what visitors leave at the door
            foreach (var sd in new[] { -1f, 1f })
            {
                var at = entry + side * sd * (across / 2f - 1.6f) - ahead * 1.2f;
                Stand(i, P("Lantern_Post_0" + Pick(1, 2)), at, yawIn, 1.5f, 0.9f, 1f, 1f, 1.2f);
                PointLight(at + UnityEngine.Vector3.up * 3.2f, warm, 10f, 2.2f, lights);
            }
            AlongWalls(i, 2, () => P(Pick("Armor_Stand_01", "Armor_Stand_02", "Umbrella_Closed_01", "Bench_03", "Rack_01")), S, 0.9f, 1.2f);
            Torches(i, 2, true);
            FlankExit(i);
            break;
        }
        case "court":
        {
            // the inner court: raked gravel, a cherry tree to one side of the way across, stone lanterns in the
            // corners, a basin, bamboo against the walls, and the tree's fallen blossom
            var treeAt = mid + side * (across * 0.24f) - ahead * (depth * 0.08f);
            var tree = Prop(En("Tree_Cherry_Blossom_0" + Pick(1, 2, 3)), treeAt, PR() * 360f, 0.95f);
            Block(treeAt, new UnityEngine.Vector3(1.6f, 3f, 1.6f), 0f); Take(treeAt, 2.2f);
            Flat(En("CherryBlossom_Pile_0" + Pick(1, 2, 3)), treeAt, PR() * 360f, 1.5f);
            for (var k = 0; k < 14; k++) Flat(En("CherryBlossom_Small_0" + (1 + propRng.Next(8))), treeAt + V((PR() - 0.5f) * 13f, (PR() - 0.5f) * 13f), PR() * 360f, 1.3f + PR());
            PointLight(treeAt + UnityEngine.Vector3.up * 4.5f, new UnityEngine.Color(1f, 0.78f, 0.86f), 13f, 1.8f, lights);
            var rockAt = mid - side * (across * 0.26f) + ahead * (depth * 0.16f);
            Flat(En("Rock_Circle_01"), rockAt, PR() * 360f, 0.55f, 0.02f);
            Prop(P("Rocks_01"), rockAt, PR() * 360f, 2.6f); Block(rockAt, new UnityEngine.Vector3(1.8f, 1.5f, 1.8f), 0f); Take(rockAt, 2.6f);
            for (var k = 0; k < 10; k++)
            {
                var at = Anywhere(i, 2.5f);
                Flat(En(propRng.Next(4) == 0 ? "Sand_Pattern_Circle_01" : "Sand_Pattern_0" + (1 + propRng.Next(6))), at, 90f * propRng.Next(4), 1.7f, 0.03f);
            }
            foreach (var (x, z) in new[] { (r.x0 + 2.6f, r.z0 + 2.6f), (r.x1 - 2.6f, r.z0 + 2.6f), (r.x0 + 2.6f, r.z1 - 2.6f), (r.x1 - 2.6f, r.z1 - 2.6f) }) StoneLantern(i, V(x, z));
            Stand(i, P("Water_Basin_0" + Pick(1, 2)), mid - side * (across / 2f - 2f) - ahead * (depth * 0.2f), yawIn + 90f, 1.9f, 1.1f, 1.4f, 1.4f, 1.4f);
            AlongWalls(i, 2, () => En(Pick("Bamboo_01", "Bamboo_02", "Bamboo_Wall_01", "Bamboo_03")), 0.75f, 1.2f, 1.2f, 1.1f, 1);
            Scatter(i, 5, () => En("Grass_Clump_0" + Pick(1, 2, 3)), 1.4f, 0.5f, 0f, 1.4f);
            for (var k = 0; k < 3; k++) Flat(En("Moss_0" + (1 + propRng.Next(5))), Anywhere(i, 3f), PR() * 360f, 0.8f, 0.01f);
            break;
        }
        case "hall":
        {
            // a training hall: weapon racks and armor along the walls, targets at the far end, mats down the middle,
            // a drum, screens
            AlongWalls(i, 2, () => Of(weapons), S, 1f, 1.3f);
            AlongWalls(i, 5, () => P("Folding_Screen_01"), 1.3f, 1.6f, 0f, 0.9f, 2);
            var rugs = UnityEngine.Mathf.Max(2, UnityEngine.Mathf.RoundToInt(depth / 7f));
            for (var k = 0; k < rugs; k++)
            {
                var at = mid + ahead * (-depth / 2f + (k + 0.5f) * depth / rugs) + side * ((k % 2 == 0 ? 1f : -1f) * across * 0.22f);
                Flat(P("Rug_0" + (1 + propRng.Next(8))), at, yawIn + 90f, 2.6f);
            }
            var drumAt = mid + ahead * (depth / 2f - 2.6f) + side * (across / 2f - 2.8f);
            if (Free(i, drumAt, 1.2f)) { Prop(P("Drum_Stand_01"), drumAt, yawIn, 2.2f); Prop(P("Drum_01"), drumAt, yawIn, 2.2f, 0.7f); Block(drumAt, new UnityEngine.Vector3(2.2f, 2f, 2.4f), 0f); Take(drumAt, 1.6f); }
            for (var k = -1; k <= 1; k++) Stand(i, P("Target_01"), mid + ahead * (depth / 2f - 1.6f) + side * (k * 3.2f), yawIn, S, 0.9f, 1.3f, 1.3f);
            Torches(i, 2, true);
            Corners(i, false);
            Scatter(i, UnityEngine.Mathf.RoundToInt(w * dz / 110f), () => Of(small), S, 0.5f, 0f, 1.2f);
            break;
        }
        case "armory":
        {
            // the armory: armor on its stands in rows down the room, racks and chests along the walls, powder and arrows
            AlongWalls(i, 2, () => P(Pick("Rack_01", "Cabinet_01", "Shelf_01", "Shelf_02", "Chest_01", "Chest_03", "Armor_Storage_01", "Shield_01")), S, 1f, 1.4f);
            for (var u = -1; u <= 1; u += 2)
                for (var t = -2; t <= 2; t++)
                {
                    var at = mid + side * (u * across * 0.25f) + ahead * (t * depth / 6.5f);
                    Stand(i, P("Armor_Stand_0" + Pick(1, 2)), at, yawIn + (u > 0 ? 90f : -90f), 1.8f, 0.8f, 1.1f, 1.1f, 1.4f);
                }
            Scatter(i, 5, () => P(Pick("Ammo_Crate_01", "Ammo_Crate_02", "Barrel_01", "Box_01", "Bamboo_Pile_01")), S, 0.8f, 1.1f, 1.4f);
            Torches(i, 2, true);
            Corners(i, false);
            FlankExit(i);
            break;
        }
        case "storey":
        {
            // a storey of the pagoda: the stair it is come up by and the stair that goes on, a shrine or a statue in
            // the middle of the far wall, candles, prayer papers on the walls, a screen or two
            if (i > 0) StairBy(i, doors[i - 1], false);
            if (i < doors.Length) StairBy(i, doors[i], true);
            var shrineAt = mid + side * (across / 2f - 2.2f) * (i % 2 == 0 ? 1f : -1f);
            var shrineYaw = UnityEngine.Quaternion.LookRotation(mid - shrineAt).eulerAngles.y;
            if (Free(i, shrineAt, 1.4f, 1.2f))
            {
                Prop(P("Plinth_01"), shrineAt, shrineYaw, 2.2f);
                Prop(P(Pick("Statue_01", "Statue_02", "Shrine_01")), shrineAt, shrineYaw, 2.0f, 1.7f);
                Block(shrineAt, new UnityEngine.Vector3(2.4f, 3f, 2.2f), shrineYaw); Take(shrineAt, 1.8f);
                foreach (var sd in new[] { -1f, 1f }) { var c = shrineAt + UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, (mid - shrineAt).normalized) * sd * 1.9f; Prop(P("Candle_0" + Pick(1, 2, 3, 4)), c, PR() * 360f, 2.2f); Take(c, 0.5f); }
                PointLight(shrineAt + (mid - shrineAt).normalized * 1.4f + UnityEngine.Vector3.up * 1.6f, mistCol, 9f, 1.8f, lights);
            }
            // prayer papers and letters hung on the walls
            var k2 = 0;
            foreach (var s in slots)
            {
                if (k2++ % 2 != 0) continue;
                var pp = Put(P(propRng.Next(2) == 0 ? "Prayer_Paper_0" + Pick(1, 2, 3, 4) : "Prayer_Letters_0" + (1 + propRng.Next(8))), s.at + s.n * 0.32f, s.yaw, One(1.25f), props);
                if (pp) pp.transform.position += UnityEngine.Vector3.up * (origin.y + 0.9f - BoundsOf(pp).min.y);
            }
            AlongWalls(i, 3, () => P(Pick("Folding_Screen_01", "Cabinet_01", "Vase_02", "Vase_04", "Incense_Burner_02", "Chest_02", "Shelf_03")), S, 1f, 1.2f, 1.2f, 1);
            Flat(P("Rug_0" + (1 + propRng.Next(8))), mid, yawIn, 3.4f);
            Torches(i, 3, true);
            Scatter(i, 3, () => Of(small), S, 0.5f, 0f, 1.2f);
            break;
        }
        case "master":
        case "top":
        {
            // a guardian's room: kept clear for the fight; what stands in it stands at the walls
            Corners(i, true);
            var seat = mid + ahead * (depth / 2f - 2.4f);
            if (r.kind == "master")
            {
                // the sensei's hall: his seat before a row of screens at the far wall, drums either side, banners
                Prop(P("Throne_01"), seat, yawIn, 1.9f); Block(seat, new UnityEngine.Vector3(4.2f, 3f, 2f), yawIn); Take(seat, 2.6f);
                foreach (var sd in new[] { -1f, 1f })
                {
                    Stand(i, P("Folding_Screen_01"), seat + side * sd * 6.2f + ahead * 0.6f, yawIn, 1.5f, 1.2f, 0f, 0f, 0f);
                    var dAt = seat + side * sd * 11f - ahead * 0.4f;
                    if (Free(i, dAt, 1.3f, 0f)) { Prop(P("Drum_Stand_01"), dAt, yawIn, 2.4f); Prop(P("Drum_01"), dAt, yawIn, 2.4f, 0.8f); Block(dAt, new UnityEngine.Vector3(2.4f, 2f, 2.6f), 0f); Take(dAt, 1.7f); }
                }
                Flat(P("Rug_0" + Pick(2, 4, 6)), mid, yawIn, 6.5f);
                foreach (var s in slots) if (UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(s.n, side)) > 0.5f && propRng.Next(2) == 0) Stand(i, Of(weapons), s.at + s.n * 1.2f, s.yaw, S, 1f, 1.3f, 1.3f, 0f);
            }
            else
            {
                // the fifth floor: a shrine at the far wall behind candles, prayer papers on every wall, green light
                Prop(P("Plinth_01"), seat, yawIn, 3f); Prop(P("Shrine_01"), seat, yawIn, 2.6f, 2.3f);
                Block(seat, new UnityEngine.Vector3(3.6f, 3f, 3f), yawIn); Take(seat, 2.6f);
                PointLight(seat - ahead * 2.2f + UnityEngine.Vector3.up * 2.2f, mistCol, 14f, 3.0f, lights);
                for (var k = -3; k <= 3; k++) { if (k == 0) continue; var c = seat + side * (k * 1.5f) - ahead * (1.6f + (k % 2 == 0 ? 0.5f : 0f)); Prop(P("Candle_0" + Pick(1, 2, 3, 4)), c, PR() * 360f, 2.4f); Take(c, 0.5f); }
                foreach (var s in slots)
                {
                    var pp = Put(P(propRng.Next(2) == 0 ? "Prayer_Paper_0" + Pick(1, 2, 3, 4) : "Prayer_Letters_0" + (1 + propRng.Next(8))), s.at + s.n * 0.32f, s.yaw, One(1.3f), props);
                    if (pp) pp.transform.position += UnityEngine.Vector3.up * (origin.y + 0.9f - BoundsOf(pp).min.y);
                }
                StairBy(i, doors[i - 1], false);
                Flat(P("Rug_0" + Pick(1, 3, 5)), mid, yawIn, 6.5f);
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
    if (bannerRng.Next(6) != 0) continue;
    var full = p.piece.Find("Full"); if (!full) continue;
    var b = Put(SEP + (bannerRng.Next(3) == 0 ? "Painting_0" + (1 + bannerRng.Next(8)) : "Banner_" + (1 + bannerRng.Next(10)).ToString("00")) + ".prefab", p.mid + p.inward * 0.36f, UnityEngine.Quaternion.LookRotation(p.inward).eulerAngles.y, One(1.5f), full, true);
    if (b) b.transform.position += UnityEngine.Vector3.up * (origin.y + 3.7f - BoundsOf(b).max.y);
}
log.AppendLine("stairs " + stairs);

// ---- what is under and round the rooms: the night ----
float minX = rects.Min(r => r.x0), maxX = rects.Max(r => r.x1), minZ = rects.Min(r => r.z0), maxZ = rects.Max(r => r.z1);
var voidPlane = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane);
voidPlane.name = "Void"; UnityEngine.Object.DestroyImmediate(voidPlane.GetComponent<UnityEngine.Collider>());
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(voidPlane, scene);
voidPlane.transform.SetParent(root.transform, false);
voidPlane.transform.localPosition = new UnityEngine.Vector3((minX + maxX) / 2f, -0.3f, (minZ + maxZ) / 2f);
voidPlane.transform.localScale = new UnityEngine.Vector3(60f, 1f, 60f);
var voidMat = OwnMat("Void", new UnityEngine.Color(0.018f, 0.022f, 0.040f), UnityEngine.Color.black, 0f, true);
voidPlane.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = voidMat;
voidPlane.GetComponent<UnityEngine.MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
    System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-keep-shots.txt"), shots.ToString());
}
var scenePath = folder + "/" + sceneName + ".unity";
TowerPlaceEdits.AfterBuild(scene, scenePath, log);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath);
UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(main);
log.AppendLine("saved " + scenePath);
} catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-keep-build.txt"), log.ToString());
return null;
