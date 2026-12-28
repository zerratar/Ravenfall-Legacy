// Renders a tower floor scene from a few cameras in edit mode (opened additively, closed after), with the floor's
// fog and light for the shots; MainWorld's settings are put back. Scene path from %TEMP%/tower-capture.txt.
var tmp = System.IO.Path.GetTempPath();
var log = new System.Text.StringBuilder();
var path = System.IO.File.ReadAllText(System.IO.Path.Combine(tmp, "tower-capture.txt")).Trim();
var main = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var fog = UnityEngine.RenderSettings.fog; var fogColor = UnityEngine.RenderSettings.fogColor; var fogDensity = UnityEngine.RenderSettings.fogDensity; var fogMode = UnityEngine.RenderSettings.fogMode;
var amb = UnityEngine.RenderSettings.ambientMode; var sky = UnityEngine.RenderSettings.ambientSkyColor; var eq = UnityEngine.RenderSettings.ambientEquatorColor; var gr = UnityEngine.RenderSettings.ambientGroundColor;
var noSea = Ocean.NoSeaAt;
var sun = UnityEngine.RenderSettings.sun;
var sunRot = sun ? sun.transform.rotation : UnityEngine.Quaternion.identity; var sunColor = sun ? sun.color : UnityEngine.Color.white; var sunInt = sun ? sun.intensity : 1f;
try
{
    var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Additive);
    var floor = scene.GetRootGameObjects().Select(g => g.GetComponent<TowerPlace>()).FirstOrDefault(f => f);
    var o = floor.transform.position;
    UnityEngine.RenderSettings.fog = true; UnityEngine.RenderSettings.fogMode = UnityEngine.FogMode.ExponentialSquared;
    UnityEngine.RenderSettings.fogColor = floor.FogColor; UnityEngine.RenderSettings.fogDensity = floor.FogDensity;
    UnityEngine.RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
    UnityEngine.RenderSettings.ambientSkyColor = floor.SkyAmbient; UnityEngine.RenderSettings.ambientEquatorColor = floor.EquatorAmbient; UnityEngine.RenderSettings.ambientGroundColor = floor.GroundAmbient;
    if (sun) { sun.transform.rotation = UnityEngine.Quaternion.Euler(floor.SunAngles); sun.color = floor.SunColor; sun.intensity = floor.SunIntensity; }

    var camGo = new UnityEngine.GameObject("capture cam");
    var cam = camGo.AddComponent<UnityEngine.Camera>();
    cam.fieldOfView = 50f; cam.nearClipPlane = 0.3f; cam.farClipPlane = 1500f;
    var rt = new UnityEngine.RenderTexture(1600, 900, 24);
    cam.targetTexture = rt;
    var shotText = System.IO.File.ReadAllLines(System.IO.Path.Combine(tmp, "tower-shots.txt"));
    var shots = shotText.Where(l => l.Trim().Length > 0).Select(l => { var p = l.Split(' '); System.Func<int, float> f = i => float.Parse(p[i], System.Globalization.CultureInfo.InvariantCulture); return (name: p[0], pos: new UnityEngine.Vector3(f(1), f(2), f(3)), look: new UnityEngine.Vector3(f(4), f(5), f(6))); }).ToArray();

    // monsters on their spots, for the scale (any file at %TEMP%/tower-capture-fill.txt; the scene is closed unsaved)
    if (System.IO.File.Exists(System.IO.Path.Combine(tmp, "tower-capture-fill.txt")) && floor is TowerFloor filled && filled.Templates && filled.Spawns)
        for (var i = 0; i < filled.Spawns.childCount * 2 && filled.Templates.childCount > 0; i++)
        {
            var spot = filled.Spawns.GetChild(i / 2);
            var m = UnityEngine.Object.Instantiate(filled.Templates.GetChild(i / 2 % filled.Templates.childCount).gameObject, filled.transform);
            m.transform.position = spot.position + spot.right * (i % 2 * 2.4f - 1.2f); m.transform.rotation = UnityEngine.Quaternion.Euler(0f, i * 77f, 0f);
            var an = m.GetComponentInChildren<UnityEngine.Animator>(); if (an && an.runtimeAnimatorController) foreach (var clip in an.runtimeAnimatorController.animationClips) if (clip.name.Contains("Idle")) { clip.SampleAnimation(an.gameObject, clip.length * 0.3f); break; }
        }
    // a place under the sea: its whale and fish where they start (and the whale's shadow)
    // and the world's ocean goes, as it does in the game at a tower place (Ocean.NoSeaAt)
    Ocean.NoSeaAt = _ => true;
    foreach (var sea in floor.GetComponentsInChildren<TowerSea>()) sea.Pose(0f);
    // a place with a sky of its own: its colour behind it (the dome is only there in play), and floor 9's evening (any file
    // at %TEMP%/tower-capture-evening.txt)
    var dome = floor.GetComponent<TowerSky>(); if (dome) { cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = UnityEngine.Color.Lerp(dome.Horizon, dome.Zenith, 0.6f); }
    var noon = floor.GetComponent<TowerNoon>(); var dusk = noon && System.IO.File.Exists(System.IO.Path.Combine(tmp, "tower-capture-evening.txt")); UnityEngine.Shader.SetGlobalFloat("_NoonEvening", dusk ? 1f : 0f);
    if (dusk)
    {
        cam.backgroundColor = UnityEngine.Color.Lerp(noon.EveningHorizon, noon.EveningZenith, 0.6f); UnityEngine.RenderSettings.fogColor = noon.EveningHorizon; UnityEngine.RenderSettings.ambientSkyColor = noon.EveningSky; UnityEngine.RenderSettings.ambientEquatorColor = noon.EveningEquator; UnityEngine.RenderSettings.ambientGroundColor = noon.EveningGround;
        if (sun) { sun.transform.rotation = UnityEngine.Quaternion.Euler(noon.EveningSunAngles); sun.color = noon.EveningSun; sun.intensity = noon.EveningSunIntensity; }
        if (noon.Sun) noon.Sun.gameObject.SetActive(false); foreach (var c in noon.Chains) c.gameObject.SetActive(false); foreach (var l in noon.Lamps) l.intensity *= 1.6f;
    }
    else if (noon) foreach (var l in noon.Lamps) l.intensity *= noon.LampsAtNoon;
    // the real sky behind it, as the game makes it (TowerSky.Make): it goes with the camera
    UnityEngine.GameObject skyDome = null;
    if (dome)
    {
        if (dusk) { dome.Zenith = noon.EveningZenith; dome.Horizon = noon.EveningHorizon; }
        dome.ShootingStars = 0f;
        var own = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        typeof(TowerSky).GetMethod("Make", own).Invoke(dome, null); skyDome = (UnityEngine.GameObject)typeof(TowerSky).GetField("dome", own).GetValue(dome);
        skyDome.transform.localScale = UnityEngine.Vector3.one * UnityEngine.Mathf.Min(dome.DomeRadius, cam.farClipPlane * 0.97f);
    }
    foreach (var s in shots)
    {
        cam.transform.position = o + s.pos;
        cam.transform.LookAt(o + s.look);
        if (skyDome) skyDome.transform.position = cam.transform.position;
        cam.Render();
        UnityEngine.RenderTexture.active = rt;
        var tex = new UnityEngine.Texture2D(1600, 900, UnityEngine.TextureFormat.RGB24, false);
        tex.ReadPixels(new UnityEngine.Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(tmp, "tower-shot-" + s.name + ".png"), UnityEngine.ImageConversion.EncodeToPNG(tex));
        UnityEngine.Object.DestroyImmediate(tex);
        log.AppendLine("shot " + s.name);
    }
    if (skyDome) UnityEngine.Object.DestroyImmediate(skyDome);
    UnityEngine.RenderTexture.active = null;
    cam.targetTexture = null;
    UnityEngine.Object.DestroyImmediate(rt);
    UnityEngine.Object.DestroyImmediate(camGo);
    UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
}
catch (System.Exception e) { log.AppendLine("ERROR " + e); }
Ocean.NoSeaAt = noSea; UnityEngine.Shader.SetGlobalFloat("_NoonEvening", 0f);
UnityEngine.RenderSettings.fog = fog; UnityEngine.RenderSettings.fogColor = fogColor; UnityEngine.RenderSettings.fogDensity = fogDensity; UnityEngine.RenderSettings.fogMode = fogMode;
UnityEngine.RenderSettings.ambientMode = amb; UnityEngine.RenderSettings.ambientSkyColor = sky; UnityEngine.RenderSettings.ambientEquatorColor = eq; UnityEngine.RenderSettings.ambientGroundColor = gr;
if (sun) { sun.transform.rotation = sunRot; sun.color = sunColor; sun.intensity = sunInt; }
UnityEngine.SceneManagement.SceneManager.SetActiveScene(main);
System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "tower-capture-log.txt"), log.ToString());
return null;
