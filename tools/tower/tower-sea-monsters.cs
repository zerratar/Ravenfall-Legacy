// The Sunken Fleet's monsters that no pack has (tools/tower/blender/sea/Monsters.py): the crab, the lantern jelly and the
// figurehead as skinned prefabs with clips of their own, and the home cow and bunny in what they wear under the sea. First
//   blender --background --python tools/tower/blender/sea/sea.py -- <project> Monsters
// then, with MainWorld open in edit mode:  unity command eval_file --file tools/tower/tower-sea-monsters.cs
// Out come Assets/World/Enemies/Sea/<id>.prefab, .asset (mesh), .controller, clips, and Assets/World/Enemies/<id>.asset
// (the definition a floor finds its template by). Everything is made in a preview scene; the open one is not touched.
// The clips: Idle, Walk, Attack (the blow lands at the time in the table) and Death, on the parameters the Humanoid Enemy
// controller has (Movement, Attack, Die, revive), so EnemyMovementController drives them like any other enemy.
var tmp = System.IO.Path.GetTempPath(); var log = new System.Text.StringBuilder(); var inv = System.Globalization.CultureInfo.InvariantCulture;
var main = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
const float Deg = UnityEngine.Mathf.Deg2Rad;
var own = "Assets/World/Tower/Sea/Own/"; var folder = "Assets/World/Enemies/Sea/";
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
    // what they are painted with: the sea's own shader, never opened by the hole before the camera
    UnityEngine.Material Paint(string name, float rate)
    {
        var p = "Assets/World/Tower/Sea/Sea " + name + ".mat"; var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(p);
        if (!m) { m = new UnityEngine.Material(UnityEngine.Shader.Find("Ravenfall/Tower Sea")); UnityEditor.AssetDatabase.CreateAsset(m, p); }
        m.SetTexture("_MainTex", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(own + "Swatches.png")); m.SetFloat("_Caustics", 0.22f); m.SetFloat("_Ripple", 0f); m.SetFloat("_Growth", 0f); m.SetFloat("_Smoothness", 0.3f);
        m.SetFloat("_Glow", rate > 0f ? 1.2f : 1f); m.SetFloat("_Stays", 1f); m.SetFloat("_SwayRate", rate); m.SetVector("_SwayAxis", UnityEngine.Vector3.right); m.SetVector("_SwayAcross", UnityEngine.Vector3.forward); UnityEditor.EditorUtility.SetDirty(m); return m;
    }
    var skin = Paint("Monster", 0f); var glow = Paint("Monster Glow", 2.2f);
    var joints = System.IO.File.ReadAllLines("tools/tower/blender/sea/Monsters.txt").Where(l => l.StartsWith("joint")).Select(l => l.Split('|')).ToList();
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
        a.Definition.Id = id; a.Definition.Name = name; a.Definition.Area = "Tower, the Sunken Fleet (" + name + ")"; a.Definition.Family = family; a.Definition.Style = style; UnityEditor.EditorUtility.SetDirty(a); return a;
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

    void Crab(string clip, float t, float len)
    {
        var u = t / len; var walk = clip == "Walk"; var hit = clip == "Attack"; var dead = clip == "Death";
        // sideways, as a crab goes: his front looks at you, his feet go past
        var raise = hit ? Key(t, 0f, 0f, .20f, 1f, .35f, -.45f, .75f, 0f) : 0f; var flip = dead ? Key(t, 0f, 0f, .42f, 1f, 1.2f, 1f) : 0f;
        Put("Body", 0f, walk ? .05f * UnityEngine.Mathf.Abs(Sin(u * 2f)) : dead ? Key(t, 0f, 0f, .22f, .62f, .44f, -.24f, .52f, -.17f, .62f, -.24f, 1.2f, -.24f) : .022f * Sin(u) + .10f * UnityEngine.Mathf.Max(0f, raise), hit ? Key(t, 0f, 0f, .2f, -.16f, .35f, .42f, .75f, 0f) : 0f,
            dead ? R(0f, 18f * flip, 178f * flip + 5f * Sin(u * 3f) * UnityEngine.Mathf.Clamp01((1.1f - t) * 3f) * flip) : R(-14f * raise, walk ? 90f : 0f, walk ? 4f * Sin(u) : 0f));
        foreach (var s in new[] { -1f, 1f })
        {
            var S = s < 0 ? "L" : "R"; var o = s < 0 ? .5f : 0f;
            var snap = clip == "Idle" ? UnityEngine.Mathf.Pow(UnityEngine.Mathf.Max(0f, Sin(u * 2f + o)), 3f) : walk ? .35f : 0f; var open = hit ? Key(t, 0f, .2f, .2f, 1f, .33f, 1f, .38f, 0f, .75f, .2f) : dead ? Key(t, 0f, 1f, .5f, .3f) : snap;
            Put("Arm" + S, 0f, 0f, 0f, R(-52f * UnityEngine.Mathf.Max(0f, raise) + 14f * UnityEngine.Mathf.Max(0f, -raise) + (clip == "Idle" ? 5f * Sin(u + o) : 0f) - (dead ? 30f * flip : 0f), -s * (hit ? 26f * UnityEngine.Mathf.Max(0f, -raise) * 2f : 0f), s * (walk ? 12f : 4f * Sin(u + o))));
            Put("Claw" + S, 0f, 0f, 0f, R(walk ? -18f : -8f * snap, 0f, 0f)); Put("Finger" + S, 0f, 0f, 0f, R(0f, -s * 34f * open, 0f));
            Put("Eye" + S, 0f, 0f, 0f, R(dead ? 40f * flip : 6f * Sin(u * 2f + o), 0f, -s * (dead ? 30f * flip : 5f * Sin(u + .2f))));
            for (var i = 0; i < 3; i++)
            {
                var ph = u + ((i + (s > 0 ? 1 : 0)) % 2) * .5f; var lift = walk ? UnityEngine.Mathf.Max(0f, Sin(ph)) : 0f; var reach = walk ? UnityEngine.Mathf.Cos(ph * 2f * UnityEngine.Mathf.PI) : 0f; var curl = dead ? flip * (58f + 7f * Sin(u * 4f + i * .3f) * UnityEngine.Mathf.Clamp01((1.1f - t) * 3f)) : 0f;
                Put("Leg" + S + i, 0f, 0f, 0f, R(0f, s * (8f - 14f * i), s * (24f * lift + curl * .6f - 6f * UnityEngine.Mathf.Max(0f, raise)))); Put("Shin" + S + i, 0f, 0f, 0f, R(0f, 0f, -s * (curl - 17f * reach + 10f * lift)));
            }
        }
    }
    void Jelly(string clip, float t, float len)
    {
        var u = t / len; var walk = clip == "Walk"; var hit = clip == "Attack"; var dead = clip == "Death"; var beat = Sin(u * (clip == "Idle" ? 2f : walk ? 1f : 0f));
        var wind = hit ? Key(t, 0f, 0f, .28f, 1f, .45f, -1f, .9f, 0f) : 0f; var sink = dead ? Key(t, 0f, 0f, .75f, 1f, 1.3f, 1f) : 0f;
        Put("Body", 0f, dead ? -1.42f * sink : .13f * Sin(u) + .05f * beat + .22f * wind, hit ? Key(t, 0f, 0f, .28f, -.35f, .45f, .55f, .9f, 0f) : 0f, R(walk ? 20f + 4f * beat : -26f * wind + 14f * sink, 0f, dead ? 24f * sink : 4f * Sin(u)),
            1f + .08f * beat + .18f * wind + .28f * sink, 1f - .10f * beat - .22f * wind - .62f * sink, 1f + .08f * beat + .18f * wind + .28f * sink);
        for (var g = 0; g < 4; g++)
        {
            var a = (g * 90f + 45f) * Deg; var d = new UnityEngine.Vector3(UnityEngine.Mathf.Cos(a), 0f, UnityEngine.Mathf.Sin(a)); var flare = 7f + 9f * Sin(u * (walk ? 1f : 2f) - .18f) + (hit ? 48f * UnityEngine.Mathf.Max(0f, wind) : 0f) + 66f * sink;
            var q = UnityEngine.Quaternion.AngleAxis(flare, UnityEngine.Vector3.Cross(UnityEngine.Vector3.down, d)); if (walk) q = R(26f, 0f, 0f) * q; if (hit) q = R(-72f * UnityEngine.Mathf.Max(0f, -wind), 0f, 0f) * q; Put("Arms" + g, 0f, 0f, 0f, q);
        }
    }
    void Figure(string clip, float t, float len)
    {
        var u = t / len; var walk = clip == "Walk"; var hit = clip == "Attack"; var dead = clip == "Death";
        var bend = hit ? Key(t, 0f, 0f, .34f, -20f, .55f, 30f, .70f, 26f, 1.1f, 0f) : 0f; var fall = dead ? Key(t, 0f, 0f, .14f, -6f, .62f, 86f, .74f, 78f, .86f, 86f, 1.3f, 86f) : 0f; var hop = walk ? UnityEngine.Mathf.Abs(Sin(u)) : 0f;
        Put("Base", 0f, walk ? .26f * hop : dead ? .22f * fall / 86f : 0f, hit ? Key(t, 0f, 0f, .34f, -.1f, .55f, .35f, 1.1f, 0f) : 0f, R(walk ? 10f * (hop - .45f) : hit ? bend * .35f : -fall, 0f, walk ? 7f * Sin(u) : 0f));
        Put("Body", 0f, 0f, 0f, R(bend * .7f, clip == "Idle" ? 3f * Sin(u) : 0f, clip == "Idle" ? 1.5f * Sin(u + .25f) : 0f));
        // the arm that points: it sinks little by little, and she lifts it again, because somebody has to
        var tired = clip == "Idle" ? Key(t, 0f, 0f, len * .62f, 30f, len * .70f, 32f, len * .80f, -4f, len, 0f) : 0f;
        Put("ArmR", 0f, 0f, 0f, R(hit ? Key(t, 0f, 0f, .34f, -118f, .55f, 34f, .72f, 30f, 1.1f, 0f) : tired, 0f, 0f)); Put("ArmL", 0f, 0f, 0f, R(clip == "Idle" ? 2f * Sin(u) : 0f, 0f, walk ? -8f * hop : 0f));
        Put("Head", 0f, 0f, 0f, R(clip == "Idle" ? Key(t, 0f, 0f, len * .5f, 14f, len * .66f, 16f, len * .8f, -5f, len, 0f) : hit ? -bend * .4f : dead ? 14f * fall / 86f : 0f, clip == "Idle" ? 12f * Sin(u) : 0f, 0f));
    }

    foreach (var (kind, id, name, family, style, range, bar, blow, clips, act, mat, box) in new (string, string, string, RavenNest.Combat.EnemyFamily, RavenNest.Combat.AttackStyle, float, float, float, (string, float)[], System.Action<string, float, float>, UnityEngine.Material, UnityEngine.Bounds)[]
    {
        ("crab", "sea-crab", "Snapclaw Crab", RavenNest.Combat.EnemyFamily.Beast, RavenNest.Combat.AttackStyle.Melee, 3.5f, -.5f, .35f, new[] { ("Idle", 2.4f), ("Walk", .5f), ("Attack", .75f), ("Death", 1.2f) }, Crab, skin, new UnityEngine.Bounds(new UnityEngine.Vector3(0f, .8f, 0f), new UnityEngine.Vector3(4f, 2.6f, 4f))),
        ("jelly", "sea-jelly", "Lantern Jelly", RavenNest.Combat.EnemyFamily.Beast, RavenNest.Combat.AttackStyle.Magic, 2f, .7f, .45f, new[] { ("Idle", 3f), ("Walk", 1f), ("Attack", .9f), ("Death", 1.3f) }, Jelly, glow, new UnityEngine.Bounds(new UnityEngine.Vector3(0f, 1.4f, 0f), new UnityEngine.Vector3(4f, 3.6f, 4f))),
        ("figure", "sea-figurehead", "The Figurehead", RavenNest.Combat.EnemyFamily.Construct, RavenNest.Combat.AttackStyle.Melee, 3.5f, .75f, .55f, new[] { ("Idle", 5f), ("Walk", 1f), ("Attack", 1.1f), ("Death", 1.3f) }, Figure, skin, new UnityEngine.Bounds(new UnityEngine.Vector3(0f, 1.3f, 0f), new UnityEngine.Vector3(5f, 5f, 5f))),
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
        if (kind == "jelly") { var l = new UnityEngine.GameObject("Glow").AddComponent<UnityEngine.Light>(); l.transform.SetParent(bones["Body"], false); l.type = UnityEngine.LightType.Point; l.color = new UnityEngine.Color(.72f, .55f, 1f); l.range = 5f; l.intensity = 2f; l.shadows = UnityEngine.LightShadows.None; }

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
        var up = death.AddTransition(move); up.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "revive"); up.duration = .1f; up.hasExitTime = false; UnityEditor.EditorUtility.SetDirty(ctrl);

        var an = go.GetComponent<UnityEngine.Animator>(); an.avatar = null; an.runtimeAnimatorController = ctrl; an.applyRootMotion = false; an.cullingMode = UnityEngine.AnimatorCullingMode.CullUpdateTransforms;
        var mc = go.GetComponent<EnemyMovementController>(); mc.attackAnimationLength = blow; mc.deathAnimationLength = clips[3].Item2;
        log.AppendLine(id + ": " + ts.Count / 3 + " triangles, " + bones.Count + " joints"); Finish(go, Define(source, id, name, family, style), range, bar);
    }

    // ---- the cow and the bunny, dressed for the sea ----
    foreach (var (id, name, from, bone, things) in new (string, string, string, string, (string part, UnityEngine.Vector3 at, UnityEngine.Vector3 turn, float size)[])[]
    {
        ("sea-cow", "Salt Cow", "home-cow", "joint6", new[] { ("cow-Goggles", new UnityEngine.Vector3(-.17f, 1.40f, 1.42f), new UnityEngine.Vector3(28f, 0f, 0f), .42f), ("cow-Snorkel", new UnityEngine.Vector3(-.17f, 1.34f, 1.46f), new UnityEngine.Vector3(10f, 0f, 0f), .52f), ("cow-Weed", new UnityEngine.Vector3(-.17f, 1.42f, 1.25f), new UnityEngine.Vector3(0f, 0f, 0f), .55f) }),
        ("sea-bunny", "Sea Bunny", "home-bunny", "actor:skin_Head_M", new[] { ("bunny-Goggles", new UnityEngine.Vector3(0f, .235f, .20f), new UnityEngine.Vector3(8f, 0f, 0f), .17f), ("bunny-Ring", new UnityEngine.Vector3(0f, .13f, .01f), new UnityEngine.Vector3(-6f, 0f, 0f), .24f) }),
    })
    {
        var source = Source(from); var go = Copy(source, id); var all = go.GetComponentsInChildren<UnityEngine.Transform>(true); var head = all.First(t => t.name == bone);
        foreach (var (part, at, turn, size) in things)
        {
            var hold = part.EndsWith("Ring") ? all.First(t => t.name == "actor:skin_Spine1Part1_M") : head; var g = new UnityEngine.GameObject(part.Split('-')[1]); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, preview);
            g.transform.SetPositionAndRotation(UnityEngine.Vector3.Scale(at, go.transform.localScale), UnityEngine.Quaternion.Euler(turn) * UnityEngine.Quaternion.Euler(0f, 180f, 0f)); g.transform.localScale = UnityEngine.Vector3.one * size; g.transform.SetParent(hold, true);
            g.AddComponent<UnityEngine.MeshFilter>().sharedMesh = parts[part]; g.AddComponent<UnityEngine.MeshRenderer>().sharedMaterial = skin;
        }
        Finish(go, Define(source, id, name, RavenNest.Combat.EnemyFamily.Beast, RavenNest.Combat.AttackStyle.Melee), -1f, -99f);
    }
    UnityEditor.AssetDatabase.SaveAssets();
}
catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview); }
System.IO.File.WriteAllText(tmp + "tower-sea-monsters.txt", log.ToString());
return log.ToString();
