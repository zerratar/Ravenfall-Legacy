// Unity CLI eval_file. Set %TEMP%/astra-key.txt to the place name (without Tower_).
// Rebuild the art in place, keeping the scene, gameplay objects, templates and NavMesh asset IDs.
var tmp=System.IO.Path.GetTempPath();
var key=System.IO.File.ReadAllText(tmp+"astra-key.txt").Trim();
var report=tmp+"astra-"+key+"-build.txt";
var log=new System.Text.StringBuilder();
if(!new[]{"BoughBridges","Glade","StarThrone","SilverStair"}.Contains(key)) return "unknown place";
if(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.sceneCount!=1 || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="MainWorld") return "requires only MainWorld in edit mode";
var path="Assets/Scenes/Tower/Tower_"+key+".unity";
var own="Assets/World/Tower/Astra/Own/";
var woods="Assets/World/Tower/ElvenTrees/";
var lines=System.IO.File.ReadAllLines("tools/tower/blender/astra/"+key+".txt");
var sync=UnityEditor.ImportAssetOptions.ForceSynchronousImport;
UnityEditor.AssetDatabase.ImportAsset(own+key+".fbx",sync);
T Asset<T>(string p) where T:UnityEngine.Object {
    var a=UnityEditor.AssetDatabase.LoadAssetAtPath<T>(p);
    if(!a)throw new System.Exception("Missing "+p);
    return a;
}
UnityEngine.Material Palette(string title,string tex,bool glow){
    var p=own+title+".mat";
    var m=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(p);
    if(!m){
        m=new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));
        m.SetTexture("_BaseMap",Asset<UnityEngine.Texture2D>(tex));
        m.SetFloat("_Smoothness",.19f);
        if(glow){
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap",Asset<UnityEngine.Texture2D>(own+"Starlight.png"));
            m.SetColor("_EmissionColor",UnityEngine.Color.white*3.4f);
        }else {m.SetFloat("_Cull",0);m.doubleSidedGI=true;}
        m.globalIlluminationFlags=UnityEngine.MaterialGlobalIlluminationFlags.None;
        UnityEditor.AssetDatabase.CreateAsset(m,p);
    }
    if(glow && !m.IsKeywordEnabled("_EMISSION")){
        m.globalIlluminationFlags=UnityEngine.MaterialGlobalIlluminationFlags.BakedEmissive;
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor",UnityEngine.Color.white*2.15f);
        UnityEditor.EditorUtility.SetDirty(m);
        UnityEditor.AssetDatabase.SaveAssetIfDirty(m);
    }
    return m;
}
foreach(var file in new[]{"Court","Starlight"}){
    var t=own+file+".png";
    UnityEditor.AssetDatabase.ImportAsset(t,sync);
    var imp=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(t);
    if(imp.mipmapEnabled || imp.textureCompression!=UnityEditor.TextureImporterCompression.Uncompressed){
        imp.textureCompression=UnityEditor.TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled=false; imp.filterMode=UnityEngine.FilterMode.Point;imp.SaveAndReimport();
    }
}
foreach(var file in new[]{"Linden.fbx","Willow.fbx","Aspen.fbx","Elder.fbx","Heartwood.png"})UnityEditor.AssetDatabase.ImportAsset(own+file,sync);
var heartwood=Palette("Silverwood",own+"Heartwood.png",false);
var marble=Palette("Moonstone",own+"Court.png",true);
var glowPath=own+"Lamplight.mat";
var glass=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(glowPath);
if(!glass){
    glass=new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Unlit"));
    glass.SetTexture("_BaseMap",Asset<UnityEngine.Texture2D>(own+"Starlight.png"));
    glass.SetColor("_BaseColor",new UnityEngine.Color(1.7f,1.65f,1.6f,1));
    UnityEditor.AssetDatabase.CreateAsset(glass,glowPath);
}
var silver=Palette("Silverleaf",woods+"Silver_Palette.png",false);
var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path,UnityEditor.SceneManagement.OpenSceneMode.Additive);
try {
    var root=scene.GetRootGameObjects().Single(x=>x.GetComponent<TowerFloor>()).transform;
    var ids=scene.GetRootGameObjects().Single(x=>x.GetComponent<TowerPlaceIds>()).GetComponent<TowerPlaceIds>();
    var f=root.GetComponent<TowerFloor>();
    if(TowerPlaceEdits.Load(scene.name).Count>0 || TowerPlaceEdits.Compute(scene,false).Count>0)throw new System.Exception("Review hand edits before rebuilding");
    if(root.localPosition!=new UnityEngine.Vector3(0,0,-6000)||f.Templates.childCount!=10||f.Templates.gameObject.activeSelf)throw new System.Exception("unexpected floor");
    var names=new[]{"Terrain","Pool","Water","Props","Backdrop","Lights","Fx","Walkable","Mist Not Walkable","Water Not Walkable","Hills Not Walkable","Pool Not Walkable","Starfall Court"};
    foreach(var t in root.Cast<UnityEngine.Transform>().Where(x=>names.Contains(x.name)).ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);
    UnityEngine.GameObject Add(string n,UnityEngine.Transform parent){
        var go=new UnityEngine.GameObject(n);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);
        go.transform.SetParent(parent,false);return go;
    }
    var art=Add("Starfall Court",root).transform;
    var plants=Add("Silver grove",art).transform;
    var lamps=Add("Lanterns",art).transform;
    var land=Add("Masonry",art).transform;
    land.localRotation=UnityEngine.Quaternion.Euler(0,180,0);
    var meshes=Asset<UnityEngine.GameObject>(own+key+".fbx").GetComponentsInChildren<UnityEngine.MeshFilter>();
    foreach(var mf in meshes){
        var go=Add(mf.name,land);
        if(mf.name.StartsWith("Walk")||mf.name.StartsWith("Barrier")){
            go.AddComponent<UnityEngine.MeshCollider>().sharedMesh=mf.sharedMesh;
            if(mf.name.StartsWith("Barrier")){
                var mod=go.AddComponent<Unity.AI.Navigation.NavMeshModifier>();
                mod.overrideArea=true;mod.area=1;
            }
        }else{
            go.AddComponent<UnityEngine.MeshFilter>().sharedMesh=mf.sharedMesh;
            var r=go.AddComponent<UnityEngine.MeshRenderer>();
            r.sharedMaterial=mf.name.StartsWith("Gleam_")?glass:marble;
            if(mf.name.StartsWith("Gleam_")||mf.name.StartsWith("Lattice")||mf.name.StartsWith("Vista"))r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
    f.SkyAmbient=new UnityEngine.Color(.57f,.65f,.91f);
    f.EquatorAmbient=new UnityEngine.Color(.44f,.49f,.69f);
    f.GroundAmbient=new UnityEngine.Color(.19f,.21f,.36f);
    f.FogColor=new UnityEngine.Color(.19f,.245f,.44f);
    f.FogDensity=key=="BoughBridges"?.008f:.006f;
    f.SunIntensity=1.28f;
    root.GetComponent<TowerSky>().Horizon=f.FogColor;
    if(f.CloudSea){f.CloudSeaCoverage=.73f;f.CloudSeaTop=-21f;f.CloudSeaBrightness=1.03f;}
    int index=0;
    foreach(var line in lines){
        if(string.IsNullOrWhiteSpace(line)) continue;
        var a=line.Split('|');
        float Num(int i)=>float.Parse(a[i],System.Globalization.CultureInfo.InvariantCulture);
        var p=new UnityEngine.Vector3(Num(1),Num(2),Num(3));
        switch(a[0]){
            case "spawn": f.SpawnPoint.localPosition=p; break;
            case "boss": f.BossPoint.localPosition=p; break;
            case "spot": f.Spawns.GetChild(index++).localPosition=p; break;
            case "fall":{
                var waterfall=Add("Silver spillway",art);
                waterfall.SetActive(false);
                waterfall.transform.localPosition=p;
                waterfall.transform.localRotation=UnityEngine.Quaternion.Euler(0,180,0);
                var wf=waterfall.AddComponent<TowerWaterfall>();
                wf.Height=Num(5);wf.Width=Num(4);wf.Reach=1.87f;wf.Speed=.53f;
                wf.Tint=new UnityEngine.Color(.47f,.84f,1,.75f);
                waterfall.SetActive(true);
                break;
            }
            case "warm": case "cold":{
                var l=Add(a[0],lamps).AddComponent<UnityEngine.Light>();
                l.transform.localPosition=p;l.type=UnityEngine.LightType.Point;l.shadows=UnityEngine.LightShadows.None;
                l.range=Num(4);l.intensity=Num(5);
                l.color=a[0]=="warm"?new UnityEngine.Color(1,.57f,.24f):new UnityEngine.Color(.25f,.68f,1);
                break;
            }
            case "tree": case "statue":{
                bool plant=a[0]=="tree";
                bool woody=plant&&!a[6].StartsWith("Star_Flowers");
                var src=Asset<UnityEngine.GameObject>(plant?(woody?own:woods)+a[6]+".fbx":"Assets/PolygonElvenRealm/Prefabs/Props/SM_Prop_Statue_"+a[6]+".prefab");
                var go=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(src,scene);
                go.transform.SetParent(plants,false);go.transform.localPosition=p;
                go.transform.localRotation=UnityEngine.Quaternion.Euler(0,Num(5),0)*src.transform.localRotation;
                go.transform.localScale=src.transform.localScale*Num(4);
                foreach(var r in go.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)){
                    if(plant)r.sharedMaterial=woody?heartwood:silver;
                    if(p.y<0||p.magnitude>110||a[6]=="Elder")r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                foreach(var c in go.GetComponentsInChildren<UnityEngine.Collider>(true))UnityEngine.Object.DestroyImmediate(c);
                if(!plant){
                    var rr=go.GetComponentsInChildren<UnityEngine.MeshRenderer>();
                    var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);
                    go.transform.position+=root.position+p-new UnityEngine.Vector3(b.center.x,b.min.y,b.center.z);
                    log.AppendLine("statue "+a[6]+" "+b.size);
                }
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
                break;
            }
            default: throw new System.Exception(line);
        }
    }
    if(index!=f.Spawns.childCount) throw new System.Exception("spot count "+index);
    var surf=root.GetComponent<Unity.AI.Navigation.NavMeshSurface>();
    var asset=surf.navMeshData;
    if(UnityEditor.AssetDatabase.GetAssetPath(asset)!=path.Replace(".unity","/NavMesh.asset"))throw new System.Exception("nav path");
    UnityEngine.Physics.SyncTransforms();
    surf.BuildNavMesh();
    var fresh=surf.navMeshData;
    if(!fresh)throw new System.Exception("bake failed");
    log.AppendLine(TowerAudit.Run(scene).Report());
    if(!log.ToString().Contains("problems 0"))throw new System.Exception("walk check failed before save");
    UnityEditor.EditorUtility.CopySerialized(fresh,asset);
    UnityEditor.EditorUtility.SetDirty(asset);
    surf.RemoveData();surf.navMeshData=asset;surf.AddData();
    UnityEngine.Object.DestroyImmediate(fresh);
    UnityEditor.AssetDatabase.SaveAssetIfDirty(asset);
    ids.Entries.Clear();ids.Inners.Clear();TowerPlaceEdits.Stamp(scene,"Astra");
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
    if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,path))throw new System.Exception("save failed");
    log.AppendLine("saved "+path);
} catch(System.Exception e){log.AppendLine("ERROR "+e);}
finally { UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true); }
System.IO.File.WriteAllText(report,log.ToString());
return log.ToString();