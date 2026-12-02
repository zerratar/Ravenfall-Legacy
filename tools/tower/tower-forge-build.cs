// The forge kit: builds a floor 5 (the forge in the volcano, v0.9.8) place of rooms from a table, on the citadel kit's
// method (tower-citadel-build.cs): a layout is a list of rooms in route order, doors are put where two rooms that follow
// each other share a wall, the dressing is by room kind. Two things are new here. A room may be made of several
// rectangles (its main one and more: a tunnel with side branches and dead ends, a hall with an alcove), with no wall
// between its own parts; and the look is the dwarven set of the Dungeon Realms pack (5 m floors and walls, pillars,
// forges, smelters, lava gutters, ore, runes), firelit: dark basalt, orange light, lava that glows by the pack's own
// emission, cool rune blue in the vault. The owner (2026-12-01): floors must not repeat the same layouts over and over.
//
// The layout's key in %TEMP%/tower-forge-layout.txt: Mines, Foundry or RuneVault.
// Scene: Assets/Scenes/Tower/Tower_<key>.unity at (0, 0, -6000) like every floor. Log: %TEMP%/tower-forge-build.txt.
// Run with MainWorld active and the editor not playing; then tower-audit.cs on the scene.
// The monster templates are one list near the end ("monster templates").
var tmp = System.IO.Path.GetTempPath();
var log = new System.Text.StringBuilder();
try {
var key = System.IO.File.ReadAllText(System.IO.Path.Combine(tmp, "tower-forge-layout.txt")).Trim();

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
var title = ""; var light = "forge"; var seed = 1;
if (key == "Mines")
{
    // long tunnels that turn and branch, dead ends with ore in them, opening into the ore hall and the motherlode
    title = "The Deep Mines"; light = "mine"; seed = 3;
    Room("The Lift", "lift", 2, -5f, -100f, 5f, -85f);
    Room("The Old Drift", "tunnel", 4, -5f, -85f, 5f, -60f,   5f, -70f, 25f, -60f,   -15f, -80f, -5f, -75f);
    Room("The Gallery", "gallery", 5, 25f, -75f, 45f, -50f,   45f, -65f, 55f, -60f);
    Room("The Long Stope", "tunnel", 5, 30f, -50f, 40f, -20f,   10f, -35f, 30f, -25f,   40f, -45f, 50f, -40f);
    Room("The Ore Hall", "orehall", 10, -25f, -50f, 10f, -15f);
    Room("The Motherlode", "arena", 0, -25f, -15f, 10f, 20f);
}
else if (key == "Foundry")
{
    // a hub and its spokes: the casting hall in the middle, the smelters west and east of it, the slag passage round
    // its south side, the great furnace north of it; the way goes round the hall before it goes in
    title = "The Foundry"; light = "forge"; seed = 5;
    Room("The Tipple", "tipple", 2, -40f, -85f, -25f, -70f);
    Room("The West Smelter", "smelter", 4, -45f, -70f, -20f, -40f);
    Room("The Slag Passage", "passage", 3, -20f, -80f, 20f, -65f);
    Room("The East Smelter", "smelter", 5, 20f, -80f, 45f, -45f);
    Room("The Casting Hall", "casting", 10, -20f, -65f, 20f, -30f,   20f, -45f, 30f, -35f);
    Room("The Great Furnace", "furnace", 0, -20f, -30f, 20f, 5f);
}
else if (key == "RuneVault")
{
    // a loop of halls round the vault's core: in from the south, round by the east, the north and the west, and only
    // then into the core in the middle (the core is seen through the halls' inner windows all the way)
    title = "The Rune Vault"; light = "rune"; seed = 7;
    Room("The Seal Door", "seal", 2, -5f, -85f, 5f, -70f);
    Room("The Hall of Names", "runehall", 6, -30f, -70f, 30f, -55f);
    Room("The Hall of Oaths", "runehall", 4, 15f, -55f, 30f, -25f);
    Room("The Hall of Echoes", "runehall", 6, -30f, -25f, 30f, -10f);
    Room("The Hoard", "hoard", 8, -30f, -55f, -15f, -25f);
    Room("The Vault of Runes", "vault", 0, -15f, -55f, 15f, -25f);
}
else { System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-forge-build.txt"), "unknown layout '" + key + "'"); return null; }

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
// The place's light. The citadel's lesson: a wall that faces away from the sun is lit by the equator's ambient alone, and
// came out black in play; so the ambient is kept high and the stone is tinted, not starved of light.
var fireCol = new UnityEngine.Color(1f, 0.55f, 0.22f);
var warm = new UnityEngine.Color(1f, 0.68f, 0.38f);
var runeBlue = new UnityEngine.Color(0.35f, 0.72f, 1f);
var stoneTint = new UnityEngine.Color(0.66f, 0.58f, 0.56f);
var floorTint = new UnityEngine.Color(0.72f, 0.64f, 0.60f);
if (light == "forge")
{
    // the foundry: its floor, its walls and everything on them were one orange-brown in play (the pack's stone is
    // brown, and the ambient and the sun were both orange on top of it). The stone's own light is near grey now,
    // the floor a cool dark slate and the walls a warmer, lighter stone, so the fires' orange is the fires'
    floor.SkyAmbient = new UnityEngine.Color(0.50f, 0.47f, 0.52f); floor.EquatorAmbient = new UnityEngine.Color(0.41f, 0.37f, 0.39f); floor.GroundAmbient = new UnityEngine.Color(0.11f, 0.07f, 0.06f);
    floor.FogColor = new UnityEngine.Color(0.10f, 0.05f, 0.035f); floor.FogDensity = 0.008f;
    floor.SunColor = new UnityEngine.Color(1f, 0.78f, 0.60f); floor.SunIntensity = 0.9f; floor.SunAngles = new UnityEngine.Vector3(64f, 25f, 0f);
    stoneTint = new UnityEngine.Color(0.74f, 0.66f, 0.66f); floorTint = new UnityEngine.Color(0.55f, 0.59f, 0.69f);
}
else if (light == "mine")
{
    // deep rock: cooler and dimmer, the lanterns and the ore's glow do the work
    floor.SkyAmbient = new UnityEngine.Color(0.50f, 0.47f, 0.52f); floor.EquatorAmbient = new UnityEngine.Color(0.43f, 0.39f, 0.40f); floor.GroundAmbient = new UnityEngine.Color(0.09f, 0.07f, 0.07f);
    floor.FogColor = new UnityEngine.Color(0.055f, 0.045f, 0.05f); floor.FogDensity = 0.009f;
    floor.SunColor = new UnityEngine.Color(0.86f, 0.74f, 0.62f); floor.SunIntensity = 0.75f; floor.SunAngles = new UnityEngine.Vector3(70f, -20f, 0f);
    stoneTint = new UnityEngine.Color(0.60f, 0.57f, 0.58f); floorTint = new UnityEngine.Color(0.64f, 0.60f, 0.60f);
}
else if (light == "rune")
{
    // the vault: cold stone under rune light
    floor.SkyAmbient = new UnityEngine.Color(0.46f, 0.52f, 0.72f); floor.EquatorAmbient = new UnityEngine.Color(0.38f, 0.42f, 0.56f); floor.GroundAmbient = new UnityEngine.Color(0.06f, 0.07f, 0.11f);
    floor.FogColor = new UnityEngine.Color(0.035f, 0.05f, 0.09f); floor.FogDensity = 0.008f;
    floor.SunColor = new UnityEngine.Color(0.66f, 0.80f, 1f); floor.SunIntensity = 0.9f; floor.SunAngles = new UnityEngine.Vector3(60f, 140f, 0f);
    stoneTint = new UnityEngine.Color(0.60f, 0.64f, 0.74f); floorTint = new UnityEngine.Color(0.64f, 0.68f, 0.78f);
}

var rockTint = new UnityEngine.Color(stoneTint.r * 0.80f, stoneTint.g * 0.80f, stoneTint.b * 0.80f);
var DR = "Assets/PolygonDungeonRealms/Prefabs/";
var DRE = DR + "Environments/SM_Env_";
var DRP = DR + "Props/SM_Prop_";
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
// runes: cool blue in the vault, ember orange elsewhere
var runeMat = light == "rune" ? OwnMat("RuneGlow", new UnityEngine.Color(0.18f, 0.45f, 0.85f), new UnityEngine.Color(0.9f, 2.6f, 6.0f))
    : OwnMat("RuneGlow", new UnityEngine.Color(0.85f, 0.38f, 0.10f), new UnityEngine.Color(5.5f, 1.9f, 0.4f));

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

// ---- floors: the dwarven 5 m slabs, tinted by place ----
var tileRng = new System.Random(41 + seed);
var tiled = new System.Collections.Generic.HashSet<string>();
foreach (var q in rects)
{
    for (var x = q.x0; x < q.x1 - 0.1f; x += 5)
        for (var z = q.z0; z < q.z1 - 0.1f; z += 5)
        {
            var cx = x + 2.5f; var cz = z + 2.5f;
            if (!tiled.Add(Key(cx, cz))) continue;
            var tg = Put(DRE + "Dwarf_Floor_" + (1 + tileRng.Next(12)).ToString("00") + ".prefab", V(cx, cz), 90f * tileRng.Next(4), One(1f), geo);
            DarkenAll(tg, floorTint, "Floor");
            if (tg) { var tb = BoundsOf(tg); tg.transform.position += UnityEngine.Vector3.up * (origin.y + 0.02f - tb.max.y); }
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
var plainWalls = new[] { "Dwarf_Wall_01", "Dwarf_Wall_02", "Dwarf_Wall_03", "Dwarf_Wall_04", "Dwarf_Wall_05", "Dwarf_Wall_06" };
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
            string kind;
            if (door >= 0) kind = "Dwarf_Wall_Archway_01";
            // the vault's core is seen from the halls round it
            else if (key == "RuneVault" && !outer && (ri == last || behind == last) && wallRng.Next(2) == 0) kind = "Dwarf_Wall_Window_0" + (1 + wallRng.Next(2));
            else kind = plainWalls[wallRng.Next(plainWalls.Length)];
            var w = Put(DRE + kind + ".prefab", V(mx, mz), yaw, One(1f), full);
            DarkenAll(w, stoneTint, "Wall");
            Ground(w, 0f);
            var low = Group("LowRoot", piece);
            if (door < 0)
            {
                // what is left of it while it is cut: the same wall, a metre high
                var foot = Put(DRE + plainWalls[0] + ".prefab", V(mx, mz), yaw, new UnityEngine.Vector3(1f, 0.2f, 1f), low);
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
    var pk = "Dwarf_Pillar_0" + (1 + wallRng.Next(4));
    var pg = Put(DRE + pk + ".prefab", j.at, 0f, One(1.02f), full);
    DarkenAll(pg, stoneTint, "Wall"); Ground(pg, 0f);
    var low = Group("LowRoot", piece);
    var foot = Put(DRE + pk + ".prefab", j.at, 0f, new UnityEngine.Vector3(1.02f, 0.22f, 1.02f), low);
    DarkenAll(foot, stoneTint, "Wall"); Ground(foot, 0f);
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

// ---- the gates: two leaves in the arch, sealed with a wall of fire ----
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
        hinge.localPosition = new UnityEngine.Vector3(side * 1.4f, 0f, 0f);
        var leaf = Put(DF + "Buildings/SM_Bld_Door_Large_01.prefab", UnityEngine.Vector3.zero, 0f, new UnityEngine.Vector3(0.74f, 0.70f, 1f), hinge, false);
        if (leaf)
        {
            leaf.transform.SetParent(hinge, false);
            var leafRoot = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(DF + "Buildings/SM_Bld_Door_Large_01.prefab").transform.localRotation;
            leaf.transform.localRotation = UnityEngine.Quaternion.Euler(0f, side > 0 ? 0f : 180f, 0f) * leafRoot;
            leaf.transform.localPosition = UnityEngine.Vector3.zero;
            leaf.transform.localScale = new UnityEngine.Vector3(0.74f, 0.70f, 1f);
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
    // loose rock, ore, rubble and statues in the walls' own stone (the pack's are near white, and glow in a dark room)
    if (path.Contains("Rock_") || path.Contains("Rubble") || path.Contains("Ore_Pile") || path.Contains("Tiles_Loose") || path.Contains("Statue") || path.Contains("Pillar_Base") || path.Contains("Obelisk_0")) DarkenAll(go, rockTint, "Rock");
    return go;
}
// a brazier with its fire and light
bool Fire(int i, float x, float z, bool big, bool force = false)
{
    var at = V(x, z);
    if (!force && !Free(i, at, 0.9f)) return false;
    Prop(DRP + "Dwarf_Brazier_01.prefab", at, PR() * 360f, big ? 0.85f : 0.6f);
    Flames(V3(x, big ? 1.25f : 0.9f, z), big ? 1.2f : 0.8f, fxRoot);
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
        var t = Put(DF + "Props/SM_Prop_Torch_0" + Pick(1, 2, 3) + ".prefab", s.at + s.n * 0.45f, s.yaw, One(1.3f), props);
        if (t) t.transform.position += UnityEngine.Vector3.up * 2.4f;
        PointLight(s.at + s.n * 0.9f + UnityEngine.Vector3.up * 2.8f, lantern ? warm : fireCol, 8f, lantern ? 1.4f : 1.6f, lights);
    }
}
// a rune on the wall, glowing (the pack's letters and symbols, in the place's rune colour)
var runeCount = 0;
void Rune(UnityEngine.Vector3 at, UnityEngine.Vector3 n, float height, float size)
{
    var name = propRng.Next(4) == 0 ? "SM_Rune_Letter_0" + (1 + propRng.Next(9)) : "SM_Rune_Symbol_" + (1 + propRng.Next(79)).ToString("00");
    var go = Put(DR + "Runes/" + name + ".prefab", at + n * 0.42f, UnityEngine.Quaternion.LookRotation(n).eulerAngles.y, One(size), props);
    if (!go) return;
    go.transform.position += UnityEngine.Vector3.up * (origin.y + height - BoundsOf(go).center.y);
    foreach (var r in go.GetComponentsInChildren<UnityEngine.MeshRenderer>()) { var ms = r.sharedMaterials; for (var k = 0; k < ms.Length; k++) ms[k] = runeMat; r.sharedMaterials = ms; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
    runeCount++;
}
void Runes(int i, int every, float size = 2.6f)
{
    var k = 0;
    foreach (var s in WallSlots(i))
    {
        if (k++ % every != 0) continue;
        Rune(s.at, s.n, 2.7f, size);
        if (k % (every * 3) == 1) PointLight(s.at + s.n * 1.2f + UnityEngine.Vector3.up * 2.7f, light == "rune" ? runeBlue : fireCol, 7f, 1.3f, fxRoot);
    }
}
// dwarven statues on bases along the walls
void Statues(int i, int every = 2)
{
    var k = 0;
    foreach (var s in WallSlots(i))
    {
        if (k++ % every != 0) continue;
        var at = s.at + s.n * 1.6f;
        if (!Free(i, at, 0.9f, 1.6f)) continue;
        Prop(DRE + "Dwarf_Pillar_Base_0" + Pick(1, 2) + ".prefab", at, s.yaw, 0.6f);
        Prop(DRE + "Statue_0" + Pick(1, 2, 5, 6) + ".prefab", at, s.yaw, 1.5f, 0.3f);
        Block(at, new UnityEngine.Vector3(1.8f, 2f, 1.8f), 0f); Take(at, 1.2f);
    }
}
// a lava gutter along a wall slot: the pack's gutter, glowing by its own emission, a dim light over every third
var gutters = 0;
void Gutter(int i, (UnityEngine.Vector3 at, UnityEngine.Vector3 n, float yaw) s)
{
    var at = s.at + s.n * 0.95f;
    if (taken.Any(t => (t.at - at).magnitude < t.r + 0.4f)) return;
    var g = Put(DRE + "Dwarf_Forge_Gutter_Straight_0" + Pick(1, 2) + ".prefab", at, s.yaw + 90f, One(1f), props);
    Ground(g, 0f);
    Block(at, new UnityEngine.Vector3(5f, 0.6f, 0.9f), s.yaw); Take(at, 0.8f);
    if (gutters++ % 3 == 0) PointLight(at + s.n * 0.4f + UnityEngine.Vector3.up * 0.9f, fireCol, 6f, 1.6f, fxRoot);
}
var rocks = new[] { "Rock_Medium_01", "Rock_Medium_02", "Rock_Medium_04", "Rock_Medium_05", "Rock_Medium_06", "Rubble_Rocks_01", "Rubble_Rocks_02", "Rubble_Slab_03", "Rubble_Slab_04", "Tiles_Loose_01", "Tiles_Loose_04" };
var crystals = new[] { "Crystal_Rock_A_01", "Crystal_Rock_B_02", "Crystal_Rock_C_01", "Crystal_Rock_D_03", "Crystal_Rock_E_01", "Crystal_Rock_F_02", "Crystal_Rock_G_01" };
var stores = new[] { "Barrel_01", "Barrel_02", "Crate_01", "Barrel_Small_01", "Dwarf_Weapon_Barrel_01", "Crate_01" };
string E(string[] of) => DRE + of[propRng.Next(of.Length)] + ".prefab";
string Pp(string[] of) => DRP + of[propRng.Next(of.Length)] + ".prefab";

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
    var back = mid + ahead * (depth / 2f - 2.4f);                       // by the far wall
    var yawIn = UnityEngine.Quaternion.LookRotation(-ahead).eulerAngles.y; // facing the players as they come in
    // the dead ends of a room of several parts: the middle of each further part's far end
    var deadEnds = extras[i].Where(e => !doors.Any(d => d.x > e.x0 - 0.1f && d.x < e.x1 + 0.1f && d.z > e.z0 - 0.1f && d.z < e.z1 + 0.1f)).ToList();

    switch (r.kind)
    {
        case "lift":
        {
            // where the cage comes down: the capstan, carts on their rail, crates of what goes up
            Stand(i, DRP + "Dwarf_Capstar_01.prefab", mid + side * (across / 2f - 3f) - ahead * 1f, 20f, 0.8f, 2f, 3f, 3f);
            Stand(i, DRP + "Dwarf_Cart_03.prefab", mid - side * (across / 2f - 1.8f) + ahead * 2f, yawIn, 1.2f, 1.2f, 1.4f, 2.6f, 1.4f);
            foreach (var s in slots) if (propRng.Next(2) == 0) Stand(i, DRP + Pick("Crate_Stack_01", "Barrel_Stack_01", "Crate_01", "Barrel_01") + ".prefab", s.at + s.n * 1.3f, s.yaw, 1f, 1.2f, 1.8f, 1.6f, 1.5f);
            Torches(i, 2, true);
            FlankExit(i);
            break;
        }
        case "tunnel":
        {
            // a tunnel: lanterns, what the miners left along the walls, ore and crystal in the dead ends
            foreach (var e in deadEnds)
            {
                var c = V((e.x0 + e.x1) / 2f, (e.z0 + e.z1) / 2f);
                // its far end: the end furthest from the room's main part
                var far = V(UnityEngine.Mathf.Abs(e.x0 - mid.x) > UnityEngine.Mathf.Abs(e.x1 - mid.x) ? e.x0 + 2.4f : e.x1 - 2.4f, c.z);
                if (e.x1 - e.x0 < e.z1 - e.z0) far = V(c.x, UnityEngine.Mathf.Abs(e.z0 - mid.z) > UnityEngine.Mathf.Abs(e.z1 - mid.z) ? e.z0 + 2.4f : e.z1 - 2.4f);
                Prop(DRE + "Ore_Pile_0" + Pick(1, 2) + ".prefab", far, PR() * 360f, 0.75f);
                Block(far, new UnityEngine.Vector3(3.6f, 1f, 3.6f), 0f); Take(far, 2.6f);
                for (var k = 0; k < 4; k++) Prop(Pp(crystals), far + V((PR() - 0.5f) * 3.4f, (PR() - 0.5f) * 3.4f), PR() * 360f, 1.6f + PR() * 0.8f, 0.25f);
                PointLight(far + UnityEngine.Vector3.up * 1.6f, fireCol, 9f, 2.2f, lights);
            }
            foreach (var s in slots)
            {
                var roll = propRng.Next(6);
                if (roll == 0) Stand(i, Pp(stores), s.at + s.n * 1.1f, PR() * 360f, 1.1f, 0.7f, 0.9f, 0.9f, 1.3f);
                else if (roll == 1) Stand(i, E(new[] { "Rock_Medium_06", "Rock_Medium_07", "Rubble_Slab_02" }), s.at + s.n * 1.2f, PR() * 360f, 1f, 1f, 1.4f, 1.4f, 1.3f);
                else if (roll == 2) Stand(i, Pp(crystals), s.at + s.n * 0.9f, PR() * 360f, 2f, 0.6f, 0f, 0f, 1.2f);
                else if (roll == 3) Stand(i, DRP + "Dwarf_Cart_03.prefab", s.at + s.n * 1.3f, s.yaw + 90f, 1.2f, 1.2f, 1.4f, 2.6f, 1.4f);
            }
            Scatter(i, 5, () => E(rocks), 1.1f, 0.5f, 0f, 1.2f);
            Torches(i, 3, true);
            break;
        }
        case "gallery":
        {
            // a pillared gallery where the shifts ate: tables and stools, racks of picks, barrels
            foreach (var sd in new[] { -1f, 1f })
                for (var t = 5f; t < depth - 4f; t += 7.5f)
                {
                    var at = entry + ahead * t + side * sd * (across / 4f + 0.5f);
                    if (!Free(i, at, 1f, 1.8f)) continue;
                    DarkenAll(Prop(DRE + "Dwarf_Pillar_05.prefab", at, 0f, 1f), stoneTint, "Wall");
                    Block(at, new UnityEngine.Vector3(1.6f, 3f, 1.6f), 0f); Take(at, 1.3f);
                }
            foreach (var sd in new[] { -1f, 1f })
            {
                var table = mid + side * sd * (across / 2f - 3.2f) + ahead * sd * 3f;
                if (Stand(i, DRP + "Dwarf_Table_03.prefab", table, yawIn + 90f, 1.2f, 1.9f, 1.8f, 4f))
                {
                    for (var c = 0; c < 4; c++) Prop(DRP + "Dwarf_Chair_Stool_01.prefab", table + side * (c < 2 ? -1.3f : 1.3f) + ahead * (c % 2 == 0 ? -1f : 1f), PR() * 360f, 1.2f);
                    PointLight(table + UnityEngine.Vector3.up * 2.2f, warm, 7f, 1.3f, fxRoot);
                }
            }
            foreach (var s in slots) if (propRng.Next(3) == 0) Stand(i, DRP + Pick("Barrel_Shelf_Large_01", "Dwarf_Weapon_Barrel_02", "Barrel_Stack_01", "Crate_Stack_01") + ".prefab", s.at + s.n * 0.9f, s.yaw, 1f, 1f, 2.2f, 1f, 1.5f);
            foreach (var e in deadEnds) { var c = V((e.x0 + e.x1) / 2f, (e.z0 + e.z1) / 2f); Prop(DRP + "Dwarf_TreasureChest_01.prefab", c, yawIn, 0.8f); Block(c, new UnityEngine.Vector3(3f, 1f, 1.6f), yawIn); Take(c, 1.8f); PointLight(c + UnityEngine.Vector3.up * 1.6f, warm, 7f, 1.6f, fxRoot); }
            Torches(i, 2, true);
            Corners(i, false);
            break;
        }
        case "orehall":
        {
            // the hall the tunnels were dug for: heaps of ore, crystal growing out of the walls, the crane over it
            foreach (var (u, t) in new[] { (-0.28f, -0.22f), (0.28f, -0.25f), (-0.26f, 0.24f), (0.25f, 0.22f) })
            {
                var at = mid + side * (across * u) + ahead * (depth * t);
                if (!Free(i, at, 2.8f, 2.4f)) continue;
                Prop(DRE + "Ore_Pile_0" + Pick(1, 2) + ".prefab", at, PR() * 360f, 0.9f);
                Block(at, new UnityEngine.Vector3(4f, 1f, 4f), 0f); Take(at, 3f);
                for (var k = 0; k < 3; k++) Prop(Pp(crystals), at + V((PR() - 0.5f) * 3.6f, (PR() - 0.5f) * 3.6f), PR() * 360f, 1.6f + PR(), 0.3f);
            }
            var kc = 0;
            foreach (var s in slots)
            {
                if (kc++ % 3 != 1) continue;
                var at = s.at + s.n * 1.8f;
                if (!Free(i, at, 1.8f, 1.8f)) continue;
                Prop(DRE + "Crystals_Cluster_Large_0" + Pick(2, 3, 4) + ".prefab", at, PR() * 360f, 0.55f);
                Block(at, new UnityEngine.Vector3(2.2f, 2f, 2.2f), 0f); Take(at, 1.9f);
                PointLight(at + UnityEngine.Vector3.up * 1.8f, fireCol, 9f, 2.0f, fxRoot);
            }
            Stand(i, DRP + "Dwarf_Cart_03.prefab", mid + side * 3.5f, 35f, 1.2f, 1.3f, 1.4f, 2.6f, 2f);
            Scatter(i, 5, () => E(new[] { "Rock_Medium_06", "Rock_Medium_07", "Rock_Round_05" }), 0.8f, 1.6f, 1.8f, 2f);
            Scatter(i, 8, () => E(rocks), 1.2f, 0.5f);
            Corners(i, true);
            Torches(i, 3, true);
            break;
        }
        case "arena":
        case "furnace":
        case "vault":
        {
            // a guardian's room: kept clear for the fight; what stands in it stands at the walls
            Corners(i, true);
            if (r.kind == "furnace")
            {
                // the great furnace: two forges at the far wall with their mouths to the room, lava gutters down the sides
                foreach (var sd in new[] { -1f, 1f })
                {
                    var at = mid + ahead * (depth / 2f - 2.6f) + side * sd * (across / 4f);
                    Prop(DRE + "Dwarf_Forge_01.prefab", at, yawIn, 1f);
                    Block(at, new UnityEngine.Vector3(4.4f, 3f, 4f), yawIn); Take(at, 3f);
                    PointLight(at - ahead * 2.6f + UnityEngine.Vector3.up * 1.6f, fireCol, 14f, 3.4f, lights);
                }
                foreach (var s in slots) if (UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(s.n, side)) > 0.5f) Gutter(i, s);
            }
            else if (r.kind == "vault")
            {
                // the vault's core: glowing obelisks toward its corners, runes on every wall, a throne nobody has sat on in an age
                foreach (var (u, t) in new[] { (-0.3f, -0.3f), (0.3f, -0.3f), (-0.3f, 0.3f), (0.3f, 0.3f) })
                {
                    var at = mid + side * (across * u) + ahead * (depth * t);
                    Prop(DRE + "Obelisk_Glow_03.prefab", at, PR() * 360f, 0.6f);
                    Block(at, new UnityEngine.Vector3(1.8f, 3f, 1.8f), 0f); Take(at, 1.6f);
                    PointLight(at + UnityEngine.Vector3.up * 3f, runeBlue, 12f, 2.6f, lights);
                }
                var seat = mid + ahead * (depth / 2f - 2.6f);
                Prop(DRP + "Dwarf_Throne_01.prefab", seat, yawIn, 0.9f); Block(seat, new UnityEngine.Vector3(3.2f, 3f, 2f), yawIn); Take(seat, 2.4f);
                var ring = Put(DRE + "Dwarf_Floor_Round_01.prefab", mid, 0f, One(1.6f), props);
                if (ring) { DarkenAll(ring, floorTint, "Floor"); ring.transform.position += UnityEngine.Vector3.up * (origin.y + 0.06f - BoundsOf(ring).max.y); }
                Runes(i, 1, 3f);
            }
            else
            {
                // the motherlode: crystal the size of trees at the walls
                foreach (var s in slots) if (propRng.Next(3) == 0)
                {
                    var at = s.at + s.n * 2f;
                    if (!Free(i, at, 1.9f, 0f)) continue;
                    Prop(DRE + "Crystals_Cluster_Large_0" + Pick(1, 2, 3) + ".prefab", at, PR() * 360f, 0.6f);
                    Block(at, new UnityEngine.Vector3(2.4f, 2f, 2.4f), 0f); Take(at, 2f);
                    PointLight(at + UnityEngine.Vector3.up * 2f, fireCol, 10f, 2.2f, fxRoot);
                }
                foreach (var s in slots) if (propRng.Next(3) == 0) Stand(i, E(rocks), s.at + s.n * (1.4f + PR()), PR() * 360f, 1.3f, 0.8f, 0f, 0f, 0f);
            }
            break;
        }
        case "tipple":
        {
            // where the ore comes in: carts, stacks of crates and barrels, a table for the tally
            foreach (var s in slots) if (propRng.Next(2) == 0) Stand(i, DRP + Pick("Crate_Stack_01", "Barrel_Stack_01", "Barrel_Shelf_Large_01", "Crate_01") + ".prefab", s.at + s.n * 1.2f, s.yaw, 1f, 1.2f, 2f, 1.6f, 1.5f);
            Stand(i, DRP + "Dwarf_Cart_03.prefab", mid + side * (across / 4f), 20f, 1.2f, 1.3f, 1.4f, 2.6f, 1.8f);
            Stand(i, DRP + "Dwarf_Table_02.prefab", mid - side * (across / 2f - 2.4f) - ahead * 2f, yawIn + 90f, 1.2f, 1.3f, 1.8f, 2.6f);
            Scatter(i, 3, () => E(rocks), 1.1f, 0.5f);
            Torches(i, 2);
            FlankExit(i);
            break;
        }
        case "smelter":
        {
            // a smelter: the forge at the far wall, the smelter and its mould on the floor, anvils, the lava running in gutters
            var forge = mid + ahead * (depth / 2f - 2.6f);
            Prop(DRE + "Dwarf_Forge_01.prefab", forge, yawIn, 1f);
            Block(forge, new UnityEngine.Vector3(4.4f, 3f, 4f), yawIn); Take(forge, 3f);
            PointLight(forge - ahead * 2.6f + UnityEngine.Vector3.up * 1.6f, fireCol, 14f, 3.4f, lights);
            var sm = mid - side * (across / 4f) + ahead * 1f;
            if (Free(i, sm, 3.4f, 2.2f)) { Prop(DRE + "Dwarf_Forge_Smelter_02.prefab", sm, yawIn + 90f, 1f); Block(sm, new UnityEngine.Vector3(5.6f, 2.4f, 7f), yawIn + 90f); Take(sm, 3.8f); PointLight(sm + UnityEngine.Vector3.up * 2.4f, fireCol, 11f, 2.6f, lights); }
            var mould = mid + side * (across / 4f) - ahead * 1f;
            if (Free(i, mould, 3f, 2.2f)) { Prop(DRP + "Dwarf_Smelter_Mould_01.prefab", mould, yawIn, 0.8f); Block(mould, new UnityEngine.Vector3(3.2f, 0.6f, 6.4f), yawIn); Take(mould, 3.3f); PointLight(mould + UnityEngine.Vector3.up * 1.2f, fireCol, 8f, 2.0f, fxRoot); }
            for (var a = 0; a < 3; a++)
            {
                var at = Anywhere(i, 3f);
                if (!Free(i, at, 1.2f, 1.8f)) continue;
                Prop(DRP + "Anvil_01.prefab", at, PR() * 360f, 1.3f); Block(at, new UnityEngine.Vector3(1.6f, 1.2f, 1f), 0f); Take(at, 1.3f);
            }
            var kg = 0;
            foreach (var s in slots) { if (UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(s.n, side)) > 0.5f && kg++ % 2 == 0) Gutter(i, s); else if (propRng.Next(3) == 0) Stand(i, Pp(stores), s.at + s.n * 1.1f, PR() * 360f, 1.1f, 0.7f, 0.9f, 0.9f, 1.3f); }
            Scatter(i, 3, () => DRP + "Dwarf_Cog_Pile_0" + (1 + propRng.Next(5)) + ".prefab", 1.1f, 0.7f);
            Corners(i, false);
            Torches(i, 3);
            break;
        }
        case "passage":
        {
            // the slag passage: lava running in gutters down both walls
            foreach (var s in slots) Gutter(i, s);
            Scatter(i, 3, () => E(rocks), 1.1f, 0.5f);
            Scatter(i, 2, () => DRP + "Dwarf_Cog_Pile_0" + (1 + propRng.Next(5)) + ".prefab", 1.1f, 0.7f);
            Torches(i, 3);
            FlankExit(i);
            break;
        }
        case "casting":
        {
            // the casting hall, the foundry's hub: rows of pillars, moulds down the middle of each side, machines at the walls
            foreach (var sd in new[] { -1f, 1f })
                for (var t = 6f; t < depth - 4f; t += 8f)
                {
                    var at = entry + ahead * t + side * sd * (across / 2f - 6f);
                    if (!Free(i, at, 1f, 1.8f)) continue;
                    DarkenAll(Prop(DRE + "Dwarf_Pillar_06.prefab", at, 0f, 1f), stoneTint, "Wall");
                    Block(at, new UnityEngine.Vector3(1.9f, 3f, 1.9f), 0f); Take(at, 1.4f);
                }
            foreach (var (u, t) in new[] { (-0.22f, -0.18f), (0.22f, 0.02f), (-0.22f, 0.22f) })
            {
                var at = mid + side * (across * u) + ahead * (depth * t);
                if (!Free(i, at, 3f, 2.4f)) continue;
                Prop(DRP + "Dwarf_Smelter_Mould_01.prefab", at, yawIn + 90f, 0.8f); Block(at, new UnityEngine.Vector3(6.4f, 0.6f, 3.2f), yawIn); Take(at, 3.4f);
                PointLight(at + UnityEngine.Vector3.up * 1.2f, fireCol, 8f, 2.0f, fxRoot);
            }
            var big = mid + side * (across * 0.22f) - ahead * (depth * 0.24f);
            if (Free(i, big, 3.6f, 2.4f)) { Prop(DRE + "Dwarf_Forge_Smelter_02.prefab", big, yawIn, 1f); Block(big, new UnityEngine.Vector3(5.6f, 2.4f, 7f), yawIn); Take(big, 3.8f); PointLight(big + UnityEngine.Vector3.up * 2.4f, fireCol, 11f, 2.6f, lights); }
            foreach (var s in slots)
            {
                var roll = propRng.Next(5);
                if (roll == 0) Stand(i, DRP + "Dwarf_Cog_Box_02.prefab", s.at + s.n * 1.9f, s.yaw, 0.7f, 1.6f, 2.2f, 2.2f, 1.8f, 1.5f);
                else if (roll == 1) Stand(i, DRP + "Anvil_01.prefab", s.at + s.n * 1.6f, s.yaw + 90f, 1.3f, 1f, 1.6f, 1f, 1.6f);
                else if (roll == 2) Stand(i, Pp(stores), s.at + s.n * 1.1f, PR() * 360f, 1.1f, 0.7f, 0.9f, 0.9f, 1.3f);
            }
            foreach (var e in deadEnds) { var c = V((e.x0 + e.x1) / 2f, (e.z0 + e.z1) / 2f); Prop(DRP + "Dwarf_Table_03.prefab", c, 0f, 1.2f); Block(c, new UnityEngine.Vector3(4f, 1f, 1.8f), 0f); Take(c, 2f); }
            Scatter(i, 4, () => DRP + "Dwarf_Cog_Pile_0" + (1 + propRng.Next(5)) + ".prefab", 1.1f, 0.7f);
            Corners(i, true);
            Torches(i, 3);
            break;
        }
        case "seal":
        {
            // the vault's door: obelisks either side of the way in, the first runes
            FlankExit(i);
            Statues(i, 2);
            Runes(i, 2);
            break;
        }
        case "runehall":
        {
            // a hall of the vault: the old kings in stone along its walls, runes between them, an obelisk now and then
            Statues(i, 3);
            Runes(i, 2);
            foreach (var s in slots) if (propRng.Next(6) == 0) { var at = s.at + s.n * 1.8f; if (Stand(i, DRE + "Dwarf_Obelisk_0" + Pick(1, 2) + ".prefab", at, PR() * 360f, 0.7f, 1.3f, 2f, 2f, 1.8f)) PointLight(at + UnityEngine.Vector3.up * 2.4f, runeBlue, 8f, 1.6f, fxRoot); }
            Scatter(i, 3, () => E(new[] { "Statue_Broken_01", "Statue_Broken_03", "Statue_Broken_06", "Rubble_Slab_02", "Tiles_Loose_02" }), 1.2f, 0.8f, 0f, 1.4f);
            Scatter(i, 3, () => E(rocks), 1f, 0.5f);
            Torches(i, 4, true);
            break;
        }
        case "hoard":
        {
            // the hoard: gold in heaps, chests, racks of arms nobody came back for
            foreach (var (u, t) in new[] { (-0.2f, -0.28f), (0.2f, -0.05f), (-0.2f, 0.25f) })
            {
                var at = mid + side * (across * u) + ahead * (depth * t);
                if (!Free(i, at, 2.4f, 2f)) continue;
                Prop(DRP + "Gold_Pile_01.prefab", at, PR() * 360f, 0.8f); Block(at, new UnityEngine.Vector3(3f, 0.8f, 3f), 0f); Take(at, 2.6f);
                PointLight(at + UnityEngine.Vector3.up * 1.4f, warm, 8f, 1.8f, fxRoot);
            }
            foreach (var s in slots)
            {
                var roll = propRng.Next(4);
                if (roll == 0) Stand(i, DRP + "Dwarf_TreasureChest_01.prefab", s.at + s.n * 1.3f, s.yaw, 0.7f, 1.3f, 2.8f, 1.5f, 1.6f);
                else if (roll == 1) Stand(i, DRP + Pick("Dwarf_Weapon_Barrel_02", "Dwarf_Weapon_Barrel_01", "Gold_Pile_03") + ".prefab", s.at + s.n * 1.1f, s.yaw, 1.1f, 0.8f, 1f, 1f, 1.4f);
            }
            Runes(i, 2);
            Scatter(i, 5, () => DRP + "Gold_Coins_0" + Pick(1, 3, 6, 7) + ".prefab", 1.6f, 0.4f);
            Corners(i, false);
            Torches(i, 4, true);
            break;
        }
    }
    // what every room under the mountain has lying about, by its size (never on the way through)
    if (r.kind != "arena" && r.kind != "furnace" && r.kind != "vault")
        Scatter(i, UnityEngine.Mathf.RoundToInt(RectsOf(i).Sum(q => (q.x1 - q.x0) * (q.z1 - q.z0)) / 80f), () => E(new[] { "Rock_Small_03", "Rock_Small_04", "Rock_Small_05", "Rubble_Slab_05", "Tiles_Loose_06", "Rubble_Rocks_03" }), 1.4f, 0.4f, 0f, 1f);
    log.AppendLine("room " + i + " " + r.name + " (" + r.kind + ") placed " + (placed - before));
}

// banners on some of the outer walls' inner faces (the pack's hang 10 m: brought to a wall's height)
var bannerRng = new System.Random(19 + seed);
foreach (var p in pieces.Where(p => p.door < 0 && p.outer))
{
    if (key == "Mines" || bannerRng.Next(7) != 0) continue;
    var full = p.piece.Find("Full"); if (!full) continue;
    var b = Put(DRP + "Banner_0" + (1 + bannerRng.Next(6)) + ".prefab", p.mid + p.inward * 0.45f, UnityEngine.Quaternion.LookRotation(p.inward).eulerAngles.y, One(0.38f), full, true);
    if (b) b.transform.position += UnityEngine.Vector3.up * (origin.y + 4.6f - BoundsOf(b).max.y);
}
log.AppendLine("runes " + runeCount + ", gutters " + gutters);

// ---- what is under and round the rooms: darkness with an ember in it ----
float minX = rects.Min(r => r.x0), maxX = rects.Max(r => r.x1), minZ = rects.Min(r => r.z0), maxZ = rects.Max(r => r.z1);
var voidPlane = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane);
voidPlane.name = "Void"; UnityEngine.Object.DestroyImmediate(voidPlane.GetComponent<UnityEngine.Collider>());
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(voidPlane, scene);
voidPlane.transform.SetParent(root.transform, false);
voidPlane.transform.localPosition = new UnityEngine.Vector3((minX + maxX) / 2f, -0.3f, (minZ + maxZ) / 2f);
voidPlane.transform.localScale = new UnityEngine.Vector3(60f, 1f, 60f);
var voidMat = OwnMat("Void", light == "rune" ? new UnityEngine.Color(0.014f, 0.018f, 0.03f) : new UnityEngine.Color(0.032f, 0.016f, 0.012f), UnityEngine.Color.black, 0f, true);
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
    System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-forge-shots.txt"), shots.ToString());
}
var scenePath = folder + "/" + sceneName + ".unity";
TowerPlaceEdits.AfterBuild(scene, scenePath, log);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath);
UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(main);
log.AppendLine("saved " + scenePath);
} catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-forge-build.txt"), log.ToString());
return null;
