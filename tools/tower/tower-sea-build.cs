// Floor 8, the Sunken Fleet (v0.9.9): builds a place's scene from what tools/tower/blender/sea/sea.py made for it (its
// FBX in Assets/World/Tower/Sea/Own and its .txt of lights, spots, shafts and bubbles). The place's key (the scene's name
// without Tower_) in %TEMP%/tower-sea-key.txt. Log: %TEMP%/tower-sea-build.txt; it saves nothing unless the walk check
// says "problems 0". Safe to run again: the scene is made anew and the owner's hand edits are put back (TowerPlaceEdits).
// Run with only MainWorld open and the editor not playing:  unity command eval_file --file tools/tower/tower-sea-build.cs
var tmp = System.IO.Path.GetTempPath();
var log = new System.Text.StringBuilder();
var inv = System.Globalization.CultureInfo.InvariantCulture;
var main = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.sceneCount != 1 || main.name != "MainWorld") { System.IO.File.WriteAllText(tmp + "tower-sea-build.txt", "ERROR needs only MainWorld, in edit mode"); return null; }
UnityEngine.SceneManagement.Scene scene = default;
var watch = System.Diagnostics.Stopwatch.StartNew(); void Lap(string what) { log.AppendLine("took " + what + " " + (watch.ElapsedMilliseconds / 1000f).ToString("0.0", inv) + " s"); watch.Restart(); }
System.IO.File.WriteAllText(tmp + "tower-sea-build.txt", "running");
try
{
    var key = System.IO.File.ReadAllText(tmp + "tower-sea-key.txt").Trim();
    var title = key == "ShipGraveyard" ? "The Ship Graveyard" : key == "KelpForest" ? "The Kelp Forest" : key == "SunkenPort" ? "The Sunken Port" : key == "Maelstrom" ? "The Maelstrom" : key == "SmugglersCave" ? "The Smugglers' Cave" : key == "Flagship" ? "The Flagship" : key == "Saltlantern" ? "Saltlantern" : null;
    var isTown = key == "Saltlantern";   // a town: people, work places and a cutscene instead of monsters
    if (title == null) throw new System.Exception("unknown place " + key);
    var own = "Assets/World/Tower/Sea/Own/"; var sea = "Assets/World/Tower/Sea/";
    var sceneName = "Tower_" + key; var path = "Assets/Scenes/Tower/" + sceneName + ".unity"; var data = "Assets/Scenes/Tower/" + sceneName;
    if (!UnityEditor.AssetDatabase.IsValidFolder(data)) UnityEditor.AssetDatabase.CreateFolder("Assets/Scenes/Tower", sceneName);
    var sync = UnityEditor.ImportAssetOptions.ForceSynchronousImport;

    // ---- the models and the swatches (and the shaders, with the light they share) ----
    foreach (var f in new[] { "SeaLight.hlsl", "TowerSea.shader", "TowerSeaSurface.shader" })
    {
        // only when they changed: every import compiles all their variants again, which takes a minute
        var stamp = System.IO.File.GetLastWriteTimeUtc(sea + f).Ticks.ToString(); if (UnityEditor.SessionState.GetString("TowerSea " + f, "") == stamp) continue;
        UnityEditor.AssetDatabase.ImportAsset(sea + f, sync); UnityEditor.SessionState.SetString("TowerSea " + f, stamp);
    }
    UnityEditor.AssetDatabase.ImportAsset(own + "Swatches.png", sync);
    var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(own + "Swatches.png");
    if (ti.mipmapEnabled || ti.textureCompression != UnityEditor.TextureImporterCompression.Uncompressed || ti.npotScale != UnityEditor.TextureImporterNPOTScale.None)
    {
        ti.mipmapEnabled = false; ti.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed; ti.filterMode = UnityEngine.FilterMode.Point; ti.npotScale = UnityEditor.TextureImporterNPOTScale.None;
        ti.alphaSource = UnityEditor.TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = false; ti.wrapMode = UnityEngine.TextureWrapMode.Clamp; ti.SaveAndReimport();
    }
    UnityEditor.AssetDatabase.ImportAsset(own + key + ".fbx", sync);
    var mi = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(own + key + ".fbx");
    if (mi.materialImportMode != UnityEditor.ModelImporterMaterialImportMode.None || mi.importAnimation || mi.importNormals != UnityEditor.ModelImporterNormals.Import)
    {
        mi.materialImportMode = UnityEditor.ModelImporterMaterialImportMode.None; mi.importAnimation = false; mi.importCameras = false; mi.importLights = false; mi.importBlendShapes = false;
        mi.animationType = UnityEditor.ModelImporterAnimationType.None; mi.importNormals = UnityEditor.ModelImporterNormals.Import; mi.importTangents = UnityEditor.ModelImporterTangents.None;
        mi.indexFormat = UnityEditor.ModelImporterIndexFormat.UInt32; mi.swapUVChannels = false; mi.generateSecondaryUV = false; mi.SaveAndReimport();
    }
    Lap("import");
    var swatches = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(own + "Swatches.png");

    // ---- one material per kind, shared by all the floor's places ----
    UnityEngine.Material Mat(string name, string shader, System.Action<UnityEngine.Material> set)
    {
        var p = sea + "Sea " + name + ".mat"; var s = UnityEngine.Shader.Find(shader); if (!s) throw new System.Exception("no shader " + shader);
        var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(p);
        if (!m) { m = new UnityEngine.Material(s); UnityEditor.AssetDatabase.CreateAsset(m, p); }
        m.shader = s; if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", swatches); set(m); UnityEditor.EditorUtility.SetDirty(m); return m;
    }
    void Look(UnityEngine.Material m, float net, float ripple, float growth, float smooth) { m.SetFloat("_Caustics", net); m.SetFloat("_Ripple", ripple); m.SetFloat("_Growth", growth); m.SetFloat("_Smoothness", smooth); m.SetFloat("_SwayRate", 0f); m.SetFloat("_Glow", 1.15f); }
    void Swim(UnityEngine.Material m, UnityEngine.Vector3 along, UnityEngine.Vector3 across, float rate) { m.SetVector("_SwayAxis", along); m.SetVector("_SwayAcross", across); m.SetFloat("_SwayRate", rate); }
    var mats = new System.Collections.Generic.Dictionary<string, UnityEngine.Material>
    {
        ["Sand"] = Mat("Sand", "Ravenfall/Tower Sea", m => Look(m, 0.42f, 1f, 0f, 0.05f)),
        ["Solid"] = Mat("Solid", "Ravenfall/Tower Sea", m => { Look(m, 0.36f, 0f, 0.6f, 0.14f); m.SetColor("_GrowthColor", new UnityEngine.Color(0.30f, 0.46f, 0.24f)); }),
        ["Live"] = Mat("Live", "Ravenfall/Tower Sea", m => Look(m, 0.30f, 0f, 0f, 0.22f)),
        ["Sway"] = Mat("Sway", "Ravenfall/Tower Sea", m => { Look(m, 0.45f, 0f, 0f, 0.15f); Swim(m, new UnityEngine.Vector3(1f, 0f, 0.35f), new UnityEngine.Vector3(-0.3f, 0f, 0.8f), 0.8f); }),
        ["Far"] = Mat("Far", "Ravenfall/Tower Sea", m => Look(m, 0f, 0f, 0f, 0.05f)),
        ["Whale"] = Mat("Whale", "Ravenfall/Tower Sea", m => { Look(m, 0.8f, 0f, 0f, 0.25f); Swim(m, UnityEngine.Vector3.up, UnityEngine.Vector3.zero, 0.9f); }),
        ["Fish"] = Mat("Fish", "Ravenfall/Tower Sea", m => { Look(m, 0.3f, 0f, 0f, 0.4f); Swim(m, UnityEngine.Vector3.right, UnityEngine.Vector3.zero, 6.5f); }),
        ["Jelly"] = Mat("Jelly", "Ravenfall/Tower Sea", m => { Look(m, 0f, 0f, 0f, 0.3f); m.SetFloat("_Glow", 1.5f); Swim(m, UnityEngine.Vector3.right, UnityEngine.Vector3.forward, 1.6f); }),
        ["Surface"] = Mat("Surface", "Ravenfall/Tower Sea Surface", m => { }),
    };
    // a bubble: a thin bright ring with a glint, made here
    var bubblePng = own + "Bubble.png";
    if (!System.IO.File.Exists(bubblePng))
    {
        var t = new UnityEngine.Texture2D(64, 64, UnityEngine.TextureFormat.RGBA32, false);
        for (var y = 0; y < 64; y++) for (var x = 0; x < 64; x++)
        {
            var d = new UnityEngine.Vector2(x - 31.5f, y - 31.5f) / 30f; var r = d.magnitude;
            var a = UnityEngine.Mathf.Clamp01(1f - UnityEngine.Mathf.Abs(r - 0.84f) / 0.13f) * 0.8f + (r < 0.84f ? 0.10f : 0f) + UnityEngine.Mathf.Clamp01(1f - (d - new UnityEngine.Vector2(-0.34f, 0.38f)).magnitude / 0.2f);
            t.SetPixel(x, y, new UnityEngine.Color(1f, 1f, 1f, UnityEngine.Mathf.Clamp01(a)));
        }
        System.IO.File.WriteAllBytes(bubblePng, UnityEngine.ImageConversion.EncodeToPNG(t)); UnityEngine.Object.DestroyImmediate(t);
        UnityEditor.AssetDatabase.ImportAsset(bubblePng, sync);
        var bi = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(bubblePng); bi.alphaIsTransparency = true; bi.wrapMode = UnityEngine.TextureWrapMode.Clamp; bi.SaveAndReimport();
    }
    var bubbleMat = Mat("Bubble", "Universal Render Pipeline/Particles/Unlit", m =>
    {
        m.SetTexture("_BaseMap", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(bubblePng)); m.SetColor("_BaseColor", new UnityEngine.Color(0.80f, 1f, 1f, 0.75f));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetOverrideTag("RenderType", "Transparent"); m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
    });

    // ---- the floor ----
    scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive);
    var root = new UnityEngine.GameObject((isTown ? "Tower Town - " : "Tower Floor - ") + title); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
    root.transform.position = new UnityEngine.Vector3(isTown ? 4800f : 0f, 0f, -6000f);
    UnityEngine.Transform Child(string n, UnityEngine.Transform parent) { var g = new UnityEngine.GameObject(n); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, scene); g.transform.SetParent(parent, false); return g.transform; }
    var fights = isTown ? null : root.AddComponent<TowerFloor>(); var town = isTown ? root.AddComponent<TowerTown>() : null; TowerPlace floor = isTown ? (TowerPlace)town : fights;
    floor.Radius = isTown ? 95f : 135f;
    floor.SkyAmbient = new UnityEngine.Color(0.40f, 0.70f, 0.80f);
    floor.EquatorAmbient = new UnityEngine.Color(0.30f, 0.52f, 0.58f);
    floor.GroundAmbient = new UnityEngine.Color(0.24f, 0.29f, 0.30f);
    floor.FogColor = new UnityEngine.Color(0.09f, 0.47f, 0.54f);
    floor.FogDensity = 0.0074f;
    floor.SunColor = new UnityEngine.Color(1f, 0.96f, 0.88f);
    floor.SunIntensity = 1.08f;
    floor.SunAngles = new UnityEngine.Vector3(60f, -28f, 0f);
    UnityEngine.Transform townPeople = null, arrival = null;
    if (isTown)
    {
        town.Key = "saltlantern"; town.TitleColor = new UnityEngine.Color(1f, 0.83f, 0.45f); town.TitleOutline = new UnityEngine.Color(0.03f, 0.20f, 0.27f);
        floor.EquatorAmbient = new UnityEngine.Color(0.40f, 0.52f, 0.55f); floor.GroundAmbient = new UnityEngine.Color(0.33f, 0.29f, 0.26f); floor.FogDensity = 0.0062f; floor.SunIntensity = 1.12f;
        town.Strolls = Child("Strolls", root.transform); town.RestSpots = Child("Resting Place", root.transform); town.Work = Child("Work", root.transform);
        town.Cutscene = Child("Cutscene", root.transform); arrival = Child("Arrival", town.Cutscene); townPeople = Child("People Marks", root.transform);
    }
    var sky = root.AddComponent<TowerSky>();
    sky.Horizon = floor.FogColor; sky.Zenith = new UnityEngine.Color(0.16f, 0.72f, 0.74f);
    var water = root.AddComponent<TowerSea>();
    if (key == "Maelstrom")   // the kraken's arm Captain Fathom calls down (TowerBossArms), bent by the game: the mesh must be readable
    {
        var af = own + "KrakenArm.fbx"; UnityEditor.AssetDatabase.ImportAsset(af, UnityEditor.ImportAssetOptions.ForceSynchronousImport);
        var am = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(af);
        if (!am.isReadable || am.materialImportMode != UnityEditor.ModelImporterMaterialImportMode.None || am.importNormals != UnityEditor.ModelImporterNormals.Import)
        {
            am.isReadable = true; am.materialImportMode = UnityEditor.ModelImporterMaterialImportMode.None; am.importAnimation = false; am.importCameras = false; am.importLights = false;
            am.animationType = UnityEditor.ModelImporterAnimationType.None; am.importNormals = UnityEditor.ModelImporterNormals.Import; am.importTangents = UnityEditor.ModelImporterTangents.None; am.swapUVChannels = false; am.SaveAndReimport();
        }
        water.Arm = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(af).GetComponentInChildren<UnityEngine.MeshFilter>().sharedMesh;
        water.ArmMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(sea + "Sea Live.mat");
        if (!water.Arm || !water.ArmMaterial) log.AppendLine("ERROR no kraken arm");
    }

    var art = Child("Sunken Fleet", root.transform);
    var turned = UnityEngine.Quaternion.Euler(0f, 180f, 0f);   // Blender's FBX faces the other way
    var land = Child("Sea Floor", art); land.localRotation = turned;
    var walkable = Child("Walkable", root.transform); walkable.localRotation = turned;
    var swim = Child("Swimmers", art); var extras = new System.Collections.Generic.List<UnityEngine.GameObject>(); var swimmers = new System.Collections.Generic.SortedDictionary<string, UnityEngine.Transform>();
    var tris = 0; var drawn = 0; var leafs = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<(UnityEngine.Mesh mesh, string kind)>>();
    foreach (var mf in UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(own + key + ".fbx").GetComponentsInChildren<UnityEngine.MeshFilter>())
    {
        var kind = mf.name.Split('_')[0];
        if (kind == "Walk" || kind == "Barrier")
        {
            var c = Child(mf.name, walkable).gameObject; c.AddComponent<UnityEngine.MeshCollider>().sharedMesh = mf.sharedMesh;
            if (kind == "Barrier") { var mod = c.AddComponent<Unity.AI.Navigation.NavMeshModifier>(); mod.overrideArea = true; mod.area = 1; }
            continue;
        }
        if (kind.StartsWith("Leaf"))
        {
            // a gate's door leaf, its hinge at the origin: hung in every gate below (LeafL-Solid, LeafR-Live: the side, the material)
            var side = kind.Substring(4, 1); if (!leafs.TryGetValue(side, out var list)) leafs[side] = list = new System.Collections.Generic.List<(UnityEngine.Mesh, string)>();
            list.Add((mf.sharedMesh, kind.Substring(5))); continue;
        }
        var fish = kind.StartsWith("Fish"); var jelly = kind.StartsWith("Jelly"); var parent = land;
        if (fish || jelly || kind == "Whale") { parent = Child(kind, swim); swimmers[kind] = parent; }
        var go = Child(mf.name, parent).gameObject; if (parent != land) go.transform.localRotation = turned;
        go.AddComponent<UnityEngine.MeshFilter>().sharedMesh = mf.sharedMesh;
        var r = go.AddComponent<UnityEngine.MeshRenderer>(); r.sharedMaterial = mats[fish ? "Fish" : jelly ? "Jelly" : kind];
        var casts = kind == "Solid" || kind == "Live" || kind == "Sway"; if (mf.name.Contains("Wreck") && !mf.name.Contains("Wreck_bridge") || mf.name.Contains("Wall")) casts = false;
        r.shadowCastingMode = casts ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        if (kind == "Surface" || kind == "Far") r.receiveShadows = false;
        if (kind == "Surface") extras.Add(go);
        for (var i = 0; i < mf.sharedMesh.subMeshCount; i++) tris += (int)mf.sharedMesh.GetIndexCount(i) / 3; drawn++;
    }

    // ---- what the layout wrote down ----
    var spawns = Child("Spawns", root.transform); if (fights) fights.Spawns = spawns;
    var spawn = Child("Spawn Point", root.transform); floor.SpawnPoint = spawn; var boss = Child("Boss Point", root.transform); if (fights) fights.BossPoint = boss;
    var lamps = Child("Lanterns", art); var shafts = Child("Shafts", art); var bubbles = Child("Bubbles", art); extras.Add(bubbles.gameObject);
    var sun = UnityEngine.Quaternion.Euler(floor.SunAngles); var rng = new System.Random(8); var lights = 0;
    var rounds = new System.Collections.Generic.List<TowerSea.Swimmer>();
    var cross = new System.Collections.Generic.List<UnityEngine.Vector3>(); var ways = new System.Collections.Generic.List<(string way, UnityEngine.Vector3 at)>();
    // a place of rooms (TowerRoute): "zone" begins a room at its arrival, the spots after it are its own, "gate" is its way on
    var zones = new System.Collections.Generic.List<TowerZone>(); UnityEngine.Transform zonesRoot = null, gatesRoot = null;
    foreach (var line in System.IO.File.ReadAllLines("tools/tower/blender/sea/" + key + ".txt"))
    {
        if (string.IsNullOrWhiteSpace(line)) continue;
        var a = line.Split('|'); float F(int i) => float.Parse(a[i], inv); var p = new UnityEngine.Vector3(F(1), F(2), F(3));
        switch (a[0])
        {
            case "spawn": spawn.localPosition = p; break;
            case "boss": boss.localPosition = p; break;
            case "beam":
                // the lighthouse's: two shafts of light going round, for nobody
                var lampAt = Child("Lamp Beam", art); lampAt.localPosition = p; lampAt.gameObject.AddComponent<AutoRotate>().rotationSpeed = new UnityEngine.Vector3(0f, 14f, 0f); extras.Add(lampAt.gameObject);
                foreach (var way1 in new[] { 0f, 180f })
                {
                    var ray = Child("Ray", lampAt); ray.localRotation = UnityEngine.Quaternion.Euler(3f, way1, 0f); ray.localPosition = ray.localRotation * UnityEngine.Vector3.forward * 2.2f;
                    var rs = ray.gameObject.AddComponent<TowerLightShaft>(); rs.Width = 2.0f; rs.Height = 2.2f; rs.Length = 62f; rs.Spread = 4.2f; rs.Tint = new UnityEngine.Color(1f, 0.86f, 0.52f, 0.13f);
                }
                break;
            case "mark": case "shot": case "stroll": case "rest": case "work":
                // where, what it looks at, and (all but shots and strolls) its name
                UnityEngine.Transform mk;
                if (a[0] == "mark") mk = a[7] == "spawn" ? spawn : Child(a[7], townPeople);
                else if (a[0] == "shot") mk = Child("Shot " + (arrival.childCount + 1), arrival);
                else if (a[0] == "stroll") mk = Child("Stroll", town.Strolls);
                else if (a[0] == "rest") mk = Child(a[7] + " " + (town.RestSpots.childCount + 1), town.RestSpots);
                else { var kindOf = town.Work.Find(a[7]); if (!kindOf) kindOf = Child(a[7], town.Work); mk = Child("Stand " + (kindOf.childCount + 1), kindOf); }
                mk.localPosition = p; var looks = new UnityEngine.Vector3(F(4), F(5), F(6)) - p; if (a[0] != "shot") looks.y = 0f; mk.localRotation = UnityEngine.Quaternion.LookRotation(looks); break;
            case "cross": cross.Add(p); break;
            case "way": ways.Add((a[4], p)); break;
            case "zone":
                if (!zonesRoot) { zonesRoot = Child("Zones", root.transform); gatesRoot = Child("Gates", root.transform); }
                var zt = Child("Zone " + zones.Count + " - " + a[4], zonesRoot); var zone = zt.gameObject.AddComponent<TowerZone>(); zone.Title = a[4];
                zone.Entry = Child("Entry", zt); zone.Entry.localPosition = p; zone.Spawns = Child("Spawns", zt); zones.Add(zone); break;
            case "gate":
                // x, h, y, yaw (toward the next room), half the doorway's width, its height
                var gt = Child("Gate " + (zones.Count - 1) + " (" + zones[zones.Count - 1].Title + ")", gatesRoot); gt.localPosition = p; gt.localRotation = UnityEngine.Quaternion.Euler(0f, -F(4), 0f);
                var gate = gt.gameObject.AddComponent<TowerGate>(); var half = F(5); var high = F(6); var hinges = new System.Collections.Generic.List<UnityEngine.Transform>(); var opens = new System.Collections.Generic.List<float>();
                foreach (var side in new[] { "L", "R" })
                {
                    var hinge = Child(side == "L" ? "Left Leaf" : "Right Leaf", gt); hinge.localPosition = new UnityEngine.Vector3(side == "L" ? -half : half, 0f, 0f);
                    foreach (var (mesh, of) in leafs[side])
                    {
                        var lg = Child("Leaf " + of, hinge).gameObject; lg.transform.localRotation = turned; lg.AddComponent<UnityEngine.MeshFilter>().sharedMesh = mesh;
                        var lm = lg.AddComponent<UnityEngine.MeshRenderer>(); lm.sharedMaterial = mats[of]; for (var i = 0; i < mesh.subMeshCount; i++) tris += (int)mesh.GetIndexCount(i) / 3; drawn++;
                    }
                    hinges.Add(hinge); opens.Add(side == "L" ? -100f : 100f);
                }
                gate.Leaves = hinges.ToArray(); gate.OpenYaw = opens.ToArray();
                var seal = Child("Seal", gt); gate.Seal = seal.gameObject; var wardAt = Child("Ward", seal); wardAt.localPosition = new UnityEngine.Vector3(0f, 0.02f, -0.35f);
                var ward = wardAt.gameObject.AddComponent<TowerWard>(); ward.Width = half * 2f - 0.1f; ward.Height = high; ward.Apron = 2.4f; ward.Tint = new UnityEngine.Color(0.30f, 0.95f, 1f, 0.6f);
                var sl = Child("Seal Light", gt).gameObject.AddComponent<UnityEngine.Light>(); sl.transform.localPosition = new UnityEngine.Vector3(0f, 2f, -1.6f); sl.type = UnityEngine.LightType.Point; sl.color = new UnityEngine.Color(0.35f, 0.95f, 1f); sl.range = 9f; sl.intensity = 4f; sl.shadows = UnityEngine.LightShadows.None; gate.SealLight = sl; lights++;
                var stop = gt.gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>(); stop.shape = UnityEngine.AI.NavMeshObstacleShape.Box; stop.size = new UnityEngine.Vector3(half * 2f, 3f, 1.2f); stop.center = new UnityEngine.Vector3(0f, 1.5f, 0f); stop.carving = true; stop.carveOnlyStationary = false; stop.enabled = false;
                zones[zones.Count - 1].Exit = gate; break;
            case "spot":
                if (zones.Count > 0) { var own1 = Child("Spot", zones[zones.Count - 1].Spawns); own1.localPosition = p; own1.localRotation = UnityEngine.Quaternion.Euler(0f, rng.Next(360), 0f); }
                var s = Child("Spot", spawns); s.localPosition = p; s.localRotation = UnityEngine.Quaternion.Euler(0f, rng.Next(360), 0f); break;
            case "warm": case "cold":
                var l = Child(a[0] == "warm" ? "Lamp" : "Glow", lamps).gameObject.AddComponent<UnityEngine.Light>(); l.transform.localPosition = p; l.type = UnityEngine.LightType.Point; l.shadows = UnityEngine.LightShadows.None;
                l.range = F(4); l.intensity = F(5); l.color = a[0] == "warm" ? new UnityEngine.Color(1f, 0.62f, 0.28f) : new UnityEngine.Color(0.30f, 0.92f, 1f); lights++; break;
            case "shaft":
                // from the surface down along the sun, landing where the layout says
                var h = Child("Shaft", shafts); var down = sun * UnityEngine.Vector3.forward; h.localRotation = sun;
                h.localPosition = new UnityEngine.Vector3(p.x, 1f, p.z) - down * (40f / -down.y);
                var ls = h.gameObject.AddComponent<TowerLightShaft>(); ls.Width = F(4); ls.Height = F(4) * 0.55f; ls.Length = 40f / -down.y; ls.Spread = 1.7f; ls.Tint = new UnityEngine.Color(0.62f, 1f, 0.94f, 0.055f); break;
            case "swim":
                // the whale and the schools on their rounds, the jellies drifting with their own light
                if (!swimmers.TryGetValue(a[4], out var body)) throw new System.Exception("no swimmer " + a[4]);
                rounds.Add(new TowerSea.Swimmer { Body = body, Middle = p, Radii = new UnityEngine.Vector2(F(5), F(6)), Seconds = F(7), Start = F(8), Bob = F(9), Drifts = a[10] == "1" });
                if (a[10] == "1")
                {
                    var g = Child("Glow", body).gameObject.AddComponent<UnityEngine.Light>(); g.transform.localPosition = new UnityEngine.Vector3(0f, -0.8f, 0f); g.type = UnityEngine.LightType.Point; g.shadows = UnityEngine.LightShadows.None;
                    g.range = 11f; g.intensity = 4f; g.color = new UnityEngine.Color(0.72f, 0.55f, 1f); lights++;
                }
                break;
            case "bubbles":
                var b = Child("Bubbles", bubbles); b.localPosition = p; b.localRotation = UnityEngine.Quaternion.Euler(-90f, 0f, 0f);
                var ps = b.gameObject.AddComponent<UnityEngine.ParticleSystem>(); var pm = ps.main; pm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(6f, 9f); pm.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(1.3f, 2.4f);
                pm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.10f, 0.42f); pm.maxParticles = 60; pm.prewarm = true; pm.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local; pm.startColor = UnityEngine.Color.white;
                var em = ps.emission; em.rateOverTime = 2.2f; var sh = ps.shape; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = 5f; sh.radius = 0.5f;
                var no = ps.noise; no.enabled = true; no.strength = 0.35f; no.frequency = 0.5f; no.quality = UnityEngine.ParticleSystemNoiseQuality.Low;
                var ov = ps.colorOverLifetime; ov.enabled = true; var gr = new UnityEngine.Gradient(); gr.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0f), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1f) }, new[] { new UnityEngine.GradientAlphaKey(0f, 0f), new UnityEngine.GradientAlphaKey(1f, 0.1f), new UnityEngine.GradientAlphaKey(0.8f, 0.8f), new UnityEngine.GradientAlphaKey(0f, 1f) }); ov.color = gr;
                var pr = b.GetComponent<UnityEngine.ParticleSystemRenderer>(); pr.sharedMaterial = bubbleMat; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; pr.receiveShadows = false; break;
            default: throw new System.Exception("unknown line " + line);
        }
    }
    if (!isTown) boss.localRotation = UnityEngine.Quaternion.LookRotation(new UnityEngine.Vector3(spawn.localPosition.x - boss.localPosition.x, 0f, spawn.localPosition.z - boss.localPosition.z));

    if (zones.Count > 0)
    {
        if (zones[zones.Count - 1].Exit || zones[zones.Count - 1].SpotCount > 0) throw new System.Exception("the last room is the boss's: no gate, no spots");
        for (var i = 0; i < zones.Count; i++)
        {
            if (i < zones.Count - 1 && (!zones[i].Exit || zones[i].SpotCount == 0)) throw new System.Exception("room " + zones[i].Title + " wants a gate and spots");
            var from = zones[i].Entry.localPosition; var to = i < zones.Count - 1 ? zones[i].Exit.transform.localPosition : boss.localPosition; to.y = from.y; zones[i].Entry.localRotation = UnityEngine.Quaternion.LookRotation(to - from);
            log.AppendLine("room " + i + " " + zones[i].Title + ", spots " + zones[i].SpotCount);
        }
        var route = root.AddComponent<TowerRoute>(); route.Zones = zones.ToArray(); fights.Route = route;
        var last = zones[zones.Count - 1].Entry.localPosition; boss.localRotation = UnityEngine.Quaternion.LookRotation(new UnityEngine.Vector3(last.x - boss.localPosition.x, 0f, last.z - boss.localPosition.z));
    }
    if (rounds.Count != swimmers.Count) throw new System.Exception("a swimmer without a round");
    water.Swimmers = rounds.ToArray(); water.Extras = extras.ToArray(); water.Pose(0f);

    if (!isTown)
    {
    // ---- hidden monsters to copy: every model of the floor ----
    var templates = Child("Templates", root.transform); templates.gameObject.SetActive(false); fights.Templates = templates;
    var all = UnityEngine.Object.FindObjectsByType<EnemyController>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
    foreach (var id in new[] { "ravebridge-skeleton" })
    {
        var source = all.FirstOrDefault(e => e.gameObject.scene == main && e.Definition && e.Definition.Definition != null && e.Definition.Definition.Id == id && !e.IsRaidBoss && !e.IsDungeonBoss);
        if (!source) { log.AppendLine("no enemy for " + id); continue; }
        var copy = UnityEngine.Object.Instantiate(source.gameObject); copy.name = id; UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(copy, scene);
        copy.transform.SetParent(templates, false); copy.transform.localPosition = UnityEngine.Vector3.zero; copy.transform.localRotation = UnityEngine.Quaternion.identity; copy.SetActive(true); copy.GetComponent<EnemyController>().Island = null;
    }
    foreach (var id in new[] { "sea-sailor", "sea-crab", "sea-jelly", "sea-siren", "sea-brute", "sea-figurehead", "sea-commodore", "sea-captain", "sea-cow", "sea-bunny" })
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/World/Enemies/Sea/" + id + ".prefab");
        if (!prefab) { log.AppendLine("no prefab yet for " + id); continue; }
        var pc = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene); pc.name = id; pc.transform.SetParent(templates, false); pc.transform.localPosition = UnityEngine.Vector3.zero; pc.transform.localRotation = UnityEngine.Quaternion.identity;
    }

    }
    else { UnityEngine.Object.DestroyImmediate(spawns.gameObject); UnityEngine.Object.DestroyImmediate(boss.gameObject); }
    Lap("scene");
    // ---- where one can walk ----
    var surface = root.AddComponent<Unity.AI.Navigation.NavMeshSurface>(); surface.agentTypeID = 0; surface.collectObjects = Unity.AI.Navigation.CollectObjects.Children;
    surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders; surface.layerMask = ~0; surface.defaultArea = 0;
    UnityEngine.Physics.SyncTransforms(); surface.BuildNavMesh();
    if (!surface.navMeshData) throw new System.Exception("the navmesh came out empty");
    var navPath = data + "/NavMesh.asset"; var old = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(navPath);
    if (old)
    {
        var fresh = surface.navMeshData; UnityEditor.EditorUtility.CopySerialized(fresh, old); UnityEditor.EditorUtility.SetDirty(old);
        surface.RemoveData(); surface.navMeshData = old; surface.AddData(); UnityEngine.Object.DestroyImmediate(fresh);
    }
    else UnityEditor.AssetDatabase.CreateAsset(surface.navMeshData, navPath);
    Lap("navmesh");
    var audit = TowerAudit.Run(scene).Report(); log.AppendLine(audit); Lap("walk check");
    // every way over by itself (the audit is happy with one): points one after another, straight along the crossing
    UnityEngine.Vector3 Ground(UnityEngine.Vector3 p) { var from = root.transform.TransformPoint(new UnityEngine.Vector3(p.x, 6.5f, p.z)); return UnityEngine.AI.NavMesh.SamplePosition(UnityEngine.Physics.Raycast(from, UnityEngine.Vector3.down, out var hit, 40f) ? hit.point : from, out var at, 2f, UnityEngine.AI.NavMesh.AllAreas) ? at.position : from; }
    var blocked = 0;
    for (var i = 1; i < cross.Count; i++)
    {
        if (UnityEngine.Mathf.Abs(cross[i].x - cross[i - 1].x) > 1f) continue;
        UnityEngine.Vector3 a = Ground(cross[i - 1]), b = Ground(cross[i]); var way = new UnityEngine.AI.NavMeshPath(); UnityEngine.AI.NavMesh.CalculatePath(a, b, UnityEngine.AI.NavMesh.AllAreas, way);
        var length = 0f; for (var k = 1; k < way.corners.Length; k++) length += UnityEngine.Vector3.Distance(way.corners[k - 1], way.corners[k]);
        var ok = way.status == UnityEngine.AI.NavMeshPathStatus.PathComplete && length < UnityEngine.Vector3.Distance(a, b) * 1.5f + 2f; if (!ok) blocked++;
        log.AppendLine((ok ? "crossing ok " : "crossing BLOCKED ") + cross[i - 1] + " to " + cross[i] + " " + way.status + " " + length.ToString("0.0"));
    }
    for (var i = 1; i < ways.Count; i++)
    {
        // the ways round something in the middle: each open by itself, from one point to the next without a detour
        if (ways[i].way != ways[i - 1].way) continue;
        UnityEngine.Vector3 a = Ground(ways[i - 1].at), b = Ground(ways[i].at); var way = new UnityEngine.AI.NavMeshPath(); UnityEngine.AI.NavMesh.CalculatePath(a, b, UnityEngine.AI.NavMesh.AllAreas, way);
        var length = 0f; for (var k = 1; k < way.corners.Length; k++) length += UnityEngine.Vector3.Distance(way.corners[k - 1], way.corners[k]);
        if (way.status == UnityEngine.AI.NavMeshPathStatus.PathComplete && length < UnityEngine.Vector3.Distance(a, b) * 1.6f + 3f) continue;
        blocked++; log.AppendLine("way " + ways[i].way + " BLOCKED " + ways[i - 1].at + " to " + ways[i].at + " " + way.status + " " + length.ToString("0.0"));
    }
    if (isTown)
    {
        // everybody can be reached and has room before them; every stand, stroll and rest spot is on the walked ground
        var hour = new UnityEngine.AI.NavMeshPath();
        foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>())
        {
            var who = t.parent == townPeople; if (!who && t.parent != town.Strolls && t.parent != town.RestSpots && !t.name.StartsWith("Stand ")) continue;
            if (!UnityEngine.AI.NavMesh.SamplePosition(t.position, out var hit, 0.45f, UnityEngine.AI.NavMesh.AllAreas)) { log.AppendLine("off the ground: " + t.parent.name + "/" + t.name + " " + t.localPosition); blocked++; continue; }
            UnityEngine.AI.NavMesh.CalculatePath(town.Spawn, hit.position, UnityEngine.AI.NavMesh.AllAreas, hour);
            if (hour.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) { log.AppendLine("no way to " + t.parent.name + "/" + t.name + " " + t.localPosition); blocked++; continue; }
            if (who && UnityEngine.AI.NavMesh.Raycast(hit.position, hit.position + t.forward * 2.5f, out _, UnityEngine.AI.NavMesh.AllAreas)) { log.AppendLine("no room before " + t.name); blocked++; }
        }
        log.AppendLine("work " + town.Work.childCount + ", people " + townPeople.childCount + ", strolls " + town.Strolls.childCount + ", rest " + town.RestSpots.childCount + ", shots " + arrival.childCount);
        if (town.Work.childCount != 14 || townPeople.childCount != 4 || arrival.childCount != 5) throw new System.Exception("something of the town is missing");
    }
    if (blocked > 0 && !System.IO.File.Exists(tmp + "tower-sea-force.txt")) throw new System.Exception("a crossing is blocked, nothing saved");
    log.AppendLine("drawn " + drawn + ", triangles " + tris + ", lights " + lights + ", spots " + (isTown ? 0 : spawns.childCount));
    if (!audit.Contains("problems 0") && !System.IO.File.Exists(tmp + "tower-sea-force.txt")) throw new System.Exception("the walk check failed, nothing saved");
    TowerPlaceEdits.AfterBuild(scene, path, log);
    UnityEditor.AssetDatabase.SaveAssetIfDirty(UnityEditor.AssetDatabase.LoadMainAssetAtPath(navPath));
    foreach (var m in mats.Values) UnityEditor.AssetDatabase.SaveAssetIfDirty(m); UnityEditor.AssetDatabase.SaveAssetIfDirty(bubbleMat);
    if (!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, path)) throw new System.Exception("the scene did not save");
    Lap("saving"); log.AppendLine("saved " + path);
}
catch (System.Exception e) { log.AppendLine("ERROR " + e); }
finally { if (scene.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true); UnityEngine.SceneManagement.SceneManager.SetActiveScene(main); }
System.IO.File.WriteAllText(tmp + "tower-sea-build.txt", log.ToString());
return null;
