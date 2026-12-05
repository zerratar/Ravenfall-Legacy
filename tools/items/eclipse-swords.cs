// The Eclipse swords' models (docs/winter-festival-design.md, section 6): Dawnbrand (pale gold) and Duskbrand (deep
// violet), forged as a pair, so both are POLYGON Dark Fortress's Sword 03 (with its fit in the hand). The sword uses a
// small corner of the pack's 4096 atlas: that corner is cut out, run through a gold and a violet ramp by brightness,
// and the mesh's UVs are moved onto the cut (one mesh for both). The emission map's corner is cut the same way and
// tinted, so the runes glow in the sword's own color. The normal map is left off (it was laid out for the atlas).
//   unity command eval_file --file "<repo>\tools\items\eclipse-swords.cs" --timeout 60
// It writes into Assets/Resources/Character/Weapons/Legendary (the game's models are not in the repository): a mesh,
// four textures, two materials and two prefabs, made again from nothing each run.
const string Source = "Assets/Resources/Character/Weapons/DarkFortress/DF Sword 03.prefab";
const string Folder = "Assets/Resources/Character/Weapons/Legendary";
if (!UnityEditor.AssetDatabase.IsValidFolder(Folder)) UnityEditor.AssetDatabase.CreateFolder("Assets/Resources/Character/Weapons", "Legendary");

var sourcePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Source);
if (!sourcePrefab) return "no source prefab";
var sourceRenderer = sourcePrefab.GetComponentInChildren<UnityEngine.MeshRenderer>();
var sourceMaterial = sourceRenderer.sharedMaterial;
var sourceMesh = sourceRenderer.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
var albedo = sourceMaterial.GetTexture("_Albedo_Map") as UnityEngine.Texture2D;
var emission = sourceMaterial.GetTexture("_Emission_Map") as UnityEngine.Texture2D;
if (!albedo) return "no albedo";

// the corner of the atlas the sword uses, with a few pixels to spare
var uvs = sourceMesh.uv;
float u0 = 1, v0 = 1, u1 = 0, v1 = 0;
foreach (var uv in uvs) { u0 = UnityEngine.Mathf.Min(u0, uv.x); v0 = UnityEngine.Mathf.Min(v0, uv.y); u1 = UnityEngine.Mathf.Max(u1, uv.x); v1 = UnityEngine.Mathf.Max(v1, uv.y); }
var size = albedo.width;
var x0 = UnityEngine.Mathf.Max(0, UnityEngine.Mathf.FloorToInt(u0 * size) - 4);
var y0 = UnityEngine.Mathf.Max(0, UnityEngine.Mathf.FloorToInt(v0 * size) - 4);
var x1 = UnityEngine.Mathf.Min(size, UnityEngine.Mathf.CeilToInt(u1 * size) + 4);
var y1 = UnityEngine.Mathf.Min(size, UnityEngine.Mathf.CeilToInt(v1 * size) + 4);
var w = x1 - x0;
var h = y1 - y0;

// a texture's corner as pixels (a blit of the whole texture into a readable copy, then the corner)
UnityEngine.Color32[] Cut(UnityEngine.Texture2D texture)
{
    var full = texture.width;
    var rt = UnityEngine.RenderTexture.GetTemporary(full, full, 0, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB);
    UnityEngine.Graphics.Blit(texture, rt);
    var was = UnityEngine.RenderTexture.active;
    UnityEngine.RenderTexture.active = rt;
    var scale = full / (float)size;
    var cx = UnityEngine.Mathf.FloorToInt(x0 * scale);
    var cy = UnityEngine.Mathf.FloorToInt(y0 * scale);
    var cw = UnityEngine.Mathf.Max(1, UnityEngine.Mathf.RoundToInt(w * scale));
    var ch = UnityEngine.Mathf.Max(1, UnityEngine.Mathf.RoundToInt(h * scale));
    var copy = new UnityEngine.Texture2D(cw, ch, UnityEngine.TextureFormat.RGBA32, false);
    copy.ReadPixels(new UnityEngine.Rect(cx, cy, cw, ch), 0, 0);
    copy.Apply();
    UnityEngine.RenderTexture.active = was;
    UnityEngine.RenderTexture.ReleaseTemporary(rt);
    if (cw != w || ch != h)
    {
        // the same size as the albedo's cut
        var scaled = new UnityEngine.Color32[w * h];
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                scaled[y * w + x] = copy.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h);
        UnityEngine.Object.DestroyImmediate(copy);
        return scaled;
    }
    var pixels = copy.GetPixels32();
    UnityEngine.Object.DestroyImmediate(copy);
    return pixels;
}

var albedoCut = Cut(albedo);
var emissionCut = emission ? Cut(emission) : null;

