// The citadel kit: builds a floor 4 (the Dread Citadel, v0.9.8) layout of rooms from a table. One script, many places:
// a layout is a list of rooms in route order (a rectangle each on a 5 m grid, a kind of dressing, how many monster
// spots, indoors or open to the sky); doors are put where two rooms that follow each other share a wall. The walls,
// their cut-away stubs (TowerCutaway), the gates with their ghostfire seals, the zones and the walkable ground are the
// great hall's (tower-greathall-build.cs, docs/tower-design.md section 22); the dressing is by room kind, so a new
// layout is a new table, not a new script. The owner (2026-12-01): floors must not repeat the same layouts over and over.
//
// The layout's key in %TEMP%/tower-citadel-layout.txt: Dungeons, Ossuary, Ramparts, Bailey or ThroneRoom.
// Scene: Assets/Scenes/Tower/Tower_<key>.unity at (0, 0, -6000) like every floor. Log: %TEMP%/tower-citadel-build.txt.
// Run with MainWorld active and the editor not playing; then tower-audit.cs on the scene.
var tmp = System.IO.Path.GetTempPath();
var log = new System.Text.StringBuilder();
try {
var key = System.IO.File.ReadAllText(System.IO.Path.Combine(tmp, "tower-citadel-layout.txt")).Trim();

// ---- the layouts ----
// a room: name, x0, z0, x1, z1 (multiples of 5), kind of dressing, monster spots, open to the sky (parapets, no tall walls)
var rooms = new System.Collections.Generic.List<(string name, float x0, float z0, float x1, float z1, string kind, int spots, bool open)>();
var title = ""; var light = "moon"; var raised = false; var seed = 1;
if (key == "Dungeons")
{
    title = "The Dungeons"; light = "deep"; seed = 3;
    rooms.Add(("Guardroom", -10f, -95f, 5f, -80f, "guard", 3, false));
    rooms.Add(("Cell Block", -10f, -80f, 0f, -40f, "cells", 5, false));
    rooms.Add(("The Rack", 0f, -60f, 20f, -40f, "torture", 4, false));
    rooms.Add(("The Oubliette", 0f, -40f, 30f, -15f, "pit", 10, false));
    rooms.Add(("The Warden's Hall", -30f, -40f, 0f, -15f, "arena", 0, false));
}
else if (key == "Ossuary")
{
    title = "The Bone Chapel"; light = "violet"; seed = 5;
    rooms.Add(("Lychgate", -5f, -100f, 10f, -85f, "gate", 2, false));
    rooms.Add(("The Nave", -5f, -85f, 10f, -50f, "chapel", 5, false));
    rooms.Add(("The Charnel House", -25f, -65f, -5f, -50f, "ossuary", 4, false));
    rooms.Add(("The Catacombs", -25f, -50f, -5f, -25f, "crypt", 5, false));
    rooms.Add(("The Reliquary", -5f, -50f, 25f, -25f, "relics", 10, false));
    rooms.Add(("The Sanctum", -5f, -25f, 25f, 5f, "arena", 0, false));
}
else if (key == "Ramparts")
{
    title = "The Ramparts"; light = "red"; raised = true; seed = 7;
    rooms.Add(("The South Tower", -10f, -95f, 5f, -80f, "top", 3, true));
    rooms.Add(("The Long Walk", -10f, -80f, 0f, -50f, "walk", 3, true));
    rooms.Add(("The Bell Tower", -15f, -50f, 5f, -30f, "top", 4, true));
    rooms.Add(("The Broken Span", 5f, -45f, 35f, -35f, "walk", 3, true));
    rooms.Add(("The East Bastion", 35f, -55f, 60f, -30f, "top", 10, true));
    rooms.Add(("The Gallows Walk", 40f, -30f, 50f, -10f, "walk", 0, true));
    rooms.Add(("The Keep Roof", 30f, -10f, 60f, 20f, "arena", 0, true));
}
else if (key == "Bailey")
{
    title = "The Outer Bailey"; light = "eclipse"; seed = 11;
    rooms.Add(("The Drawbridge", -10f, -100f, 10f, -85f, "gate", 2, true));
    rooms.Add(("The Killing Ground", -20f, -85f, 20f, -55f, "yard", 7, true));
    rooms.Add(("The Gatehouse", -5f, -55f, 10f, -40f, "corridor", 3, false));
    rooms.Add(("The Inner Ward", -20f, -40f, 25f, -5f, "yard", 12, true));
    rooms.Add(("The Keep Steps", 25f, -35f, 60f, -5f, "arena", 0, true));
}
else if (key == "ThroneRoom")
{
    title = "The Throne Room"; light = "moon"; seed = 13;
    rooms.Add(("The Antechamber", -10f, -100f, 10f, -85f, "gate", 3, false));
    rooms.Add(("The Gallery of Kings", -5f, -85f, 10f, -45f, "arms", 6, false));
    rooms.Add(("The Court", -15f, -45f, 25f, -15f, "feast", 12, false));
    rooms.Add(("The Hollow Throne", -15f, -15f, 25f, 25f, "throne", 0, false));
}
else { System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-citadel-build.txt"), "unknown layout '" + key + "'"); return null; }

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
floor.Fireflies = 2.5f;
var ghostGreen = new UnityEngine.Color(0.35f, 1f, 0.55f);
var stoneTint = new UnityEngine.Color(0.56f, 0.56f, 0.66f);
var floorTint = new UnityEngine.Color(0.66f, 0.64f, 0.78f);
var openTint = new UnityEngine.Color(0.60f, 0.62f, 0.66f);
if (light == "moon")
{
    floor.SkyAmbient = new UnityEngine.Color(0.48f, 0.47f, 0.72f); floor.EquatorAmbient = new UnityEngine.Color(0.32f, 0.29f, 0.46f); floor.GroundAmbient = new UnityEngine.Color(0.08f, 0.07f, 0.10f);
    floor.FogColor = new UnityEngine.Color(0.08f, 0.07f, 0.12f); floor.FogDensity = 0.008f;
    floor.SunColor = new UnityEngine.Color(0.62f, 0.68f, 0.95f); floor.SunIntensity = 1.1f; floor.SunAngles = new UnityEngine.Vector3(58f, 35f, 0f);
    floor.EquatorAmbient = new UnityEngine.Color(0.42f, 0.39f, 0.58f); stoneTint = new UnityEngine.Color(0.66f, 0.66f, 0.76f);
}
else if (light == "deep")
{
    // under the keep: almost no moon, the torches and the ghostfire do the work
    floor.SkyAmbient = new UnityEngine.Color(0.52f, 0.54f, 0.70f); floor.EquatorAmbient = new UnityEngine.Color(0.44f, 0.44f, 0.56f); floor.GroundAmbient = new UnityEngine.Color(0.07f, 0.06f, 0.07f);
    floor.FogColor = new UnityEngine.Color(0.06f, 0.07f, 0.08f); floor.FogDensity = 0.009f;
    floor.SunColor = new UnityEngine.Color(0.55f, 0.66f, 0.78f); floor.SunIntensity = 0.75f; floor.SunAngles = new UnityEngine.Vector3(70f, -20f, 0f);
    stoneTint = new UnityEngine.Color(0.64f, 0.68f, 0.72f); floorTint = new UnityEngine.Color(0.60f, 0.64f, 0.66f);
}
else if (light == "violet")
{
    floor.SkyAmbient = new UnityEngine.Color(0.56f, 0.46f, 0.78f); floor.EquatorAmbient = new UnityEngine.Color(0.44f, 0.36f, 0.60f); floor.GroundAmbient = new UnityEngine.Color(0.09f, 0.06f, 0.11f);
    floor.FogColor = new UnityEngine.Color(0.10f, 0.06f, 0.14f); floor.FogDensity = 0.009f;
    floor.SunColor = new UnityEngine.Color(0.74f, 0.62f, 0.98f); floor.SunIntensity = 0.95f; floor.SunAngles = new UnityEngine.Vector3(62f, 140f, 0f);
    stoneTint = new UnityEngine.Color(0.70f, 0.64f, 0.78f); floorTint = new UnityEngine.Color(0.72f, 0.66f, 0.80f);
}
else if (light == "red")
{
    // the wall walks under a red moon
    floor.SkyAmbient = new UnityEngine.Color(0.56f, 0.46f, 0.56f); floor.EquatorAmbient = new UnityEngine.Color(0.40f, 0.30f, 0.38f); floor.GroundAmbient = new UnityEngine.Color(0.10f, 0.07f, 0.10f);
    floor.FogColor = new UnityEngine.Color(0.15f, 0.08f, 0.12f); floor.FogDensity = 0.006f;
    floor.SunColor = new UnityEngine.Color(1f, 0.70f, 0.62f); floor.SunIntensity = 1.2f; floor.SunAngles = new UnityEngine.Vector3(40f, 215f, 0f);
    openTint = new UnityEngine.Color(0.64f, 0.62f, 0.68f);
    // the mist the walls stand in (the sky places' cloud sea, low and dark)
    floor.CloudSea = true; floor.CloudSeaTop = -7f; floor.CloudSeaBottom = -45f; floor.CloudSeaCoverage = 0.75f; floor.CloudSeaPuff = 45f; floor.CloudSeaDark = 0.55f; floor.CloudSeaBrightness = 0.9f;
}
else if (light == "eclipse")
{
    // the bailey under the eclipse: a sick green-grey day
    floor.SkyAmbient = new UnityEngine.Color(0.52f, 0.64f, 0.58f); floor.EquatorAmbient = new UnityEngine.Color(0.42f, 0.50f, 0.46f); floor.GroundAmbient = new UnityEngine.Color(0.08f, 0.10f, 0.08f);
    floor.FogColor = new UnityEngine.Color(0.10f, 0.14f, 0.12f); floor.FogDensity = 0.007f;
    floor.SunColor = new UnityEngine.Color(0.72f, 0.90f, 0.78f); floor.SunIntensity = 1.2f; floor.SunAngles = new UnityEngine.Vector3(48f, -40f, 0f);
    openTint = new UnityEngine.Color(0.58f, 0.62f, 0.56f);
}

var DF = "Assets/Synty/PolygonDarkFortress/Prefabs/";
var HM = "Assets/Synty/PolygonHorrorMansion/Prefabs/Props/";
var AE = "Assets/PolygonAncientEmpire/Prefabs/Props/Banners/";
var PD = "Assets/PolygonDungeon/Prefabs/Environments/";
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
// the lowest point of a placed thing on the floor (a pack's pivot is not always at its foot)
void Ground(UnityEngine.GameObject go, float y = 0f)
{
    if (!go) return;
    var rs = go.GetComponentsInChildren<UnityEngine.Renderer>().Where(r => !(r is UnityEngine.ParticleSystemRenderer)).ToArray();
    if (rs.Length == 0) return;
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    go.transform.position += UnityEngine.Vector3.up * (origin.y + y - b.min.y);
}

var geo = Group("Floors", root.transform);
var walls = Group("Walls", root.transform);
var props = Group("Props", root.transform);
var lights = Group("Lights", root.transform);
var fxRoot = Group("Fx", root.transform); fxRoot.gameObject.AddComponent<TowerFx>();
var nav = Group("Walkable", root.transform);
var zonesRoot = Group("Zones", root.transform);

// ---- materials: the pack's stone darkened and cooled; one set per place ----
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
var capMat = OwnMat("WallCap", new UnityEngine.Color(0.13f, 0.12f, 0.15f), UnityEngine.Color.black);
var runeMat = OwnMat("RuneGlow", new UnityEngine.Color(0.45f, 0.16f, 0.75f), new UnityEngine.Color(3.2f, 0.9f, 6.4f));
var greenFlames = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Synty/PolygonDarkFortress/Materials/FX/Fire/FireFrames_Green_01.mat");
var emberSrc = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Synty/PolygonDarkFortress/Materials/FX/Fire/Ember_01.mat");
UnityEngine.Material greenEmbers = null;
if (emberSrc)
{
    var ep = dataFolder + "/Ember_Green.mat";
    greenEmbers = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(ep);
    if (!greenEmbers) { greenEmbers = new UnityEngine.Material(emberSrc); UnityEditor.AssetDatabase.CreateAsset(greenEmbers, ep); }
    else greenEmbers.CopyPropertiesFromMaterial(emberSrc);
    foreach (var prop in new[] { "_BaseColor", "_Color" }) if (greenEmbers.HasProperty(prop)) greenEmbers.SetColor(prop, new UnityEngine.Color(0.5f, 3.2f, 1.2f, 1f));
    if (greenEmbers.HasProperty("_EmissionColor")) greenEmbers.SetColor("_EmissionColor", new UnityEngine.Color(0.1f, 1.2f, 0.4f));
    UnityEditor.EditorUtility.SetDirty(greenEmbers);
}

// ---- rooms and doors ----
int RoomAt(float x, float z, float m = 0f) { for (var i = 0; i < rooms.Count; i++) { var r = rooms[i]; if (x > r.x0 + m && x < r.x1 - m && z > r.z0 + m && z < r.z1 - m) return i; } return -1; }
bool InRoom(float x, float z, float m = 0f) => RoomAt(x, z, m) >= 0;
string Key(float x, float z) => UnityEngine.Mathf.RoundToInt(x * 2f) + "," + UnityEngine.Mathf.RoundToInt(z * 2f);
// room i's door into room i + 1: the piece nearest the middle of the wall they share
var doors = new UnityEngine.Vector3[rooms.Count - 1];
for (var i = 0; i < rooms.Count - 1; i++)
{
    var a = rooms[i]; var b = rooms[i + 1];
    var found = false;
    foreach (var (ax, bx) in new[] { (a.x1, b.x0), (a.x0, b.x1) })
        if (UnityEngine.Mathf.Abs(ax - bx) < 0.1f)
        {
            var lo = UnityEngine.Mathf.Max(a.z0, b.z0); var hi = UnityEngine.Mathf.Min(a.z1, b.z1);
            if (hi - lo >= 5f) { var n = UnityEngine.Mathf.FloorToInt((hi - lo) / 5f); doors[i] = V(ax, lo + 2.5f + 5f * ((n - 1) / 2)); found = true; }
        }
    if (!found)
        foreach (var (az, bz) in new[] { (a.z1, b.z0), (a.z0, b.z1) })
            if (UnityEngine.Mathf.Abs(az - bz) < 0.1f)
            {
                var lo = UnityEngine.Mathf.Max(a.x0, b.x0); var hi = UnityEngine.Mathf.Min(a.x1, b.x1);
                if (hi - lo >= 5f) { var n = UnityEngine.Mathf.FloorToInt((hi - lo) / 5f); doors[i] = V(lo + 2.5f + 5f * ((n - 1) / 2), az); found = true; }
            }
    if (!found) log.AppendLine("NO SHARED WALL between " + a.name + " and " + b.name);
}
// from door d, the unit step that leads into room i (the door's wall's normal on that side)
UnityEngine.Vector3 Into(UnityEngine.Vector3 d, int i)
{
    foreach (var ax in new[] { new UnityEngine.Vector3(1f, 0f, 0f), new UnityEngine.Vector3(-1f, 0f, 0f), new UnityEngine.Vector3(0f, 0f, 1f), new UnityEngine.Vector3(0f, 0f, -1f) })
    {
        var r = rooms[i]; var px = d.x + ax.x * 1.5f; var pz = d.z + ax.z * 1.5f;
        if (px > r.x0 && px < r.x1 && pz > r.z0 && pz < r.z1) return ax;
    }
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

// ---- floors: the dungeon pack's 5 m stone tiles, tinted by room ----
var tileRng = new System.Random(41 + seed);
var plain = new[] { "SM_Env_Tiles_01", "SM_Env_Tiles_02", "SM_Env_Tiles_03", "SM_Env_Tiles_04", "SM_Env_Tiles_05", "SM_Env_Tiles_06", "SM_Env_Tiles_07", "SM_Env_Tiles_08" };
for (var ri = 0; ri < rooms.Count; ri++)
{
    var r = rooms[ri];
    var ornate = r.kind == "throne" || r.kind == "arena" || r.kind == "relics";
    var mid = Mid(ri);
    for (var x = r.x0; x < r.x1 - 0.1f; x += 5)
        for (var z = r.z0; z < r.z1 - 0.1f; z += 5)
        {
            var cx = x + 2.5f; var cz = z + 2.5f;
            var tile = ornate && UnityEngine.Mathf.Abs(cx - mid.x) < 6f && UnityEngine.Mathf.Abs(cz - mid.z) < 6f ? "SM_Env_Tiles_Ornate_0" + (1 + tileRng.Next(2)) : plain[tileRng.Next(plain.Length)];
            var tg = Put(PD + "Floors/" + tile + ".prefab", V(cx, cz), 90f * tileRng.Next(4), One(1f), geo);
            DarkenAll(tg, r.open ? openTint : floorTint, r.open ? "Open" : "Floor");
            Ground(tg, 0f); if (tg) { var trs = tg.GetComponentsInChildren<UnityEngine.Renderer>(); var tb = trs[0].bounds; foreach (var q in trs) tb.Encapsulate(q.bounds); tg.transform.position += UnityEngine.Vector3.up * (origin.y + 0.02f - tb.max.y); }
        }
    var slab = new UnityEngine.GameObject("Floor " + r.name); slab.transform.SetParent(nav, false);
    slab.transform.localPosition = new UnityEngine.Vector3((r.x0 + r.x1) / 2f, -0.25f, (r.z0 + r.z1) / 2f);
    var bc = slab.AddComponent<UnityEngine.BoxCollider>(); bc.size = new UnityEngine.Vector3(r.x1 - r.x0, 0.5f, r.z1 - r.z0);
}
foreach (var d in doors)
{
    var s = new UnityEngine.GameObject("Doorway"); s.transform.SetParent(nav, false); s.transform.localPosition = new UnityEngine.Vector3(d.x, -0.25f, d.z);
    var b = s.AddComponent<UnityEngine.BoxCollider>(); b.size = new UnityEngine.Vector3(4f, 0.5f, 4f);
}

// ---- walls ----
var stubA = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/World/Tower/GreatHall/Models/GreatHallWallStub.fbx");
var stubB = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/World/Tower/GreatHall/Models/GreatHallWallStubB.fbx");
var stubArch = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/World/Tower/GreatHall/Models/GreatHallArchStub.fbx");
if (!stubA || !stubArch) log.AppendLine("missing stubs (run tools/tower/blender/tower_great_hall.py)");
void Stub(UnityEngine.GameObject model, UnityEngine.GameObject fullGo, UnityEngine.Transform parent, UnityEngine.Vector3 local, float yaw)
{
    if (!model || !fullGo) return;
    var fr = fullGo.GetComponentsInChildren<UnityEngine.MeshRenderer>();
    var fb = fr[0].bounds; foreach (var r in fr) fb.Encapsulate(r.bounds);
    UnityEngine.GameObject best = null; var bestErr = float.MaxValue;
    foreach (var turn in new[] { 0f, 90f, 180f, 270f })
    {
        var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(model, scene);
        go.transform.SetParent(parent, true);
        go.transform.rotation = root.transform.rotation * UnityEngine.Quaternion.Euler(0f, yaw + turn, 0f) * model.transform.localRotation;
        go.transform.position = root.transform.TransformPoint(local);
        var rs = go.GetComponentsInChildren<UnityEngine.MeshRenderer>();
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        var len = UnityEngine.Mathf.Max(b.size.x, b.size.z); var want = UnityEngine.Mathf.Max(fb.size.x, fb.size.z);
        if (len > 0.01f && UnityEngine.Mathf.Abs(len / want - 1f) > 0.05f) go.transform.localScale *= want / len;
        b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        go.transform.position += new UnityEngine.Vector3(fb.center.x - b.center.x, fb.min.y - b.min.y, fb.center.z - b.center.z);
        b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        var err = UnityEngine.Mathf.Abs(b.size.x - fb.size.x) + UnityEngine.Mathf.Abs(b.size.z - fb.size.z);
        if (err < bestErr) { if (best) UnityEngine.Object.DestroyImmediate(best); best = go; bestErr = err; }
        else UnityEngine.Object.DestroyImmediate(go);
    }
    best.name = "Low";
    {
        var rs = best.GetComponentsInChildren<UnityEngine.MeshRenderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        if (b.size.y < 0.5f || b.size.y > 2f) log.AppendLine("STUB TURNED WRONG " + model.name + " at " + local + " size " + b.size);
    }
    var fullMats = fr[0].sharedMaterials;
    foreach (var r in best.GetComponentsInChildren<UnityEngine.MeshRenderer>())
    {
        var ms = r.sharedMaterials;
        for (var i = 0; i < ms.Length; i++)
        {
            var n = ms[i] ? ms[i].name.ToLowerInvariant() : "";
            UnityEngine.Material pick = null;
            if (n.StartsWith("cap")) pick = capMat;
            else if (n.Contains("brick_large")) pick = fullMats.FirstOrDefault(m => m && m.name.StartsWith("Brick_Large"));
            else if (n.Contains("mat_01a")) pick = fullMats.FirstOrDefault(m => m && m.name.StartsWith("PolygonDarkFortress_Mat_01_A"));
            ms[i] = pick ? pick : fullMats.FirstOrDefault(m => m && m.name.StartsWith("Brick")) ?? fullMats[UnityEngine.Mathf.Min(i, fullMats.Length - 1)];
        }
        r.sharedMaterials = ms;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.enabled = false;
    }
}

var wallRng = new System.Random(7 + seed);
var done = new System.Collections.Generic.HashSet<string>();
// every wall piece: where, the side its first room is on, is there nothing behind it, its door (-1 none), tall or a parapet
var pieces = new System.Collections.Generic.List<(UnityEngine.Transform piece, UnityEngine.Vector3 mid, UnityEngine.Vector3 inward, bool outer, int door, bool tall)>();
var gates = new TowerGate[doors.Length];
var plainWalls = new[] { "SM_Bld_Wall_L_01", "SM_Bld_Wall_L_01", "SM_Bld_Wall_L_02", "SM_Bld_Wall_L_03" };
var windowWalls = new[] { "SM_Bld_Wall_L_Window_01", "SM_Bld_Wall_L_Window_02" };
var parapets = new[] { "SM_Bld_Battlements_01", "SM_Bld_Battlements_01", "SM_Bld_Battlements_02" };
var anyTall = false;
for (var ri = 0; ri < rooms.Count; ri++)
{
    var r = rooms[ri];
    void Edge(float ax, float az, float bx, float bz)
    {
        var len = UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(bx - ax), UnityEngine.Mathf.Abs(bz - az));
        var alongX = UnityEngine.Mathf.Abs(bx - ax) > 0.1f;
        for (var t = 0f; t < len - 0.1f; t += 5f)
        {
            var mx = ax + (bx - ax) * (t + 2.5f) / len; var mz = az + (bz - az) * (t + 2.5f) / len;
            if (!done.Add(Key(mx, mz))) continue;
            var n = alongX ? new UnityEngine.Vector3(0f, 0f, 1f) : new UnityEngine.Vector3(1f, 0f, 0f);
            if (RoomAt(mx + n.x * 1.5f, mz + n.z * 1.5f) != ri) n = -n;
            var behind = RoomAt(mx - n.x * 1.5f, mz - n.z * 1.5f);
            var outer = behind < 0;
            var door = DoorAt(mx, mz);
            // tall where either side is indoors; a parapet where the sky is on both sides
            var tall = !r.open || (behind >= 0 && !rooms[behind].open);
            var yaw = alongX ? 0f : 90f;
            var piece = new UnityEngine.GameObject((door >= 0 ? "Door " : tall ? "Wall " : "Parapet ") + mx + "," + mz).transform;
            piece.SetParent(walls, false);
            piece.localPosition = V(mx, mz);
            piece.localRotation = UnityEngine.Quaternion.LookRotation(n);
            if (tall || door >= 0)
            {
                anyTall = true;
                var full = Group("Full", piece);
                string kind;
                if (door >= 0) kind = "SM_Bld_Wall_L_Arch_01";
                else if (outer && wallRng.Next(3) == 0) kind = windowWalls[wallRng.Next(windowWalls.Length)];
                else kind = plainWalls[wallRng.Next(plainWalls.Length)];
                var w = Put(DF + "Buildings/" + kind + ".prefab", V(mx, mz), yaw, One(1f), full);
                DarkenAll(w, stoneTint, "Wall");
                var low = Group("LowRoot", piece);
                Stub(door >= 0 ? stubArch : (wallRng.Next(2) == 0 ? stubA : (stubB ? stubB : stubA)), w, low, V(mx, mz), yaw);
                var wp = piece.gameObject.AddComponent<TowerWallPiece>();
                wp.Full = full.gameObject; wp.Low = low.gameObject; wp.HalfLength = 2.5f;
            }
            else
            {
                var pp = Put(DF + "Buildings/" + parapets[wallRng.Next(parapets.Length)] + ".prefab", V(mx, mz), yaw, One(1f), piece);
                DarkenAll(pp, stoneTint, "Wall");
                Ground(pp, 0f);
            }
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
            pieces.Add((piece, V(mx, mz), n, outer, door, tall || door >= 0));
        }
    }
    Edge(r.x0, r.z0, r.x1, r.z0);
    Edge(r.x0, r.z1, r.x1, r.z1);
    Edge(r.x0, r.z0, r.x0, r.z1);
    Edge(r.x1, r.z0, r.x1, r.z1);
}
log.AppendLine("wall pieces " + pieces.Count + " (tall " + pieces.Count(p => p.tall) + ")");

// pillars at the joints of tall walls, each its own cut-away piece
var joints = new System.Collections.Generic.Dictionary<string, (UnityEngine.Vector3 at, UnityEngine.Vector3 n)>();
foreach (var p in pieces.Where(p => p.tall))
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
    var pg = Put(DF + "Buildings/SM_Bld_L_Pillar_01.prefab", j.at, UnityEngine.Quaternion.LookRotation(j.n).eulerAngles.y, One(1.05f), full);
    DarkenAll(pg, stoneTint, "Wall");
    var low = Group("LowRoot", piece);
    var foot = Put(DF + "Buildings/SM_Bld_L_Pillar_01.prefab", j.at, UnityEngine.Quaternion.LookRotation(j.n).eulerAngles.y, new UnityEngine.Vector3(1.05f, 0.2f, 1.05f), low);
    DarkenAll(foot, stoneTint, "Wall");
    if (foot) foreach (var r in foot.GetComponentsInChildren<UnityEngine.Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.enabled = false; }
    var wp = piece.gameObject.AddComponent<TowerWallPiece>();
    wp.Full = full.gameObject; wp.Low = low.gameObject; wp.HalfLength = 0.6f;
}
log.AppendLine("pillars " + joints.Count);

// ---- the gates: two leaves in the arch, sealed with ghostfire ----
UnityEngine.GameObject GreenFire(UnityEngine.Vector3 local, float scale, UnityEngine.Transform parent)
{
    var f = Put(DF + "FX/FX_Fire_01.prefab", local, 0f, One(scale), parent, false);
    if (!f) return null;
    foreach (var pr in f.GetComponentsInChildren<UnityEngine.ParticleSystemRenderer>(true))
    {
        var ms = pr.sharedMaterials;
        for (var i = 0; i < ms.Length; i++)
        {
            if (!ms[i]) continue;
            if (ms[i].name.StartsWith("FireFrames") && greenFlames) ms[i] = greenFlames;
            else if (ms[i].name.StartsWith("Ember") && greenEmbers) ms[i] = greenEmbers;
        }
        pr.sharedMaterials = ms;
    }
    return f;
}
for (var i = 0; i < doors.Length; i++)
{
    var d = doors[i];
    var piece = pieces.First(p => p.door == i);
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
        var leaf = Put(DF + "Buildings/SM_Bld_Door_Large_01.prefab", UnityEngine.Vector3.zero, 0f, new UnityEngine.Vector3(0.74f, 0.82f, 1f), hinge, false);
        if (leaf)
        {
            leaf.transform.SetParent(hinge, false);
            var leafRoot = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(DF + "Buildings/SM_Bld_Door_Large_01.prefab").transform.localRotation;
            leaf.transform.localRotation = UnityEngine.Quaternion.Euler(0f, side > 0 ? 0f : 180f, 0f) * leafRoot;
            leaf.transform.localPosition = UnityEngine.Vector3.zero;
            leaf.transform.localScale = new UnityEngine.Vector3(0.74f, 0.82f, 1f);
        }
        leaves.Add(hinge);
        yaws.Add(side > 0 ? 100f : -100f);
    }
    gate.Leaves = leaves.ToArray();
    gate.OpenYaw = yaws.ToArray();
    var seal = new UnityEngine.GameObject("Seal"); seal.transform.SetParent(gateGo.transform, false);
    for (var k = -1; k <= 1; k++) GreenFire(root.transform.InverseTransformPoint(gateGo.transform.TransformPoint(new UnityEngine.Vector3(k * 1.1f, 0.1f, -0.6f))), 0.9f, seal.transform);
    var sl = new UnityEngine.GameObject("Seal Light"); sl.transform.SetParent(gateGo.transform, false); sl.transform.localPosition = new UnityEngine.Vector3(0f, 2f, -1.2f);
    var gl = sl.AddComponent<UnityEngine.Light>(); gl.type = UnityEngine.LightType.Point; gl.color = ghostGreen; gl.range = 9f; gl.intensity = 3f; gl.shadows = UnityEngine.LightShadows.None;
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
    var room = rooms[i];
    if (at.x < room.x0 + 0.7f || at.x > room.x1 - 0.7f || at.z < room.z0 + 0.7f || at.z > room.z1 - 0.7f) return false;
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
    // rubble in the walls' own stone (the pack's is near white, and glows in a dark room)
    if (path.Contains("Rubble")) DarkenAll(go, stoneTint, "Wall");
    return go;
}
var lightCount = 0;
UnityEngine.Light PointLight(UnityEngine.Vector3 local, UnityEngine.Color color, float range, float intensity, UnityEngine.Transform parent)
{
    var l = new UnityEngine.GameObject("Light"); l.transform.SetParent(parent, false); l.transform.localPosition = local;
    var pl = l.AddComponent<UnityEngine.Light>(); pl.type = UnityEngine.LightType.Point; pl.color = color; pl.range = range; pl.intensity = intensity; pl.shadows = UnityEngine.LightShadows.None;
    lightCount++;
    return pl;
}
var warm = new UnityEngine.Color(1f, 0.68f, 0.38f);
bool Ghostfire(int i, float x, float z, bool big, bool force = false)
{
    var at = V(x, z);
    if (!force && !Free(i, at, 0.9f)) return false;
    Prop(DF + "Props/" + (big ? "SM_Prop_Brazier_03" : "SM_Prop_Brazier_05") + ".prefab", at, PR() * 360f, big ? 1.6f : 1.5f);
    GreenFire(V3(x, big ? 1.9f : 1.65f, z), big ? 1.2f : 0.8f, fxRoot);
    PointLight(V3(x, 2.6f, z), ghostGreen, big ? 13f : 10f, big ? 3.2f : 2.4f, lights);
    Block(at, new UnityEngine.Vector3(1.4f, 1.5f, 1.4f), 0f);
    Take(at, 1.1f);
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
    var r = rooms[i];
    var list = new System.Collections.Generic.List<(UnityEngine.Vector3 at, UnityEngine.Vector3 n, float yaw)>();
    void Side(float ax, float az, float bx, float bz, UnityEngine.Vector3 n)
    {
        var len = UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(bx - ax), UnityEngine.Mathf.Abs(bz - az));
        for (var t = 0f; t < len - 0.1f; t += 5f)
        {
            var m = V(ax + (bx - ax) * (t + 2.5f) / len, az + (bz - az) * (t + 2.5f) / len);
            if (doors.Any(d => (d - m).magnitude < 5.1f)) continue;
            list.Add((m, n, UnityEngine.Quaternion.LookRotation(n).eulerAngles.y));
        }
    }
    Side(r.x0, r.z0, r.x1, r.z0, new UnityEngine.Vector3(0f, 0f, 1f));
    Side(r.x0, r.z1, r.x1, r.z1, new UnityEngine.Vector3(0f, 0f, -1f));
    Side(r.x0, r.z0, r.x0, r.z1, new UnityEngine.Vector3(1f, 0f, 0f));
    Side(r.x1, r.z0, r.x1, r.z1, new UnityEngine.Vector3(-1f, 0f, 0f));
    return list;
}
// loose things anywhere free in a room
void Scatter(int i, int n, System.Func<string> pick, float scale, float radius, float block = 0f, float lane = 1.6f)
{
    var r = rooms[i]; var made = 0; var tries = 0;
    while (made < n && tries++ < 200)
    {
        var at = V(r.x0 + 1.5f + PR() * (r.x1 - r.x0 - 3f), r.z0 + 1.5f + PR() * (r.z1 - r.z0 - 3f));
        if (Stand(i, pick(), at, PR() * 360f, scale * (0.9f + PR() * 0.25f), radius, block, block, lane)) made++;
    }
}
// a crimson runner down the way through a room
void Runner(int i)
{
    var m = Mid(i);
    var from = EntryOf(i); var to = i < doors.Length ? doors[i] : m + (m - from);
    foreach (var (a, b) in new[] { (from, m), (m, to) })
    {
        var len = (b - a).magnitude; if (len < 3f) continue;
        var dir = (b - a) / len; var yaw = UnityEngine.Quaternion.LookRotation(dir).eulerAngles.y;
        for (var t = 2f; t < len - 2.5f; t += 3.4f)
        {
            var rug = Put(HM + "SM_Prop_Rug_Tileable_01.prefab", a + dir * t, yaw, new UnityEngine.Vector3(1.4f, 1f, 1.4f), props);
            if (rug) rug.transform.position += UnityEngine.Vector3.up * 0.03f;
        }
    }
}
// knights in armor on plinths along the walls
void Knights(int i, int every = 1)
{
    var k = 0;
    foreach (var s in WallSlots(i))
    {
        if (k++ % every != 0) continue;
        var at = s.at + s.n * 1.5f;
        if (!Free(i, at, 0.8f, 1.6f)) continue;
        Prop(DF + "Props/SM_Prop_Plinth_01.prefab", at, s.yaw, 1.3f);
        Prop(DF + "Props/SM_Prop_Statue_0" + Pick(1, 3, 4) + ".prefab", at, s.yaw, 1.25f, 1.05f);
        Block(at, new UnityEngine.Vector3(1.2f, 2f, 1.2f), 0f); Take(at, 1f);
    }
}
// ghostfire in a room's corners
void Corners(int i, bool big)
{
    var r = rooms[i];
    foreach (var (x, z) in new[] { (r.x0 + 2.6f, r.z0 + 2.6f), (r.x1 - 2.6f, r.z0 + 2.6f), (r.x0 + 2.6f, r.z1 - 2.6f), (r.x1 - 2.6f, r.z1 - 2.6f) }) Ghostfire(i, x, z, big);
}
// ghostfire either side of the door out of a room
void FlankExit(int i)
{
    if (i >= doors.Length) return;
    var d = doors[i]; var inn = Into(d, i); var cross = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, inn);
    foreach (var sd in new[] { -1f, 1f })
    {
        var at = d + inn * 2.2f + cross * sd * 3.3f; var r = rooms[i];
        if (at.x < r.x0 + 1.4f || at.x > r.x1 - 1.4f || at.z < r.z0 + 1.4f || at.z > r.z1 - 1.4f) continue;
        if (taken.Any(t => (t.at - at).magnitude < t.r + 0.9f)) continue;
        Ghostfire(i, at.x, at.z, false, true);
    }
}
// a torch on the wall with its light (the light is always on: the room's own)
void Torches(int i, int every = 2)
{
    var k = 0;
    foreach (var s in WallSlots(i))
    {
        if (k++ % every != 0) continue;
        var t = Put(DF + "Props/SM_Prop_Torch_0" + Pick(1, 2, 3) + ".prefab", s.at + s.n * 0.45f, s.yaw, One(1.3f), props);
        if (t) t.transform.position += UnityEngine.Vector3.up * 2.6f;
        PointLight(s.at + s.n * 0.9f + UnityEngine.Vector3.up * 3f, warm, 8f, 1.5f, lights);
    }
}
var rubble = new[] { "Environment/SM_Env_Rubble_Pile_01", "Environment/SM_Env_Rubble_Pile_02", "Environment/SM_Env_Rubble_Pile_03", "Environment/SM_Env_Rubble_Brick_01", "Environment/SM_Env_Rubble_Brick_02", "Environment/SM_Env_Rubble_Brick_03" };
var corpses = new[] { "Props/SM_Prop_Corpse_01", "Props/SM_Prop_Corpse_02", "Props/SM_Prop_Corpse_04", "Props/SM_Prop_Corpse_05", "Props/SM_Prop_Corpse_06", "Props/SM_Prop_Corpse_07", "Props/SM_Prop_Corpse_08" };
// (the pack's Env_Bones are a giant's: not for a floor people walk on)
var bones = new[] { "Props/SM_Prop_Skull_Pile_01", "Props/SM_Prop_Skull_Pile_02", "Props/SM_Prop_Skull_Pile_03", "Props/SM_Prop_Bone_Pile_01", "Props/SM_Prop_Bone_01", "Props/SM_Prop_Bone_02", "Props/SM_Prop_Bone_03", "Props/SM_Prop_Skull_01", "Props/SM_Prop_Skull_04" };
var urns = new[] { "Props/SM_Prop_Urn_01", "Props/SM_Prop_Urn_02", "Props/SM_Prop_Urn_03", "Props/SM_Prop_Urn_Damaged_01" };
string P(string[] of) => DF + of[propRng.Next(of.Length)] + ".prefab";

