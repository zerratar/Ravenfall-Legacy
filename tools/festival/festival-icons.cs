// festival-icons.cs (edit mode, unity command eval_file; never in play mode): icons for the winter festival's new
// items from their own Resources prefabs, as the pet icons look (three quarters from the front, 256 px, transparent).
// List: tools/festival/festival-icons.txt (slug | prefab | yaw). Skinned models are drawn in the prefab's own pose.
// Written to Assets/Resources/Items/<slug>.png (not versioned) and RavenNest's wwwroot/imgs/items/<slug>.png.
// Temp/festival-icons.job may hold "out=<folder>" for a trial run.
var project = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, ".."));
var listPath = System.IO.Path.Combine(project, "tools", "festival", "festival-icons.txt");
var jobPath = System.IO.Path.Combine(project, "Temp", "festival-icons.job");
var iconFolder = "Assets/Resources/Items";
var websiteFolder = System.IO.Path.GetFullPath(System.IO.Path.Combine(project, "..", "RavenNest", "src", "RavenNest.Blazor", "wwwroot", "imgs", "items"));
var likeIcon = iconFolder + "/baby-raccoon.png";
const int Size = 256;
const int Super = 4;
const float Fill = 0.84f;
if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "not in play mode";
string trialOut = null;
if (System.IO.File.Exists(jobPath))
    foreach (var raw in System.IO.File.ReadAllLines(jobPath))
        if (raw.Trim().StartsWith("out=")) trialOut = raw.Trim().Substring(4).Trim();
var log = new System.Text.StringBuilder();
var pru = new UnityEditor.PreviewRenderUtility();
try
{
    foreach (var raw in System.IO.File.ReadAllLines(listPath))
    {
        var line = raw.Trim();
        if (line.Length == 0 || line[0] == '#') continue;
        var icon = line.Split('|');
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(icon[1].Trim());
        if (!prefab) { log.Append("NO PREFAB " + icon[1] + "\n"); continue; }
        var yaw = float.Parse(icon[2].Trim(), System.Globalization.CultureInfo.InvariantCulture);
        var holder = new UnityEngine.GameObject("icon") { hideFlags = UnityEngine.HideFlags.HideAndDontSave };
        pru.AddSingleGO(holder);
        try
        {
            var model = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(prefab, holder.transform);
            model.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
            model.transform.localPosition = UnityEngine.Vector3.zero;
            model.transform.localRotation = UnityEngine.Quaternion.identity;
            var rotation = UnityEngine.Quaternion.Euler(18f, 180f + yaw, 0f);
            var right = rotation * UnityEngine.Vector3.right; var up = rotation * UnityEngine.Vector3.up; var forward = rotation * UnityEngine.Vector3.forward;
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            void Add(UnityEngine.Vector3 p)
            {
                var x = UnityEngine.Vector3.Dot(p, right); var y = UnityEngine.Vector3.Dot(p, up); var z = UnityEngine.Vector3.Dot(p, forward);
                if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y; if (z < minZ) minZ = z; if (z > maxZ) maxZ = z;
            }
            foreach (var mf in holder.GetComponentsInChildren<UnityEngine.MeshFilter>())
                if (mf.sharedMesh) { var m = mf.transform.localToWorldMatrix; foreach (var v in mf.sharedMesh.vertices) Add(m.MultiplyPoint3x4(v)); }
            foreach (var smr in holder.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>())
            {
                var baked = new UnityEngine.Mesh();
                smr.BakeMesh(baked, true);
                var m = smr.transform.localToWorldMatrix;
                foreach (var v in baked.vertices) Add(m.MultiplyPoint3x4(v));
                UnityEngine.Object.DestroyImmediate(baked);
            }
            var center = right * ((minX + maxX) * 0.5f) + up * ((minY + maxY) * 0.5f) + forward * ((minZ + maxZ) * 0.5f);
            var extent = UnityEngine.Mathf.Max(maxX - minX, maxY - minY);
            var cam = pru.camera;
            cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
            cam.orthographic = true;
            cam.orthographicSize = extent * 0.5f / Fill;
            cam.nearClipPlane = 0.01f; cam.farClipPlane = 100f;
            cam.transform.rotation = rotation;
            cam.transform.position = center - forward * 30f;
            var data = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (data) { data.renderPostProcessing = false; data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.None; }
            pru.lights[0].intensity = 1.2f;
            pru.lights[0].transform.rotation = rotation * UnityEngine.Quaternion.Euler(30f, 30f, 0f);
            pru.lights[1].intensity = 0.5f;
            pru.ambientColor = new UnityEngine.Color(0.55f, 0.57f, 0.6f);
            var big = Size * Super;
            UnityEngine.Color32[] Shot(UnityEngine.Color background)
            {
                cam.backgroundColor = background;
                pru.BeginStaticPreview(new UnityEngine.Rect(0, 0, big, big));
                pru.Render(true, false);
                var tex = pru.EndStaticPreview();
                var px = tex.GetPixels32();
                UnityEngine.Object.DestroyImmediate(tex);
                return px;
            }
            var onBlack = Shot(UnityEngine.Color.black);
            var onWhite = Shot(UnityEngine.Color.white);
            var small = new UnityEngine.Color32[Size * Size];
            for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
            {
                int r = 0, g = 0, b = 0, a = 0;
                for (var dy = 0; dy < Super; dy++)
                for (var dx = 0; dx < Super; dx++)
                {
                    var i = (y * Super + dy) * big + x * Super + dx;
                    var k = onBlack[i]; var w = onWhite[i];
                    var alpha = 255 - ((w.r - k.r) + (w.g - k.g) + (w.b - k.b)) / 3;
                    a += alpha < 0 ? 0 : alpha > 255 ? 255 : alpha;
                    r += k.r; g += k.g; b += k.b;
                }
                small[y * Size + x] = a == 0 ? new UnityEngine.Color32(0, 0, 0, 0)
                    : new UnityEngine.Color32((byte)System.Math.Min(255, r * 255 / a), (byte)System.Math.Min(255, g * 255 / a), (byte)System.Math.Min(255, b * 255 / a), (byte)(a / (Super * Super)));
            }
            var result = new UnityEngine.Texture2D(Size, Size, UnityEngine.TextureFormat.RGBA32, false);
            result.SetPixels32(small);
            var png = UnityEngine.ImageConversion.EncodeToPNG(result);
            UnityEngine.Object.DestroyImmediate(result);
            var slug = icon[0].Trim();
            if (trialOut != null)
            {
                System.IO.Directory.CreateDirectory(trialOut);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(trialOut, slug + ".png"), png);
            }
            else
            {
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(project, iconFolder, slug + ".png"), png);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(websiteFolder, slug + ".png"), png);
                var path = iconFolder + "/" + slug + ".png";
                UnityEditor.AssetDatabase.ImportAsset(path);
                var like = UnityEditor.AssetImporter.GetAtPath(likeIcon) as UnityEditor.TextureImporter;
                var importer = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter;
                if (importer)
                {
                    if (like) { var st = new UnityEditor.TextureImporterSettings(); like.ReadTextureSettings(st); importer.SetTextureSettings(st); importer.SetPlatformTextureSettings(like.GetDefaultPlatformTextureSettings()); }
                    importer.textureType = UnityEditor.TextureImporterType.Sprite;
                    importer.spriteImportMode = UnityEditor.SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
            }
            log.Append("ok " + slug + "\n");
        }
        finally { UnityEngine.Object.DestroyImmediate(holder); }
    }
}
finally { pru.Cleanup(); }
return log.ToString();
