// The tribute people in the tower towns (v0.9.8.2a, the owner 2026-12-03: "a few more references to players that has been
// really helpful throughout the years"). Adds them to the town scenes that are already built, without rebuilding a
// town: each town's build script has the same Person line, so a rebuild keeps them. Safe to run again: a person with
// the same key (and their lamp) is replaced. Saves only the tower town scenes it opens; the open scene is left alone.
// Ravenfall > Tower Places writes the new people into tools/tower/layouts/*.edits.json as hand edits when the scenes
// save; this puts those files back as they were at the end, as the build scripts make these people (a rebuild would
// get them twice).
//   unity command eval_file --file tools/tower/tower-add-tributes.cs
// The people, their places (town-local x, z; the build scripts use the same) and the point they face:
var tributes = new (string town, string key, string look, float x, float z, float faceX, float faceZ, float scale)[]
{
    ("Mossgate",   "madgarou",  "SM_Chr_Merchant_01",      16.8f,  -0.2f,  0f,    0f,   1f),    // Old Madgarou, the lamplighter, on the east lane
    ("Rimeholt",   "lenszel",   "SM_Chr_FortuneTeller_01", -6.2f, -22.2f,  0f,  -32f,   1f),    // Lenszel, facing the road in from the arrival
    ("Galewharf",  "trip",      "SM_Chr_Rider_01",        -11.0f, -16.5f,  0f,  -16f,   1f),    // Trip the First, back from somewhere far
    ("Galewharf",  "menidalf",  "SM_Chr_Hermit_01",        -2.5f,  30.0f,  0f,    0f,   1f),    // Menidalf the Wandering, by the north gate
    ("Lingerwick", "dave",      "SM_Chr_Monk_01",          25.8f,   6.2f,  0f,    0f,   1f),    // Dusty Dave, a ghost among his books
    ("Bellowsend", "cyberjoel", "Chr_Nomad_Male_02",      -14.0f, -23.5f,  0f,  -10f,   1f),    // Cyber Joel, a human tinkerer among dwarves
    ("Mistwillow", "judge",     "SM_Chr_Generic_Male_01", -19.8f,   8.1f, -7f,    8f,   1f),    // RavenMMO, the Retired Judge
};
var packs = new System.Collections.Generic.Dictionary<string, string>
{
    ["Bellowsend"] = "Assets/PolygonDungeonRealms/Prefabs/Characters/",
    ["Mistwillow"] = "Assets/Synty/PolygonSamuraiEmpire/Prefabs/Characters/",
};
var idle = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.RuntimeAnimatorController>("Assets/Animations/Barkeep.controller");
var log = new System.Text.StringBuilder();
// the place editor's hand edits files, to put back after the scenes save (see the top)
var editsBefore = new System.Collections.Generic.Dictionary<string, string>();
foreach (var townName in tributes.Select(t => t.town).Distinct())
{
    var file = "tools/tower/layouts/Tower_" + townName + ".edits.json";
    editsBefore[file] = System.IO.File.Exists(file) ? System.IO.File.ReadAllText(file) : null;
}
float Facing(float x, float z, float fx, float fz) => UnityEngine.Mathf.Atan2(fx - x, fz - z) * UnityEngine.Mathf.Rad2Deg;