for (var i = 0; i < rooms.Count; i++)
{
    var r = rooms[i]; var mid = Mid(i); var entry = EntryOf(i);
    var w = r.x1 - r.x0; var dz = r.z1 - r.z0;
    var slots = WallSlots(i);
    var before = placed;
    // the wall the room is come in by is behind the players; the one across from it is where a room's centerpiece stands
    var far = i < doors.Length ? doors[i] : mid + (mid - entry);
    var ahead = (mid - entry); ahead.y = 0f; ahead = ahead.sqrMagnitude > 0.01f ? ahead.normalized : UnityEngine.Vector3.forward;
    if (UnityEngine.Mathf.Abs(ahead.x) > UnityEngine.Mathf.Abs(ahead.z)) ahead = new UnityEngine.Vector3(UnityEngine.Mathf.Sign(ahead.x), 0f, 0f); else ahead = new UnityEngine.Vector3(0f, 0f, UnityEngine.Mathf.Sign(ahead.z));
    var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, ahead);
    var depth = UnityEngine.Mathf.Abs(ahead.x) > 0.5f ? w : dz;      // the room's length the way it is walked
    var across = UnityEngine.Mathf.Abs(ahead.x) > 0.5f ? dz : w;
    var back = mid + ahead * (depth / 2f - 2.2f);                       // by the far wall
    var yawIn = UnityEngine.Quaternion.LookRotation(-ahead).eulerAngles.y; // facing the players as they come in

    if (i == 0)
    {
        // where the players arrive: the great door they came in by behind them (in the place of that wall piece)
        var behind = pieces.Where(p => p.door < 0 && p.tall && RoomAt(p.mid.x + p.inward.x, p.mid.z + p.inward.z) == i).OrderBy(p => (p.mid - (entry - ahead * 5f)).magnitude).FirstOrDefault();
        if (behind.piece)
        {
            var full = behind.piece.Find("Full");
            for (var k = full.childCount - 1; k >= 0; k--) UnityEngine.Object.DestroyImmediate(full.GetChild(k).gameObject);
            DarkenAll(Put(DF + "Buildings/SM_Bld_Wall_Door_Large_01.prefab", behind.mid, UnityEngine.Mathf.Abs(behind.inward.x) > 0.5f ? 90f : 0f, One(1f), full), stoneTint, "Wall");
        }
    }
    switch (r.kind)
    {
        case "gate":
        {
            Corners(i, true);
            Scatter(i, 3, () => P(rubble), 1.2f, 1.2f);
            Scatter(i, 2, () => P(corpses), 1f, 1f);
            Stand(i, DF + "Props/SM_Prop_Barricade_01.prefab", mid + side * (across / 2f - 3f) + ahead * 1f, yawIn + 75f, 1.1f, 1.6f, 3f, 1.2f);
            Stand(i, DF + "Props/SM_Prop_Cage_01.prefab", mid - side * (across / 2f - 2.5f) - ahead * 2f, 30f, 1f, 1.2f, 1.6f, 1.6f);
            break;
        }
        case "guard":
        {
            // a guardroom: bunks along the walls, a table with the watch's supper, chests, a rack of spears' worth of crates
            var k = 0;
            foreach (var s in slots)
            {
                var at = s.at + s.n * 1.3f;
                if (k++ % 2 == 0) { if (Stand(i, DF + "Props/SM_Prop_Bed_01.prefab", at, s.yaw + 90f, 1.15f, 1.5f, 3f, 1.4f, 1.8f)) continue; }
                else Stand(i, DF + "Props/" + Pick("SM_Prop_Chest_01", "SM_Prop_Cupboard_01", "SM_Prop_Crate_01") + ".prefab", s.at + s.n * 1.1f, s.yaw, 1.2f, 1f, 1.6f, 1f, 1.6f);
            }
            var table = mid + side * (across / 4f);
            if (Stand(i, DF + "Props/SM_Prop_Table_02.prefab", table, 0f, 1.3f, 1.6f, 2.2f, 2.2f))
            {
                foreach (var item in new[] { "SM_Prop_Food_01", "SM_Prop_Goblet_01", "SM_Prop_Plate_01", "SM_Prop_Candle_01" }) Prop(DF + "Props/" + item + ".prefab", table + V((PR() - 0.5f) * 1.2f, (PR() - 0.5f) * 1.2f), PR() * 360f, 1.1f, 1.3f);
                PointLight(table + UnityEngine.Vector3.up * 2.2f, warm, 7f, 1.4f, fxRoot);
                for (var c = 0; c < 3; c++) { var ca = table + UnityEngine.Quaternion.Euler(0f, c * 120f + 20f, 0f) * UnityEngine.Vector3.forward * 1.9f; Prop(DF + "Props/SM_Prop_Chair_0" + Pick(1, 3, 4) + ".prefab", ca, UnityEngine.Quaternion.LookRotation(table - ca).eulerAngles.y, 1.15f); }
            }
            Torches(i, 2);
            FlankExit(i);
            break;
        }
        case "cells":
        {
            // a cell block: a cage against every wall piece, some with their last tenant, chains and shackles between
            foreach (var s in slots)
            {
                var at = s.at + s.n * 1.4f;
                if (!Free(i, at, 1.1f, 1.5f)) continue;
                Prop(DF + "Props/SM_Prop_Cage_01.prefab", at, s.yaw, 1.35f);
                if (propRng.Next(3) > 0) Prop(DF + "Props/SM_Prop_Corpse_Prisoner_0" + (1 + propRng.Next(5)) + ".prefab", at, s.yaw + PR() * 60f - 30f, 1f, 0.05f);
                Block(at, new UnityEngine.Vector3(2.2f, 2f, 2.2f), s.yaw); Take(at, 1.3f);
                var sh = Put(DF + "Props/SM_Prop_Shackles_Wall_01.prefab", s.at + s.n * 0.4f + UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, s.n) * 2f, s.yaw, One(1.4f), props);
                if (sh) sh.transform.position += UnityEngine.Vector3.up * 1.7f;
            }
            Scatter(i, 3, () => DF + "Props/SM_Prop_Chain_Pile_0" + (1 + propRng.Next(2)) + ".prefab", 1.2f, 0.7f, 0f, 1.2f);
            Scatter(i, 2, () => P(bones), 1.1f, 0.6f, 0f, 1.2f);
            Torches(i, 2);
            break;
        }
        case "torture":
        {
            Stand(i, DF + "Props/SM_Prop_Stretching_Rack_01.prefab", mid + side * (across / 4f), yawIn + 90f, 1.25f, 2.2f, 2.6f, 4f);
            Stand(i, DF + "Props/SM_Prop_Torture_Device_01.prefab", mid - side * (across / 4f) + ahead * 2f, yawIn, 1.3f, 1.6f, 2.4f, 1.8f);
            Stand(i, DF + "Props/SM_Prop_Boiling_Oil_01.prefab", back - side * (across / 4f), yawIn, 1f, 2.2f, 3f, 3f);
            Stand(i, DF + "Props/SM_Prop_Table_01.prefab", back + side * (across / 4f), yawIn, 1.3f, 1.6f, 2.6f, 1.4f);
            Prop(DF + "Props/SM_Prop_Surgical_Tool_01.prefab", back + side * (across / 4f), PR() * 360f, 1.2f, 1.3f);
            foreach (var s in slots) if (propRng.Next(3) == 0) Stand(i, DF + "Props/" + Pick("SM_Prop_Cage_02", "SM_Prop_Cage_03", "SM_Prop_Head_Spike_01", "SM_Prop_Corpse_Spike_01") + ".prefab", s.at + s.n * 1.2f, s.yaw, 1.2f, 0.9f, 1.2f, 1.2f, 1.6f);
            Scatter(i, 3, () => P(bones), 1.1f, 0.6f);
            Scatter(i, 2, () => DF + "Props/SM_Prop_Limb_0" + (1 + propRng.Next(4)) + ".prefab", 1.2f, 0.4f);
            Corners(i, false);
            Torches(i, 3);
            break;
        }
        case "pit":
        {
            // the oubliette: a pit of soul water in the middle, cages and the forgotten round it
            var pool = Put(DF + "Environment/SM_Env_Spirit_Pool_01.prefab", mid, 0f, new UnityEngine.Vector3(0.75f, 0.5f, 0.75f), props);
            Block(mid, new UnityEngine.Vector3(4.2f, 0.5f, 4.2f), 0f); Take(mid, 3.2f);
            PointLight(mid + UnityEngine.Vector3.up * 1.2f, ghostGreen, 12f, 2.6f, lights);
            for (var a = 0; a < 9; a++)
            {
                var ra = mid + UnityEngine.Quaternion.Euler(0f, a * 40f + PR() * 14f, 0f) * UnityEngine.Vector3.forward * (2.5f + PR() * 0.5f);
                Prop(DF + "Environment/SM_Env_Rubble_Brick_0" + (1 + propRng.Next(4)) + ".prefab", ra, PR() * 360f, 0.9f + PR() * 0.4f);
            }
            foreach (var s in slots) if (propRng.Next(2) == 0) Stand(i, DF + "Props/" + Pick("SM_Prop_Cage_01", "SM_Prop_Cage_03", "SM_Prop_Cage_01", "SM_Prop_Bone_Pile_01") + ".prefab", s.at + s.n * 1.6f, s.yaw, 1f, 1.4f, 2f, 2f, 1.6f);
            Scatter(i, 6, () => P(bones), 1.15f, 0.7f);
            Scatter(i, 3, () => P(rubble), 1.1f, 1.1f);
            Scatter(i, 2, () => DF + "Props/SM_Prop_Chain_Pile_0" + (1 + propRng.Next(2)) + ".prefab", 1.3f, 0.7f);
            Corners(i, true);
            Torches(i, 3);
            break;
        }
        case "chapel":
        {
            // a nave: pews either side of the aisle, candle stands at its head
            for (var t = 4f; t < depth - 6f; t += 3.2f)
                foreach (var sd in new[] { -1f, 1f })
                {
                    var at = entry + ahead * t + side * sd * (across / 4f + 0.6f);
                    if (!Free(i, at, 1.3f, 1.7f)) continue;
                    Ground(Put(DF + "Props/SM_Prop_Bench_01.prefab", at, yawIn, new UnityEngine.Vector3(1.6f, 1.1f, 1.2f), props));
                    Block(at, new UnityEngine.Vector3(3f, 0.8f, 1f), yawIn); Take(at, 1.4f);
                }
            foreach (var sd in new[] { -1f, 1f })
            {
                var at = mid + ahead * (depth / 2f - 3f) + side * sd * (across / 2f - 2.2f);
                if (Stand(i, DF + "Props/SM_Prop_Candle_Stand_02.prefab", at, 0f, 1.5f, 0.6f, 0.8f, 0.8f)) PointLight(at + UnityEngine.Vector3.up * 1.8f, warm, 7f, 1.3f, fxRoot);
            }
            Knights(i, 3);
            Scatter(i, 2, () => DF + "Props/SM_Prop_Coffin_01" + Pick("", "_Damaged_01") + ".prefab", 1.1f, 1.3f);
            Torches(i, 2);
            break;
        }
        case "ossuary":
        {
            // a charnel house: skulls and bones heaped against every wall, urns between
            foreach (var s in slots)
            {
                Stand(i, DF + "Props/SM_Prop_Bone_Pile_01.prefab", s.at + s.n * 1.3f, s.yaw + PR() * 40f - 20f, 1.25f, 1.5f, 2.6f, 1.8f, 1.4f);
                for (var k = 0; k < 2; k++) Prop(DF + "Props/SM_Prop_Skull_Pile_0" + (1 + propRng.Next(3)) + ".prefab", s.at + s.n * (0.8f + PR() * 1.4f) + UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, s.n) * (PR() * 4f - 2f), PR() * 360f, 1.4f);
            }
            Scatter(i, 4, () => P(urns), 1.3f, 0.6f, 0.9f);
            Scatter(i, 3, () => DF + "Props/SM_Prop_Coffin_01" + Pick("", "_Damaged_01") + ".prefab", 1.1f, 1.3f, 0f);
            Scatter(i, 4, () => P(bones), 1.2f, 0.6f);
            Corners(i, false);
            break;
        }
        case "crypt":
        {
            // rows of coffins on biers, candles, cobwebs in the corners
            for (var t = 3.5f; t < depth - 3f; t += 4f)
                for (var u = -across / 2f + 3f; u <= across / 2f - 3f; u += 3.4f)
                {
                    var at = entry + ahead * t + side * u;
                    if (!Free(i, at, 1.2f, 1.6f)) continue;
                    Prop(DF + "Props/SM_Prop_Coffin_01" + (propRng.Next(4) == 0 ? "_Damaged_01" : "") + ".prefab", at, yawIn + (propRng.Next(6) == 0 ? 25f : 0f), 1.15f, 0.02f);
                    Block(at, new UnityEngine.Vector3(1.4f, 0.8f, 2.6f), yawIn); Take(at, 1.4f);
                }
            foreach (var s in slots) if (propRng.Next(3) == 0) { var at = s.at + s.n * 1f; if (Stand(i, DF + "Props/SM_Prop_Candle_Stand_0" + Pick(1, 2, 3) + ".prefab", at, 0f, 1.4f, 0.5f, 0.7f, 0.7f, 1.4f)) PointLight(at + UnityEngine.Vector3.up * 1.7f, warm, 6f, 1.2f, fxRoot); }
            Scatter(i, 3, () => P(urns), 1.3f, 0.6f, 0.9f);
            Scatter(i, 2, () => P(bones), 1.1f, 0.6f);
            Corners(i, false);
            break;
        }
        case "relics":
        {
            // a reliquary: a shrine's worth of relics on plinths round a font of soul water
            Put(DF + "Environment/SM_Env_Spirit_Pool_01.prefab", mid, 0f, new UnityEngine.Vector3(0.5f, 0.5f, 0.5f), props);
            Block(mid, new UnityEngine.Vector3(2.8f, 0.5f, 2.8f), 0f); Take(mid, 2.4f);
            PointLight(mid + UnityEngine.Vector3.up * 1.2f, new UnityEngine.Color(0.65f, 0.3f, 1f), 14f, 2.6f, lights);
            for (var a = 0; a < 6; a++)
            {
                var at = mid + UnityEngine.Quaternion.Euler(0f, a * 60f + 30f, 0f) * UnityEngine.Vector3.forward * UnityEngine.Mathf.Min(w, dz) * 0.3f;
                if (!Free(i, at, 0.8f, 1.6f)) continue;
                Prop(DF + "Props/SM_Prop_Plinth_01.prefab", at, 0f, 1.1f);
                Prop(DF + "Props/" + Pick("SM_Prop_Relic_01", "SM_Prop_Crystal_01", "SM_Prop_Skull_03", "SM_Prop_Urn_04", "SM_Prop_Crystal_02") + ".prefab", at, PR() * 360f, 1.4f, 0.9f);
                Block(at, new UnityEngine.Vector3(1.1f, 1.6f, 1.1f), 0f); Take(at, 0.9f);
            }
            Knights(i, 2);
            Scatter(i, 4, () => P(urns), 1.3f, 0.6f, 0.9f);
            Scatter(i, 4, () => P(bones), 1.2f, 0.6f);
            Corners(i, true);
            break;
        }
        case "arms":
        {
            Knights(i, 1);
            Runner(i);
            FlankExit(i);
            break;
        }
        case "feast":
        {
            // long tables down both sides, benches, the feast still on them
            var feast = new[] { "SM_Prop_Food_01", "SM_Prop_Food_02", "SM_Prop_Food_03", "SM_Prop_Food_04", "SM_Prop_Goblet_01", "SM_Prop_Goblet_02", "SM_Prop_Plate_01", "SM_Prop_Plate_02" };
            foreach (var sd in new[] { -1f, 1f })
                for (var t = 6f; t < depth - 8f; t += 8.5f)
                {
                    var at = entry + ahead * t + side * sd * (across / 2f - 6f);
                    if (!Free(i, at, 2.6f, 2f)) continue;
                    var ty = UnityEngine.Quaternion.LookRotation(ahead).eulerAngles.y + 90f;
                    Prop(DF + "Props/SM_Prop_Table_03.prefab", at - ahead * 1.95f, ty, 1.15f); Prop(DF + "Props/SM_Prop_Table_03.prefab", at + ahead * 1.95f, ty, 1.15f);
                    foreach (var bs in new[] { -1.5f, 1.5f }) { Put(DF + "Props/SM_Prop_Bench_01.prefab", at - ahead * 1.95f + side * bs, ty, new UnityEngine.Vector3(2f, 1f, 1f), props); Put(DF + "Props/SM_Prop_Bench_01.prefab", at + ahead * 1.95f + side * bs, ty, new UnityEngine.Vector3(2f, 1f, 1f), props); }
                    Block(at, new UnityEngine.Vector3(8f, 1f, 3.8f), ty); Take(at, 4.2f);
                    for (var k = 0; k < 5; k++) Prop(DF + "Props/" + feast[propRng.Next(feast.Length)] + ".prefab", at + ahead * (PR() * 6.4f - 3.2f) + side * ((PR() - 0.5f) * 0.8f), PR() * 360f, 1.1f, 0.95f);
                    var cs = Prop(HM + "SM_Prop_Candle_Stand_02.prefab", at, PR() * 360f, 1.6f, 0.95f);
                    PointLight(at + UnityEngine.Vector3.up * 2.4f, warm, 7f, 1.3f, fxRoot);
                }
            Knights(i, 2);
            Runner(i);
            Corners(i, true);
            Scatter(i, 3, () => DF + "Props/SM_Prop_Chair_01_Damaged_01.prefab", 1.1f, 0.7f);
            break;
        }
        case "throne":
        {
            // the hollow king's seat: the throne on its dais at the far wall, the great knights, the biggest fires
            var seat = mid + ahead * (depth / 2f - 3f);
            var th = Prop(DF + "Props/SM_Prop_Throne_01.prefab", seat, yawIn, 2.6f, 0.3f);
            Block(seat, new UnityEngine.Vector3(4.4f, 3f, 2.8f), yawIn); Take(seat, 3.4f);
            foreach (var sd in new[] { -1f, 1f })
            {
                var at = seat + side * sd * 7f;
                Prop(DF + "Props/SM_Prop_Statue_0" + Pick(1, 3) + ".prefab", at, yawIn, 1.9f); Block(at, new UnityEngine.Vector3(1.4f, 2.5f, 1.4f), 0f); Take(at, 1.2f);
                Ghostfire(i, (seat + side * sd * 3.8f - ahead * 1.5f).x, (seat + side * sd * 3.8f - ahead * 1.5f).z, true, true);
            }
            Runner(i);
            Knights(i, 2);
            Corners(i, true);
            Scatter(i, 5, () => DF + "Props/SM_Prop_Skull_Pile_0" + (1 + propRng.Next(3)) + ".prefab", 1.3f, 0.7f);
            break;
        }
        case "arena":
        {
            // a guardian's room: kept clear for the fight, fires in the corners and by the walls, the fallen at the edges
            Corners(i, true);
            foreach (var s in slots) if (propRng.Next(4) == 0) Ghostfire(i, (s.at + s.n * 1.6f).x, (s.at + s.n * 1.6f).z, false);
            if (!r.open) Knights(i, 3);
            foreach (var s in slots) if (propRng.Next(3) == 0) Stand(i, P(propRng.Next(2) == 0 ? rubble : bones), s.at + s.n * (1.4f + PR()), PR() * 360f, 1.2f, 1f, 0f, 0f, 1.6f);
            break;
        }
        case "corridor":
        {
            Torches(i, 1);
            Scatter(i, 2, () => P(rubble), 1.1f, 1f);
            Scatter(i, 2, () => P(corpses), 1f, 1f);
            FlankExit(i);
            break;
        }
        case "yard":
        {
            // an open ward: what a siege left behind
            var big = new[] { ("Vehicles/SM_Veh_Catapult_01", 3.6f, 4f, 7f), ("Props/SM_Prop_Tent_02", 2.6f, 4.6f, 2.6f), ("Props/SM_Prop_Tent_03", 3.2f, 5.6f, 5.6f), ("Props/SM_Prop_Ballista_01", 2.4f, 3.6f, 4.2f), ("Props/SM_Prop_Scaffolding_01", 3f, 5.7f, 2.8f), ("Vehicles/SM_Veh_Arrow_Launcher_01", 2.4f, 3.4f, 4.3f), ("Props/SM_Prop_Shelter_01", 3.8f, 7.2f, 4.2f) };
            var made = 0; var tries = 0;
            var want = UnityEngine.Mathf.RoundToInt(w * dz / 170f);
            while (made < want && tries++ < 300)
            {
                var b = big[propRng.Next(big.Length)];
                var at = V(r.x0 + 4f + PR() * (w - 8f), r.z0 + 4f + PR() * (dz - 8f));
                if (Stand(i, DF + b.Item1 + ".prefab", at, PR() * 360f, 1f, b.Item2, b.Item3, b.Item4, 3f)) made++;
            }
            Scatter(i, UnityEngine.Mathf.RoundToInt(w * dz / 260f), () => DF + "Environment/SM_Env_Tree_Dead_0" + (1 + propRng.Next(2)) + ".prefab", 0.55f, 1.6f, 1.4f, 3f);
            Scatter(i, UnityEngine.Mathf.RoundToInt(w * dz / 200f), () => DF + "Props/SM_Prop_Barricade_0" + (1 + propRng.Next(2)) + ".prefab", 1.2f, 1.4f, 2.2f);
            Scatter(i, UnityEngine.Mathf.RoundToInt(w * dz / 240f), () => DF + "Props/" + Pick("SM_Prop_Corpse_Spike_01", "SM_Prop_Corpse_Spike_02", "SM_Prop_Head_Spike_01", "SM_Prop_Head_Spike_02") + ".prefab", 1.2f, 0.7f, 0.8f);
            Scatter(i, UnityEngine.Mathf.RoundToInt(w * dz / 150f), () => P(rubble), 1.2f, 1.1f);
            Scatter(i, UnityEngine.Mathf.RoundToInt(w * dz / 200f), () => P(corpses), 1f, 1f);
            Scatter(i, 3, () => DF + "Props/SM_Prop_Crate_01.prefab", 1.6f, 0.7f, 1f);
            Corners(i, true);
            break;
        }
        case "walk":
        {
            // a wall walk: baskets of arrows and oil by the parapet, a brazier now and then
            var k = 0;
            foreach (var s in slots)
            {
                k++;
                if (k % 3 == 0) Ghostfire(i, (s.at + s.n * 1.4f).x, (s.at + s.n * 1.4f).z, false);
                else if (propRng.Next(2) == 0) Stand(i, DF + "Props/" + Pick("SM_Prop_Arrow_Basket_01", "SM_Prop_Crate_01", "SM_Prop_Cannonball_01", "SM_Prop_Barricade_02") + ".prefab", s.at + s.n * 1.2f, s.yaw, 1.3f, 0.7f, 0.9f, 0.9f, 1.5f);
            }
            Scatter(i, 2, () => P(corpses), 1f, 1f, 0f, 1.2f);
            break;
        }
        case "top":
        {
            // a tower's top: a siege engine trained over the wall, shot and baskets, a flag
            Stand(i, DF + Pick("Props/SM_Prop_Ballista_01", "Vehicles/SM_Veh_Cannon_01", "Vehicles/SM_Veh_Arrow_Launcher_01") + ".prefab", mid + side * (across / 4f) + ahead * (depth / 6f), yawIn + 180f + 40f, 1f, 2.4f, 3.6f, 4.2f);
            if (w * dz > 350f) Stand(i, DF + Pick("Props/SM_Prop_Ballista_01", "Vehicles/SM_Veh_Catapult_01", "Props/SM_Prop_Boiling_Oil_01") + ".prefab", mid - side * (across / 4f) - ahead * (depth / 6f), yawIn - 60f, 1f, 3f, 3.8f, 5f);
            foreach (var s in slots) if (propRng.Next(3) == 0) Stand(i, DF + "Props/" + Pick("SM_Prop_Arrow_Basket_01", "SM_Prop_Crate_01", "SM_Prop_Cannonball_01", "SM_Prop_Cage_03") + ".prefab", s.at + s.n * 1.2f, s.yaw, 1.3f, 0.7f, 0.9f, 0.9f, 1.5f);
            Scatter(i, 2, () => P(corpses), 1f, 1f);
            Scatter(i, 2, () => P(rubble), 1.1f, 1f);
            Corners(i, w * dz > 350f);
            break;
        }
    }
    // what every room of an old keep has lying about, by its size (never on the way through)
    if (r.kind != "arena" && r.kind != "throne")
    {
        Scatter(i, UnityEngine.Mathf.RoundToInt(w * dz / 70f), () => DF + "Environment/SM_Env_Rubble_Brick_0" + (1 + propRng.Next(4)) + ".prefab", 0.9f, 0.5f);
        if (!r.open) Scatter(i, UnityEngine.Mathf.RoundToInt(w * dz / 90f), () => P(bones), 1.2f, 0.5f);
    }
    log.AppendLine("room " + i + " " + r.name + " (" + r.kind + ") placed " + (placed - before));
}

