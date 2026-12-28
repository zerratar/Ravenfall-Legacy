using UnityEngine;

/// <summary>
///     A place's own sky (tower band 3, the Storm Spire): the world's sunny sky does not belong over a storm, and a place
///     only sets the fog and the light (TowerManager). While the camera is at the place, a dome round the camera hides the
///     world's sky: <see cref="Zenith"/> overhead, fading to <see cref="Horizon"/> (the place's fog colour, so it meets the
///     haze) at the horizon. Cheap: one mesh, no lights, no fog on it. A night place (floor 7, the Starfall Court) can
///     have <see cref="Stars"/> in it (tiny quads in the same mesh) and now and then a shooting star (one more quad).
/// </summary>
public sealed class TowerSky : MonoBehaviour
{
    public Color Zenith = new Color(0.20f, 0.22f, 0.29f);
    public Color Horizon = new Color(0.66f, 0.70f, 0.78f);

    /// <summary>How far round the camera the dome is (inside its far clip).</summary>
    public float DomeRadius = 900f;

    /// <summary>The camera's reach that shows the dome.</summary>
    public float CameraRadius = 260f;

    /// <summary>How starry the sky is: 0 none, 1 about 1400 stars (more near the top, fading out at the horizon).</summary>
    [Range(0f, 2f)] public float Stars;

    /// <summary>Shooting stars a minute (0 none).</summary>
    public float ShootingStars;

    private GameObject dome;
    private static Mesh mesh;

    // the shooting star: a thin streak, bright at its head, the sky's colour at its tail
    private Mesh streak;
    private float nextStreak = -1f, streakStart = -10f;
    private Vector3 streakFrom, streakAlong;
    private const float StreakTime = 0.9f;

    private void LateUpdate()
    {
        var cam = Camera.main;
        var show = cam && (cam.transform.position - transform.position).sqrMagnitude <= CameraRadius * CameraRadius;
        if (!show)
        {
            if (dome && dome.activeSelf) dome.SetActive(false);
            return;
        }
        if (!dome) Make();
        if (!dome.activeSelf) dome.SetActive(true);
        dome.transform.position = cam.transform.position;
        // potato mode draws no further than 100 m: a dome beyond that is cut away, and the world's sky showed in its place
        dome.transform.localScale = Vector3.one * Mathf.Min(DomeRadius, cam.farClipPlane * 0.97f);
        if (ShootingStars > 0f) Streak();
    }

    private void Streak()
    {
        var now = Time.time;
        if (nextStreak < 0f) nextStreak = now + Random.Range(2f, 60f / ShootingStars);
        if (now >= nextStreak)
        {
            nextStreak = now + Random.Range(0.4f, 1.6f) * 60f / ShootingStars;
            streakStart = now;
            // somewhere up the sky, falling slant-wise
            var yaw = Random.Range(0f, Mathf.PI * 2f); var up = Random.Range(0.35f, 0.8f);
            streakFrom = new Vector3(Mathf.Cos(yaw) * Mathf.Sqrt(1f - up * up), up, Mathf.Sin(yaw) * Mathf.Sqrt(1f - up * up));
            var side = Vector3.Cross(Vector3.up, streakFrom).normalized * (Random.value < 0.5f ? -1f : 1f);
            var down = Vector3.Cross(streakFrom, side).normalized;
            if (down.y > 0f) down = -down;
            streakAlong = (side * Random.Range(0.6f, 1f) + down * Random.Range(0.4f, 0.8f)).normalized * Random.Range(0.25f, 0.4f);
        }
        if (!streak) return;
        var t = (now - streakStart) / StreakTime;
        if (t < 0f || t > 1f)
        {
            if (streak.vertexCount > 0) streak.Clear();
            return;
        }
        var head = (streakFrom + streakAlong * t).normalized * 0.99f;
        var tail = (streakFrom + streakAlong * Mathf.Max(0f, t - 0.35f)).normalized * 0.99f;
        var across = Vector3.Cross(head, head - tail).normalized * 0.0016f;
        var bright = Mathf.Sin(t * Mathf.PI);
        var sky = SkyAt(tail.y);
        var vertices = new[] { head + across, head - across, tail };
        var colours = new[] { Out(Color.Lerp(SkyAt(head.y), new Color(1f, 1f, 1f), bright)), Out(Color.Lerp(SkyAt(head.y), new Color(0.85f, 0.92f, 1f), bright)), Out(sky) };
        streak.Clear();
        streak.vertices = vertices; streak.colors = colours; streak.triangles = new[] { 0, 1, 2, 0, 2, 1 };
        streak.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
    }

    private Color SkyAt(float y) => Color.Lerp(Horizon, Zenith, Mathf.Pow(Mathf.Clamp01(y), 0.55f));

