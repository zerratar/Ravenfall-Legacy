// Run with: unity command eval_file --file tools/easter-eggs/world-gags.cs (MainWorld open; edit mode for the final one)
//
// Makes Assets/Resources/EasterEggs/World Gags.prefab (local, as everything under Resources): the silly scenes of
// docs/easter-eggs.md, which SillySurprises puts in the world when the game starts. MainWorld is only read (ground
// heights, where the anvil and the fountain chicken are): it is never changed or saved. The pieces are built in a
// preview scene and saved as the prefab. Every scene is a WorldGag holding its pieces; signs get their words from
// Localization when they show (UI_GAG_SIGN_...). Rerun to rebuild; positions and sizes are in the list below.
//
// - Ironhill: a sheep standing on the forge-master's anvil, and a sign asking people to stop (bottle note 18)
// - Home: a seagull guarding a stolen sandwich on a DO NOT FEED THE SEAGULLS sign by the fishing spot (notes 9, 10)
// - Away: WANTED: ONE LEFT BOOT by the pirates' market (bottle note 16, the Old Boot odd find)
// - Heim: a skeleton who waited too long by his rod on the pier, BITING ANY MINUTE NOW; a fish in a scarf (note 32)
// - Kyo: Quackers, a little yellow duckling, bobbing in the sea by the hot spring (bottle note 19, the Quackers find)
// - Ravebridge: THERE IS NO COW LEVEL by the cow field gate (under the island, so it hides with it)
// - Home, Friday the 13th only: a black cat on the town hall square, BAD LUCK TODAY. PET THE CAT ANYWAY
// - Home, April 1st only: King Clucksworth, a hen in a big crown before the town hall, and ALL HAIL KING CLUCKSWORTH
// - Templates (hidden): the fish for the fish slap, the party hat and the cone for April 1st (2026-12-03: also RavenMMO
//   the Cow in a judge's wig, for the cow that gets around, and the confetti for the arena's upset)
// - Thank-yous (2026-12-03), shown whatever the setting says (WorldGag.Always): Madgarou's Lantern on Home's north-east
//   shore with its plaque, the Iron Cross and Wooden Cross signs at the crossroads, the fishing boat TJ54 by the ferry
//   dock, the Founders' Wall on the town hall plaza and the tavern's Thank You board (PatronBoard), and Thpathpa at
//   his own table in the tavern
var world = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (world.path != "Assets/Scenes/MainWorld.unity") return "open MainWorld first";
// works in play mode too (for trying placements: the game puts it in the world again with SillySurprises reloaded)

const string Animals = "Assets/Low Poly Animated Animals/- Prefabs/Animals/";
const string Board = "Assets/Polygonal Fantasy Pack/Environment Prefabs/Misc/Text Signboard 01.prefab";
const string Out = "Assets/Resources/EasterEggs/World Gags.prefab";
const float SeaLevel = -3.31f;
var missing = new System.Collections.Generic.List<string>();
var log = new System.Text.StringBuilder();
var preview = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var root = new UnityEngine.GameObject("World Gags");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, preview);
var font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Fonts/FOT-NewRodin Pro B SDF.asset");
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Resources/EasterEggs")) UnityEditor.AssetDatabase.CreateFolder("Assets/Resources", "EasterEggs");
// the sign board's face: its pack's own material has a shader this project does not have (it draws pink)
const string BoardFacePath = "Assets/Resources/EasterEggs/Sign Board Face.mat";
var boardFace = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(BoardFacePath);
if (!boardFace)
{
    boardFace = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));
    UnityEditor.AssetDatabase.CreateAsset(boardFace, BoardFacePath);
}
boardFace.SetColor("_BaseColor", new UnityEngine.Color(0.17f, 0.11f, 0.07f));
boardFace.SetFloat("_Smoothness", 0.1f);
UnityEditor.EditorUtility.SetDirty(boardFace);

