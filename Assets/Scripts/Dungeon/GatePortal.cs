using RavenNest.Combat;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
///     A gate's portal out in the world (docs/tower-worlds-proposal.md section 16, step 5): a rift standing on an island
///     while the gate is open, in its floor's color (red for a red gate), its size by rank, with a thin beam of light
///     to its floor's section of the world tower. A gate nobody goes into breaks out of it: the portal turns red and
///     the break's guardian and horde come out in front of it (RaidManager.SpawnBreak). A raid's break that came from
///     no gate opens one of its own the same way. Everything is made here in code (the repository keeps no prefabs).
///     The rift, the ring on the ground and the beam are drawn by Ravenfall/GatePortal (Assets/World/Gates, its material
///     in Resources): a torn, flickering edge, energy swirling into a dark heart, the world behind bent toward it. Without
///     that material the older look of textured squares stands in. Potato mode keeps the rift, its shards and the beam,
///     without the bent world, the motes, sparks, lightning or the light.
/// </summary>
public sealed class GatePortal : MonoBehaviour
{
    /// <summary>The portal of the gate that is open now, if any.</summary>
    public static GatePortal Gate { get; private set; }

    /// <summary>The portal a break came out of, while the break stands.</summary>
    public static GatePortal Break { get; private set; }

    public IslandController Island { get; private set; }
    public Chunk Chunk { get; private set; }

    /// <summary>The ground under the rift.</summary>
    public Vector3 Spot { get; private set; }

    /// <summary>Where what comes out of the rift stands: a point on the navmesh in front of it.</summary>
    public Vector3 Front { get; private set; }

    public GateDefinition Definition { get; private set; }

    // how big the rift is by rank (its radius, metres): E 2.1 to S 3.6
    private static float RadiusOf(GateRank rank) => 2.1f + 0.3f * Mathf.Clamp((int)rank, 0, 5);

    private const float OpenSeconds = 1.6f;
    private const float CloseSeconds = 1.3f;
    private const float BreakSeconds = 2.4f;

    private float radius;
    private Color color;
    private Color shown;
    private float born;
    private float closing = -1f;
    private float broke = -1f;
    private float flash;
    private bool potato;

    private Transform rift;
    private Transform swirl;
    private Transform swirlBack;
    private Transform shardRing;
    private Transform[] shards;
    private Vector3[] shardHome;
    private Material swirlMaterial, swirlBackMaterial, rimMaterial, groundMaterial, beamMaterial;
    // drawn by the portal shader (shaded), else by the textured squares
    private bool shaded;
    private Material riftMaterial, shardMaterial;
    private ParticleSystem sparks;
    private LineRenderer[] arcs;
    private float[] arcUntil;
    private float nextArc;
    private float seed;
    private LineRenderer beam;
    private ParticleSystem motes;
    private Light glow;
    private Vector3 beamEnd;
    private float nextMote;

    // ---- Opening and closing ----------------------------------------------------------------------------------

    /// <summary>
    ///     A gate opened: its portal stands on an island a raid could be on (RaidManager.BreakChunk), where a break
    ///     would come out. Null when no island can have one.
    /// </summary>
    public static GatePortal OpenForGate(GateDefinition gate)
    {
        CloseGate();
        var game = GameManager.Instance;
        var chunk = game && game.Raid ? game.Raid.BreakChunk() : null;
        if (chunk == null || gate == null) return null;
        Gate = Open(gate, chunk, SpotFor(chunk, gate.Rank));
        return Gate;
    }

    // what stands in the way of a rift: buildings, rocks, trees, props, fields (not players, monsters or the ground's
    // own walkable layers)
    private static readonly int Blocking = LayerMask.GetMask("Default", "Mining", "Tree", "Not Walkable", "Building", "Farming", "Environment", "Torch");

