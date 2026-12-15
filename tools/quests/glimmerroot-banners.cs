// Run with: unity command eval_file --file tools/quests/glimmerroot-banners.cs, in play mode with someone in Glimmerroot
// (!tower town glimmerroot).
//
// The website's wide quest pictures of Glimmerroot's three quest chains, taken in the town itself: Lirael at her gate,
// Tobias by his star jars and Wren with her basket. Players, marks and speech are hidden for the shot. Drawn at 3200 x
// 1200 into Temp/ImageGen/questui as chain-<key>-wide.png; the website has them at 1600 x 600 (imgs/quests/*.jpg).
var town = TowerTown.Loaded;
if (!town || town.Key != "glimmerroot") return "nobody is in Glimmerroot";
UnityEngine.Vector3 V(float x, float y, float z) => town.transform.TransformPoint(new UnityEngine.Vector3(x, y, z));
var shots = new (string Name, UnityEngine.Vector3 From, UnityEngine.Vector3 To, float Fov)[]
{
    ("chain-silvergate-wide", V(0.6f, 5.6f, 21.6f), V(1.3f, 5.95f, 29f), 33f),
    ("chain-wishes-wide", V(-18.4f, 5.9f, 16.6f), V(-17.3f, 5.95f, 23.5f), 34f),
    ("chain-starling-wide", V(-9.6f, 1.6f, -11.2f), V(-12.3f, 1.2f, -5.2f), 30f),
};
var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
void Hide(UnityEngine.GameObject go, bool all) { foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>()) if (r.enabled && (all || r is UnityEngine.SpriteRenderer || r.GetComponent<TMPro.TMP_Text>())) { r.enabled = false; hidden.Add(r); } }
foreach (var p in GameManager.Instance.Players.GetAllPlayers()) if (p) Hide(p.gameObject, true);
foreach (var n in town.People) Hide(n.gameObject, false);
// the name tags are world canvases of their own, not under their players
var tags = new System.Collections.Generic.List<UnityEngine.Canvas>();
foreach (var c in UnityEngine.Object.FindObjectsByType<UnityEngine.Canvas>(UnityEngine.FindObjectsInactive.Exclude)) if (c.enabled && c.renderMode == UnityEngine.RenderMode.WorldSpace) { c.enabled = false; tags.Add(c); }
foreach (var t in UnityEngine.Object.FindObjectsByType<TMPro.TextMeshPro>(UnityEngine.FindObjectsInactive.Exclude)) Hide(t.gameObject, false);
// Wren looks past the camera rather than out of the picture
var wren = town.Person("wren").transform; var stood = wren.rotation;
wren.rotation = UnityEngine.Quaternion.Euler(0f, 145f, 0f);
var main = UnityEngine.Camera.main;
var go = new UnityEngine.GameObject("Banner Camera"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.CopyFrom(main); cam.farClipPlane = 2500f;
var from = main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); var data = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
if (from) { data.renderPostProcessing = from.renderPostProcessing; data.antialiasing = from.antialiasing; }
var rt = new UnityEngine.RenderTexture(3200, 1200, 24); cam.targetTexture = rt; cam.aspect = 3200f / 1200f;
var tex = new UnityEngine.Texture2D(3200, 1200, UnityEngine.TextureFormat.RGB24, false);
System.IO.Directory.CreateDirectory("Temp/ImageGen/questui");
foreach (var s in shots)
{
    cam.fieldOfView = s.Fov; cam.transform.position = s.From; cam.transform.LookAt(s.To);
    cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 3200, 1200), 0, 0); UnityEngine.RenderTexture.active = null;
    System.IO.File.WriteAllBytes("Temp/ImageGen/questui/" + s.Name + ".png", tex.EncodeToPNG());
}
wren.rotation = stood;
foreach (var r in hidden) if (r) r.enabled = true;
foreach (var c in tags) if (c) c.enabled = true;
cam.targetTexture = null; rt.Release(); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(tex); UnityEngine.Object.Destroy(go);
return "taken " + shots.Length;