// what is under a point in MainWorld, looked for from a little above the height it should be at (roofs and trees
// above are skipped that way)
UnityEngine.Vector3 Ground(float x, float y, float z)
{
    var ps = world.GetPhysicsScene();
    if (ps.Raycast(new UnityEngine.Vector3(x, y + 1.0f, z), UnityEngine.Vector3.down, out var hit, 5f, ~0, UnityEngine.QueryTriggerInteraction.Ignore)) return hit.point;
    missing.Add("no ground at " + x + ", " + y + ", " + z);
    return new UnityEngine.Vector3(x, y, z);
}
// "Parent/Name": a scene object by its name and its parent's
UnityEngine.Transform FindInWorld(string path)
{
    var parts = path.Split('/');
    var name = parts[parts.Length - 1];
    var parent = parts.Length > 1 ? parts[parts.Length - 2] : null;
    foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None))
        if (t.name == name && t.gameObject.scene == world && (parent == null || (t.parent && t.parent.name == parent))) return t;
    missing.Add("no " + path + " in MainWorld");
    return null;
}
UnityEngine.Bounds BoundsOf(UnityEngine.GameObject o)
{
    var rs = o.GetComponentsInChildren<UnityEngine.Renderer>();
    var b = rs.Length > 0 ? rs[0].bounds : new UnityEngine.Bounds(o.transform.position, UnityEngine.Vector3.zero);
    foreach (var r in rs) b.Encapsulate(r.bounds);
    return b;
}
WorldGag Gag(string key, string day = "", string island = "")
{
    var g = new UnityEngine.GameObject(key);
    g.transform.SetParent(root.transform, false);
    var gag = g.AddComponent<WorldGag>();
    gag.Key = key; gag.Day = day; gag.Island = island;
    gag.Texts = new TMPro.TextMeshPro[0]; gag.TextKeys = new string[0];
    return gag;
}
UnityEngine.GameObject Put(string path, UnityEngine.Transform parent, UnityEngine.Vector3 at, float yaw, float scale = 1f)
{
    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
    if (!prefab) { missing.Add(path); return null; }
    var o = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, parent);
    o.transform.SetPositionAndRotation(at, UnityEngine.Quaternion.Euler(0f, yaw, 0f));
    o.transform.localScale = UnityEngine.Vector3.one * scale;
    foreach (var c in o.GetComponentsInChildren<UnityEngine.Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
    return o;
}
// an animal from the Low Poly pack, in a holder of its own (its clips move its root): its own scripts off, a quiet
// receiver for its clips' sound events, and a state to hold
UnityEngine.GameObject Animal(string name, UnityEngine.Transform parent, UnityEngine.Vector3 at, float yaw, float scale, string state = null, bool still = false, string[] bools = null)
{
    var holder = new UnityEngine.GameObject(name);
    holder.transform.SetParent(parent, false);
    holder.transform.SetPositionAndRotation(at, UnityEngine.Quaternion.Euler(0f, yaw, 0f));
    holder.transform.localScale = UnityEngine.Vector3.one * scale;
    var o = Put(Animals + name + ".prefab", holder.transform, at, yaw, 1f);
    if (!o) return null;
    o.transform.localPosition = UnityEngine.Vector3.zero;
    o.transform.localRotation = UnityEngine.Quaternion.identity;
    o.transform.localScale = UnityEngine.Vector3.one;
    // the pack's prefabs hold a script that no longer exists: unpacked, so the missing one can be taken off
    UnityEditor.PrefabUtility.UnpackPrefabInstance(o, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
    foreach (var t in o.GetComponentsInChildren<UnityEngine.Transform>(true)) UnityEditor.GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
    foreach (var m in o.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true)) if (m) UnityEngine.Object.DestroyImmediate(m);
    // a navmesh agent would pull it to the nearest walkable ground (off the anvil); no physics or sounds either
    foreach (var a in o.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true)) UnityEngine.Object.DestroyImmediate(a);
    foreach (var a in o.GetComponentsInChildren<UnityEngine.Rigidbody>(true)) UnityEngine.Object.DestroyImmediate(a);
    foreach (var a in o.GetComponentsInChildren<UnityEngine.AudioSource>(true)) UnityEngine.Object.DestroyImmediate(a);
    var animator = o.GetComponentInChildren<UnityEngine.Animator>();
    if (animator)
    {
        animator.cullingMode = UnityEngine.AnimatorCullingMode.CullCompletely;
        animator.applyRootMotion = true; // the clips' own root movement stays a (tiny) motion instead of a jump
        animator.gameObject.AddComponent<MonkeyVoice>(); // the clips' AnimalSound events, answered quietly
        if (!string.IsNullOrEmpty(state) || bools != null)
        {
            var pose = animator.gameObject.AddComponent<SillyAnimalPose>();
            pose.State = state;
            pose.TrueBools = bools;
        }
        if (still) animator.enabled = false;
    }
    return holder;
}
// a standing sign board with words on it, facing yaw (the words face the board's +Z)
UnityEngine.GameObject Sign(WorldGag gag, UnityEngine.Vector3 at, float yaw, string textKey, float scale = 1.3f)
{
    var post = Put(Board, gag.transform, at - UnityEngine.Vector3.up * 0.04f, yaw, scale);
    if (!post) return null;
    UnityEngine.Transform face = null;
    foreach (var mf in post.GetComponentsInChildren<UnityEngine.MeshFilter>()) if (mf.name.EndsWith("Text")) face = mf.transform;
    if (!face) { missing.Add("no text face on the board"); return post; }
    var mb = face.GetComponent<UnityEngine.MeshFilter>().sharedMesh.bounds;
    face.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = boardFace;
    var label = new UnityEngine.GameObject("Words");
    label.transform.SetParent(face, false);
    var tmp = label.AddComponent<TMPro.TextMeshPro>();
    if (font) tmp.font = font;
    tmp.rectTransform.sizeDelta = new UnityEngine.Vector2(mb.size.x * 0.84f, mb.size.y * 0.82f);
    label.transform.localPosition = new UnityEngine.Vector3(mb.center.x, mb.center.y, mb.max.z + 0.006f);
    label.transform.localRotation = UnityEngine.Quaternion.Euler(0f, 180f, 0f);
    tmp.enableAutoSizing = true; tmp.fontSizeMin = 0.05f; tmp.fontSizeMax = 1.2f;
    tmp.alignment = TMPro.TextAlignmentOptions.Center;
    tmp.textWrappingMode = TMPro.TextWrappingModes.Normal;
    tmp.color = new UnityEngine.Color(0.97f, 0.91f, 0.74f);
    tmp.fontStyle = TMPro.FontStyles.Normal; // the font is the bold cut already
    tmp.lineSpacing = -12f;
    var field = typeof(Localization).GetField(textKey);
    tmp.text = field != null ? (string)field.GetValue(null) : textKey;
    var texts = new System.Collections.Generic.List<TMPro.TextMeshPro>(gag.Texts) { tmp };
    var keys = new System.Collections.Generic.List<string>(gag.TextKeys) { textKey };
    gag.Texts = texts.ToArray(); gag.TextKeys = keys.ToArray();
    return post;
}

