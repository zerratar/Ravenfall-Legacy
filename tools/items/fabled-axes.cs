// The Fabled axes' models (docs/bonds-design.md): the Golden Axe and the Silver Axe, made from the Iron Axe (a plain
// woodcutter's axe, with its fit in the hand) with its palette texture run through a gold and a silver ramp by
// brightness, so the whole axe is of the metal, haft and all, as in the fable.
//   unity command eval_file --file "<repo>\tools\items\fabled-axes.cs"
// It writes into Assets/Resources/Character/Weapons/Fabled (the game's models are not in the repository): two
// textures, two materials and two prefabs, made again from nothing each run.
const string Source = "Assets/Resources/Character/Weapons/Axes/Iron Axe.prefab";
const string Folder = "Assets/Resources/Character/Weapons/Fabled";
if (!UnityEditor.AssetDatabase.IsValidFolder(Folder)) UnityEditor.AssetDatabase.CreateFolder("Assets/Resources/Character/Weapons", "Fabled");

var sourcePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Source);
if (!sourcePrefab) return "no source prefab";
var sourceMaterial = sourcePrefab.GetComponentInChildren<UnityEngine.Renderer>().sharedMaterial;
var sourceTexture = sourceMaterial.GetTexture("_BaseMap") as UnityEngine.Texture2D;
if (!sourceTexture) return "no source texture";

// a readable copy of the palette
var rt = UnityEngine.RenderTexture.GetTemporary(sourceTexture.width, sourceTexture.height, 0, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB);
UnityEngine.Graphics.Blit(sourceTexture, rt);
var was = UnityEngine.RenderTexture.active;
UnityEngine.RenderTexture.active = rt;
var copy = new UnityEngine.Texture2D(sourceTexture.width, sourceTexture.height, UnityEngine.TextureFormat.RGBA32, false);
copy.ReadPixels(new UnityEngine.Rect(0, 0, rt.width, rt.height), 0, 0);
copy.Apply();
UnityEngine.RenderTexture.active = was;
UnityEngine.RenderTexture.ReleaseTemporary(rt);
var pixels = copy.GetPixels32();

// a metal's ramp by brightness: shadow, body, highlight
UnityEngine.Color Ramp(float t, UnityEngine.Color dark, UnityEngine.Color mid, UnityEngine.Color bright)
{
    t = UnityEngine.Mathf.Clamp01(t);
    return t < 0.5f ? UnityEngine.Color.Lerp(dark, mid, t * 2f) : UnityEngine.Color.Lerp(mid, bright, (t - 0.5f) * 2f);
}

string Make(string name, UnityEngine.Color dark, UnityEngine.Color mid, UnityEngine.Color bright, float smoothness)
{
    var result = new UnityEngine.Color32[pixels.Length];
    for (var i = 0; i < pixels.Length; i++)
    {
        var p = pixels[i];
        var lum = (0.299f * p.r + 0.587f * p.g + 0.114f * p.b) / 255f;
        // the palette's colors are mostly mid tones: stretched, so the head and the haft still differ
        var c = Ramp((lum - 0.12f) / 0.62f, dark, mid, bright);
        result[i] = new UnityEngine.Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), p.a);
    }
    var texture = new UnityEngine.Texture2D(copy.width, copy.height, UnityEngine.TextureFormat.RGBA32, false);
    texture.SetPixels32(result);
    texture.Apply();
    var texturePath = Folder + "/" + name + " Palette.png";
    System.IO.File.WriteAllBytes(texturePath, texture.EncodeToPNG());
    UnityEngine.Object.DestroyImmediate(texture);
    UnityEditor.AssetDatabase.ImportAsset(texturePath, UnityEditor.ImportAssetOptions.ForceUpdate);
    var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texturePath);
    var sourceImporter = UnityEditor.AssetImporter.GetAtPath(UnityEditor.AssetDatabase.GetAssetPath(sourceTexture)) as UnityEditor.TextureImporter;
    importer.sRGBTexture = true;
    importer.mipmapEnabled = sourceImporter != null && sourceImporter.mipmapEnabled;
    importer.filterMode = sourceTexture.filterMode;
    importer.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
    importer.SaveAndReimport();
    var palette = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texturePath);

    var materialPath = Folder + "/" + name + ".mat";
    UnityEditor.AssetDatabase.DeleteAsset(materialPath);
    var material = new UnityEngine.Material(sourceMaterial) { name = name };
    material.SetTexture("_BaseMap", palette);
    material.SetTexture("_MainTex", palette);
    material.SetFloat("_Smoothness", smoothness);
    UnityEditor.AssetDatabase.CreateAsset(material, materialPath);

    var prefabPath = Folder + "/" + name + ".prefab";
    UnityEditor.AssetDatabase.DeleteAsset(prefabPath);
    if (!UnityEditor.AssetDatabase.CopyAsset(Source, prefabPath)) return name + ": the prefab could not be copied";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(prefabPath);
    root.name = name;
    foreach (var r in root.GetComponentsInChildren<UnityEngine.Renderer>(true)) r.sharedMaterial = material;
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    return name + " made";
}

var gold = Make("Golden Axe", new UnityEngine.Color(0.52f, 0.31f, 0.04f), new UnityEngine.Color(1f, 0.76f, 0.16f), new UnityEngine.Color(1f, 0.95f, 0.6f), 0.92f);
var silver = Make("Silver Axe", new UnityEngine.Color(0.30f, 0.33f, 0.38f), new UnityEngine.Color(0.78f, 0.80f, 0.84f), new UnityEngine.Color(0.98f, 0.99f, 1f), 0.95f);
UnityEngine.Object.DestroyImmediate(copy);
UnityEditor.AssetDatabase.SaveAssets();
UnityEditor.AssetDatabase.Refresh();
return gold + "; " + silver + " (palette " + sourceTexture.width + "x" + sourceTexture.height + ")";
