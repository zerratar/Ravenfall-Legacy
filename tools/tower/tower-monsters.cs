// Run with: unity command eval_file --file tools/tower/tower-monsters.cs (edit mode, MainWorld open)
//
// Makes the monsters the tower's floors 5 to 8 need that the game did not have (docs/tower-floor5-handoff.md and
// docs/tower-floor6-handoff.md, "NEW models"): one prefab per kind in Assets/World/Enemies/Forge and
// Assets/World/Enemies/Samurai, and one EnemyDefinitionAsset per kind in Assets/World/Enemies (the floors find their
// templates by the definition's id, RavenNest.Combat.Tower's Model). Made the way the Dark Fortress ones are
// (tools/dark-fortress/dark-fortress-enemies.cs): MainWorld's Ravebridge skeleton (its EnemyController, movement,
// colliders, NavMeshAgent and the Humanoid Enemy animator) with its bodies taken out and a Synty character put in, the
// character's avatar on the animator. All eight sources are humanoid: the samurai pack's on the game's own skeleton
// (CharactersAvatar), the Fantasy Rivals golems and demon and the Dungeon Realms demon on the big one (their prefabs
// are scaled 1.6 to 2.5; here the body is at 1 and the monster's size is the prefab root's scale, which a floor
// multiplies by its own, TowerFloor.Make). The Living Ore is the skeleton itself with its rock golem body shown (the
// Dungeon pack's bodies all sit in that enemy already, as the goblin's and the tormented soul's do).
//
// Nothing is added to the open scene: the copies are made in a preview scene and destroyed after saving. The packs
// are local imports (not versioned), so the prefabs only work on a machine that has them, like the tower scenes.
// Rerun after changing the table; the tower builders put the prefabs into their places' templates
// (tower-forge-build.cs, tower-forge-open-build.cs).
var log = new System.Text.StringBuilder();
var RV = "Assets/PolygonFantasyRivals/Prefabs/";
var SE = "Assets/Synty/PolygonSamuraiEmpire/Prefabs/";
var ER = "Assets/PolygonElvenRealm/Prefabs/";
var PR = "Assets/Synty/PolygonPirateRealm/Prefabs/";
var AE = "Assets/PolygonAncientEmpire/Prefabs/";
// only the rows whose id starts with what %TEMP%/tower-monsters-only.txt says (e.g. "elf-"), all when there is none
var onlyFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tower-monsters-only.txt");
var only = System.IO.File.Exists(onlyFile) ? System.IO.File.ReadAllText(onlyFile).Trim() : "";
// id | name in the editor | folder | body ("child:<name>" of the skeleton, or a character prefab) | family (EnemyFamily) |
// style (0 melee, 2 magic) | attack range | health bar offset | size | weapon in the right hand (or -) | where it points
// while they stand ("up": a spear or staff held upright, "forward": a blade) | a tint of its own over the pack's colours (or -) | another of the pack's colour sets (its material's name; may be left out)
var table = new[]
{
    "forge-imp|Cinder Imp|Forge|Assets/PolygonDungeonRealms/Prefabs/Characters/Chr_BR_Demon_01.prefab|3|2|3.5|0.1|1|-|up|1.25 0.55 0.45",
    "forge-golem|Slag Golem|Forge|" + RV + "Characters/Character_BR_ElementalGolem_01.prefab|6|0|3.5|0.5|1.4|-|up|0.80 0.50 0.42",
    "forge-automaton|Clockwork Sentry|Forge|" + RV + "Characters/Character_BR_MechanicalGolem_01.prefab|6|0|3.5|0.4|1.25|-|up|1.25 0.95 0.50",
    "forge-rock|Living Ore|Forge|child:Character_Rock_Golem|6|0|3.5|0.1|1.1|-|up|1.15 0.80 0.62",
    "sam-ashigaru|Ashigaru Spearman|Samurai|" + SE + "Characters/SM_Chr_Soldier_Male_01.prefab|1|0|3.5|0.1|1|" + SE + "Weapons/SM_Wep_Spear_01.prefab|up|-",
    "sam-kunoichi|Night Kunoichi|Samurai|" + SE + "Characters/SM_Chr_Kunoichi_01.prefab|1|0|3.5|0|1|" + SE + "Weapons/SM_Wep_Knife_01.prefab|forward|-",
    "sam-tengu|Crow Tengu|Samurai|" + SE + "Characters/SM_Chr_Tengu_Male_01.prefab|3|2|3.5|0.15|1.05|" + SE + "Weapons/SM_Wep_Staff_01.prefab|up|-",
    "sam-oni|Oni Brute|Samurai|" + RV + "Characters/Character_BR_RedDemon_01.prefab|1|0|3.5|0.4|1.3|" + RV + "Weapons/SM_Wep_RedDemon_01.prefab|up|-",
    // floor 7, the Starfall Court (docs/tower-floor7-handoff.md): the Elven Realm pack's elves, gone cold (a frosty tint)
    "elf-knight|Silverleaf Knight|Elven|" + ER + "Characters/SM_Chr_Knight_Male_01.prefab|1|0|3.5|0.2|1.05|" + ER + "Weapons/SM_Wep_Glaive_01.prefab|up|0.80 0.90 1.12",
    "elf-rogue|Moonshade Rogue|Elven|" + ER + "Characters/SM_Chr_Rogue_Female_01.prefab|1|0|3.5|0|1|" + ER + "Weapons/SM_Wep_Dagger_08.prefab|forward|0.78 0.86 1.08",
    "elf-oracle|Starfall Oracle|Elven|" + ER + "Characters/SM_Chr_Priestess_Female_01.prefab|1|2|3.5|0.1|1|" + ER + "Weapons/SM_Wep_Staff_02.prefab|up|0.82 0.92 1.15",
    "elf-queen|Queen Ilyvaine|Elven|" + ER + "Characters/SM_Chr_Queen_Female_01.prefab|1|2|3.5|0.15|1.05|" + ER + "Weapons/SM_Wep_Staff_02.prefab|up|0.85 0.95 1.18",
    // floor 8, the Sunken Fleet (docs/tower-floors-8-9-design.md): the Pirate Realm pack's crew, drowned (a green, cold tint)
    "sea-sailor|Drowned Sailor|Sea|" + PR + "Characters/SM_Chr_Male_01.prefab|1|0|3.5|0.1|1|" + PR + "Weapons/SM_Wep_Sword_01.prefab|forward|0.34 0.90 0.95",
    "sea-siren|Tideless Siren|Sea|" + PR + "Characters/SM_Chr_Creature_Female_01.prefab|1|2|3.5|0.1|1|" + PR + "Weapons/SM_Wep_Trident_01.prefab|up|-",
    "sea-brute|Barnacle Brute|Sea|" + PR + "Characters/SM_Chr_Male_Large_01.prefab|1|0|3.5|0.3|1.1|" + PR + "Weapons/SM_Wep_Harpoon_01.prefab|up|0.50 0.92 0.92",
    "sea-commodore|Commodore Eelbeard|Sea|" + PR + "Characters/SM_Chr_Captain_04.prefab|1|0|3.5|0.25|1|" + PR + "Weapons/SM_Wep_Sword_04.prefab|forward|0.80 0.98 0.98",
    "sea-captain|Captain Fathom|Sea|" + PR + "Characters/SM_Chr_Captain_02.prefab|1|0|3.5|0.25|1|" + PR + "Weapons/SM_Wep_Sword_02.prefab|forward|-",
    // floor 9, the Everlasting Noon (docs/tower-floors-8-9-design.md): the Ancient Empire pack's people, sunburnt; what they
    // wear and carry of our own comes on with tower-noon-monsters.cs, run after this
    "noon-legionary|Sun Legionary|Noon|" + AE + "Characters/SM_Chr_Soldier_Male_01.prefab|1|0|3.5|0.2|1|" + AE + "Weapons/SM_Wep_Sword_01.prefab|forward|1.10 0.94 0.86|PolygonAncientEmpire_01_B",
    "noon-centurion|Overtime Centurion|Noon|" + AE + "Characters/SM_Chr_Captain_Male_01.prefab|1|0|3.5|0.25|1.05|" + AE + "Weapons/SM_Wep_Sword_02.prefab|forward|1.10 0.94 0.86|PolygonAncientEmpire_01_B",
    "noon-senator|Sleepless Senator|Noon|" + AE + "Characters/SM_Chr_Politician_Male_01.prefab|1|2|3.5|0.1|1|-|up|-",
    "noon-statue|Restless Statue|Noon|" + AE + "Characters/SM_Chr_Upperclass_Male_01.prefab|6|0|3.5|0.1|1.1|" + AE + "Weapons/SM_Wep_Spear_01.prefab|up|-",
    "noon-gorgon|Bathhouse Gorgon|Noon|" + AE + "Characters/SM_Chr_Upperclass_Female_01.prefab|1|2|3.5|0.2|1|-|up|0.74 0.98 0.72",
    "noon-taxman|Avaritius|Noon|" + AE + "Characters/SM_Chr_Upperclass_Male_01.prefab|1|0|3.5|0.1|1|-|up|1.06 0.90 1.10",
    "noon-vintner|The Vintner|Noon|" + AE + "Characters/SM_Chr_Farmer_Male_01.prefab|1|0|3.5|0.15|1.05|-|up|1.12 0.86 0.92",
    "noon-champion|Aurelia|Noon|" + AE + "Characters/SM_Chr_Soldier_Female_01.prefab|1|0|3.5|0.2|1|" + AE + "Weapons/SM_Wep_Sword_03.prefab|forward|1.12 1.0 0.80|PolygonAncientEmpire_04_A",
    "noon-emperor|Emperor Solarius|Noon|" + AE + "Characters/SM_Chr_Leader_Male_01.prefab|1|0|3.5|0.35|1.05|-|up|1.12 1.0 0.84",
};
var main = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var all = UnityEngine.Object.FindObjectsByType<EnemyController>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
EnemyController source = null;
foreach (var e in all)
    if (e.gameObject.scene == main && e.Definition && e.Definition.Definition != null && e.Definition.Definition.Id == "ravebridge-skeleton" && !e.IsRaidBoss && !e.IsDungeonBoss) { source = e; break; }