    /// <summary>
    ///     Where a rift can stand in a place: on the navmesh, reachable from the island's spawn, with room round it and
    ///     nothing (a column, a house, a tree) where the rift and its shards would be. The best found when none is clear.
    /// </summary>
    public static Vector3 SpotFor(Chunk chunk, GateRank rank)
    {
        var r = RadiusOf(rank);
        var centre = chunk.CenterPointWorld;
        var mask = NavMeshHelper.AreaMaskAt(centre);
        var island = chunk.Island;
        var hasStart = NavMesh.SamplePosition(island ? island.SpawnPosition : centre, out var start, 10f, mask);
        var path = new NavMeshPath();
        var best = RaidManager.BossSpot(chunk);
        var bestScore = float.MinValue;
        var hits = new Collider[16];
        for (var i = 0; i < 40; i++)
        {
            var offset = i == 0 ? Vector2.zero : Random.insideUnitCircle * (10f + i * 0.6f);
            if (!NavMesh.SamplePosition(centre + new Vector3(offset.x, 0f, offset.y), out var hit, 6f, mask)) continue;
            if (hasStart && (!NavMesh.CalculatePath(start.position, hit.position, mask, path) || path.status != NavMeshPathStatus.PathComplete)) continue;
            var room = NavMesh.FindClosestEdge(hit.position, out var edge, mask) ? edge.distance : 0f;
            var toward = island ? island.SpawnPosition - hit.position : Vector3.forward;
            toward.y = 0f;
            if (toward.sqrMagnitude < 1f) toward = Vector3.forward;
            var rotation = Quaternion.LookRotation(toward.normalized, Vector3.up);
            // the rift's box: from knee height to over its top, as wide as its shards, a step deep each way
            var count = Physics.OverlapBoxNonAlloc(hit.position + Vector3.up * (r + 0.6f), new Vector3(r * 1.35f, r, 1.2f), hits, rotation, Blocking, QueryTriggerInteraction.Ignore);
            var score = Mathf.Min(room, r + 2f) - count * 4f;
            if (count == 0 && room >= r + 1f) return hit.position;
            if (score > bestScore)
            {
                bestScore = score;
                best = hit.position;
            }
        }
        return best;
    }

    /// <summary>A break with no gate's portal to come out of (a raid's own): it opens one where it stands.</summary>
    public static GatePortal OpenForBreak(GateDefinition gate, Chunk chunk, Vector3 spot)
    {
        if (gate == null || chunk == null) return null;
        var portal = Open(gate, chunk, spot);
        portal.Broken();
        return portal;
    }

    /// <summary>The open gate's portal, taken from it: a gate nobody went into hands it to its break.</summary>
    public static GatePortal TakeGate()
    {
        var portal = Gate;
        Gate = null;
        return portal;
    }

    /// <summary>The gate is over (cleared, failed or gone): its portal closes.</summary>
    public static void CloseGate()
    {
        if (Gate) Gate.Close();
        Gate = null;
    }

    /// <summary>Players went into the gate: the rift flares as they go.</summary>
    public void Entered()
    {
        flash = 1f;
    }

    /// <summary>The gate breaks: the rift turns red and stands as the break's, until the break is over.</summary>
    public void Broken()
    {
        if (broke >= 0f) return;
        broke = Time.time;
        flash = 1.4f;
        if (Gate == this) Gate = null;
        if (Break && Break != this) Break.Close();
        Break = this;
    }

    public void Close()
    {
        if (closing >= 0f) return;
        closing = Time.time;
        if (Gate == this) Gate = null;
        if (Break == this) Break = null;
    }

    private static GatePortal Open(GateDefinition gate, Chunk chunk, Vector3 spot)
    {
        var go = new GameObject("Gate Portal (" + gate.RankName + ", floor " + gate.Floor + ")");
        var portal = go.AddComponent<GatePortal>();
        portal.Build(gate, chunk, spot);
        return portal;
    }

    // ---- Building it ------------------------------------------------------------------------------------------