// one mesh for both: the UVs moved onto the cut
var meshPath = Folder + "/Eclipse Sword Mesh.asset";
UnityEditor.AssetDatabase.DeleteAsset(meshPath);
var mesh = UnityEngine.Object.Instantiate(sourceMesh);
mesh.name = "Eclipse Sword";
var moved = new UnityEngine.Vector2[uvs.Length];
for (var i = 0; i < uvs.Length; i++)
    moved[i] = new UnityEngine.Vector2((uvs[i].x * size - x0) / w, (uvs[i].y * size - y0) / h);
mesh.uv = moved;
UnityEditor.AssetDatabase.CreateAsset(mesh, meshPath);

UnityEngine.Color Ramp(float t, UnityEngine.Color dark, UnityEngine.Color mid, UnityEngine.Color bright)
{
    t = UnityEngine.Mathf.Clamp01(t);
    return t < 0.5f ? UnityEngine.Color.Lerp(dark, mid, t * 2f) : UnityEngine.Color.Lerp(mid, bright, (t - 0.5f) * 2f);
}

UnityEngine.Texture2D Save(string path, UnityEngine.Color32[] pixels, bool color)
{
    var texture = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.RGBA32, false);
    texture.SetPixels32(pixels);
    texture.Apply();
    System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
    UnityEngine.Object.DestroyImmediate(texture);
    UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
    var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
    importer.sRGBTexture = color;
    importer.mipmapEnabled = true;
    importer.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
    importer.SaveAndReimport();
    return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(path);
}

string Make(string name, UnityEngine.Color dark, UnityEngine.Color mid, UnityEngine.Color bright, UnityEngine.Color glow, float glowStrength, float smoothness, float metallic)
{
    var colored = new UnityEngine.Color32[albedoCut.Length];
    for (var i = 0; i < albedoCut.Length; i++)
    {
        var p = albedoCut[i];
        var lum = (0.299f * p.r + 0.587f * p.g + 0.114f * p.b) / 255f;
        var c = Ramp((lum - 0.08f) / 0.7f, dark, mid, bright);
        colored[i] = new UnityEngine.Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), p.a);
    }
    var albedoTexture = Save(Folder + "/" + name + " Albedo.png", colored, true);

    UnityEngine.Texture2D emissionTexture = null;
    if (emissionCut != null)
    {
        var tinted = new UnityEngine.Color32[emissionCut.Length];
        for (var i = 0; i < emissionCut.Length; i++)
        {
            var p = emissionCut[i];
            var lum = UnityEngine.Mathf.Max(p.r, UnityEngine.Mathf.Max(p.g, p.b)) / 255f;
            var c = glow * lum;
            tinted[i] = new UnityEngine.Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), 255);
        }
        emissionTexture = Save(Folder + "/" + name + " Emission.png", tinted, true);
    }

    var materialPath = Folder + "/" + name + ".mat";
    UnityEditor.AssetDatabase.DeleteAsset(materialPath);
    var material = new UnityEngine.Material(sourceMaterial) { name = name };
    material.SetTexture("_Albedo_Map", albedoTexture);
    material.SetTexture("_MainTex", albedoTexture);
    material.SetTexture("_Normal_Map", null);
    material.SetTexture("_BumpMap", null);
    material.DisableKeyword("_NORMALMAP");
    material.SetTexture("_Emission_Map", emissionTexture);
    material.SetTexture("_EmissionMap", emissionTexture);
    material.SetColor("_Emission_Color", UnityEngine.Color.white * glowStrength);
    material.SetFloat("_Smoothness", smoothness);
    material.SetFloat("_Metallic", metallic);
    UnityEditor.AssetDatabase.CreateAsset(material, materialPath);

    var prefabPath = Folder + "/" + name + ".prefab";
    UnityEditor.AssetDatabase.DeleteAsset(prefabPath);
    if (!UnityEditor.AssetDatabase.CopyAsset(Source, prefabPath)) return name + ": the prefab could not be copied";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(prefabPath);
    root.name = name;
    foreach (var f in root.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) f.sharedMesh = mesh;
    foreach (var r in root.GetComponentsInChildren<UnityEngine.Renderer>(true)) r.sharedMaterial = material;
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    return name + " made";
}

// (the gold's glow is dimmer: a bright gold blade glowing at full strength washes out to white)
var dawn = Make("Dawnbrand", new UnityEngine.Color(0.40f, 0.26f, 0.07f), new UnityEngine.Color(0.92f, 0.72f, 0.32f), new UnityEngine.Color(1f, 0.92f, 0.68f),
    new UnityEngine.Color(1f, 0.68f, 0.24f), 0.9f, 0.8f, 0.6f);
var dusk = Make("Duskbrand", new UnityEngine.Color(0.06f, 0.03f, 0.14f), new UnityEngine.Color(0.32f, 0.17f, 0.66f), new UnityEngine.Color(0.76f, 0.64f, 1f),
    new UnityEngine.Color(0.58f, 0.32f, 1f), 1.6f, 0.8f, 0.6f);
UnityEditor.AssetDatabase.SaveAssets();
return dawn + "; " + dusk + " (cut " + w + "x" + h + " at " + x0 + "," + y0 + ")";
