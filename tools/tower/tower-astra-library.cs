// Add the reading furniture once, leaving the built rooms, gates and route intact.
var path="Assets/Scenes/Tower/Tower_StarLibrary.unity";
if(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.sceneCount!=1 || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="MainWorld")return "requires only MainWorld";
var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path,UnityEditor.SceneManagement.OpenSceneMode.Additive);
var sb=new System.Text.StringBuilder();
try{
var root=scene.GetRootGameObjects().Single(x=>x.GetComponent<TowerFloor>()).transform;
var f=root.GetComponent<TowerFloor>();
var surf=root.GetComponentInChildren<Unity.AI.Navigation.NavMeshSurface>();
var gates=root.GetComponentsInChildren<TowerGate>(true);
var o=root.position;

if(root.Find("Astronomers' desks") || TowerPlaceEdits.Compute(scene,false).Count!=0 || gates.Length!=5 || f.Route.Zones.Length!=6) return "check live library";
var own="Assets/World/Tower/Astra/Own/";
UnityEditor.AssetDatabase.ImportAsset(own+"StarLibrary.fbx",UnityEditor.ImportAssetOptions.ForceSynchronousImport);
UnityEngine.GameObject Add(string n,UnityEngine.Transform parent){
    var go=new UnityEngine.GameObject(n);
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);
    go.transform.SetParent(parent,false);return go;
}
var furniture=Add("Astronomers' desks",root).transform;
var marble=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(own+"Moonstone.mat");
var glass=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(own+"Lamplight.mat");
var model=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(own+"StarLibrary.fbx");
foreach(var mf in model.GetComponentsInChildren<UnityEngine.MeshFilter>()){
    var blocked=mf.name.StartsWith("Barrier");
    var go=Add(mf.name,blocked?surf.transform:furniture);
    go.transform.localRotation=UnityEngine.Quaternion.Euler(0,180,0);
    if(blocked){
        go.AddComponent<UnityEngine.MeshCollider>().sharedMesh=mf.sharedMesh;
        var mod=go.AddComponent<Unity.AI.Navigation.NavMeshModifier>();
        mod.overrideArea=true;mod.area=1;
    }else{
        go.AddComponent<UnityEngine.MeshFilter>().sharedMesh=mf.sharedMesh;
        go.AddComponent<UnityEngine.MeshRenderer>().sharedMaterial=mf.name.StartsWith("Gleam_")?glass:marble;
    }
}
foreach(var line in System.IO.File.ReadAllLines("tools/tower/blender/astra/StarLibrary.txt")){
    var a=line.Split('|');
    float Num(int i)=>float.Parse(a[i],System.Globalization.CultureInfo.InvariantCulture);
    var l=Add("Reading lamp",furniture).AddComponent<UnityEngine.Light>();
    l.transform.localPosition=new UnityEngine.Vector3(Num(1),Num(2),Num(3));
    l.type=UnityEngine.LightType.Point;l.shadows=UnityEngine.LightShadows.None;
    l.range=Num(4);l.intensity=Num(5)*.81f;l.color=new UnityEngine.Color(1,.57f,.24f);
}
var asset=surf.navMeshData;
if(UnityEditor.AssetDatabase.GetAssetPath(asset)!=path.Replace(".unity","/NavMesh.asset"))throw new System.Exception("nav path");
var obstacles=gates.SelectMany(g=>g.GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>(true)).Where(x=>x.enabled).ToArray();
try{
    foreach(var x in obstacles)x.enabled=false;
    UnityEngine.Physics.SyncTransforms();surf.BuildNavMesh();
}finally{foreach(var x in obstacles)x.enabled=true;}
var fresh=surf.navMeshData;
var result=TowerAudit.Run(scene);sb.AppendLine(result.Report());
if(result.Problems!=0 || !fresh)return sb.ToString();
UnityEditor.EditorUtility.CopySerialized(fresh,asset);UnityEditor.EditorUtility.SetDirty(asset);
surf.RemoveData();surf.navMeshData=asset;surf.AddData();
UnityEngine.Object.DestroyImmediate(fresh);
UnityEditor.AssetDatabase.SaveAssetIfDirty(asset);
TowerPlaceEdits.Stamp(scene,"Astra library additions");
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,path))throw new System.Exception("save failed");
sb.AppendLine("saved "+path);
}finally{UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);}
return sb.ToString();