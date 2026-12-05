// snowball-model.cs (edit mode, unity command eval_file; never in play mode): the Snowball item's model for its icon, a
// lumpy low-poly ball of packed snow (an icosphere pushed in and out a little, flat shaded, a few clumps stuck on).
// Written to Assets/Resources/Items/Models/Snowball.prefab (Assets/Resources is not versioned); festival-icons.cs
// renders the icon from it (tools/festival/festival-icons.txt). Made again from nothing each run, the same every run.
if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "not in play mode";
const string Folder = "Assets/Resources/Items/Models";
if (!UnityEditor.AssetDatabase.IsValidFolder(Folder)) UnityEditor.AssetDatabase.CreateFolder("Assets/Resources/Items", "Models");
var random = new System.Random(1225);

// an icosphere: the icosahedron split twice, the corners pushed to the sphere and moved in or out a little
UnityEngine.Mesh Ball(string name, float bump)
{
    var t = (1f + UnityEngine.Mathf.Sqrt(5f)) / 2f;
    var v = new System.Collections.Generic.List<UnityEngine.Vector3> {
        new UnityEngine.Vector3(-1, t, 0), new UnityEngine.Vector3(1, t, 0), new UnityEngine.Vector3(-1, -t, 0), new UnityEngine.Vector3(1, -t, 0),
        new UnityEngine.Vector3(0, -1, t), new UnityEngine.Vector3(0, 1, t), new UnityEngine.Vector3(0, -1, -t), new UnityEngine.Vector3(0, 1, -t),
        new UnityEngine.Vector3(t, 0, -1), new UnityEngine.Vector3(t, 0, 1), new UnityEngine.Vector3(-t, 0, -1), new UnityEngine.Vector3(-t, 0, 1) };
    var f = new System.Collections.Generic.List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
        3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
    var mid = new System.Collections.Generic.Dictionary<long, int>();
    int Mid(int a, int b)
    {
        var key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
        if (mid.TryGetValue(key, out var i)) return i;
        v.Add((v[a] + v[b]) * 0.5f);
        mid[key] = v.Count - 1;
        return v.Count - 1;
    }
    // split twice (round enough to read as a snowball, still the low-poly look)
    var split = f;
    for (var pass = 0; pass < 2; pass++)
    {
        var next = new System.Collections.Generic.List<int>();
        for (var i = 0; i < split.Count; i += 3)
        {
            int a = split[i], b = split[i + 1], c = split[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
            next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
        }
        split = next;
        for (var i = 0; i < v.Count; i++) v[i] = v[i].normalized;
    }
    for (var i = 0; i < v.Count; i++) v[i] = v[i].normalized * (1f + ((float)random.NextDouble() * 2f - 1f) * bump);
    // flat shaded: every triangle its own three corners
    var verts = new UnityEngine.Vector3[split.Count];
    var tris = new int[split.Count];
    for (var i = 0; i < split.Count; i++) { verts[i] = v[split[i]]; tris[i] = i; }
    var mesh = new UnityEngine.Mesh { name = name, vertices = verts, triangles = tris };
    mesh.RecalculateNormals();
    mesh.RecalculateBounds();
    return mesh;
}

var meshPath = Folder + "/Snowball Mesh.asset";
UnityEditor.AssetDatabase.DeleteAsset(meshPath);
var ball = Ball("Snowball", 0.045f);
UnityEditor.AssetDatabase.CreateAsset(ball, meshPath);
var clump = Ball("Snowball Clump", 0.1f);
UnityEditor.AssetDatabase.AddObjectToAsset(clump, meshPath);

var materialPath = Folder + "/Snowball.mat";
UnityEditor.AssetDatabase.DeleteAsset(materialPath);
var material = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")) { name = "Snowball" };
material.SetColor("_BaseColor", new UnityEngine.Color(0.93f, 0.96f, 1f));
material.SetFloat("_Smoothness", 0.35f);
UnityEditor.AssetDatabase.CreateAsset(material, materialPath);

var root = new UnityEngine.GameObject("Snowball");
void Part(string name, UnityEngine.Mesh mesh, UnityEngine.Vector3 position, float scale)
{
    var go = new UnityEngine.GameObject(name);
    go.transform.SetParent(root.transform, false);
    go.transform.localPosition = position;
    go.transform.localScale = UnityEngine.Vector3.one * scale;
    go.AddComponent<UnityEngine.MeshFilter>().sharedMesh = mesh;
    go.AddComponent<UnityEngine.MeshRenderer>().sharedMaterial = material;
}
Part("Ball", ball, UnityEngine.Vector3.zero, 0.5f);
// a few clumps stuck on where it was packed
Part("Clump 1", clump, new UnityEngine.Vector3(0.26f, 0.28f, -0.30f), 0.15f);
Part("Clump 2", clump, new UnityEngine.Vector3(-0.38f, 0.18f, -0.12f), 0.12f);
Part("Clump 3", clump, new UnityEngine.Vector3(0.08f, -0.36f, -0.30f), 0.13f);
var prefabPath = Folder + "/Snowball.prefab";
UnityEditor.AssetDatabase.DeleteAsset(prefabPath);
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
UnityEngine.Object.DestroyImmediate(root);
UnityEditor.AssetDatabase.SaveAssets();
return "made " + prefabPath;