// ---- Ironhill: a sheep on the anvil -----------------------------------------------------------------------------
{
    var gag = Gag("ironhill-sheep-on-the-anvil");
    var anvil = FindInWorld("Dwarf Hold/SM_Prop_Anvil_01");
    if (anvil)
    {
        var top = BoundsOf(anvil.gameObject);
        Animal("Sheep", gag.transform, new UnityEngine.Vector3(top.center.x, top.max.y - 0.03f, top.center.z), anvil.eulerAngles.y + 170f, 0.68f, "idle");
        log.AppendLine("sheep on the anvil at " + top.center + " top " + top.max.y);
    }
    Sign(gag, Ground(27.2f, 5.4f, 455.6f), 60f, "UI_GAG_SIGN_ANVIL", 1.15f);
}

// ---- Home: a seagull guarding a stolen sandwich on a sign by the fishing spot -------------------------------------
{
    var gag = Gag("home-seagull-sandwich");
    var post = Sign(gag, Ground(121.6f, -2.7f, 79.0f), 250f, "UI_GAG_SIGN_SEAGULLS", 1.35f);
    if (post)
    {
        // the board's top edge: the posts stick out above it a little, so the gull and its loot sit between them
        UnityEngine.Bounds face = BoundsOf(post);
        foreach (var mf in post.GetComponentsInChildren<UnityEngine.MeshRenderer>()) if (mf.name.EndsWith("Text")) face = mf.bounds;
        var top = new UnityEngine.Vector3(face.center.x, face.max.y + 0.01f, face.center.z);
        var side = post.transform.right;
        Animal("Seagul", gag.transform, top + side * 0.18f, 250f - 90f, 1.0f, "Sitting", false, new[] { "isSitting" });
        Put("Assets/Synty/PolygonFantasyVillage/Prefabs/Props/SM_Prop_Food_Sandwich_01.prefab", gag.transform, top - side * 0.2f, 230f, 0.7f);
    }
}

// ---- Away: wanted, one left boot ---------------------------------------------------------------------------------
{
    var gag = Gag("away-wanted-left-boot");
    Sign(gag, Ground(228.6f, -1.6f, -287.6f), 200f, "UI_GAG_SIGN_BOOT", 1.4f);
}