if (!source) return "no ravebridge-skeleton in the open scene";
var sourceAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinitionAsset>("Assets/World/Enemies/ravebridge-skeleton.asset");
UnityEngine.Transform Find(UnityEngine.Transform t, string name)
{
    if (t.name == name) return t;
    for (var i = 0; i < t.childCount; i++) { var f = Find(t.GetChild(i), name); if (f) return f; }
    return null;
}
var preview = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try
{
    foreach (var row in table)
    {
        var c = row.Split('|');
        var id = c[0];
        if (only.Length > 0 && !id.StartsWith(only)) continue;
        var folder = "Assets/World/Enemies/" + c[2];
        if (!System.IO.Directory.Exists(folder)) { System.IO.Directory.CreateDirectory(folder); UnityEditor.AssetDatabase.Refresh(); }
        var child = c[3].StartsWith("child:") ? c[3].Substring(6) : null;
        var charPrefab = child == null ? UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(c[3]) : null;
        if (child == null && !charPrefab) { log.AppendLine("no character " + c[3]); continue; }

        // the definition: the skeleton's numbers (a tower floor replaces them with its own), this kind's id
        var assetPath = "Assets/World/Enemies/" + id + ".asset";
        var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinitionAsset>(assetPath);
        if (!asset)
        {
            asset = UnityEngine.ScriptableObject.CreateInstance<EnemyDefinitionAsset>();
            UnityEditor.AssetDatabase.CreateAsset(asset, assetPath);
        }
        var json = UnityEngine.JsonUtility.ToJson(sourceAsset.Definition);
        UnityEngine.JsonUtility.FromJsonOverwrite(json, asset.Definition);
        asset.Definition.Id = id;
        asset.Definition.Name = c[1];
        asset.Definition.Area = "Tower, " + (c[2] == "Forge" ? "the Emberforge Deeps" : c[2] == "Elven" ? "the Starfall Court" : c[2] == "Sea" ? "the Sunken Fleet" : c[2] == "Noon" ? "the Everlasting Noon" : "the Moonblossom Keep") + " (" + c[1] + ")";
        asset.Definition.Family = (RavenNest.Combat.EnemyFamily)int.Parse(c[4]);
        asset.Definition.Style = (RavenNest.Combat.AttackStyle)int.Parse(c[5]);
        UnityEditor.EditorUtility.SetDirty(asset);

        var holder = new UnityEngine.GameObject("holder");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(holder, preview);
        var copy = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(source.gameObject, holder.transform);
        copy.transform.SetParent(null);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(copy, preview);
        UnityEngine.Object.DestroyImmediate(holder);
        copy.name = id;
        copy.transform.SetPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
        copy.transform.localScale = UnityEngine.Vector3.one;
        var animator = copy.GetComponent<UnityEngine.Animator>();
        string avatarName;
        if (child != null)
        {
            // the skeleton's own bodies: this one shown, the others gone (they are dead weight in every copy)
            UnityEngine.Transform body = null;
            for (var i = copy.transform.childCount - 1; i >= 0; i--)
            {
                var ch = copy.transform.GetChild(i);
                if (ch.name == child) { body = ch; ch.gameObject.SetActive(true); }
                else if (ch.name != "Root") UnityEngine.Object.DestroyImmediate(ch.gameObject);
            }
            if (!body) { log.AppendLine(id + ": the skeleton has no body " + child); UnityEngine.Object.DestroyImmediate(copy); continue; }
            avatarName = animator.avatar ? animator.avatar.name : "none";
        }
        else
        {
            for (var i = copy.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(copy.transform.GetChild(i).gameObject);
            var body = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(charPrefab, copy.transform);
            var bodyAnimator = body.GetComponent<UnityEngine.Animator>();
            var avatar = bodyAnimator ? bodyAnimator.avatar : null;
            while (body.transform.childCount > 0)
            {
                var ch = body.transform.GetChild(0);
                // the pack keeps every character's body in each prefab, switched off: only the shown ones come along
                if (!ch.gameObject.activeSelf && ch.GetComponent<UnityEngine.SkinnedMeshRenderer>()) { UnityEngine.Object.DestroyImmediate(ch.gameObject); continue; }
                ch.SetParent(copy.transform, false);
            }
            UnityEngine.Object.DestroyImmediate(body);
            animator.avatar = avatar;
            avatarName = avatar ? avatar.name : "none";
        }
        animator.applyRootMotion = false;
        // a pack material that did not come along (the demon's eyes had Unity's default): the body's own
        UnityEngine.Material bodyMat = null;
        foreach (var r in copy.GetComponentsInChildren<UnityEngine.Renderer>(true)) foreach (var m in r.sharedMaterials) if (m && m.name != "Default-Material" && !bodyMat) bodyMat = m;
        foreach (var r in copy.GetComponentsInChildren<UnityEngine.Renderer>(true))
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (r is UnityEngine.SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
            var ms = r.sharedMaterials; var changed = false;
            for (var i = 0; i < ms.Length; i++) if ((!ms[i] || ms[i].name == "Default-Material") && bodyMat) { ms[i] = bodyMat; changed = true; }
            if (changed) r.sharedMaterials = ms;
        }
        // what it holds
        if (c[9] != "-")
        {
            var weapon = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(c[9]);
            var hand = Find(copy.transform, "Hand_R"); if (!hand) hand = animator.avatar && animator.avatar.isHuman ? animator.GetBoneTransform(UnityEngine.HumanBodyBones.RightHand) : null; if (!hand) foreach (var t in copy.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name.EndsWith("Hand_R")) { hand = t; break; }
            if (!weapon || !hand) log.AppendLine(id + ": no " + (weapon ? "right hand" : "weapon " + c[9]));
            else
            {
                // turned in the standing pose: its long side (from the grip toward its far end) upright, or forward
                UnityEngine.AnimationClip idle = null;
                foreach (var clip in animator.runtimeAnimatorController.animationClips) if (clip.name == "Idle") idle = clip;
                if (idle) idle.SampleAnimation(copy, idle.length * 0.3f);
                var w = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(weapon, hand);
                w.name = weapon.name;
                w.transform.localPosition = UnityEngine.Vector3.zero;
                w.transform.localRotation = UnityEngine.Quaternion.identity;
                var mf = w.GetComponentInChildren<UnityEngine.MeshFilter>();
                if (mf && mf.sharedMesh)
                {
                    var mb = mf.sharedMesh.bounds;
                    var ext = mb.extents; var centre = mb.center;
                    var axis = ext.x >= ext.y && ext.x >= ext.z ? UnityEngine.Vector3.right : ext.y >= ext.z ? UnityEngine.Vector3.up : UnityEngine.Vector3.forward;
                    // the far end is where the mesh reaches furthest from the grip
                    if (UnityEngine.Vector3.Dot(centre, axis) < 0f) axis = -axis;
                    var now = mf.transform.TransformDirection(axis);
                    var want = c[10] == "forward" ? (copy.transform.forward + UnityEngine.Vector3.up * 0.25f).normalized : (UnityEngine.Vector3.up + copy.transform.forward * 0.12f).normalized;
                    w.transform.rotation = UnityEngine.Quaternion.FromToRotation(now, want) * w.transform.rotation;
                }
                foreach (var col in w.GetComponentsInChildren<UnityEngine.Collider>(true)) UnityEngine.Object.DestroyImmediate(col);
            }
        }
        // another of the pack's own colour sets
        if (c.Length > 12)
        {
            var look = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(UnityEditor.AssetDatabase.GUIDToAssetPath(UnityEditor.AssetDatabase.FindAssets(c[12] + " t:material")[0]));
            foreach (var r in copy.GetComponentsInChildren<UnityEngine.Renderer>(true)) r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, _ => look);
        }
        // its own colours: a copy of the pack's material, tinted (the slag golem had moss, the sentry was steel)
        if (c[11] != "-")
        {
            var t = c[11].Split(' ');
            var tint = new UnityEngine.Color(float.Parse(t[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(t[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(t[2], System.Globalization.CultureInfo.InvariantCulture));
            var made = new System.Collections.Generic.Dictionary<UnityEngine.Material, UnityEngine.Material>();
            foreach (var r in copy.GetComponentsInChildren<UnityEngine.Renderer>(true))
            {
                var ms = r.sharedMaterials;
                for (var i = 0; i < ms.Length; i++)
                {
                    if (!ms[i]) continue;
                    if (!made.TryGetValue(ms[i], out var own))
                    {
                        var matPath = folder + "/" + id + (made.Count > 0 ? "-" + made.Count : "") + ".mat";
                        own = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matPath);
                        if (!own) { own = new UnityEngine.Material(ms[i]); UnityEditor.AssetDatabase.CreateAsset(own, matPath); } else own.CopyPropertiesFromMaterial(ms[i]);
                        foreach (var prop in new[] { "_BaseColor", "_Color", "_Color_Tint" })
                            if (own.HasProperty(prop)) { var col = own.GetColor(prop); own.SetColor(prop, new UnityEngine.Color(col.r * tint.r, col.g * tint.g, col.b * tint.b, col.a)); }
                        UnityEditor.EditorUtility.SetDirty(own);
                        made[ms[i]] = own;
                    }
                    ms[i] = own;
                }
                r.sharedMaterials = ms;
            }
        }
        copy.transform.localScale = UnityEngine.Vector3.one * float.Parse(c[8], System.Globalization.CultureInfo.InvariantCulture);

        var enemy = copy.GetComponent<EnemyController>();
        enemy.Definition = asset;
        enemy.Island = null;
        var so = new UnityEditor.SerializedObject(enemy);
        var range = so.FindProperty("attackRange"); if (range != null) range.floatValue = float.Parse(c[6], System.Globalization.CultureInfo.InvariantCulture);
        var bar = so.FindProperty("healthBarOffset"); if (bar != null) bar.floatValue = float.Parse(c[7], System.Globalization.CultureInfo.InvariantCulture);
        so.ApplyModifiedPropertiesWithoutUndo();

        var path = folder + "/" + id + ".prefab";
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(copy, path);
        var kids = copy.transform.childCount;
        UnityEngine.Object.DestroyImmediate(copy);
        log.AppendLine("saved " + path + " avatar=" + avatarName + " children=" + kids);
    }
    UnityEditor.AssetDatabase.SaveAssets();
}
finally
{
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);
}
System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tower-monsters.txt"), log.ToString());
return log.ToString();