    private void Build(GateDefinition gate, Chunk chunk, Vector3 spot)
    {
        Definition = gate;
        Chunk = chunk;
        Island = chunk.Island;
        Spot = spot;
        radius = RadiusOf(gate.Rank);
        color = gate.Red ? new Color(1f, 0.22f, 0.16f) : WorldTower.FloorGlow(gate.Floor);
        shown = color;
        born = Time.time;
        potato = GameManager.Instance && GameManager.Instance.PotatoMode;

        // it faces the island's heart (where the players gather), and what comes out stands in front of it
        var toward = Island ? Island.SpawnPosition - spot : Vector3.forward;
        toward.y = 0f;
        if (toward.sqrMagnitude < 1f) toward = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
        toward.Normalize();
        transform.SetPositionAndRotation(spot, Quaternion.LookRotation(toward, Vector3.up));
        var mask = NavMeshHelper.AreaMaskAt(spot);
        var front = spot + toward * (radius + 3f);
        Front = NavMesh.SamplePosition(front, out var hit, 4f, mask) ? hit.position : spot;

        rift = new GameObject("Rift").transform;
        rift.SetParent(transform, false);
        rift.localPosition = Vector3.up * (radius + 0.5f);
        rift.localScale = Vector3.zero;
        seed = Random.Range(0f, 100f);

        var template = Resources.Load<Material>("GatePortal");
        shaded = template && template.shader && template.shader.isSupported;
        if (shaded)
        {
            // the rift on one square (its edge at two thirds of the way out, the glow and the bent world beyond it)
            riftMaterial = Shaded(template, 0f);
            Quad("Rift", rift, radius * 1.5f, riftMaterial, 0f);
            groundMaterial = Shaded(template, 2f);
            var ring = Quad("Ground ring", transform, radius * 1.55f, groundMaterial, 0f);
            ring.localPosition = Vector3.up * 0.06f;
            ring.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        else
        {
            // the rift: a dark heart, two swirls turning against each other, a bright rim
            Quad("Heart", rift, radius * 0.92f, Alpha(Textures.Heart, new Color(0.03f, 0.01f, 0.06f, 0.92f)), 0f);
            swirlBackMaterial = Additive(Textures.Swirl, color * 0.6f);
            swirlBack = Quad("Swirl (back)", rift, radius, swirlBackMaterial, -0.02f);
            swirlBack.localScale = new Vector3(-radius * 2f, radius * 2f, 1f);
            swirlMaterial = Additive(Textures.Swirl, color);
            swirl = Quad("Swirl", rift, radius, swirlMaterial, -0.04f);
            rimMaterial = Additive(Textures.Rim, color);
            Quad("Rim", rift, radius * 1.12f, rimMaterial, -0.06f);

            // a soft glow on the ground under it
            groundMaterial = Additive(Textures.Rim, color * 0.5f);
            var ground = Quad("Ground glow", transform, radius * 1.3f, groundMaterial, 0f);
            ground.localPosition = Vector3.up * 0.08f;
            ground.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        // dark shards of the floor's stone floating round the rim, faintly lit from inside by the rift's color
        shardRing = new GameObject("Shards").transform;
        shardRing.SetParent(rift, false);
        var stone = shardMaterial = new Material(Stone()) { name = "Gate Portal Shard", hideFlags = HideFlags.DontSave };
        stone.EnableKeyword("_EMISSION");
        if (stone.HasProperty("_EmissionColor")) stone.SetColor("_EmissionColor", color * 0.25f);
        var count = 7 + (int)gate.Rank;
        shards = new Transform[count];
        shardHome = new Vector3[count];
        for (var i = 0; i < count; i++)
        {
            var a = (i + Random.Range(-0.25f, 0.25f)) / count * Mathf.PI * 2f;
            var r = radius * Random.Range(1.16f, 1.32f);
            var shard = new GameObject("Shard " + i).transform;
            shard.SetParent(shardRing, false);
            shard.localPosition = shardHome[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Random.Range(-0.35f, 0.35f));
            shard.localRotation = Quaternion.Euler(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f));
            shard.localScale = Vector3.one * radius * Random.Range(0.16f, 0.27f);
            shard.gameObject.AddComponent<MeshFilter>().sharedMesh = Shapes.Shard(i);
            var mr = shard.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = stone;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shards[i] = shard;
        }

        if (!potato)
        {
            motes = Motes();
            sparks = Sparks();
            Arcs();
            var light = new GameObject("Light");
            light.transform.SetParent(rift, false);
            light.transform.localPosition = Vector3.back * 1.2f;
            glow = light.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = color;
            glow.range = radius * 5f;
            glow.intensity = 0f;
            glow.shadows = LightShadows.None;
        }

        Beam(gate.Floor);
    }

    // the thin beam to the floor's section of the world tower
    private void Beam(int floor)
    {
        var tower = WorldTower.Instance;
        if (!tower) return;
        var from = rift.position + Vector3.up * radius * 1.1f;
        beamEnd = tower.FloorPoint(floor, from);
        var go = new GameObject("Beam");
        go.transform.SetParent(transform, false);
        beam = go.AddComponent<LineRenderer>();
        beam.useWorldSpace = true;
        // it arcs up into the sky and comes down on the floor's section: seen against the sky from the islands,
        // where a straight beam lay low over the sea and was lost in it
        var length = Vector3.Distance(from, beamEnd);
        var rise = Mathf.Clamp(length * 0.16f, 40f, 220f);
        const int points = 32;
        beam.positionCount = points;
        for (var i = 0; i < points; i++)
        {
            var t = i / (float)(points - 1);
            beam.SetPosition(i, Vector3.Lerp(from, beamEnd, t) + Vector3.up * (rise * 4f * t * (1f - t)));
        }
        beam.alignment = LineAlignment.View;
        beam.textureMode = LineTextureMode.Tile;
        beam.widthCurve = new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.05f, 1.4f), new Keyframe(0.5f, 5f), new Keyframe(1f, 7f));
        beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        beam.receiveShadows = false;
        if (shaded)
        {
            // the shader's beam: along it in metres (uv.x 0 to 1 over the arc's length)
            var arcLength = 0f;
            for (var i = 1; i < points; i++) arcLength += Vector3.Distance(beam.GetPosition(i - 1), beam.GetPosition(i));
            beam.textureMode = LineTextureMode.Stretch;
            beamMaterial = Shaded(Resources.Load<Material>("GatePortal"), 1f);
            beamMaterial.SetFloat("_Length", arcLength);
            beam.sharedMaterial = beamMaterial;
            return;
        }
        beamMaterial = Additive(Textures.Beam, color * 0f);
        // one band of light every 60 m along it
        if (beamMaterial.HasProperty("_BaseMap")) beamMaterial.SetTextureScale("_BaseMap", new Vector2(1f / 60f, 1f));
        beamMaterial.mainTextureScale = new Vector2(1f / 60f, 1f);
        beam.sharedMaterial = beamMaterial;
    }

    private ParticleSystem Motes()
    {
        var go = new GameObject("Motes");
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 30f;
        main.maxParticles = 600;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.enabled = false;
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = Additive(Textures.Dot, Color.white);
        // streaks drawn in along their way
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.12f;
        renderer.lengthScale = 1.5f;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        ps.Play();
        return ps;
    }

    private bool burstOpen, burstBroken;

    // sparks thrown off the rim, falling
    private ParticleSystem Sparks()
    {
        var go = new GameObject("Sparks");
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 30f;
        main.maxParticles = 400;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0.9f;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.enabled = false;
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = Additive(Textures.Dot, Color.white);
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.06f;
        renderer.lengthScale = 1f;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        ps.Play();
        return ps;
    }

    private void Burst(int count)
    {
        var hot = Color.Lerp(shown, Color.white, 0.5f);
        for (var i = 0; i < count; i++)
        {
            var a = Random.Range(0f, Mathf.PI * 2f);
            var dir = rift.right * Mathf.Cos(a) + rift.up * Mathf.Sin(a);
            var p = new ParticleSystem.EmitParams
            {
                position = rift.position + dir * radius,
                velocity = dir * Random.Range(3f, 9f) + rift.forward * Random.Range(-2f, 2f) + Vector3.up * Random.Range(0f, 3f),
                startLifetime = Random.Range(0.6f, 1.4f),
                startSize = Random.Range(0.06f, 0.14f),
                startColor = hot,
            };
            sparks.Emit(p, 1);
        }
    }

    // ---- Lightning at the rim -----------------------------------------------------------------------------------

    private void Arcs()
    {
        arcs = new LineRenderer[3];
        arcUntil = new float[3];
        var material = Additive(Textures.Dot, Color.white);
        for (var i = 0; i < arcs.Length; i++)
        {
            var go = new GameObject("Arc " + i);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 9;
            line.alignment = LineAlignment.View;
            line.widthMultiplier = 0.14f;
            line.sharedMaterial = material;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            arcs[i] = line;
        }
        nextArc = Time.time + 1f;
    }

    // now and then a crackle of lightning jumps along the rim or out to a shard; a broken rift crackles more
    private void Lightning(float now, float close)
    {
        if (closing < 0f && now >= nextArc && now - born > OpenSeconds)
        {
            nextArc = now + Random.Range(0.25f, broke >= 0f ? 0.8f : 1.8f);
            for (var i = 0; i < arcs.Length; i++)
            {
                if (arcUntil[i] > now) continue;
                Strike(arcs[i]);
                arcUntil[i] = now + Random.Range(0.08f, 0.22f);
                break;
            }
        }
        for (var i = 0; i < arcs.Length; i++)
        {
            var on = arcUntil[i] > now;
            arcs[i].enabled = on;
            if (!on) continue;
            var c = Color.Lerp(shown, Color.white, 0.6f) * close;
            arcs[i].startColor = arcs[i].endColor = c;
        }
    }

    private void Strike(LineRenderer line)
    {
        var scale = rift.localScale.x;
        var a = Random.Range(0f, Mathf.PI * 2f);
        Vector3 Rim(float angle, float reach) => rift.position + (rift.right * Mathf.Cos(angle) + rift.up * Mathf.Sin(angle)) * radius * reach * scale;
        var from = Rim(a, 1f);
        // along the rim, or out to one of the shards
        var to = Random.value < 0.5f || shards == null || shards.Length == 0
            ? Rim(a + Random.Range(0.4f, 1.1f) * (Random.value < 0.5f ? -1f : 1f), Random.Range(0.95f, 1.15f))
            : shards[Random.Range(0, shards.Length)].position;
        var n = line.positionCount;
        for (var i = 0; i < n; i++)
        {
            var t = i / (float)(n - 1);
            var jitter = (i == 0 || i == n - 1) ? Vector3.zero : Random.insideUnitSphere * radius * 0.12f * scale;
            line.SetPosition(i, Vector3.Lerp(from, to, t) + jitter);
        }
    }

    // ---- Every frame --------------------------------------------------------------------------------------------

    private void Update()
    {
        var now = Time.time;
        var dt = Time.deltaTime;
        var open = Smooth((now - born) / OpenSeconds);
        var close = closing >= 0f ? 1f - Smooth((now - closing) / CloseSeconds) : 1f;
        if (closing >= 0f && now - closing > CloseSeconds)
        {
            Destroy(gameObject);
            return;
        }

        // broken: the color runs to red, with a flare
        var target = broke >= 0f ? Color.Lerp(color, new Color(1f, 0.16f, 0.1f), Smooth((now - broke) / BreakSeconds)) : color;
        shown = Color.Lerp(shown, target, 1f - Mathf.Exp(-dt * 3f));
        flash = Mathf.MoveTowards(flash, 0f, dt * 0.8f);

        // it tears open with a little overshoot, and folds shut
        var grow = open < 1f ? open + Mathf.Sin(open * Mathf.PI) * 0.12f : 1f;
        var scale = grow * close * (1f + flash * 0.08f);
        rift.localScale = Vector3.one * scale;

        var breathe = 0.85f + 0.15f * Mathf.Sin(now * 2.1f);
        var bright = (breathe + flash) * close;
        if (shaded)
        {
            var broken = broke >= 0f ? 1f : 0f;
            Shade(riftMaterial, shown, breathe + flash * 1.5f, close, broken);
            Shade(groundMaterial, shown, (0.8f + flash) * open, close, broken);
            if (beamMaterial)
            {
                var beamUp = Smooth((now - born - OpenSeconds * 0.6f) / 1.5f) * close;
                Shade(beamMaterial, shown, 1.1f * (0.9f + flash), beamUp, broken);
            }
            shardRing.Rotate(0f, 0f, 9f * dt, Space.Self);
            for (var i = 0; i < shards.Length; i++)
            {
                shards[i].localPosition = shardHome[i] + new Vector3(0f, 0f, Mathf.Sin(now * 0.9f + i * 1.7f) * 0.25f);
                shards[i].Rotate(13f * dt, 21f * dt, 0f, Space.Self);
            }
            if (shardMaterial && shardMaterial.HasProperty("_EmissionColor")) shardMaterial.SetColor("_EmissionColor", shown * (0.2f + flash * 0.6f) * close);
        }
        else if (!potato || closing >= 0f || open < 1f)
        {
            swirl.Rotate(0f, 0f, -55f * dt, Space.Self);
            swirlBack.Rotate(0f, 0f, 32f * dt, Space.Self);
            shardRing.Rotate(0f, 0f, 9f * dt, Space.Self);
            for (var i = 0; i < shards.Length; i++)
            {
                shards[i].localPosition = shardHome[i] + new Vector3(0f, 0f, Mathf.Sin(now * 0.9f + i * 1.7f) * 0.25f);
                shards[i].Rotate(13f * dt, 21f * dt, 0f, Space.Self);
            }
        }
        if (!shaded)
        {
            Tint(swirlMaterial, shown * bright);
            Tint(swirlBackMaterial, shown * 0.6f * bright);
            Tint(rimMaterial, shown * (1.1f + flash) * close);
            Tint(groundMaterial, shown * 0.28f * open * close);
        }

        // sparks thrown out as it tears open and as it breaks
        if (sparks)
        {
            if (!burstOpen && now - born > OpenSeconds * 0.35f) { burstOpen = true; Burst(60); }
            if (broke >= 0f && !burstBroken) { burstBroken = true; Burst(110); }
        }
        if (arcs != null) Lightning(now, close);

        if (glow)
        {
            glow.color = shown;
            // the lightning lights the ground for a moment
            var arcLight = 0f;
            if (arcUntil != null) foreach (var until in arcUntil) if (until > now) arcLight = 1f;
            glow.intensity = 6f * open * close * (breathe + flash * 2f + arcLight * 0.8f);
        }

        if (motes && closing < 0f && now >= nextMote)
        {
            nextMote = now + 0.05f;
            Mote(shown);
        }

        if (beam && !shaded)
        {
            // the beam comes after the rift is open, and goes first
            var beamUp = Smooth((now - born - OpenSeconds * 0.6f) / 1.5f) * close;
            Tint(beamMaterial, shown * 1.3f * beamUp * (0.9f + flash));
            if (!potato)
            {
                var offset = new Vector2(-now * 0.35f, 0f);
                if (beamMaterial.HasProperty("_BaseMap")) beamMaterial.SetTextureOffset("_BaseMap", offset);
                beamMaterial.mainTextureOffset = offset;
            }
        }
    }

    // a mote drawn in from round the rim, spiralling to the heart
    private void Mote(Color c)
    {
        var a = Random.Range(0f, Mathf.PI * 2f);
        var r = radius * Random.Range(1.2f, 1.7f) * rift.localScale.x;
        var local = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Random.Range(-0.4f, 0.4f));
        var at = rift.TransformPoint(local / Mathf.Max(0.01f, rift.localScale.x));
        var inward = (rift.position - at).normalized;
        var swirlDir = Vector3.Cross(rift.forward, inward);
        var life = Random.Range(0.9f, 1.4f);
        var p = new ParticleSystem.EmitParams
        {
            position = at,
            velocity = (inward * 0.9f + swirlDir * 0.35f) * (r / life),
            startLifetime = life,
            startSize = Random.Range(0.08f, 0.2f) * radius / 2.5f,
            startColor = Color.Lerp(c, Color.white, 0.35f),
        };
        motes.Emit(p, 1);
    }

    private void OnDestroy()
    {
        if (Gate == this) Gate = null;
        if (Break == this) Break = null;
        Destroy(riftMaterial);
        Destroy(shardMaterial);
        Destroy(swirlMaterial);
        Destroy(swirlBackMaterial);
        Destroy(rimMaterial);
        Destroy(groundMaterial);
        Destroy(beamMaterial);
    }

    private static float Smooth(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    // ---- Materials and shapes -----------------------------------------------------------------------------------

    private Material Shaded(Material template, float mode)
    {
        var m = new Material(template) { name = "Gate Portal (" + mode + ")", hideFlags = HideFlags.DontSave };
        m.SetFloat("_Mode", mode);
        m.SetFloat("_Seed", seed);
        // the world bent behind the rift needs the camera's copy of the scene, which potato mode may not keep
        var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        m.SetFloat("_Scene", !potato && pipeline && pipeline.supportsCameraOpaqueTexture ? 1f : 0f);
        Shade(m, color, 1f, 0f, 0f);
        return m;
    }

    private static void Shade(Material m, Color c, float bright, float fade, float broken)
    {
        if (!m) return;
        c.a = 1f;
        m.SetColor("_Color", c);
        m.SetFloat("_Bright", bright);
        m.SetFloat("_Fade", Mathf.Clamp01(fade));
        m.SetFloat("_Broken", broken);
    }

    private static void Tint(Material m, Color c)
    {
        if (!m) return;
        c.a = 1f;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
    }

    private static Transform Quad(string name, Transform parent, float r, Material material, float z)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 0f, z);
        go.transform.localScale = new Vector3(r * 2f, r * 2f, 1f);
        go.AddComponent<MeshFilter>().sharedMesh = Shapes.Quad;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go.transform;
    }

    // drawn adding light (the tower's climbing light's and the hero trail's material), both sides
    private static Material Additive(Texture2D texture, Color c)
    {
        var template = Resources.Load<Material>("HeroTrail");
        var m = template ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default"));
        m.name = "Gate Portal " + texture.name;
        m.hideFlags = HideFlags.DontSave;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", texture);
        m.mainTexture = texture;
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
        Tint(m, c);
        return m;
    }

    // drawn over what is behind it (the rift's dark heart)
    private static Material Alpha(Texture2D texture, Color c)
    {
        var m = new Material(Shader.Find("Sprites/Default")) { name = "Gate Portal Heart", hideFlags = HideFlags.DontSave };
        m.mainTexture = texture;
        m.color = c;
        return m;
    }

    private static Material stone;

    private static Material Stone()
    {
        if (stone) return stone;
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        stone = new Material(shader) { name = "Gate Portal Shard", hideFlags = HideFlags.DontSave };
        var c = new Color(0.17f, 0.16f, 0.21f);
        if (stone.HasProperty("_BaseColor")) stone.SetColor("_BaseColor", c);
        stone.color = c;
        if (stone.HasProperty("_Smoothness")) stone.SetFloat("_Smoothness", 0.25f);
        return stone;
    }

    private static class Shapes
    {
        private static Mesh quad;
        private static readonly Mesh[] shards = new Mesh[6];

        public static Mesh Quad
        {
            get
            {
                if (quad) return quad;
                quad = new Mesh { name = "Gate Portal Quad", hideFlags = HideFlags.DontSave };
                quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
                quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
                quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                quad.RecalculateNormals();
                quad.RecalculateBounds();
                return quad;
            }
        }

        // a rough, flat-faced splinter of rock (an octahedron pulled long and knocked about), six kinds
        public static Mesh Shard(int index)
        {
            var k = index % shards.Length;
            if (shards[k]) return shards[k];
            var random = new System.Random(1931 + k * 17);
            float J(float s) => (float)(random.NextDouble() * 2 - 1) * s;
            var tip = new Vector3(J(0.15f), 1.6f + J(0.4f), J(0.15f));
            var foot = new Vector3(J(0.15f), -1.1f + J(0.3f), J(0.15f));
            var ring = new Vector3[5];
            for (var i = 0; i < ring.Length; i++)
            {
                var a = i / (float)ring.Length * Mathf.PI * 2f + J(0.3f);
                var r = 0.55f + J(0.18f);
                ring[i] = new Vector3(Mathf.Cos(a) * r, J(0.25f), Mathf.Sin(a) * r * 0.75f);
            }
            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                var n = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                triangles.Add(n); triangles.Add(n + 1); triangles.Add(n + 2);
            }
            for (var i = 0; i < ring.Length; i++)
            {
                var a = ring[i];
                var b = ring[(i + 1) % ring.Length];
                Face(tip, b, a);
                Face(foot, a, b);
            }
            var mesh = new Mesh { name = "Gate Portal Shard " + k, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return shards[k] = mesh;
        }
    }

    private static class Textures
    {
        private static Texture2D swirl, heart, rim, beam, dot;

        public static Texture2D Swirl => swirl ? swirl : swirl = Make("Swirl", 256, (x, y) =>
        {
            var r = Mathf.Sqrt(x * x + y * y);
            if (r >= 1f) return 0f;
            var a = Mathf.Atan2(y, x);
            // three arms that wind in toward the heart
            var arms = 0.5f + 0.5f * Mathf.Sin(a * 3f + Mathf.Log(r + 0.05f) * 5.5f);
            arms = Mathf.Pow(arms, 2.2f);
            var edge = Mathf.Clamp01((1f - r) / 0.18f);
            var heart = Mathf.Clamp01((r - 0.08f) / 0.35f);
            return Mathf.Clamp01(arms * edge * heart * (0.8f + r * 1.1f) + Mathf.Pow(Mathf.Clamp01(1f - r), 6f) * 0.3f);
        });

        public static Texture2D Heart => heart ? heart : heart = Make("Heart", 128, (x, y) =>
        {
            var r = Mathf.Sqrt(x * x + y * y);
            return Mathf.Clamp01((1f - r) / 0.25f);
        });

        public static Texture2D Rim => rim ? rim : rim = Make("Rim", 256, (x, y) =>
        {
            var r = Mathf.Sqrt(x * x + y * y);
            var d = (r - 0.86f) / 0.045f;
            var halo = (r - 0.86f) / 0.13f;
            return Mathf.Clamp01(Mathf.Exp(-d * d) * 0.9f + Mathf.Exp(-halo * halo) * 0.3f);
        });

        public static Texture2D Dot => dot ? dot : dot = Make("Dot", 64, (x, y) =>
        {
            var r = Mathf.Clamp01(Mathf.Sqrt(x * x + y * y));
            return Mathf.Pow(1f - r, 2.2f);
        });

        // across the beam (v) soft edges and a bright core; along it (u) a band of light and a fainter run
        public static Texture2D Beam
        {
            get
            {
                if (beam) return beam;
                const int W = 128, H = 32;
                beam = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "Beam", wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave };
                var pixels = new Color32[W * H];
                for (var y = 0; y < H; y++)
                for (var x = 0; x < W; x++)
                {
                    var v = (y + 0.5f) / H * 2f - 1f;
                    var u = (x + 0.5f) / W;
                    var across = Mathf.Exp(-v * v * 5f) * 0.6f + Mathf.Exp(-v * v * 40f) * 0.4f;
                    var band = Mathf.Exp(-Mathf.Pow((u - 0.5f) / 0.06f, 2f));
                    var a = across * (0.45f + 0.55f * band);
                    pixels[y * W + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(a)));
                }
                beam.SetPixels32(pixels);
                beam.Apply();
                return beam;
            }
        }

        private static Texture2D Make(string name, int size, System.Func<float, float, float> alpha)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var fx = (x + 0.5f) / size * 2f - 1f;
                var fy = (y + 0.5f) / size * 2f - 1f;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(alpha(fx, fy))));
            }
            t.SetPixels32(pixels);
            t.Apply(true);
            return t;
        }
    }
}