// ---- Heim: the skeleton who waited for a bite, and a fish in a scarf ----------------------------------------------
{
    var gag = Gag("heim-skeleton-fisher");
    Put("Assets/PolygonDungeon/Prefabs/Props/SM_Prop_Skeleton_01.prefab", gag.transform, Ground(-298.6f, -2f, -381.9f) + UnityEngine.Vector3.up * 0.02f, 95f, 0.95f);
    // the rod leans out over the water on the pier's east side
    var rod = Put("Assets/PolygonPirates/Prefabs/Props/SM_Prop_FishingRod_01.prefab", gag.transform, Ground(-297.5f, -2f, -382.2f) + UnityEngine.Vector3.up * 0.04f, 0f, 1f);
    if (rod) rod.transform.rotation = UnityEngine.Quaternion.FromToRotation(UnityEngine.Vector3.up, new UnityEngine.Vector3(0.85f, 0.55f, 0.25f).normalized);
    Sign(gag, Ground(-297.0f, -2f, -384.2f), 200f, "UI_GAG_SIGN_BITING", 1.0f);

    // a fish standing up in the half barrel on the shore, a scarf round its neck (bottle note 32: three scarves)
    var scarf = Gag("heim-fish-in-a-scarf");
    var bucket = FindInWorld("SM_Prop_Barrel_Half_01_Snow 3");
    if (bucket)
    {
        var bb = BoundsOf(bucket.gameObject);
        // lying on the rim on its belly, its side to the pier; the scarves round its neck, their ends blowing back
        var yaw = -45f;
        var fish = Animal("Fish", scarf.transform, new UnityEngine.Vector3(bb.center.x, bb.max.y, bb.center.z), yaw, 0.55f, null, true);
        if (fish)
        {
            var fb = BoundsOf(fish);
            fish.transform.position += UnityEngine.Vector3.up * (bb.max.y - 0.06f - fb.min.y);
            fb = BoundsOf(fish);
            var forward = UnityEngine.Quaternion.Euler(0f, yaw, 0f) * UnityEngine.Vector3.forward;
            for (var i = 0; i < 3; ++i)
            {
                var neck = fb.center + forward * fb.extents.z * (0.34f - i * 0.2f) + UnityEngine.Vector3.up * fb.extents.y * 0.12f;
                var wrap = Put("Assets/Synty/PolygonFantasyVillage/Prefabs/Characters/Chr_Attach/SM_Chr_Attach_Scarf_01.prefab", scarf.transform, neck, 0f, 1.2f - i * 0.1f);
                if (!wrap) continue;
                // the ring (round a neck, so flat) stood up round the body, its ends trailing back; then centred on the neck
                wrap.transform.rotation = UnityEngine.Quaternion.Euler(0f, yaw + 90f, 0f) * UnityEngine.Quaternion.Euler(-90f + (i - 1) * 12f, 0f, 0f);
                var wb = BoundsOf(wrap);
                wrap.transform.position += neck - wb.center;
            }
        }
    }
}

// ---- Kyo: Quackers in the water by the hot spring ----------------------------------------------------------------
{
    var gag = Gag("kyo-quackers-in-the-onsen");
    var duck = Animal("Chick", gag.transform, new UnityEngine.Vector3(-551.5f, SeaLevel - 0.11f, 67.5f), 210f, 3.2f, null, true);
    if (duck) duck.AddComponent<SillyBob>();
}

// ---- Ravebridge: there is no cow level ---------------------------------------------------------------------------
{
    var gag = Gag("ravebridge-no-cow-level", "", "Ravebridge");
    Sign(gag, Ground(-1589.6f, 2.6f, 1699.2f), 160f, "UI_GAG_SIGN_COW_LEVEL", 1.35f);
}

// ---- Home, Friday the 13th: a black cat on the town hall square --------------------------------------------------
{
    var gag = Gag("home-friday-13th-black-cat", "fri13");
    Animal("Cat_Black", gag.transform, Ground(-15.2f, 8f, -120.4f), 150f, 1.7f, "Cat_Sit", false, new[] { "isSitting" });
    Sign(gag, Ground(-16.5f, 8f, -118.9f), 145f, "UI_GAG_SIGN_FRIDAY", 1.1f);
}

// ---- Home, April 1st: King Clucksworth ----------------------------------------------------------------------------
// a hen in a big crown in front of the town hall fountain (every town hall tier has it there), and the sign; the
// real Sir Clucksworth the Dethroned only sits on the top tier's fountain, so the king is a visiting hen
{
    var gag = Gag("home-april-king-clucksworth", "04-01");
    var at = Ground(-19.6f, 8f, -118.4f);
    var hen = Animal("Hen", gag.transform, at, 200f, 1.5f, null);
    if (hen)
    {
        // on the hen's head bone, so it goes where the head goes
        UnityEngine.Transform head = null;
        foreach (var t in hen.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name.StartsWith("Head") && head == null) head = t;
        var crownAt = head ? head.position + UnityEngine.Vector3.up * 0.11f : BoundsOf(hen).max;
        var crown = Put("Assets/EpiXR_PolygonHats/Prefabs/Lp_CrownHat01.prefab", gag.transform, crownAt, 200f, 0.95f);
        if (crown && head) crown.transform.SetParent(head, true);
        log.AppendLine("king's head bone: " + (head ? head.name + " at " + head.position : "none"));
    }
    Sign(gag, Ground(-17.7f, 8f, -119.6f), 200f, "UI_GAG_SIGN_KING", 1.3f);
}

