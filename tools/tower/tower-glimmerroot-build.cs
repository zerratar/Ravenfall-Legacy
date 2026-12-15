// Glimmerroot. Run glimmerroot.py first, then unity command eval_file --file tools/tower/tower-glimmerroot-build.cs --timeout 60
// Build only this town. MainWorld stays active. Refuse to replace an edited scene.
var log=new System.Text.StringBuilder();
var path="Assets/Scenes/Tower/Tower_Glimmerroot.unity";
var data=path.Replace(".unity","");
var own="Assets/World/Tower/Astra/Own/";
var woods="Assets/World/Tower/ElvenTrees/";
var navPath=data+"/NavMesh.asset";
if(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.sceneCount!=1 || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="MainWorld") return "requires only MainWorld in edit mode";
if(TowerPlaceEdits.Load("Tower_Glimmerroot").Count!=0)return "review saved hand edits first";
if(System.IO.File.Exists(path)){
    var previous=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path,UnityEditor.SceneManagement.OpenSceneMode.Additive);
    try {
        var old=previous.GetRootGameObjects().SingleOrDefault(g=>g.GetComponent<TowerTown>());
        if(!old||!old.transform.Find("Moonwell village")||old.GetComponentInChildren<IslandNpc>(true)||TowerPlaceEdits.Compute(previous,false).Count!=0)
            return "review changes before replacing Glimmerroot";
    } finally { UnityEditor.SceneManagement.EditorSceneManager.CloseScene(previous,true); }
}
T Asset<T>(string p) where T:UnityEngine.Object {
    var a=UnityEditor.AssetDatabase.LoadAssetAtPath<T>(p);
    if(!a)throw new System.Exception("Missing "+p);
    return a;
}
var sync=UnityEditor.ImportAssetOptions.ForceSynchronousImport;
var swatch=own+"GlimmerrootHoney.png";
UnityEditor.AssetDatabase.ImportAsset(swatch,sync);
var tex=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(swatch);
if(tex.mipmapEnabled||tex.textureCompression!=UnityEditor.TextureImporterCompression.Uncompressed||tex.npotScale!=UnityEditor.TextureImporterNPOTScale.None){
    tex.textureCompression=UnityEditor.TextureImporterCompression.Uncompressed;
    tex.mipmapEnabled=false;tex.filterMode=UnityEngine.FilterMode.Point;tex.npotScale=UnityEditor.TextureImporterNPOTScale.None;
    tex.SaveAndReimport();
}
UnityEditor.AssetDatabase.ImportAsset(own+"Glimmerroot.fbx",sync);
UnityEngine.Material Palette(string title,bool glow){
    var p=own+title+".mat";
    var m=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(p);
    var create=!m;
    if(create)m=new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/"+(glow?"Unlit":"Lit")));
    m.SetTexture("_BaseMap",Asset<UnityEngine.Texture2D>(swatch));
    if(glow)m.SetColor("_BaseColor",new UnityEngine.Color(1.48f,1.42f,1.31f,1));
    else m.SetFloat("_Smoothness",.13f);
    m.SetFloat("_Cull",0);
    if(create)UnityEditor.AssetDatabase.CreateAsset(m,p);
    else {UnityEditor.EditorUtility.SetDirty(m);UnityEditor.AssetDatabase.SaveAssetIfDirty(m);}
    return m;
}
var wood=Asset<UnityEngine.Material>(own+"Silverwood.mat");
var petals=Asset<UnityEngine.Material>(own+"Silverleaf.mat");
var lit=Palette("GlimmerrootHoney",false);
var glass=Palette("GlimmerrootGlow",true);
var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
try {
    UnityEngine.Transform Add(string name,UnityEngine.Transform parent=null){
        var go=new UnityEngine.GameObject(name);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);
        if(parent)go.transform.SetParent(parent,false);
        return go.transform;
    }
    var root=Add("Tower Town - Glimmerroot");
    root.position=new UnityEngine.Vector3(4200,0,-6000);
    var town=root.gameObject.AddComponent<TowerTown>();
    town.Key="glimmerroot";
    town.Radius=95;town.HazeDepth=5;
    town.SkyAmbient=new UnityEngine.Color(.62f,.61f,.8f);
    town.EquatorAmbient=new UnityEngine.Color(.59f,.49f,.59f);
    town.GroundAmbient=new UnityEngine.Color(.32f,.19f,.25f);
    town.SunColor=new UnityEngine.Color(.98f,.855f,.88f);
    town.SunIntensity=1.04f;town.SunAngles=new UnityEngine.Vector3(48,155,0);
    town.FogColor=new UnityEngine.Color(.19f,.245f,.44f);
    town.FogDensity=.0068f;town.Fireflies=6f;
    town.TitleColor=new UnityEngine.Color(1,.83f,.51f);
    town.TitleOutline=new UnityEngine.Color(.17f,.09f,.23f);
    var sky=root.gameObject.AddComponent<TowerSky>();
    sky.Zenith=new UnityEngine.Color(.03f,.03f,.11f);sky.Horizon=town.FogColor;
    sky.DomeRadius=900;sky.CameraRadius=260;sky.Stars=1.1f;sky.ShootingStars=3.5f;
    var art=Add("Moonwell village",root);
    var trees=Add("Silver grove",art);
    var lights=Add("Lanterns",art);
    var ground=Add("Walkable",root);
    var buildings=Add("Houses",art);
    foreach(var mf in Asset<UnityEngine.GameObject>(own+"Glimmerroot.fbx").GetComponentsInChildren<UnityEngine.MeshFilter>()){
        var name=mf.name;
        bool collision=name.StartsWith("Walk")||name.StartsWith("Barrier");
        var parent=collision?ground:art;
        var house=name.Replace("Gleam_","").Split('_');
        if(house.Length>2&&(house[1]=="L0"||house[1]=="L1")){
            parent=buildings.Find(house[0]);
            if(!parent)parent=Add(house[0],buildings);
        }
        var go=Add(name,parent).gameObject;
        go.transform.localRotation=UnityEngine.Quaternion.Euler(0,180,0);
        // Use the built-in canopy fade on the foreground tree houses. Both the shell and
        // glowing windows share an LODGroup, leaving the furnished floor when occluded.
        if(parent.parent==buildings&&parent.name!="Archive")go.name="Treehouse "+name;
        if(collision){
            go.AddComponent<UnityEngine.MeshCollider>().sharedMesh=mf.sharedMesh;
            if(name.StartsWith("Barrier")){
                var mod=go.AddComponent<Unity.AI.Navigation.NavMeshModifier>();
                mod.overrideArea=true;mod.area=1;
            }
        }else{
            go.AddComponent<UnityEngine.MeshFilter>().sharedMesh=mf.sharedMesh;
            var r=go.AddComponent<UnityEngine.MeshRenderer>();
            r.sharedMaterial=name.StartsWith("Gleam_")?glass:name=="Heartwood"?wood:lit;
            if(name.StartsWith("Gleam_")||name.StartsWith("Vista")||name=="Heartwood")r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
    foreach(UnityEngine.Transform h in buildings){
        var group=h.gameObject.AddComponent<UnityEngine.LODGroup>();
        var renderers=h.GetComponentsInChildren<UnityEngine.Renderer>();
        group.SetLODs(new[]{new UnityEngine.LOD(.29f,renderers.Where(r=>r.name.Contains("_L0_")).ToArray()),
                            new UnityEngine.LOD(.009f,renderers.Where(r=>r.name.Contains("_L1_")).ToArray())});
        group.RecalculateBounds();
    }
    town.Strolls=Add("Strolls",root);
    town.RestSpots=Add("Resting Place",root);
    town.Work=Add("Work",root);
    town.Cutscene=Add("Cutscene",root);
    var arrival=Add("Arrival",town.Cutscene);
    var people=Add("People Marks",root);
    foreach(var line in System.IO.File.ReadAllLines("tools/tower/blender/astra/glimmerroot.txt")){
        if(string.IsNullOrWhiteSpace(line))continue;
        var a=line.Split('|');
        float Num(int i)=>float.Parse(a[i],System.Globalization.CultureInfo.InvariantCulture);
        var p=new UnityEngine.Vector3(Num(1),Num(2),Num(3));
        if(a[0]=="tree"){
            bool flower=a[6].StartsWith("Star_Flowers");
            var src=Asset<UnityEngine.GameObject>((flower?woods:own)+a[6]+".fbx");
            var go=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(src,scene);
            go.transform.SetParent(trees,false);go.transform.localPosition=p;
            go.transform.localRotation=UnityEngine.Quaternion.Euler(0,Num(5),0)*src.transform.localRotation;
            go.transform.localScale=src.transform.localScale*Num(4);
            foreach(var r in go.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)){
                r.sharedMaterial=flower?petals:wood;
                // The Elder is part of the skyline. Its very deep trunk gives it a bounding box
                // covering the plaza, which would otherwise fade out the crown on arrival.
                if(!flower&&a[6]!="Elder"&&!r.name.Contains("Tree")){
                    r.gameObject.name="Tree "+r.name;
                    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(r.gameObject);
                }
                if(p.magnitude>39||a[6]=="Elder")r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            if(a[6]=="Elder")log.AppendLine("Elder LODs "+go.GetComponentInChildren<UnityEngine.LODGroup>()?.lodCount);
            continue;
        }
        if(a[0]=="warm"||a[0]=="cold"){
            var lamp=Add(a[0]+" "+(lights.childCount+1),lights);
            lamp.localPosition=p;
            var l=lamp.gameObject.AddComponent<UnityEngine.Light>();
            l.type=UnityEngine.LightType.Point;l.shadows=UnityEngine.LightShadows.None;
            l.range=Num(4);l.intensity=Num(5);
            l.color=a[0]=="warm"?new UnityEngine.Color(1,.617f,.245f):new UnityEngine.Color(.24f,.78f,1);
            continue;
        }
        UnityEngine.Transform marker;
        switch(a[0]){
            case "mark":
                marker=a[7]=="spawn"?(town.SpawnPoint=Add("Spawn Point",root)):Add(a[7],people);break;
            case "shot":marker=Add("Shot "+(arrival.childCount+1),arrival);break;
            case "stroll":marker=Add("Stroll",town.Strolls);break;
            case "rest":marker=Add(a[7]+" "+(town.RestSpots.childCount+1),town.RestSpots);break;
            case "work":{
                var w=town.Work.Find(a[7]);if(!w)w=Add(a[7],town.Work);
                marker=Add("Stand "+(w.childCount+1),w);break;
            }
            default:throw new System.Exception(line);
        }
        marker.localPosition=p;
        var dir=new UnityEngine.Vector3(Num(4),Num(5),Num(6))-p;
        if(a[0]!="shot")dir.y=0;
        marker.localRotation=UnityEngine.Quaternion.LookRotation(dir);
    }
    log.AppendLine("lights "+lights.childCount+" houses "+buildings.childCount+" trees and flowers "+trees.childCount);
    if(lights.childCount>30||buildings.childCount!=4||town.Work.childCount!=14||people.childCount!=4||arrival.childCount!=5||town.Strolls.childCount!=25)throw new System.Exception("unexpected layout");
    var surface=root.gameObject.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
    surface.agentTypeID=0;surface.collectObjects=Unity.AI.Navigation.CollectObjects.Children;
    surface.useGeometry=UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
    surface.layerMask=~0;surface.defaultArea=0;
    UnityEngine.Physics.SyncTransforms();
    surface.BuildNavMesh();
    var fresh=surface.navMeshData;
    if(!fresh)throw new System.Exception("no bake");
    var audit=TowerAudit.Run(scene);
    log.AppendLine(audit.Report());
    int misses=0;
    foreach(var t in root.GetComponentsInChildren<UnityEngine.Transform>()){
        bool npc=t.parent==people;
        if(!npc&&t!=town.SpawnPoint&&t.parent!=town.Strolls&&t.parent!=town.RestSpots&&!t.name.StartsWith("Stand "))continue;
        if(!UnityEngine.AI.NavMesh.SamplePosition(t.position,out var hit,.32f,-1)){
            log.AppendLine("off "+t.parent.name+"/"+t.name+" "+t.localPosition);misses++;continue;
        }
        if(!npc)continue;
        var route=new UnityEngine.AI.NavMeshPath();
        UnityEngine.AI.NavMesh.CalculatePath(town.Spawn,hit.position,-1,route);
        bool clear=!UnityEngine.AI.NavMesh.Raycast(hit.position,hit.position+t.forward*3,out var obstacle,-1);
        log.AppendLine(t.name+" "+route.status+" 3m clear "+clear);
        if(!clear||route.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)misses++;
    }
    if(misses>0||audit.Problems>0)throw new System.Exception("check positions before saving");
    if(!UnityEditor.AssetDatabase.IsValidFolder(data))UnityEditor.AssetDatabase.CreateFolder("Assets/Scenes/Tower","Tower_Glimmerroot");
    var asset=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(navPath);
    if(asset){
        UnityEditor.EditorUtility.CopySerialized(fresh,asset);
        UnityEditor.EditorUtility.SetDirty(asset);
        surface.RemoveData();surface.navMeshData=asset;surface.AddData();
        UnityEngine.Object.DestroyImmediate(fresh);
        UnityEditor.AssetDatabase.SaveAssetIfDirty(asset);
    }else UnityEditor.AssetDatabase.CreateAsset(fresh,navPath);
    TowerPlaceEdits.AfterBuild(scene,path,log);
    if(log.ToString().Contains("ERROR"))throw new System.Exception("check IDs before saving");
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
    if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,path))throw new System.Exception("save failed");
    log.AppendLine("saved "+path);
} catch(System.Exception e){log.AppendLine("ERROR "+e);}
finally { UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true); }
System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(),"tower-glimmerroot-build.txt"),log.ToString());
return log.ToString();