foreach (var townName in tributes.Select(t => t.town).Distinct())
{
    var path = "Assets/Scenes/Tower/Tower_" + townName + ".unity";
    var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Additive);
    try
    {
        UnityEngine.Physics.SyncTransforms();
        var root = scene.GetRootGameObjects().FirstOrDefault(r => r.GetComponent<TowerTown>());
        if (!root) { log.AppendLine(townName + ": no town"); continue; }
        var origin = root.transform.position;
        var people = root.transform.Find("People");
        // an existing person: the copy for the older towns, the talk settings and the lamp for all
        var template = people.GetComponentsInChildren<IslandNpc>(true).FirstOrDefault();
        UnityEngine.Light lamp = null;
        foreach (var l in root.GetComponentsInChildren<UnityEngine.Light>(true))
        {
            var d = l.transform.position - template.transform.position; d.y = 0f;
            if (d.magnitude < 0.5f && (lamp == null || l.transform.position.y < lamp.transform.position.y)) lamp = l;
        }
        foreach (var t in tributes.Where(t => t.town == townName))
        {
            // again: away with the old one
            foreach (UnityEngine.Transform p in people.Cast<UnityEngine.Transform>().ToList()) if (p.name == t.key) UnityEngine.Object.DestroyImmediate(p.gameObject);
            foreach (var l in root.GetComponentsInChildren<UnityEngine.Light>(true).Where(l => l.name == "Lamp - " + t.key).ToList()) UnityEngine.Object.DestroyImmediate(l.gameObject);

            var at = origin + new UnityEngine.Vector3(t.x, 0f, t.z);
            if (UnityEngine.Physics.Raycast(at + UnityEngine.Vector3.up * 40f, UnityEngine.Vector3.down, out var hit, 80f, ~0, UnityEngine.QueryTriggerInteraction.Ignore)) at = hit.point;
            else log.AppendLine(t.key + ": no ground");
            UnityEngine.GameObject go;
            if (packs.TryGetValue(townName, out var pack))
            {
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(pack + t.look + ".prefab");
                if (!prefab) { log.AppendLine(t.key + ": no model " + t.look); continue; }
                go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
                go.transform.SetParent(people, true);
                foreach (var a in go.GetComponentsInChildren<UnityEngine.Animator>(true)) { a.runtimeAnimatorController = idle; a.applyRootMotion = false; }
                var npc = go.AddComponent<IslandNpc>();
                UnityEditor.EditorUtility.CopySerialized(template, npc);
            }
            else
            {
                // the older towns copy a person and choose the look; Lingerwick's are ghosts
                go = UnityEngine.Object.Instantiate(template.gameObject, people);
                UnityEngine.Material ghost = null;
                if (townName == "Lingerwick")
                    foreach (UnityEngine.Transform c in template.transform)
                        if (c.name.StartsWith("SM_Chr_") && c.gameObject.activeSelf) ghost = c.GetComponentInChildren<UnityEngine.Renderer>(true)?.sharedMaterial;
                var found = false;
                foreach (UnityEngine.Transform c in go.transform)
                {
                    if (!c.name.StartsWith("SM_Chr_")) continue;
                    var on = c.name == t.look;
                    c.gameObject.SetActive(on);
                    found |= on;
                    if (on && ghost) foreach (var r in c.GetComponentsInChildren<UnityEngine.Renderer>(true)) { var ms = r.sharedMaterials; for (var i = 0; i < ms.Length; i++) ms[i] = ghost; r.sharedMaterials = ms; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                }
                if (!found) log.AppendLine(t.key + ": no look " + t.look);
            }
            go.name = t.key;
            go.transform.position = at;
            go.transform.rotation = UnityEngine.Quaternion.Euler(0f, Facing(t.x, t.z, t.faceX, t.faceZ), 0f);
            go.transform.localScale = UnityEngine.Vector3.one * t.scale;
            var me = go.GetComponent<IslandNpc>();
            me.Key = t.key;
            if (packs.ContainsKey(townName))
            {
                var b = new UnityEngine.Bounds(go.transform.position, UnityEngine.Vector3.zero);
                foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>()) b.Encapsulate(r.bounds);
                me.HeadHeight = b.size.y + 0.1f;
            }
            if (lamp)
            {
                var l = UnityEngine.Object.Instantiate(lamp.gameObject, lamp.transform.parent);
                l.name = "Lamp - " + t.key;
                l.transform.position = lamp.transform.position - template.transform.position + go.transform.position;
            }
            log.AppendLine(townName + ": " + t.key + " at " + (at - origin).ToString("F1") + (lamp ? " with lamp" : "") + " head " + me.HeadHeight.ToString("F2"));
        }
        if (townName == "Lingerwick")
        {
            // the square's clock (MidnightClock; for 7midnights, a patron), as the build script puts it
            var props = root.transform.Find("Props");
            foreach (var old in root.GetComponentsInChildren<MidnightClock>(true).ToList()) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Synty/PolygonHorrorMansion/Prefabs/Props/SM_Prop_Clock_01.prefab");
            var clock = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
            clock.transform.SetParent(props, true);
            clock.name = "Midnight Clock";
            clock.transform.rotation = UnityEngine.Quaternion.Euler(0f, 45f, 0f) * prefab.transform.localRotation;
            var at = origin + new UnityEngine.Vector3(-6.5f, 0f, -6.5f);
            clock.transform.position = at;
            var cb = new UnityEngine.Bounds(clock.transform.position, UnityEngine.Vector3.zero); var first = true;
            foreach (var r in clock.GetComponentsInChildren<UnityEngine.Renderer>()) { if (first) { cb = r.bounds; first = false; } else cb.Encapsulate(r.bounds); }
            clock.transform.position += new UnityEngine.Vector3(at.x - cb.center.x, origin.y - cb.min.y, at.z - cb.center.z);
            clock.AddComponent<MidnightClock>().Height = 2.9f;
            log.AppendLine("Lingerwick: the clock at " + (clock.transform.position - origin).ToString("F1"));
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
    }
    finally { UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true); }
}
// the place editor's files as they were before this run (see the top)
foreach (var kv in editsBefore)
{
    if (kv.Value == null) { if (System.IO.File.Exists(kv.Key)) System.IO.File.Delete(kv.Key); }
    else System.IO.File.WriteAllText(kv.Key, kv.Value);
}
return log.ToString();