// banners on the inner faces of tall walls, moonbeams through the windows on the moon's side
var bannerRng = new System.Random(19 + seed);
void Banner(UnityEngine.Transform piece, UnityEngine.Vector3 mid, UnityEngine.Vector3 inward, bool crimson)
{
    var full = piece.Find("Full"); if (!full) return;
    var path = crimson ? AE + (bannerRng.Next(2) == 0 ? "SM_Prop_Banner_01_A" : "SM_Prop_Banner_02_A") + ".prefab" : DF + "Props/SM_Prop_Banner_04.prefab";
    var at = mid + inward * 0.45f;
    var yaw = UnityEngine.Quaternion.LookRotation(-inward).eulerAngles.y + 180f;
    var b = Put(path, at, yaw, One(crimson ? 1.9f : 1.3f), full, true);
    if (!b) return;
    var rs = b.GetComponentsInChildren<UnityEngine.Renderer>();
    var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
    b.transform.position += UnityEngine.Vector3.up * (origin.y + 5.6f - bb.max.y);
}
foreach (var p in pieces.Where(p => p.tall && p.door < 0))
{
    var roll = bannerRng.Next(10);
    if (roll < 3) Banner(p.piece, p.mid, p.inward, true);
    else if (roll < 4) Banner(p.piece, p.mid, p.inward, false);
    if (!p.outer && bannerRng.Next(5) == 0) Banner(p.piece, p.mid, -p.inward, true);
}
var shafts = 0;
var moon = UnityEngine.Quaternion.Euler(floor.SunAngles) * UnityEngine.Vector3.forward;
var moonFlat = new UnityEngine.Vector3(moon.x, 0f, moon.z).normalized;
foreach (var p in pieces.Where(p => p.tall && p.outer && p.door < 0))
{
    var full = p.piece.Find("Full");
    var name = full && full.childCount > 0 ? full.GetChild(0).name : "";
    if (!name.Contains("Window") || UnityEngine.Vector3.Dot(p.inward, moonFlat) < 0.35f) continue;
    var s = new UnityEngine.GameObject("Moonbeam"); s.transform.SetParent(full, false);
    s.transform.position = root.transform.TransformPoint(p.mid + p.inward * 0.35f + UnityEngine.Vector3.up * 3.4f);
    s.transform.rotation = UnityEngine.Quaternion.LookRotation(moon, UnityEngine.Vector3.up);
    var shaft = s.AddComponent<TowerLightShaft>();
    shaft.Width = 1.3f; shaft.Height = 2.2f; shaft.Length = 3.4f / UnityEngine.Mathf.Max(0.3f, -moon.y) + 1.5f; shaft.Spread = 1.35f;
    shaft.Tint = new UnityEngine.Color(floor.SunColor.r, floor.SunColor.g, floor.SunColor.b, 0.10f);
    shafts++;
}
log.AppendLine("moonbeams " + shafts);