// ---- Thank-yous (2026-12-03): shown whatever the Silly surprises setting says (WorldGag.Always) ---------------------
UnityEngine.Material Mat(string name, UnityEngine.Color color, float smooth = 0.15f, bool unlit = false)
{
    var path = "Assets/Resources/EasterEggs/" + name + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (!m) { m = new UnityEngine.Material(UnityEngine.Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit")); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    m.SetColor("_BaseColor", color);
    if (!unlit) m.SetFloat("_Smoothness", smooth);
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
}
UnityEngine.GameObject Slab(UnityEngine.Transform parent, string name, UnityEngine.Vector3 local, UnityEngine.Vector3 size, UnityEngine.Material mat)
{
    var c = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);
    c.name = name;
    UnityEngine.Object.DestroyImmediate(c.GetComponent<UnityEngine.Collider>());
    c.transform.SetParent(parent, false);
    c.transform.localPosition = local; c.transform.localScale = size;
    c.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = mat;
    return c;
}
// words read from the holder's +z side (the TMP faces back along -z, toward the reader)
TMPro.TextMeshPro Words(UnityEngine.Transform parent, string name, UnityEngine.Vector3 local, float w, float h, UnityEngine.Color color, float max, string text)
{
    var go = new UnityEngine.GameObject(name);
    go.transform.SetParent(parent, false);
    go.transform.localPosition = local;
    go.transform.localRotation = UnityEngine.Quaternion.Euler(0f, 180f, 0f);
    var t = go.AddComponent<TMPro.TextMeshPro>();
    if (font) t.font = font;
    t.rectTransform.sizeDelta = new UnityEngine.Vector2(w, h);
    t.enableAutoSizing = true; t.fontSizeMin = 0.05f; t.fontSizeMax = max;
    t.alignment = TMPro.TextAlignmentOptions.Center;
    t.textWrappingMode = TMPro.TextWrappingModes.Normal;
    t.color = color; t.text = text;
    return t;
}
var ink = new UnityEngine.Color(0.97f, 0.91f, 0.74f);
var gold = new UnityEngine.Color(1f, 0.84f, 0.42f);

// Madgarou's Lantern: a lighthouse on Home's north-east shore, lit at dusk, and its plaque
{
    var gag = Gag("home-madgarous-lantern"); gag.Always = true;
    var foot = new UnityEngine.Vector3(110f, -2.93f, 105f);
    var lh = Put("Assets/Synty/PolygonPirateRealm/Prefabs/Buildings/SM_Bld_Lighthouse_01.prefab", gag.transform, foot, 225f, 1f);
    if (lh)
    {
        var b = BoundsOf(lh);
        var lamp = new UnityEngine.GameObject("Lamp").AddComponent<LighthouseLamp>();
        lamp.transform.SetParent(gag.transform, false);
        lamp.transform.position = new UnityEngine.Vector3(b.center.x, b.max.y - 4.2f, b.center.z);
        var turner = new UnityEngine.GameObject("Beam").transform; turner.SetParent(lamp.transform, false);
        var beam = new UnityEngine.GameObject("Beam Light").AddComponent<UnityEngine.Light>(); beam.transform.SetParent(turner, false);
        beam.type = UnityEngine.LightType.Spot; beam.range = 70f; beam.spotAngle = 16f; beam.intensity = 9f; beam.color = new UnityEngine.Color(1f, 0.88f, 0.62f); beam.shadows = UnityEngine.LightShadows.None;
        beam.transform.localRotation = UnityEngine.Quaternion.Euler(7f, 0f, 0f);
        var glow = new UnityEngine.GameObject("Glow").AddComponent<UnityEngine.Light>(); glow.transform.SetParent(lamp.transform, false);
        glow.type = UnityEngine.LightType.Point; glow.range = 16f; glow.intensity = 3f; glow.color = new UnityEngine.Color(1f, 0.82f, 0.5f); glow.shadows = UnityEngine.LightShadows.None;
        var bulb = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Sphere); bulb.name = "Lamp Glass";
        UnityEngine.Object.DestroyImmediate(bulb.GetComponent<UnityEngine.Collider>());
        bulb.transform.SetParent(lamp.transform, false); bulb.transform.localScale = UnityEngine.Vector3.one * 1.1f;
        bulb.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = Mat("Lantern Glow", new UnityEngine.Color(1f, 0.86f, 0.5f), 0f, true);
        lamp.Turner = turner;
        lamp.Lit = new[] { turner.gameObject, glow.gameObject, bulb };
        foreach (var go in lamp.Lit) go.SetActive(false);
        log.AppendLine("lighthouse bounds " + b.center + " size " + b.size);
    }
    Sign(gag, Ground(104.2f, -2.3f, 99.2f), 225f, "UI_GAG_SIGN_LANTERN", 1.25f);
}

