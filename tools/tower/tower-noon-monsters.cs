// The Everlasting Noon's monsters (tools/tower/blender/noon/Monsters.py): the sour grapes as a skinned prefab with clips of
// their own, what the pack's people wear and carry of ours (on the prefabs tower-monsters.cs made), and the home cow and
// bunny as the golden calf and the messenger. First
//   blender --background --python tools/tower/blender/noon/noon.py -- <project> Monsters
//   unity command eval_file --file tools/tower/tower-monsters.cs      (%TEMP%/tower-monsters-only.txt: "noon-")
// then, with MainWorld open in edit mode:  unity command eval_file --file tools/tower/tower-noon-monsters.cs
// Out come Assets/World/Enemies/Noon/<id>.prefab and so on, and Assets/World/Enemies/<id>.asset (the definition a floor finds
// its template by). Everything is made in a preview scene; the open one is not touched. Safe to run again.
var tmp = System.IO.Path.GetTempPath(); var log = new System.Text.StringBuilder(); var inv = System.Globalization.CultureInfo.InvariantCulture;
var main = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
const float Deg = UnityEngine.Mathf.Deg2Rad;
var own = "Assets/World/Tower/Noon/Own/"; var folder = "Assets/World/Enemies/Noon/";
var preview = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try
{
    UnityEditor.AssetDatabase.ImportAsset(own + "Monsters.fbx", UnityEditor.ImportAssetOptions.ForceSynchronousImport);
    var mi = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(own + "Monsters.fbx");
    if (mi.materialImportMode != UnityEditor.ModelImporterMaterialImportMode.None || mi.importAnimation || !mi.isReadable)
    {
        mi.materialImportMode = UnityEditor.ModelImporterMaterialImportMode.None; mi.importAnimation = false; mi.animationType = UnityEditor.ModelImporterAnimationType.None; mi.isReadable = true;
        mi.importNormals = UnityEditor.ModelImporterNormals.Import; mi.importTangents = UnityEditor.ModelImporterTangents.None; mi.SaveAndReimport();
    }
    var parts = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(own + "Monsters.fbx").GetComponentsInChildren<UnityEngine.MeshFilter>().ToDictionary(f => f.name.Substring(5), f => f.sharedMesh);
    // what they are painted with: the floor's own shader, never opened by the hole before the camera; marble and gold for whole bodies
    UnityEngine.Material Own(string name, string shader, System.Action<UnityEngine.Material> set)
    {
        var p = "Assets/World/Tower/Noon/Noon " + name + ".mat"; var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(p); var s = UnityEngine.Shader.Find(shader); if (!s) throw new System.Exception("no shader " + shader);
        if (!m) { m = new UnityEngine.Material(s); UnityEditor.AssetDatabase.CreateAsset(m, p); } m.shader = s; set(m); UnityEditor.EditorUtility.SetDirty(m); return m;
    }
    void Lit(UnityEngine.Material m, float r, float g, float b, float metal, float smooth, float glow) { m.SetColor("_BaseColor", new UnityEngine.Color(r, g, b)); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new UnityEngine.Color(r, g, b) * glow); }
    var skin = Own("Monster", "Ravenfall/Tower Noon", m => { m.CopyPropertiesFromMaterial(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/World/Tower/Noon/Noon Live.mat")); m.SetFloat("_Stays", 1f); });
    var marble = Own("Marble", "Universal Render Pipeline/Lit", m => Lit(m, .90f, .86f, .80f, 0f, .35f, .04f)); var gilt = Own("Gilt", "Universal Render Pipeline/Lit", m => Lit(m, .95f, .66f, .20f, .35f, .62f, .10f));
    var joints = System.IO.File.ReadAllLines("tools/tower/blender/noon/Monsters.txt").Where(l => l.StartsWith("joint")).Select(l => l.Split('|')).ToList();
    UnityEngine.Vector3 At(string[] j) => new UnityEngine.Vector3(float.Parse(j[1], inv), float.Parse(j[2], inv), float.Parse(j[3], inv));

    EnemyController Source(string id) => UnityEngine.Object.FindObjectsByType<EnemyController>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)
        .First(e => e.gameObject.scene == main && e.Definition && e.Definition.Definition != null && e.Definition.Definition.Id == id && !e.IsRaidBoss && !e.IsDungeonBoss);
    UnityEngine.GameObject Copy(EnemyController source, string id)
    {
        var holder = new UnityEngine.GameObject("holder"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(holder, preview);
        var go = UnityEngine.Object.Instantiate(source.gameObject, holder.transform); go.transform.SetParent(null); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, preview); UnityEngine.Object.DestroyImmediate(holder);
        go.name = id; go.transform.SetPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity); return go;
    }
    EnemyDefinitionAsset Define(EnemyController source, string id, string name, RavenNest.Combat.EnemyFamily family, RavenNest.Combat.AttackStyle style)
    {
        var p = "Assets/World/Enemies/" + id + ".asset"; var a = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinitionAsset>(p);
        if (!a) { a = UnityEngine.ScriptableObject.CreateInstance<EnemyDefinitionAsset>(); UnityEditor.AssetDatabase.CreateAsset(a, p); }
        UnityEngine.JsonUtility.FromJsonOverwrite(UnityEngine.JsonUtility.ToJson(source.Definition.Definition), a.Definition);
        a.Definition.Id = id; a.Definition.Name = name; a.Definition.Area = "Tower, the Everlasting Noon (" + name + ")"; a.Definition.Family = family; a.Definition.Style = style; UnityEditor.EditorUtility.SetDirty(a); return a;
    }
    void Finish(UnityEngine.GameObject go, EnemyDefinitionAsset def, float range, float bar)
    {
        var e = go.GetComponent<EnemyController>(); e.Definition = def; e.Island = null; var so = new UnityEditor.SerializedObject(e);
        var r = so.FindProperty("attackRange"); if (r != null && range > 0f) r.floatValue = range; var h = so.FindProperty("healthBarOffset"); if (h != null && bar > -50f) h.floatValue = bar; so.ApplyModifiedPropertiesWithoutUndo();
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, folder + go.name + ".prefab"); UnityEngine.Object.DestroyImmediate(go); log.AppendLine("saved " + def.Definition.Id);
    }

    // ---- poses: what each joint does at a moment of a clip (an offset, a turn, a size), all else rests ----
    var pose = new System.Collections.Generic.Dictionary<string, (UnityEngine.Vector3 off, UnityEngine.Quaternion rot, UnityEngine.Vector3 size)>();
    void Put(string j, float ox, float oy, float oz, UnityEngine.Quaternion q, float sx = 1f, float sy = 1f, float sz = 1f) => pose[j] = (new UnityEngine.Vector3(ox, oy, oz), q, new UnityEngine.Vector3(sx, sy, sz));
    UnityEngine.Quaternion R(float x, float y, float z) => UnityEngine.Quaternion.Euler(x, y, z);
    float Sin(float turns) => UnityEngine.Mathf.Sin(turns * UnityEngine.Mathf.PI * 2f);
    // a value along a clip, by its keys: time, value, time, value...; eased between them
    float Key(float t, params float[] k) { if (t <= k[0]) return k[1]; for (var i = 2; i < k.Length; i += 2) if (t <= k[i]) { var u = (t - k[i - 2]) / (k[i] - k[i - 2]); u = u * u * (3f - 2f * u); return UnityEngine.Mathf.Lerp(k[i - 1], k[i + 1], u); } return k[k.Length - 1]; }

    void Grape(string clip, float t, float len)
    {
        var u = t / len; var walk = clip == "Walk"; var hit = clip == "Attack"; var dead = clip == "Death"; float Abs(float v) => UnityEngine.Mathf.Abs(v);
        // it hops, and is cross about it: down on both feet, up, and a wobble that goes through the whole bunch
        var hop = walk ? UnityEngine.Mathf.Max(0f, Sin(u)) : 0f; var land = walk ? UnityEngine.Mathf.Max(0f, -Sin(u)) : 0f;
        var wind = hit ? Key(t, 0f, 0f, .22f, 1f, .36f, -1f, .75f, 0f) : 0f; var leap = hit ? Key(t, 0f, 0f, .20f, 0f, .29f, .42f, .37f, 0f, .75f, 0f) : 0f;
        var flat = dead ? Key(t, 0f, 0f, .16f, -.22f, .34f, 1f, .46f, .88f, .56f, 1f, 1.2f, 1f) : 0f; var tall = .05f * Sin(u) * (clip == "Idle" ? 1f : 0f) - .16f * land + .10f * hop - .20f * UnityEngine.Mathf.Max(0f, wind) - .86f * UnityEngine.Mathf.Max(0f, flat) + .22f * UnityEngine.Mathf.Max(0f, -flat);
        Put("Hips", 0f, .26f * hop + leap - .10f * land - .40f * UnityEngine.Mathf.Max(0f, flat) + (dead ? Key(t, 0f, 0f, .16f, .35f, .34f, 0f, 1.2f, 0f) : 0f), hit ? Key(t, 0f, 0f, .22f, -.12f, .36f, .55f, .75f, 0f) : 0f, R(walk ? 8f * hop : 0f, 0f, 0f));
        Put("Body", 0f, 0f, 0f, R(hit ? Key(t, 0f, 0f, .22f, -24f, .36f, 40f, .75f, 0f) : walk ? 6f * land : 0f, clip == "Idle" ? 10f * Key(u, 0f, 0f, .3f, 1f, .45f, 1f, .65f, -1f, .85f, -1f, 1f, 0f) : 0f, clip == "Idle" ? 3f * Sin(u) : walk ? 5f * Sin(u * .5f) * (1f - u) : 0f), 1f - .5f * tall, 1f + tall, 1f - .5f * tall);
        foreach (var s in new[] { -1f, 1f })
        {
            var S = s < 0 ? "L" : "R"; var up = hit ? 70f * UnityEngine.Mathf.Max(0f, wind) - 30f * UnityEngine.Mathf.Max(0f, -wind) : walk ? 34f * hop : dead ? 80f * Abs(flat) : 0f;
            Put("Arm" + S, 0f, 0f, 0f, R(0f, clip == "Idle" ? s * 8f * Sin(u * 2f) : 0f, s * up)); Put("Leg" + S, 0f, 0f, 0f, R(walk ? -34f * hop + 10f * land : hit ? -40f * leap * 2.4f : 0f, 0f, dead ? s * 78f * UnityEngine.Mathf.Max(0f, flat) : 0f));
        }
        var spill = dead ? Key(t, 0f, .001f, .30f, .001f, .75f, 1f, 1.2f, 1.1f) : .001f; Put("Puddle", 0f, 0f, 0f, R(0f, 0f, 0f), spill, 1f, spill);
    }

    foreach (var (kind, id, name, family, style, range, bar, blow, clips, act, mat, box) in new (string, string, string, RavenNest.Combat.EnemyFamily, RavenNest.Combat.AttackStyle, float, float, float, (string, float)[], System.Action<string, float, float>, UnityEngine.Material, UnityEngine.Bounds)[]
    {
        ("grape", "noon-grape", "Sour Grapes", RavenNest.Combat.EnemyFamily.Beast, RavenNest.Combat.AttackStyle.Melee, 3.5f, .1f, .36f, new[] { ("Idle", 2.6f), ("Walk", .55f), ("Attack", .75f), ("Death", 1.2f) }, Grape, skin, new UnityEngine.Bounds(new UnityEngine.Vector3(0f, .9f, 0f), new UnityEngine.Vector3(2.6f, 2.4f, 2.6f))),
    })
    {
        var source = Source("ravebridge-skeleton"); var go = Copy(source, id); go.transform.localScale = UnityEngine.Vector3.one;
        for (var i = go.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(go.transform.GetChild(i).gameObject);
        // ---- the bones, and one mesh hung on them, each part on its own joint ----
        var bones = new System.Collections.Generic.Dictionary<string, UnityEngine.Transform>(); var rest = new System.Collections.Generic.Dictionary<string, UnityEngine.Vector3>();
        var vs = new System.Collections.Generic.List<UnityEngine.Vector3>(); var ns = new System.Collections.Generic.List<UnityEngine.Vector3>(); var u1 = new System.Collections.Generic.List<UnityEngine.Vector2>(); var u2 = new System.Collections.Generic.List<UnityEngine.Vector2>(); var ts = new System.Collections.Generic.List<int>(); var ws = new System.Collections.Generic.List<UnityEngine.BoneWeight>();
        foreach (var j in joints.Where(q => q[4] == kind))
        {
            var b = new UnityEngine.GameObject(j[5]).transform; b.SetParent(j[6].Length > 0 ? bones[j[6]] : go.transform, false); b.localPosition = At(j); rest[j[5]] = At(j); var part = parts[kind + "-" + j[5]];
            var first = vs.Count; var p2 = new System.Collections.Generic.List<UnityEngine.Vector2>(); part.GetUVs(1, p2);
            // Blender's FBX faces the other way
            foreach (var v in part.vertices) { vs.Add(b.position + new UnityEngine.Vector3(-v.x, v.y, -v.z)); ws.Add(new UnityEngine.BoneWeight { boneIndex0 = bones.Count, weight0 = 1f }); }
            foreach (var v in part.normals) ns.Add(new UnityEngine.Vector3(-v.x, v.y, -v.z)); u1.AddRange(part.uv); u2.AddRange(p2); foreach (var i in part.triangles) ts.Add(first + i); bones[j[5]] = b;
        }
        var meshPath = folder + id + "-body.asset"; var mesh = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(meshPath); var fresh = !mesh; if (fresh) mesh = new UnityEngine.Mesh(); mesh.Clear(); mesh.name = id;
        mesh.SetVertices(vs); mesh.SetNormals(ns); mesh.SetUVs(0, u1); mesh.SetUVs(1, u2); mesh.SetTriangles(ts, 0); mesh.boneWeights = ws.ToArray(); mesh.bindposes = bones.Values.Select(b => b.worldToLocalMatrix).ToArray(); mesh.RecalculateBounds();
        if (fresh) UnityEditor.AssetDatabase.CreateAsset(mesh, meshPath); else UnityEditor.EditorUtility.SetDirty(mesh);
        var bodyGo = new UnityEngine.GameObject("Mesh"); bodyGo.transform.SetParent(go.transform, false); var smr = bodyGo.AddComponent<UnityEngine.SkinnedMeshRenderer>(); smr.sharedMesh = mesh; smr.bones = bones.Values.ToArray(); smr.sharedMaterial = mat; smr.localBounds = box; smr.updateWhenOffscreen = false;

        // ---- the clips ----
        var made = new System.Collections.Generic.Dictionary<string, UnityEngine.AnimationClip>();
        foreach (var (clipName, len) in clips)
        {
            var clipPath = folder + id + "-" + clipName + ".anim"; var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AnimationClip>(clipPath); var isNew = !clip; if (isNew) clip = new UnityEngine.AnimationClip(); clip.ClearCurves(); clip.name = clipName; clip.frameRate = 30f;
            var frames = UnityEngine.Mathf.RoundToInt(len * 30f); var tracks = new System.Collections.Generic.Dictionary<string, UnityEngine.AnimationCurve[]>();
            for (var f = 0; f <= frames; f++)
            {
                pose.Clear(); act(clipName, f / 30f, len);
                foreach (var kv in pose)
                {
                    if (!tracks.TryGetValue(kv.Key, out var c)) { c = new UnityEngine.AnimationCurve[10]; for (var i = 0; i < 10; i++) c[i] = new UnityEngine.AnimationCurve(); tracks[kv.Key] = c; }
                    var p = rest[kv.Key] + kv.Value.off; var q = kv.Value.rot; var z = kv.Value.size; if (f > 0 && c[3][f - 1].value * q.x + c[4][f - 1].value * q.y + c[5][f - 1].value * q.z + c[6][f - 1].value * q.w < 0f) q = new UnityEngine.Quaternion(-q.x, -q.y, -q.z, -q.w);
                    var vals = new[] { p.x, p.y, p.z, q.x, q.y, q.z, q.w, z.x, z.y, z.z }; for (var i = 0; i < 10; i++) c[i].AddKey(new UnityEngine.Keyframe(f / 30f, vals[i]));
                }
            }
            var props = new[] { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z", "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w", "m_LocalScale.x", "m_LocalScale.y", "m_LocalScale.z" };
            foreach (var kv in tracks)
            {
                var pathTo = UnityEditor.AnimationUtility.CalculateTransformPath(bones[kv.Key], go.transform);
                for (var i = 0; i < 10; i++)
                {
                    var c = kv.Value[i]; var keys = c.keys; if (keys.All(k => UnityEngine.Mathf.Abs(k.value - keys[0].value) < 1e-5f)) c = new UnityEngine.AnimationCurve(keys[0], new UnityEngine.Keyframe(len, keys[0].value));
                    else for (var k = 0; k < c.length; k++) c.SmoothTangents(k, 0f);
                    UnityEditor.AnimationUtility.SetEditorCurve(clip, UnityEditor.EditorCurveBinding.FloatCurve(pathTo, typeof(UnityEngine.Transform), props[i]), c);
                }
            }
            var set = UnityEditor.AnimationUtility.GetAnimationClipSettings(clip); set.loopTime = clipName == "Idle" || clipName == "Walk"; UnityEditor.AnimationUtility.SetAnimationClipSettings(clip, set);
            if (isNew) UnityEditor.AssetDatabase.CreateAsset(clip, clipPath); else UnityEditor.EditorUtility.SetDirty(clip); made[clipName] = clip;
        }
        // ---- the controller ----
        var ctrlPath = folder + id + ".controller"; UnityEditor.AssetDatabase.DeleteAsset(ctrlPath); var ctrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("Movement", UnityEngine.AnimatorControllerParameterType.Float); foreach (var p in new[] { "Attack", "Die", "revive" }) ctrl.AddParameter(p, UnityEngine.AnimatorControllerParameterType.Trigger);
        var sm = ctrl.layers[0].stateMachine; var move = ctrl.CreateBlendTreeInController("Move", out var tree, 0); tree.blendParameter = "Movement"; tree.useAutomaticThresholds = false; tree.AddChild(made["Idle"], 0f); tree.AddChild(made["Walk"], .5f); tree.AddChild(made["Walk"], 1f);
        var ch = tree.children; ch[1].timeScale = .7f; ch[2].timeScale = 1.3f; tree.children = ch; sm.defaultState = move;
        var attack = sm.AddState("Attack"); attack.motion = made["Attack"]; var death = sm.AddState("Death"); death.motion = made["Death"];
        var ta = sm.AddAnyStateTransition(attack); ta.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Attack"); ta.duration = .06f; ta.hasExitTime = false; ta.canTransitionToSelf = true;
        var back = attack.AddTransition(move); back.hasExitTime = true; back.exitTime = .92f; back.duration = .1f;
        var td = sm.AddAnyStateTransition(death); td.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Die"); td.duration = .08f; td.hasExitTime = false; td.canTransitionToSelf = false;
        var up = death.AddTransition(move); up.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "revive"); up.duration = .1f; up.hasExitTime = false; UnityEditor.EditorUtility.SetDirty(ctrl); UnityEditor.AssetDatabase.SaveAssets(); UnityEditor.AssetDatabase.ImportAsset(ctrlPath, UnityEditor.ImportAssetOptions.ForceSynchronousImport); ctrl = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(ctrlPath);

        var an = go.GetComponent<UnityEngine.Animator>(); an.avatar = null; an.runtimeAnimatorController = ctrl; an.applyRootMotion = false; an.cullingMode = UnityEngine.AnimatorCullingMode.CullUpdateTransforms;
        var mc = go.GetComponent<EnemyMovementController>(); mc.attackAnimationLength = blow; mc.deathAnimationLength = clips[3].Item2;
        log.AppendLine(id + ": " + ts.Count / 3 + " triangles, " + bones.Count + " joints"); Finish(go, Define(source, id, name, family, style), range, bar);
    }

    UnityEngine.GameObject Part(string part, UnityEngine.Transform hold, UnityEngine.Vector3 at, UnityEngine.Quaternion turn, float size, UnityEngine.Material mat = null)
    {
        var g = new UnityEngine.GameObject("Noon " + part.Split('-')[1]); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, preview); g.transform.SetPositionAndRotation(at, turn * UnityEngine.Quaternion.Euler(0f, 180f, 0f)); g.transform.localScale = UnityEngine.Vector3.one * size; g.transform.SetParent(hold, true);
        g.AddComponent<UnityEngine.MeshFilter>().sharedMesh = parts[part]; g.AddComponent<UnityEngine.MeshRenderer>().sharedMaterial = mat ? mat : skin; return g;
    }
    // ---- the pack's people: what is taken off, what is put on (where, from the bone, in the pose they stand in) ----
    var AE = "Assets/PolygonAncientEmpire/Prefabs/Weapons/";
    foreach (var (id, off, things, shield) in new (string, string[], (string part, string bone, UnityEngine.Vector3 at, UnityEngine.Vector3 turn, float size)[], string)[]
    {
        ("noon-legionary", new string[0], new (string, string, UnityEngine.Vector3, UnityEngine.Vector3, float)[0], "SM_Wep_Shield_02"),
        ("noon-centurion", new string[0], new (string, string, UnityEngine.Vector3, UnityEngine.Vector3, float)[0], "SM_Wep_Shield_03"),
        ("noon-senator", new string[0], new[] { ("senator-Scroll", "Hand_R", new UnityEngine.Vector3(.0f, -.09f, .04f), new UnityEngine.Vector3(20f, 0f, 0f), 1f), ("senator-Page", "Hand_L", new UnityEngine.Vector3(-.02f, -.05f, .07f), new UnityEngine.Vector3(0f, -10f, 0f), 1f) }, null),
        ("noon-statue", new string[0], new (string, string, UnityEngine.Vector3, UnityEngine.Vector3, float)[0], null),
        ("noon-gorgon", new[] { "Hair" }, new[] { ("gorgon-Hair", "Head", UnityEngine.Vector3.zero, UnityEngine.Vector3.zero, 1.12f) }, null),
        ("noon-taxman", new string[0], new[] { ("taxman-Book", "Hand_L", new UnityEngine.Vector3(-.03f, .10f, .08f), new UnityEngine.Vector3(0f, -80f, 0f), 1f), ("taxman-Purse", "Hand_R", new UnityEngine.Vector3(.0f, -.08f, .03f), UnityEngine.Vector3.zero, 1f) }, null),
        ("noon-vintner", new string[0], new[] { ("vintner-Cup", "Hand_R", new UnityEngine.Vector3(.0f, -.04f, .10f), new UnityEngine.Vector3(14f, 0f, 0f), 1f), ("vintner-Wreath", "Head", UnityEngine.Vector3.zero, UnityEngine.Vector3.zero, 1.08f) }, null),
        ("noon-champion", new string[0], new (string, string, UnityEngine.Vector3, UnityEngine.Vector3, float)[0], "SM_Wep_Shield_01"),
        ("noon-emperor", new[] { "Crown" }, new[] { ("emperor-Crown", "Head", UnityEngine.Vector3.zero, UnityEngine.Vector3.zero, 1.1f), ("emperor-Staff", "Hand_R", new UnityEngine.Vector3(.0f, .08f, .06f), new UnityEngine.Vector3(6f, 0f, 0f), 1f) }, null),
    })
    {
        var path = folder + id + ".prefab"; var go = UnityEditor.PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true).Where(q => q.name.StartsWith("Noon ")).ToList()) if (t) UnityEngine.Object.DestroyImmediate(t.gameObject);
            var idle = go.GetComponent<UnityEngine.Animator>().runtimeAnimatorController.animationClips.First(c => c.name == "Idle"); idle.SampleAnimation(go, idle.length * .3f);
            foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>(true).Where(q => off.Any(o => q.name.Contains("_" + o + "_"))).ToList()) UnityEngine.Object.DestroyImmediate(r.gameObject);
            var k = go.transform.localScale.x; UnityEngine.Transform B(string n) => go.GetComponentsInChildren<UnityEngine.Transform>(true).First(q => q.name == n);
            foreach (var (part, bone, at, turn, size) in things)
            {
                var b = B(bone); var g = Part(part, null, at * k, UnityEngine.Quaternion.Euler(turn), size * k); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, go.scene); g.transform.position += b.position; g.transform.SetParent(b, true);
            }
            if (shield != null)
            {
                var pf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(AE + shield + ".prefab"); var g = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(pf); g.name = "Noon Shield"; UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, go.scene);
                UnityEngine.Transform e = B("Elbow_L"), h = B("Hand_L"); g.transform.localScale = UnityEngine.Vector3.one * k * .85f; g.transform.SetPositionAndRotation(UnityEngine.Vector3.Lerp(e.position, h.position, .6f) + new UnityEngine.Vector3(-.09f, 0f, .05f) * k, UnityEngine.Quaternion.LookRotation(new UnityEngine.Vector3(-1f, 0f, .45f)));
                foreach (var c in g.GetComponentsInChildren<UnityEngine.Collider>(true)) UnityEngine.Object.DestroyImmediate(c); g.transform.SetParent(e, true);
            }
            if (id == "noon-emperor")
            {
                // the captain's cape, on the emperor's own shoulders: the pack's people all have the same bones
                var from = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/PolygonAncientEmpire/Prefabs/Characters/SM_Chr_Captain_Male_01.prefab").GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true).First(r => r.name.Contains("Cape"));
                UnityEngine.Transform Bone(UnityEngine.Transform src)   // the cape has a few of its own, hung where the captain has them
                {
                    var t = go.GetComponentsInChildren<UnityEngine.Transform>(true).FirstOrDefault(q => q.name == src.name || q.name == "Noon " + src.name); if (t) return t; var up = Bone(src.parent);
                    t = new UnityEngine.GameObject("Noon " + src.name).transform; UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(t.gameObject, go.scene); t.SetParent(up, false); t.localPosition = src.localPosition; t.localRotation = src.localRotation; t.localScale = src.localScale; return t;
                }
                var c = new UnityEngine.GameObject("Noon Cape"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(c, go.scene); c.transform.SetParent(go.transform, false); var sk = c.AddComponent<UnityEngine.SkinnedMeshRenderer>(); sk.sharedMesh = from.sharedMesh; sk.bones = from.bones.Select(Bone).ToArray(); sk.rootBone = from.rootBone ? Bone(from.rootBone) : null; sk.localBounds = from.localBounds;
                sk.sharedMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(UnityEditor.AssetDatabase.GUIDToAssetPath(UnityEditor.AssetDatabase.FindAssets("PolygonAncientEmpire_01_B t:material")[0]));
            }
            if (id == "noon-statue") foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>(true)) { var ms = r.sharedMaterials; for (var i = 0; i < ms.Length; i++) ms[i] = r.name.Contains("Crown") ? gilt : marble; r.sharedMaterials = ms; }
            if (id == "noon-champion") foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>(true)) if (r.name.Contains("Helmet") || r.transform.parent.name == "Noon Shield" || r.name == "Noon Shield") r.sharedMaterials = r.sharedMaterials.Select(_ => gilt).ToArray();
            UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, path); log.AppendLine("dressed " + id);
        }
        finally { UnityEditor.PrefabUtility.UnloadPrefabContents(go); }
    }

    // ---- the golden calf, and the messenger bunny ----
    foreach (var (id, name, from, things) in new (string, string, string, (string part, string bone, UnityEngine.Vector3 at, UnityEngine.Vector3 turn, float size)[])[]
    {
        ("noon-calf", "Golden Calf", "home-cow", new[] { ("calf-Garland", "joint6", new UnityEngine.Vector3(-.17f, 1.22f, 1.02f), new UnityEngine.Vector3(24f, 0f, 0f), .72f) }),
        ("noon-bunny", "Sandaled Bunny", "home-bunny", new[] { ("bunny-Cap", "actor:skin_Head_M", new UnityEngine.Vector3(0f, .252f, .118f), new UnityEngine.Vector3(12f, 0f, 0f), .036f), ("bunny-Bag", "actor:skin_Spine1Part1_M", new UnityEngine.Vector3(.105f, .185f, .0f), UnityEngine.Vector3.zero, .13f) }),
    })
    {
        var source = Source(from); var go = Copy(source, id); var all = go.GetComponentsInChildren<UnityEngine.Transform>(true); var size0 = go.transform.localScale;
        foreach (var (part, bone, at, turn, size) in things) Part(part, all.First(t => t.name == bone), UnityEngine.Vector3.Scale(at, size0), UnityEngine.Quaternion.Euler(turn), size * size0.x);
        if (id == "noon-bunny") foreach (var side in new[] { "L", "R" }) foreach (var (end, along, big) in new[] { ("back", -.016f, .056f), ("front", .070f, .040f) })
        {
            var b = all.First(t => t.name == "actor:skin_" + end + "Toes2_" + side); Part("bunny-Sandal", b, new UnityEngine.Vector3(b.position.x, .002f * size0.y, along * size0.z), UnityEngine.Quaternion.identity, big * size0.x);
        }
        if (id == "noon-calf") foreach (var r in go.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(_ => gilt).ToArray();
        Finish(go, Define(source, id, name, RavenNest.Combat.EnemyFamily.Beast, RavenNest.Combat.AttackStyle.Melee), -1f, -99f);
    }
    UnityEditor.AssetDatabase.SaveAssets();
    // the controller was made anew: whoever has the prefab loaded still points at the one that is gone
    UnityEditor.AssetDatabase.ImportAsset(folder + "noon-grape.prefab", UnityEditor.ImportAssetOptions.ForceUpdate | UnityEditor.ImportAssetOptions.ForceSynchronousImport);
}
catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview); }
System.IO.File.WriteAllText(tmp + "tower-noon-monsters.txt", log.ToString());
return log.ToString();