// ---- what is under and round the rooms ----
float minX = rooms.Min(r => r.x0), maxX = rooms.Max(r => r.x1), minZ = rooms.Min(r => r.z0), maxZ = rooms.Max(r => r.z1);
var voidPlane = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane);
voidPlane.name = "Void"; UnityEngine.Object.DestroyImmediate(voidPlane.GetComponent<UnityEngine.Collider>());
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(voidPlane, scene);
voidPlane.transform.SetParent(root.transform, false);
voidPlane.transform.localPosition = new UnityEngine.Vector3((minX + maxX) / 2f, raised ? -14f : -0.3f, (minZ + maxZ) / 2f);
voidPlane.transform.localScale = new UnityEngine.Vector3(60f, 1f, 60f);
// indoors a cut wall shows darkness, never the sky; under the wall walks the mist the towers stand in
var voidMat = OwnMat("Void", raised ? new UnityEngine.Color(floor.FogColor.r * 1.6f, floor.FogColor.g * 1.6f, floor.FogColor.b * 1.6f) : new UnityEngine.Color(0.018f, 0.016f, 0.026f), UnityEngine.Color.black, 0f, true);
voidPlane.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = voidMat;
voidPlane.GetComponent<UnityEngine.MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
if (raised)
{
    // the walls and towers the walks stand on: three courses of the tall wall under every outer parapet, down into the mist
    var under = Group("Under", root.transform);
    foreach (var p in pieces.Where(p => p.outer && !p.tall))
        for (var c = 1; c <= 3; c++)
        {
            var wgo = Put(DF + "Buildings/" + plainWalls[wallRng.Next(plainWalls.Length)] + ".prefab", p.mid, UnityEngine.Mathf.Abs(p.inward.x) > 0.5f ? 90f : 0f, One(1f), under);
            DarkenAll(wgo, stoneTint, "Wall");
            Ground(wgo, -6f * c);
            if (wgo) foreach (var rr in wgo.GetComponentsInChildren<UnityEngine.Renderer>()) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
    while (made < r.spots && tries++ < 1500)
    {
        var x = r.x0 + 2.5f + (float)spotRng.NextDouble() * (r.x1 - r.x0 - 5f);
        var z = r.z0 + 2.5f + (float)spotRng.NextDouble() * (r.z1 - r.z0 - 5f);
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
var last = rooms.Count - 1;
var bossAt = Mid(last) + (Mid(last) - entries[last]).normalized * UnityEngine.Mathf.Min(4f, (Mid(last) - entries[last]).magnitude * 0.3f);
var bossPoint = new UnityEngine.GameObject("Boss Point"); bossPoint.transform.SetParent(root.transform, false);
bossPoint.transform.position = W(bossAt);
bossPoint.transform.rotation = UnityEngine.Quaternion.LookRotation((entries[last] - bossAt).normalized);
floor.BossPoint = bossPoint.transform;
if (anyTall) root.AddComponent<TowerCutaway>();

// ---- monster templates, hidden: floor 4's looks, and band 1's so any part can be tried in it ----
var templates = new UnityEngine.GameObject("Templates").transform; templates.SetParent(root.transform, false);
templates.gameObject.SetActive(false);
floor.Templates = templates;
var models = new[] { "home-bunny", "ravebridge-goblin", "ravebridge-skeleton", "ravebridge-tormented-soul", "kyojin-ninja", "home-cow", "ironhill-lord-quackers", "ironhill-dragon-green", "ironhill-dragon-purple", "ironhill-dragon-white", "ironhill-dragon-blue", "atria-gladiator", "eldara-elven-soldier" };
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

// a render of every room for tower-capture2.cs: from above its near side, looking at its middle
{
    var shots = new System.Text.StringBuilder();
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    for (var i = 0; i < rooms.Count; i++)
    {
        var r = rooms[i]; var m = Mid(i); var d = r.z1 - r.z0; var wd = r.x1 - r.x0; var size = UnityEngine.Mathf.Max(d, wd);
        shots.AppendLine(key.ToLowerInvariant() + "-" + i + " " + m.x.ToString(inv) + " " + (12f + size * 0.75f).ToString(inv) + " " + (r.z0 - 3f - size * 0.12f).ToString(inv) + " " + m.x.ToString(inv) + " 0 " + (m.z - d * 0.1f).ToString(inv));
    }
    System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-citadel-shots.txt"), shots.ToString());
}
var scenePath = folder + "/" + sceneName + ".unity";
TowerPlaceEdits.AfterBuild(scene, scenePath, log);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath);
UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(main);
log.AppendLine("saved " + scenePath);
} catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-citadel-build.txt"), log.ToString());
return null;