// IronCrossorWoodenCross: the crossroads north of the bridge, one sign each way
{
    var gag = Gag("home-iron-and-wooden-cross"); gag.Always = true;
    Sign(gag, Ground(28.6f, -1.8f, 54.8f), 225f, "UI_GAG_SIGN_IRON_CROSS", 1.15f);
    Sign(gag, Ground(20.2f, -1.8f, 46.2f), 45f, "UI_GAG_SIGN_WOODEN_CROSS", 1.15f);
}

// tj54: the fishing boat TJ54, moored by the ferry dock
{
    var gag = Gag("home-fishing-boat-tj54"); gag.Always = true;
    var boat = Put("Assets/PolygonVikings/Prefabs/Vehicles/SM_Veh_FishingBoat_01.prefab", gag.transform, new UnityEngine.Vector3(143.5f, SeaLevel - 1.4f, 57.2f), 90f, 1f);
    if (boat)
    {
        var bob = boat.AddComponent<SillyBob>(); bob.Height = 0.07f; bob.Speed = 0.9f; bob.Turn = 0.5f;
        // the name on both sides of the bow, white on the hull (the boat's own measures, unturned: 2.46 wide, the
        // hull from 0.66 to 2.98 m up, 9 m long)
        foreach (var side in new[] { -1f, 1f })
        {
            var holder = new UnityEngine.GameObject(side < 0 ? "Name (port)" : "Name (starboard)").transform;
            holder.SetParent(boat.transform, false);
            holder.localPosition = new UnityEngine.Vector3(side * 1.16f, 1.75f, 2.4f);
            holder.localRotation = UnityEngine.Quaternion.Euler(0f, side * 90f, 0f);
            var t = Words(holder, "TJ54", new UnityEngine.Vector3(0f, 0f, 0.01f), 1.6f, 0.45f, UnityEngine.Color.white, 3f, "TJ54");
            t.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        }
    }
}

// the Founders' Wall: the thank-you list carved on Home's town hall plaza, following the hall (PatronBoard)
{
    var gag = Gag("home-founders-wall"); gag.Always = true;
    var wall = new UnityEngine.GameObject("Founders' Wall").transform; wall.SetParent(gag.transform, false);
    var stone = "Assets/Synty/PolygonFantasyVillage/Prefabs/Buildings/SM_Bld_Stonewall_01.prefab";
    // two by two Stonewall pieces (each 2.9 wide, 1.9 high, its footprint left of its pivot): 5.8 by 3.8 m
    for (var row = 0; row < 2; row++)
        for (var col = 0; col < 2; col++)
        {
            var piece = Put(stone, wall, UnityEngine.Vector3.zero, 0f, 1f);
            if (!piece) continue;
            piece.transform.localPosition = new UnityEngine.Vector3(1.31f + (col == 0 ? -1.45f : 1.45f) - 0.04f, row * 1.86f, 0f);
            piece.transform.localRotation = UnityEngine.Quaternion.identity;
        }
    var plate = Mat("Founders Plate", new UnityEngine.Color(0.16f, 0.15f, 0.17f), 0.3f);
    Slab(wall, "Plate", new UnityEngine.Vector3(0f, 2.05f, 0.33f), new UnityEngine.Vector3(5.2f, 3.0f, 0.08f), plate);
    Slab(wall, "Cap", new UnityEngine.Vector3(0f, 3.78f, 0f), new UnityEngine.Vector3(6.0f, 0.18f, 0.8f), Mat("Founders Cap", new UnityEngine.Color(0.55f, 0.53f, 0.5f), 0.1f));
    var board = wall.gameObject.AddComponent<PatronBoard>();
    board.Style = PatronBoard.Kind.Wall;
    board.Title = Words(wall, "Title", new UnityEngine.Vector3(0f, 3.25f, 0.38f), 4.8f, 0.5f, gold, 2.2f, "Founders' Wall");
    board.Names = Words(wall, "Names", new UnityEngine.Vector3(0f, 1.83f, 0.38f), 4.9f, 2.3f, ink, 1.2f, "");
    board.Names.lineSpacing = -8f;
    board.MaxNames = 32;
    board.FollowTownHall = true;
    board.HallOffset = new UnityEngine.Vector3(-12.7f, 0f, -15.75f);
    board.HallYaw = 44f;
    wall.position = new UnityEngine.Vector3(-36.34f, 8f, -125.47f);
    wall.rotation = UnityEngine.Quaternion.Euler(0f, 44f, 0f);
}

