// elf-hat.cs (edit mode, unity command eval_file; never in play mode): makes the winter festival's Elf Hat look
// (docs/event-cosmetics-and-pets-design.md, "Looks") from the EpiXR Christmas elf hat, as
// Assets/Resources/Character/Appearance/Head/Elf Hat.prefab, set up like the Black Santa Hat beside it: one object with
// the hat's mesh and material at its root and nothing else (no collider: the EpiXR prefab's mesh collider is left out,
// as the Santa hats have none), the root's local transform being the fit on the head (the game hangs the prefab under
// Head_Attachment at no offset; EquipmentFitWindow.cs). The Black Santa Hat has no HatMaker, so none is added unless
// it gets one (the script copies what it finds there).
// The fit: the Black Santa Hat sits at (0.002, -0.1, -0.02) at a scale of 1.45, but that scale is for its own mesh
// (Models/Santa Hat/SantaHatMin2.fbx). The EpiXR hats already in Head (Leprechaun, Uncle Sam, Top Hat, Chef Hat ...) sit
// at y -0.09 to -0.11 at a scale of about 1 with x and z at 0, which is the convention used here: (0, -0.1, 0), scale 1.
// The answer gives the hat's opening width next to the Black Santa Hat's and the Leprechaun Hat's (the bottom tenth of
// each, as worn) to check by; the owner can refine it in Ravenfall > Equipment Fit (Head pieces), and a fit saved there
// (tools/items/equipment-fits.json) is put back on a rerun.
//   unity command eval_file --file "<repo>\tools\festival\elf-hat.cs" --timeout 60
const string Source = "Assets/EpiXR_PolygonHats/Prefabs/Lp_ChristmasElfHat01.prefab";
const string Head = "Assets/Resources/Character/Appearance/Head/";
const string Target = Head + "Elf Hat.prefab";
if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "not in play mode";
var inv = System.Globalization.CultureInfo.InvariantCulture;
var project = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, ".."));
var like = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Head + "Black Santa Hat.prefab");
if (!UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Source)) return "no " + Source;

// a worn hat's opening: how wide the bottom tenth of it is, in the head attachment's space
string Opening(UnityEngine.GameObject hat)
{
    if (!hat) return "-";
    var f = hat.GetComponentInChildren<UnityEngine.MeshFilter>();
    if (!f || !f.sharedMesh) return "-";
    var m = UnityEngine.Matrix4x4.TRS(hat.transform.localPosition, hat.transform.localRotation, hat.transform.localScale) * (hat.transform.worldToLocalMatrix * f.transform.localToWorldMatrix);
    var v = f.sharedMesh.vertices;
    float minY = float.MaxValue, maxY = float.MinValue;
    for (var i = 0; i < v.Length; i++) { v[i] = m.MultiplyPoint3x4(v[i]); minY = System.Math.Min(minY, v[i].y); maxY = System.Math.Max(maxY, v[i].y); }
    float a = float.MaxValue, b = float.MinValue, c = float.MaxValue, d = float.MinValue;
    foreach (var p in v)
    {
        if (p.y > minY + 0.1f * (maxY - minY)) continue;
        a = System.Math.Min(a, p.x); b = System.Math.Max(b, p.x); c = System.Math.Min(c, p.z); d = System.Math.Max(d, p.z);
    }
    return (b - a).ToString("0.000", inv) + " x " + (d - c).ToString("0.000", inv) + " from y " + minY.ToString("0.000", inv) + " to " + maxY.ToString("0.000", inv);
}

var root = UnityEditor.PrefabUtility.LoadPrefabContents(Source);
try
{
    root.name = "Elf Hat";
    foreach (var c in root.GetComponentsInChildren<UnityEngine.Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
    foreach (var c in root.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true)) if (c) UnityEngine.Object.DestroyImmediate(c);
    root.transform.localPosition = new UnityEngine.Vector3(0f, -0.1f, 0f);
    root.transform.localRotation = UnityEngine.Quaternion.identity;
    root.transform.localScale = UnityEngine.Vector3.one;
    if (like && like.GetComponent<HatMaker>() && !root.GetComponent<HatMaker>()) root.AddComponent<HatMaker>();

    // a fit saved in the Equipment Fit window
    var fit = false;
    var fitsPath = System.IO.Path.Combine(project, "tools", "items", "equipment-fits.json");
    if (System.IO.File.Exists(fitsPath))
    {
        var fits = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(fitsPath))["fits"] as Newtonsoft.Json.Linq.JArray;
        UnityEngine.Vector3 V(Newtonsoft.Json.Linq.JToken t) => new UnityEngine.Vector3((float)t["x"], (float)t["y"], (float)t["z"]);
        if (fits != null)
            foreach (var f in fits)
            {
                if ((string)f["prefab"] != Target) continue;
                root.transform.localPosition = V(f["position"]);
                root.transform.localEulerAngles = V(f["rotation"]);
                root.transform.localScale = V(f["scale"]);
                fit = true;
            }
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, Target);
    UnityEditor.AssetDatabase.SaveAssets();
    return "saved " + Target + (fit ? " (recorded fit put back)" : "") + "; openings: elf " + Opening(root)
        + ", black santa " + Opening(like) + ", leprechaun " + Opening(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Head + "Leprechaun Hat.prefab"))
        + (like && like.GetComponent<HatMaker>() ? "; HatMaker added as the Black Santa Hat has one" : "");
}
finally
{
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
}
