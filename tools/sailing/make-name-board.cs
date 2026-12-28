// Run with: unity command eval_file --file tools/sailing/make-name-board.cs (edit mode)
//
// The board a boat's name hangs on where the hull's planks cannot carry it (the Sloop's bone hull), a plain wooden box
// of our own, and the font the names are in; both noted in BoatParts.asset for BoatNamePlate.
const string folder = "Assets/World/Sailing/Boats/";
var shader = UnityEngine.Shader.Find("Universal Render Pipeline/Lit");
var material = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(folder + "NameBoard.mat");
if (!material) { material = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(material, folder + "NameBoard.mat"); }
material.SetColor("_BaseColor", new UnityEngine.Color(0.27f, 0.16f, 0.09f));
material.SetFloat("_Smoothness", 0.15f);
var box = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);
UnityEngine.Object.DestroyImmediate(box.GetComponent<UnityEngine.Collider>());
box.GetComponent<UnityEngine.Renderer>().sharedMaterial = material;
var prefab = UnityEditor.PrefabUtility.SaveAsPrefabAsset(box, folder + "NameBoard.prefab");
UnityEngine.Object.DestroyImmediate(box);
var parts = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatParts>("Assets/World/Sailing/BoatParts.asset");
parts.NameBoard = prefab;
parts.NameFont = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Fonts/FOT-NewRodin Pro B SDF.asset");
UnityEditor.EditorUtility.SetDirty(parts);
UnityEditor.AssetDatabase.SaveAssetIfDirty(material);
UnityEditor.AssetDatabase.SaveAssetIfDirty(parts);
return prefab && parts.NameFont ? "ok" : "missing";