// the tavern's Thank You board, standing on its posts in the free north-west corner (the north wall is windows, the
// west wall has the door), turned to the room; and Thpathpa at his own table
{
    var gag = Gag("tavern-thank-you-board"); gag.Always = true; gag.InTavern = true;
    var holder = new UnityEngine.GameObject("Thank You Board").transform; holder.SetParent(gag.transform, false);
    holder.position = new UnityEngine.Vector3(-67.8f, -195.4f, 109.6f);
    holder.rotation = UnityEngine.Quaternion.Euler(0f, 138f, 0f);
    var wood = Mat("Thanks Board", new UnityEngine.Color(0.2f, 0.13f, 0.08f), 0.1f);
    var frame = Mat("Thanks Frame", new UnityEngine.Color(0.42f, 0.28f, 0.15f), 0.15f);
    Slab(holder, "Board", new UnityEngine.Vector3(0f, 0f, -0.03f), new UnityEngine.Vector3(2.6f, 1.9f, 0.06f), wood);
    Slab(holder, "Frame Top", new UnityEngine.Vector3(0f, 0.98f, 0f), new UnityEngine.Vector3(2.8f, 0.12f, 0.1f), frame);
    Slab(holder, "Frame Bottom", new UnityEngine.Vector3(0f, -0.98f, 0f), new UnityEngine.Vector3(2.8f, 0.12f, 0.1f), frame);
    Slab(holder, "Post Left", new UnityEngine.Vector3(-1.34f, -0.3f, -0.02f), new UnityEngine.Vector3(0.14f, 2.8f, 0.14f), frame);
    Slab(holder, "Post Right", new UnityEngine.Vector3(1.34f, -0.3f, -0.02f), new UnityEngine.Vector3(0.14f, 2.8f, 0.14f), frame);
    var board = holder.gameObject.AddComponent<PatronBoard>();
    board.Style = PatronBoard.Kind.Tavern;
    board.Title = Words(holder, "Title", new UnityEngine.Vector3(0f, 0.7f, 0.02f), 2.4f, 0.32f, gold, 2f, "Thank You, Patrons");
    board.Names = Words(holder, "Names", new UnityEngine.Vector3(0f, -0.16f, 0.02f), 2.42f, 1.3f, ink, 0.9f, "");
    board.Names.lineSpacing = -6f;
    board.MaxNames = 10;

    // Thpathpa, a patron and one of the arena's judges: a regular, seated like the other guests (Sitting.controller)
    var regular = Put("Assets/PolygonFantasyCharacters/Prefabs/Character_Male_Baird_01.prefab", gag.transform, new UnityEngine.Vector3(-57.4f, -197.1f, 106.4f), 4f, 1f);
    if (regular)
    {
        regular.name = "Thpathpa";
        var sit = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.RuntimeAnimatorController>("Assets/Animations/Sitting.controller");
        foreach (var a in regular.GetComponentsInChildren<UnityEngine.Animator>(true)) { a.runtimeAnimatorController = sit; a.applyRootMotion = false; }
        var npc = regular.AddComponent<TavernNpc>();
        var so = new UnityEditor.SerializedObject(npc);
        so.FindProperty("role").enumValueIndex = (int)TavernNpc.NpcRole.Regular;
        so.FindProperty("headHeight").floatValue = 2.2f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}

// ---- Templates: hidden, copied when needed -----------------------------------------------------------------------
{
    var templates = new UnityEngine.GameObject("Templates");
    templates.transform.SetParent(root.transform, false);
    var fish = Animal("Fish", templates.transform, UnityEngine.Vector3.zero, 0f, 0.45f);
    if (fish) fish.SetActive(false);
    var hat = Put("Assets/EpiXR_PolygonHats/Prefabs/Lp_PartyHat01.prefab", templates.transform, UnityEngine.Vector3.zero, 0f, 1f);
    if (hat) { hat.name = "Party Hat"; hat.SetActive(false); }
    var cone = Put("Assets/EpiXR_PolygonHats/Prefabs/Lp_TrafficCone01.prefab", templates.transform, UnityEngine.Vector3.zero, 0f, 0.8f);
    if (cone) { cone.name = "Cone"; cone.SetActive(false); }
    // RavenMMO the Cow, in a powdered judge's wig (a white afro, on the head joint), for the cow that gets around
    var cow = Animal("Cow", templates.transform, UnityEngine.Vector3.zero, 0f, 0.72f, "Idle");
    if (cow)
    {
        cow.name = "RavenMMO Cow";
        var cb = BoundsOf(cow);
        var top = new UnityEngine.Vector3(cb.center.x, cb.max.y - 0.04f, cb.center.z + cb.extents.z * 0.74f);
        UnityEngine.Transform headJoint = null; var best = float.MaxValue;
        foreach (var t in cow.GetComponentsInChildren<UnityEngine.Transform>(true))
        {
            if (!t.name.StartsWith("joint")) continue;
            var d = (t.position - top).sqrMagnitude;
            if (d < best) { best = d; headJoint = t; }
        }
        var wig = Put("Assets/PolygonDungeonRealms/Prefabs/Characters/BR_Attachmnets/SM_Chr_Attach_Dwarf_Hair_Afro_01.prefab", templates.transform, top - UnityEngine.Vector3.up * 0.1f, 0f, 0.72f);
        if (wig)
        {
            var white = Mat("Judge Wig", new UnityEngine.Color(0.95f, 0.94f, 0.9f), 0.05f);
            foreach (var r in wig.GetComponentsInChildren<UnityEngine.Renderer>(true)) { var ms = r.sharedMaterials; for (var i = 0; i < ms.Length; i++) ms[i] = white; r.sharedMaterials = ms; }
            wig.name = "Judge Wig";
            if (headJoint) wig.transform.SetParent(headJoint, true); else wig.transform.SetParent(cow.transform, true);
        }
        log.AppendLine("cow head joint " + (headJoint ? headJoint.name : "none") + " at " + top);
        cow.SetActive(false);
    }
    // confetti for the arena's upset: a burst of little coloured flakes drifting down
    {
        var conf = new UnityEngine.GameObject("Confetti");
        conf.transform.SetParent(templates.transform, false);
        var ps = conf.AddComponent<UnityEngine.ParticleSystem>();
        ps.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 1f; main.loop = false; main.playOnAwake = true;
        main.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(3.5f, 5.5f);
        main.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(5f, 10f);
        main.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.14f, 0.24f);
        main.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.gravityModifier = 0.35f;
        main.maxParticles = 400;
        main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
        var colors = new UnityEngine.Gradient();
        colors.SetKeys(new[] { new UnityEngine.GradientColorKey(new UnityEngine.Color(1f, 0.3f, 0.3f), 0f), new UnityEngine.GradientColorKey(new UnityEngine.Color(1f, 0.85f, 0.2f), 0.2f), new UnityEngine.GradientColorKey(new UnityEngine.Color(0.3f, 0.9f, 0.4f), 0.4f), new UnityEngine.GradientColorKey(new UnityEngine.Color(0.3f, 0.75f, 1f), 0.6f), new UnityEngine.GradientColorKey(new UnityEngine.Color(0.7f, 0.4f, 1f), 0.8f), new UnityEngine.GradientColorKey(new UnityEngine.Color(1f, 0.5f, 0.85f), 1f) },
            new[] { new UnityEngine.GradientAlphaKey(1f, 0f), new UnityEngine.GradientAlphaKey(1f, 1f) });
        var startColor = new UnityEngine.ParticleSystem.MinMaxGradient(colors); startColor.mode = UnityEngine.ParticleSystemGradientMode.RandomColor;
        main.startColor = startColor;
        var emission = ps.emission; emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, 180), new UnityEngine.ParticleSystem.Burst(0.4f, 140) });
        var shape = ps.shape; shape.shapeType = UnityEngine.ParticleSystemShapeType.Cone; shape.angle = 38f; shape.radius = 0.6f;
        shape.rotation = new UnityEngine.Vector3(-90f, 0f, 0f);
        var spin = ps.rotationOverLifetime; spin.enabled = true; spin.z = new UnityEngine.ParticleSystem.MinMaxCurve(-5f, 5f);
        var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 1.4f;
        var fade = ps.colorOverLifetime; fade.enabled = true;
        var alpha = new UnityEngine.Gradient(); alpha.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0f), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1f) }, new[] { new UnityEngine.GradientAlphaKey(1f, 0f), new UnityEngine.GradientAlphaKey(1f, 0.8f), new UnityEngine.GradientAlphaKey(0f, 1f) });
        fade.color = alpha;
        var pr = conf.GetComponent<UnityEngine.ParticleSystemRenderer>();
        var flake = Mat("Confetti", UnityEngine.Color.white, 0f, true);
        var unlitParticles = UnityEngine.Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (unlitParticles && flake.shader != unlitParticles) flake.shader = unlitParticles;
        pr.sharedMaterial = flake;
        conf.SetActive(false);
    }
}

UnityEditor.AssetDatabase.SaveAssetIfDirty(boardFace);
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, Out, out var ok);
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);
return (ok ? "saved " + Out : "FAILED to save (see the console)") + "\n" + log + (missing.Count > 0 ? "missing: " + string.Join("; ", missing) : "");