    // vertex colours reach the screen as they are, but the fog colour (the horizon) and the picked colours are sRGB:
    // in linear colour space they go in converted, or the sky comes out lighter than picked and the horizon off the fog
    private static Color Out(Color c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;

    /// <summary>The dome in <see cref="Zenith"/> and <see cref="Horizon"/> as they are now (an evening that comes); a starry one is made anew.</summary>
    public void Recolor()
    {
        if (!dome) return;
        if (Stars > 0f)
        {
            Destroy(dome);
            dome = null;
            return;
        }
        var own = dome.GetComponent<MeshFilter>().sharedMesh;
        var vertices = own.vertices;
        var colors = new Color[vertices.Length];
        for (var i = 0; i < vertices.Length; i++) colors[i] = Out(SkyAt(vertices[i].y));
        own.colors = colors;
    }

    private void OnDestroy()
    {
        if (dome) Destroy(dome);
        if (streak) Destroy(streak);
    }

    private void Make()
    {
        if (!mesh) mesh = Dome();
        dome = new GameObject("Tower Sky") { hideFlags = HideFlags.DontSave };
        dome.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = dome.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        // vertex colours carry the gradient. Sprites/Default (always in builds) takes no fog: URP's unlit and particle
        // shaders fog it, and at the dome's distance that is all fog colour, stars and gradient gone. Drawn after the
        // skybox (2501, not before the opaques), or the skybox paints over it wherever nothing stands in front.
        var shader = Shader.Find("Sprites/Default");
        if (!shader) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        var material = new Material(shader) { name = "Tower Sky", renderQueue = 2501 };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Cull")) material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
        renderer.sharedMaterial = material;
        // the colours live in the mesh, shared by every dome: write this place's into a copy
        var own = Instantiate(mesh);
        var colors = new Color[own.vertexCount];
        var vertices = own.vertices;
        for (var i = 0; i < vertices.Length; i++) colors[i] = Out(SkyAt(vertices[i].y));
        if (Stars > 0f) AddStars(own, vertices, colors);
        else own.colors = colors;
        dome.GetComponent<MeshFilter>().sharedMesh = own;
        if (ShootingStars > 0f)
        {
            var s = new GameObject("Shooting Star") { hideFlags = HideFlags.DontSave };
            s.transform.SetParent(dome.transform, false);
            streak = new Mesh { name = "Shooting Star" };
            streak.MarkDynamic();
            s.AddComponent<MeshFilter>().sharedMesh = streak;
            var sr = s.AddComponent<MeshRenderer>();
            sr.sharedMaterial = material;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.receiveShadows = false;
        }
    }

    /// <summary>
    ///     The stars: tiny quads just inside the dome facing its middle, in the dome's own mesh and material (opaque, so a
    ///     star is its colour: brighter ones whiter, the faint ones and those low in the sky closer to the sky's colour).
    /// </summary>
    private void AddStars(Mesh own, Vector3[] domeVertices, Color[] domeColours)
    {
        var count = Mathf.RoundToInt(1400f * Stars);
        var state = Random.state;
        Random.InitState(7177);
        var vertices = new System.Collections.Generic.List<Vector3>(domeVertices);
        var colours = new System.Collections.Generic.List<Color>(domeColours);
        var triangles = new System.Collections.Generic.List<int>(own.triangles);
        for (var i = 0; i < count; i++)
        {
            // more of them overhead than near the horizon
            var y = Mathf.Lerp(0.06f, 1f, Mathf.Sqrt(Random.value));
            var yaw = Random.Range(0f, Mathf.PI * 2f);
            var r = Mathf.Sqrt(1f - y * y);
            var d = new Vector3(Mathf.Cos(yaw) * r, y, Mathf.Sin(yaw) * r);
            var right = Vector3.Cross(Vector3.up, d).normalized;
            var up = Vector3.Cross(d, right);
            var big = Random.value;
            var size = Mathf.Lerp(0.0011f, 0.0032f, big * big * big);
            var c = d * 0.995f;
            var b = vertices.Count;
            vertices.Add(c - right * size - up * size); vertices.Add(c + right * size - up * size);
            vertices.Add(c + right * size + up * size); vertices.Add(c - right * size + up * size);
            var warm = Random.value;
            var star = warm < 0.12f ? new Color(1f, 0.88f, 0.72f) : warm < 0.45f ? new Color(0.78f, 0.86f, 1f) : Color.white;
            var shine = Mathf.Lerp(0.35f, 1f, big) * Mathf.Clamp01((y - 0.06f) / 0.25f);
            var col = Color.Lerp(SkyAt(y), star, shine);
            for (var k = 0; k < 4; k++) colours.Add(Out(col));
            // both faces: the dome's own winding faces in, and a star should never vanish for being wound the wrong way
            triangles.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3, b, b + 2, b + 1, b, b + 3, b + 2 });
        }
        Random.state = state;
        own.SetVertices(vertices);
        own.SetColors(colours);
        own.SetTriangles(triangles, 0);
        own.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
    }

    /// <summary>A unit sphere seen from inside, finer near the horizon where the colour changes most.</summary>
    private static Mesh Dome()
    {
        const int Rings = 24, Segments = 48;
        var vertices = new Vector3[(Rings + 1) * (Segments + 1)];
        for (var r = 0; r <= Rings; r++)
        {
            // from the bottom (-90) to the top (+90)
            var lat = Mathf.Lerp(-90f, 90f, r / (float)Rings) * Mathf.Deg2Rad;
            for (var s = 0; s <= Segments; s++)
            {
                var lon = s / (float)Segments * Mathf.PI * 2f;
                vertices[r * (Segments + 1) + s] = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
            }
        }
        var triangles = new int[Rings * Segments * 6];
        var t = 0;
        for (var r = 0; r < Rings; r++)
            for (var s = 0; s < Segments; s++)
            {
                var a = r * (Segments + 1) + s;
                var b = a + Segments + 1;
                // wound to face inward
                triangles[t++] = a; triangles[t++] = a + 1; triangles[t++] = b;
                triangles[t++] = b; triangles[t++] = a + 1; triangles[t++] = b + 1;
            }
        var m = new Mesh { name = "Tower Sky Dome", vertices = vertices, triangles = triangles };
        m.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
        return m;
    }
}
