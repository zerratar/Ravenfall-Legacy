// Floor 9, the Everlasting Noon (v0.9.9): builds a place's scene from what tools/tower/blender/noon/noon.py made for it (its
// FBX in Assets/World/Tower/Noon/Own and its .txt of lights, spots and the sun). The place's key (the scene's name
// without Tower_) in %TEMP%/tower-noon-key.txt. Log: %TEMP%/tower-noon-build.txt; it saves nothing unless the walk check
// says "problems 0". Safe to run again: the scene is made anew and the owner's hand edits are put back (TowerPlaceEdits).
// Run with only MainWorld open and the editor not playing:  unity command eval_file --file tools/tower/tower-noon-build.cs
var tmp = System.IO.Path.GetTempPath();
var log = new System.Text.StringBuilder();
var inv = System.Globalization.CultureInfo.InvariantCulture;
var main = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.sceneCount != 1 || main.name != "MainWorld") { System.IO.File.WriteAllText(tmp + "tower-noon-build.txt", "ERROR needs only MainWorld, in edit mode"); return null; }
UnityEngine.SceneManagement.Scene scene = default;
var watch = System.Diagnostics.Stopwatch.StartNew(); void Lap(string what) { log.AppendLine("took " + what + " " + (watch.ElapsedMilliseconds / 1000f).ToString("0.0", inv) + " s"); watch.Restart(); }
System.IO.File.WriteAllText(tmp + "tower-noon-build.txt", "running");
try
{
    var key = System.IO.File.ReadAllText(tmp + "tower-noon-key.txt").Trim();
    var title = key == "SunSteps" ? "The Sun Steps" : key == "Vineyards" ? "The Vineyards" : key == "Baths" ? "The Baths" : key == "Forum" ? "The Forum" : key == "Senate" ? "The Senate" : key == "Colosseum" ? "The Colosseum" : key == "Longnoon" ? "Longnoon" : null;
    var isTown = key == "Longnoon";   // a town: people, work places and a cutscene instead of monsters
    if (title == null) throw new System.Exception("unknown place " + key);
    var own = "Assets/World/Tower/Noon/Own/"; var sea = "Assets/World/Tower/Noon/";
    var sceneName = "Tower_" + key; var path = "Assets/Scenes/Tower/" + sceneName + ".unity"; var data = "Assets/Scenes/Tower/" + sceneName;
    if (!UnityEditor.AssetDatabase.IsValidFolder(data)) UnityEditor.AssetDatabase.CreateFolder("Assets/Scenes/Tower", sceneName);
    var sync = UnityEditor.ImportAssetOptions.ForceSynchronousImport;

    // ---- the models and the swatches (and the shaders, with the light they share) ----
    foreach (var f in new[] { "TowerNoon.shader" })
    {
        // only when they changed: every import compiles all their variants again, which takes a minute
        var stamp = System.IO.File.GetLastWriteTimeUtc(sea + f).Ticks.ToString(); if (UnityEditor.SessionState.GetString("TowerNoon " + f, "") == stamp) continue;
        UnityEditor.AssetDatabase.ImportAsset(sea + f, sync); UnityEditor.SessionState.SetString("TowerNoon " + f, stamp);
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
        var p = sea + "Noon " + name + ".mat"; var s = UnityEngine.Shader.Find(shader); if (!s) throw new System.Exception("no shader " + shader);
        var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(p);
        if (!m) { m = new UnityEngine.Material(s); UnityEditor.AssetDatabase.CreateAsset(m, p); }
        m.shader = s; if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", swatches); set(m); UnityEditor.EditorUtility.SetDirty(m); return m;
    }
    void Look(UnityEngine.Material m, float veins, float gold, float smooth, float glow = 1.1f) { m.SetFloat("_Veins", veins); m.SetFloat("_Gold", gold); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Glow", glow); m.SetFloat("_SwayRate", 0f); m.SetFloat("_Pool", 0f); m.SetFloat("_Fall", 0f); m.SetFloat("_Soft", 0f); }
    const string Noon = "Ravenfall/Tower Noon";
    var mats = new System.Collections.Generic.Dictionary<string, UnityEngine.Material>
    {
        ["Solid"] = Mat("Solid", Noon, m => Look(m, 0.8f, 0f, 0.28f)),
        ["Gold"] = Mat("Gold", Noon, m => Look(m, 0f, 1f, 0.62f)),
        ["Live"] = Mat("Live", Noon, m => Look(m, 0f, 0f, 0.18f)),
        ["Sway"] = Mat("Sway", Noon, m => { Look(m, 0f, 0f, 0.12f); m.SetVector("_SwayAxis", new UnityEngine.Vector3(1f, 0f, 0.35f)); m.SetVector("_SwayAcross", new UnityEngine.Vector3(-0.3f, 0f, 0.7f)); m.SetFloat("_SwayRate", 1.3f); }),
        ["Water"] = Mat("Water", Noon, m => { Look(m, 0f, 0f, 0.85f); m.SetFloat("_Pool", 1f); }),
        ["Fall"] = Mat("Fall", Noon, m => { Look(m, 0f, 0f, 0.5f); m.SetFloat("_Fall", 1f); }),
        ["Far"] = Mat("Far", Noon, m => Look(m, 0f, 0f, 0.05f)),
        ["Cloud"] = Mat("Cloud", Noon, m => { Look(m, 0f, 0f, 0.0f); m.SetFloat("_Soft", 0.85f); }),
        ["Sun"] = Mat("Sun", Noon, m => { Look(m, 0f, 0f, 0.3f, 2.2f); m.SetFloat("_Stays", 0f); }),
        ["Chain"] = Mat("Chain", Noon, m => Look(m, 0f, 1f, 0.6f)),
    };

    // a puff of steam: a soft round cloud with a little noise in it, made here
    var puffPng = own + "Puff.png";
    if (!System.IO.File.Exists(puffPng))
    {
        var t = new UnityEngine.Texture2D(128, 128, UnityEngine.TextureFormat.RGBA32, false);
        for (var y = 0; y < 128; y++) for (var x = 0; x < 128; x++)
        {
            var d = new UnityEngine.Vector2(x - 63.5f, y - 63.5f) / 62f; var n = UnityEngine.Mathf.PerlinNoise(x * 0.045f + 3.1f, y * 0.045f + 7.7f) * 0.65f + UnityEngine.Mathf.PerlinNoise(x * 0.11f + 9.3f, y * 0.11f) * 0.35f;
            var a = UnityEngine.Mathf.Clamp01(1f - d.magnitude * (0.82f + 0.55f * n)); t.SetPixel(x, y, new UnityEngine.Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
        }
        System.IO.File.WriteAllBytes(puffPng, UnityEngine.ImageConversion.EncodeToPNG(t)); UnityEngine.Object.DestroyImmediate(t);
        UnityEditor.AssetDatabase.ImportAsset(puffPng, sync);
        var bi = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(puffPng); bi.alphaIsTransparency = true; bi.wrapMode = UnityEngine.TextureWrapMode.Clamp; bi.SaveAndReimport();
    }
    var puffMat = Mat("Puff", "Universal Render Pipeline/Particles/Unlit", m =>
    {
        m.SetTexture("_BaseMap", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(puffPng)); m.SetColor("_BaseColor", UnityEngine.Color.white);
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
    floor.SkyAmbient = new UnityEngine.Color(0.60f, 0.70f, 0.90f);
    floor.EquatorAmbient = new UnityEngine.Color(0.66f, 0.68f, 0.78f);
    floor.GroundAmbient = new UnityEngine.Color(0.56f, 0.49f, 0.43f);
    floor.FogColor = new UnityEngine.Color(0.72f, 0.85f, 0.98f);
    floor.FogDensity = 0.0036f;
    floor.SunColor = new UnityEngine.Color(1f, 0.95f, 0.82f);
    floor.SunIntensity = 1.05f;
    floor.SunAngles = new UnityEngine.Vector3(62f, -32f, 0f);
    // a white sea of the world's own clouds under everything, the modelled ones where those are off
    floor.CloudSea = true; floor.CloudSeaTop = -10f; floor.CloudSeaBottom = -58f; floor.CloudSeaCoverage = 0.72f; floor.CloudSeaPuff = 55f; floor.CloudSeaDark = 0f; floor.CloudSeaBrightness = 1.6f; floor.HazeDepth = 34f; floor.Butterflies = 1.2f;
    UnityEngine.Transform townPeople = null, arrival = null;
    if (isTown)
    {
        town.Key = "longnoon"; town.TitleColor = new UnityEngine.Color(1f, 0.85f, 0.42f); town.TitleOutline = new UnityEngine.Color(0.36f, 0.08f, 0.10f);
        town.Strolls = Child("Strolls", root.transform); town.RestSpots = Child("Resting Place", root.transform); town.Work = Child("Work", root.transform);
        town.Cutscene = Child("Cutscene", root.transform); arrival = Child("Arrival", town.Cutscene); townPeople = Child("People Marks", root.transform);
    }
    var sky = root.AddComponent<TowerSky>();
    sky.Horizon = floor.FogColor; sky.Zenith = new UnityEngine.Color(0.16f, 0.42f, 0.88f);
    var noon = root.AddComponent<TowerNoon>();

    var art = Child("Everlasting Noon", root.transform);
    var turned = UnityEngine.Quaternion.Euler(0f, 180f, 0f);   // Blender's FBX faces the other way
    var land = Child("Marble", art); land.localRotation = turned;
    var walkable = Child("Walkable", root.transform); walkable.localRotation = turned;
    var meshClouds = Child("Clouds", art); floor.MeshClouds = meshClouds.gameObject; UnityEngine.Mesh chainMesh = null;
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
        if (kind == "Chain") { chainMesh = mf.sharedMesh; continue; }   // hung from every anchor below
        var parent = kind == "Cloud" ? meshClouds : land;
        if (kind == "Sun") { parent = Child("Sun", art); noon.Sun = parent; }
        var go = Child(mf.name, parent).gameObject; if (parent != land) go.transform.localRotation = turned;
        go.AddComponent<UnityEngine.MeshFilter>().sharedMesh = mf.sharedMesh;
        var r = go.AddComponent<UnityEngine.MeshRenderer>(); r.sharedMaterial = mats[kind];
        var casts = kind == "Solid" || kind == "Gold" || kind == "Live" || kind == "Sway";
        r.shadowCastingMode = casts ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        if (!casts && kind != "Water") r.receiveShadows = false;
        for (var i = 0; i < mf.sharedMesh.subMeshCount; i++) tris += (int)mf.sharedMesh.GetIndexCount(i) / 3; drawn++;
    }

    // ---- what the layout wrote down ----
    var spawns = Child("Spawns", root.transform); if (fights) fights.Spawns = spawns;
    var spawn = Child("Spawn Point", root.transform); floor.SpawnPoint = spawn; var boss = Child("Boss Point", root.transform); if (fights) fights.BossPoint = boss;
    var lamps = Child("Lamps", art); var chains = Child("Chains", art); var shadesRoot = Child("Shades", root.transform); var steamRoot = Child("Steam", art);
    var lampList = new System.Collections.Generic.List<UnityEngine.Light>(); var chainList = new System.Collections.Generic.List<UnityEngine.Transform>(); var shadeList = new System.Collections.Generic.List<UnityEngine.Transform>(); var rng = new System.Random(8); var lights = 0;
    var cross = new System.Collections.Generic.List<UnityEngine.Vector3>(); var ways = new System.Collections.Generic.List<(string way, UnityEngine.Vector3 at)>();
    // a place of rooms (TowerRoute): "zone" begins a room at its arrival, the spots after it are its own, "gate" is its way on
    var zones = new System.Collections.Generic.List<TowerZone>(); UnityEngine.Transform zonesRoot = null, gatesRoot = null;
    foreach (var line in System.IO.File.ReadAllLines("tools/tower/blender/noon/" + key + ".txt"))
    {
        if (string.IsNullOrWhiteSpace(line)) continue;
        var a = line.Split('|'); float F(int i) => float.Parse(a[i], inv); var p = new UnityEngine.Vector3(F(1), F(2), F(3));
        switch (a[0])
        {
            case "spawn": spawn.localPosition = p; break;
            case "boss": boss.localPosition = p; break;
            case "sun": noon.SunAt = p; noon.SunRadius = F(4); break;
            case "chain":
                // from its anchor out in the clouds to the sun; modelled along Blender's north, so turned like everything else
                var ct = Child("Chain " + (chainList.Count + 1), chains); ct.localPosition = p; var cm = Child("Links", ct); cm.localRotation = turned; cm.gameObject.AddComponent<UnityEngine.MeshFilter>().sharedMesh = chainMesh;
                var cr = cm.gameObject.AddComponent<UnityEngine.MeshRenderer>(); cr.sharedMaterial = mats["Chain"]; cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; cr.receiveShadows = false; chainList.Add(ct); break;
            case "steam":
                // rising off hot water: big soft puffs, off in potato mode (TowerNoon.Extras)
                var st = Child("Steam", steamRoot); st.localPosition = p; st.localRotation = UnityEngine.Quaternion.Euler(-90f, 0f, 0f);
                var ps = st.gameObject.AddComponent<UnityEngine.ParticleSystem>(); var pm = ps.main; pm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(4f, 7f); pm.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(0.35f, 0.8f);
                pm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(1.8f, 4.2f); pm.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.28f); pm.maxParticles = 90; pm.prewarm = true; pm.startColor = new UnityEngine.Color(1f, 1f, 1f, 0.34f);
                var em = ps.emission; em.rateOverTime = F(4) * 0.8f; var shp = ps.shape; shp.shapeType = UnityEngine.ParticleSystemShapeType.Circle; shp.radius = F(5); shp.rotation = UnityEngine.Vector3.zero; shp.randomDirectionAmount = 0f; shp.enabled = true;
                var vo = ps.velocityOverLifetime; vo.enabled = true; vo.space = UnityEngine.ParticleSystemSimulationSpace.World; vo.x = new UnityEngine.ParticleSystem.MinMaxCurve(0.15f, 0.35f); vo.y = new UnityEngine.ParticleSystem.MinMaxCurve(0.4f, 0.9f); vo.z = new UnityEngine.ParticleSystem.MinMaxCurve(-0.1f, 0.1f); pm.startSpeed = 0f;
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0f, 0.6f, 1f, 1.5f));
                var ov = ps.colorOverLifetime; ov.enabled = true; var gr = new UnityEngine.Gradient(); gr.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0f), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1f) }, new[] { new UnityEngine.GradientAlphaKey(0f, 0f), new UnityEngine.GradientAlphaKey(1f, 0.25f), new UnityEngine.GradientAlphaKey(0.7f, 0.65f), new UnityEngine.GradientAlphaKey(0f, 1f) }); ov.color = gr;
                var pr = st.GetComponent<UnityEngine.ParticleSystemRenderer>(); pr.sharedMaterial = puffMat; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; pr.receiveShadows = false; break;
            case "shade": var sh = Child("Shade " + (shadeList.Count + 1), shadesRoot); sh.localPosition = p; shadeList.Add(sh); break;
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
                var ward = wardAt.gameObject.AddComponent<TowerWard>(); ward.Width = half * 2f - 0.1f; ward.Height = high; ward.Apron = 2.4f; ward.Tint = new UnityEngine.Color(1f, 0.80f, 0.30f, 0.6f);
                var sl = Child("Seal Light", gt).gameObject.AddComponent<UnityEngine.Light>(); sl.transform.localPosition = new UnityEngine.Vector3(0f, 2f, -1.6f); sl.type = UnityEngine.LightType.Point; sl.color = new UnityEngine.Color(1f, 0.82f, 0.4f); sl.range = 9f; sl.intensity = 4f; sl.shadows = UnityEngine.LightShadows.None; gate.SealLight = sl; lights++;
                var stop = gt.gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>(); stop.shape = UnityEngine.AI.NavMeshObstacleShape.Box; stop.size = new UnityEngine.Vector3(half * 2f, 3f, 1.2f); stop.center = new UnityEngine.Vector3(0f, 1.5f, 0f); stop.carving = true; stop.carveOnlyStationary = false; stop.enabled = false;
                zones[zones.Count - 1].Exit = gate; break;
            case "spot":
                if (zones.Count > 0) { var own1 = Child("Spot", zones[zones.Count - 1].Spawns); own1.localPosition = p; own1.localRotation = UnityEngine.Quaternion.Euler(0f, rng.Next(360), 0f); }
                var s = Child("Spot", spawns); s.localPosition = p; s.localRotation = UnityEngine.Quaternion.Euler(0f, rng.Next(360), 0f); break;
            case "warm": case "cold":
                var l = Child(a[0] == "warm" ? "Lamp" : "Glow", lamps).gameObject.AddComponent<UnityEngine.Light>(); l.transform.localPosition = p; l.type = UnityEngine.LightType.Point; l.shadows = UnityEngine.LightShadows.None;
                l.range = F(4); l.intensity = F(5); l.color = a[0] == "warm" ? new UnityEngine.Color(1f, 0.62f, 0.28f) : new UnityEngine.Color(0.45f, 0.95f, 1f); lampList.Add(l); lights++; break;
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
    if (steamRoot.childCount > 0) noon.Extras = new[] { steamRoot.gameObject };
    noon.Lamps = lampList.ToArray(); noon.Chains = chainList.ToArray(); noon.Shades = shadeList.ToArray(); if (chainMesh) noon.ChainLength = chainMesh.bounds.size.z;
    noon.Pose(); if (!noon.Sun) log.AppendLine("no sun over this place");
    if (!isTown)
    {
    // ---- hidden monsters to copy: every model of the floor ----
    var templates = Child("Templates", root.transform); templates.gameObject.SetActive(false); fights.Templates = templates;
    var all = UnityEngine.Object.FindObjectsByType<EnemyController>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
    foreach (var id in new[] { "atria-gladiator" })
    {
        var source = all.FirstOrDefault(e => e.gameObject.scene == main && e.Definition && e.Definition.Definition != null && e.Definition.Definition.Id == id && !e.IsRaidBoss && !e.IsDungeonBoss);
        if (!source) { log.AppendLine("no enemy for " + id); continue; }
        var copy = UnityEngine.Object.Instantiate(source.gameObject); copy.name = id; UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(copy, scene);
        copy.transform.SetParent(templates, false); copy.transform.localPosition = UnityEngine.Vector3.zero; copy.transform.localRotation = UnityEngine.Quaternion.identity; copy.SetActive(true); copy.GetComponent<EnemyController>().Island = null;
    }
    foreach (var id in new[] { "noon-legionary", "noon-centurion", "noon-senator", "noon-statue", "noon-gorgon", "noon-grape", "noon-calf", "noon-bunny", "noon-taxman", "noon-vintner", "noon-champion", "noon-emperor" })
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/World/Enemies/Noon/" + id + ".prefab");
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
    UnityEngine.Vector3 Ground(UnityEngine.Vector3 p) { var from = root.transform.TransformPoint(new UnityEngine.Vector3(p.x, p.y + 4f, p.z)); return UnityEngine.AI.NavMesh.SamplePosition(UnityEngine.Physics.Raycast(from, UnityEngine.Vector3.down, out var hit, 40f) ? hit.point : from, out var at, 2f, UnityEngine.AI.NavMesh.AllAreas) ? at.position : from; }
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
    if (blocked > 0 && !System.IO.File.Exists(tmp + "tower-noon-force.txt")) throw new System.Exception("a crossing is blocked, nothing saved");
    log.AppendLine("drawn " + drawn + ", triangles " + tris + ", lights " + lights + ", spots " + (isTown ? 0 : spawns.childCount));
    if (!audit.Contains("problems 0") && !System.IO.File.Exists(tmp + "tower-noon-force.txt")) throw new System.Exception("the walk check failed, nothing saved");
    TowerPlaceEdits.AfterBuild(scene, path, log);
    UnityEditor.AssetDatabase.SaveAssetIfDirty(UnityEditor.AssetDatabase.LoadMainAssetAtPath(navPath));
    foreach (var m in mats.Values) UnityEditor.AssetDatabase.SaveAssetIfDirty(m); UnityEditor.AssetDatabase.SaveAssetIfDirty(puffMat);
    if (!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, path)) throw new System.Exception("the scene did not save");
    Lap("saving"); log.AppendLine("saved " + path);
}
catch (System.Exception e) { log.AppendLine("ERROR " + e); }
finally { if (scene.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true); UnityEngine.SceneManagement.SceneManager.SetActiveScene(main); }
System.IO.File.WriteAllText(tmp + "tower-noon-build.txt", log.ToString());
return null;
