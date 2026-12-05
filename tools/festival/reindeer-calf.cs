// reindeer-calf.cs (edit mode, unity command eval_file): makes the winter festival chain's pet, the Reindeer Calf, from
// the deer pet: three quarters its size, a little greyer, with a red nose that glows (an emissive-bright unlit sphere
// on the head bone at the snout's tip). Writes Assets/Resources/Pets/Christmas/Reindeer Calf.prefab and its two
// materials. Rerun to rebuild (docs/winter-festival-design.md, section 2).
var dir = "Assets/Resources/Pets/Christmas/";
var src = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Resources/Pets/Deer_HD.prefab");
var root = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/Resources/Pets/Deer_HD.prefab");
try
{
    root.name = "Reindeer Calf";
    var smr = root.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>();
    // the coat: the deer's texture, a little greyer
    var coat = new UnityEngine.Material(smr.sharedMaterial) { name = "Mat_ReindeerCalf" };
    coat.SetColor("_BaseColor", new UnityEngine.Color(0.86f, 0.83f, 0.8f, 1f));
    UnityEditor.AssetDatabase.DeleteAsset(dir + "Mat_ReindeerCalf.mat");
    UnityEditor.AssetDatabase.CreateAsset(coat, dir + "Mat_ReindeerCalf.mat");
    smr.sharedMaterial = coat;

    // the snout's tip: from the body's middle toward the head bone, the farthest vertex round the head's height (the
    // antlers stand above it)
    UnityEngine.Transform head = null;
    foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>()) if (t.name == "head") head = t;
    var baked = new UnityEngine.Mesh();
    smr.BakeMesh(baked, true);
    var verts = baked.vertices;
    var toWorld = smr.transform.localToWorldMatrix;
    var minY = float.MaxValue; var maxY = float.MinValue; var middle = UnityEngine.Vector3.zero;
    for (var i = 0; i < verts.Length; i++)
    {
        verts[i] = toWorld.MultiplyPoint3x4(verts[i]);
        minY = System.Math.Min(minY, verts[i].y); maxY = System.Math.Max(maxY, verts[i].y);
        middle += verts[i];
    }
    middle /= verts.Length;
    var headAt = head.position;
    var facing = new UnityEngine.Vector3(headAt.x - middle.x, 0f, headAt.z - middle.z).normalized;
    var h = maxY - minY;
    var tipWorld = headAt; var best = float.MinValue;
    foreach (var v in verts)
    {
        if (v.y < headAt.y - 0.2f * h || v.y > headAt.y + 0.08f * h) continue;
        var along = UnityEngine.Vector3.Dot(v - middle, facing);
        if (along > best) { best = along; tipWorld = v; }
    }
    var nose = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Sphere);
    UnityEngine.Object.DestroyImmediate(nose.GetComponent<UnityEngine.Collider>());
    nose.name = "Glowing Nose";
    var noseMat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Unlit")) { name = "Mat_ReindeerNose" };
    // brighter than white, so the bloom makes it glow
    noseMat.SetColor("_BaseColor", new UnityEngine.Color(3.2f, 0.25f, 0.18f, 1f));
    UnityEditor.AssetDatabase.DeleteAsset(dir + "Mat_ReindeerNose.mat");
    UnityEditor.AssetDatabase.CreateAsset(noseMat, dir + "Mat_ReindeerNose.mat");
    nose.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = noseMat;
    nose.GetComponent<UnityEngine.MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    var height = h;
    nose.transform.SetParent(head != null ? head : root.transform, true);
    // the front-most point is the muzzle's lower edge: up a little so the red covers the black nose (the owner,
    // 2026-12-05: the black still showed under it)
    nose.transform.position = tipWorld + UnityEngine.Vector3.up * (0.035f * h) + facing * (0.005f * h);
    var d = height * 0.075f;
    var s = nose.transform.parent.lossyScale;
    nose.transform.localScale = new UnityEngine.Vector3(d / s.x, d / s.y, d / s.z);

    root.transform.localScale = src.transform.localScale * 0.75f;
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, dir + "Reindeer Calf.prefab");
    return "saved: height " + height.ToString("0.000") + " tip " + tipWorld + " head at " + headAt + " facing " + facing;
}
finally
{
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
}
