using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     The spirit of the hot spring on Kyo (the quest chain "honest", docs/bonds-design.md and docs/easter-eggs.md): the
///     old fable of the honest woodcutter. When a player's axe has slipped into the spring it rises from the water
///     holding an axe of gold, then one of silver, then the player's own plain one, and asks each time whether it is
///     theirs (the chain's three answer steps; the server decides). An honest player gets all three; after a lie it
///     sinks at once. The spirit is a character of the game (the player's model, dressed in a robe, as the gates'
///     lost villager is made) wearing the spirit's material (Ravenfall/Spirit, Assets/World/Spirits): a figure of
///     light standing in the water (the owner, 2026-11-30: "so it looks like a character from the game"). With it the
///     real axe models, ripples, motes and a light. Potato mode keeps the figure and the axe only. Should the
///     character not be made, a plain figure of the same light stands in.
/// </summary>
public sealed class SpringSpirit : MonoBehaviour
{
    public const string Chain = "honest";

    /// <summary>The chain's first answer step (0 based): the golden axe. The silver and the plain one follow.</summary>
    public const int FirstOffer = 2;

    // where it rises: in the spring's water on Kyo, beside the islet with the lantern (the world's place, fixed)
    private static readonly Vector3 Spot = new Vector3(-562.5f, -3.3f, 77.5f);
    private const float Tall = 3.1f;
    // the character: bigger than a player (a spirit), standing up to its knees in the water
    private const float CharacterScale = 1.65f;
    private const float Sunk = 0.75f;
    private const float AxeScale = 1.4f;
    private const float RiseSeconds = 2.2f;
    private const float StaySeconds = 240f;

    // where the axe is held, in the spirit's own space: before its chest
    private Vector3 handsAt = new Vector3(0f, Tall * 0.66f, Tall * 0.36f);
    private GameObject character;
    private Animator characterAnimator;
    private float nextDress;

    private static SpringSpirit current;

    private static readonly string[] AxePrefabs =
    {
        "Character/Weapons/Fabled/Golden Axe",
        "Character/Weapons/Fabled/Silver Axe",
        "Character/Weapons/Axes/Iron Axe",
    };

    private static readonly Color[] AxeGlow =
    {
        new Color(1f, 0.82f, 0.3f), new Color(0.8f, 0.9f, 1f), new Color(0.75f, 0.7f, 0.62f),
    };

    private static readonly Color Calm = new Color(0.55f, 0.9f, 1f);
    private static readonly Color Angry = new Color(1f, 0.35f, 0.3f);
    private static readonly Color Glad = new Color(1f, 0.9f, 0.55f);

    private Transform body;
    private Transform hands;
    private Material bodyMaterial, glowMaterial;
    private readonly List<GameObject> axes = new List<GameObject>();
    private Transform glow;
    private Transform shaft;
    private Material shaftMaterial;
    private ParticleSystem motes;
    private Light lamp;
    private PlayerController forPlayer;
    private Color color = Calm;
    private Color shown = Calm;
    private float born;
    private float until;
    private float leaving = -1f;
    private float leaveSeconds = 2f;
    private float flash;
    private float nextRipple;
    private float nextMote;
    private bool potato;

    // ---- What the quest tells it ----------------------------------------------------------------------------------

    /// <summary>A step of the chain began for a player: on an answer step the spirit rises (or changes the axe it holds).</summary>
    public static void StepBegan(PlayerController player, string chain, int step)
    {
        if (chain != Chain || step < FirstOffer || step > FirstOffer + 2) return;
        Offer(player, step - FirstOffer);
    }

    /// <summary>The spirit holds up an axe for a player: 0 the golden one, 1 the silver one, 2 the player's own.</summary>
    public static void Offer(PlayerController player, int axe)
    {
        if (!Application.isPlaying) return;
        if (!current) current = Make();
        current.Hold(player, Mathf.Clamp(axe, 0, 2));
    }

    /// <summary>The player lied: it sinks at once, with every axe.</summary>
    public static void Lied(PlayerController player)
    {
        if (!current) return;
        current.color = Angry;
        current.flash = 1.2f;
        current.Leave(1.1f);
    }

    /// <summary>The player was honest three times: it holds up the golden and the silver axe together, then goes.</summary>
    public static void Honest(PlayerController player)
    {
        if (!Application.isPlaying) return;
        if (!current) current = Make();
        current.Give(player);
    }

    /// <summary>Is the spirit out of the water now (tests, and the camera).</summary>
    public static bool Out => current && current.leaving < 0f;

    public static Vector3 Place => Spot;

    // ---- Building it ------------------------------------------------------------------------------------------

    private static SpringSpirit Make()
    {
        var go = new GameObject("Spring Spirit");
        go.transform.position = Spot;
        var spirit = go.AddComponent<SpringSpirit>();
        spirit.Build();
        return spirit;
    }

    private void Build()
    {
        born = Time.time;
        until = born + StaySeconds;
        potato = GameManager.Instance && GameManager.Instance.PotatoMode;

        var template = Resources.Load<Material>("Spirit");
        var spiritLight = template && template.shader && template.shader.isSupported;
        if (spiritLight)
        {
            bodyMaterial = new Material(template) { name = "Spring Spirit", hideFlags = HideFlags.DontSave };
            bodyMaterial.SetFloat("_Height", Tall);
            bodyMaterial.SetFloat("_FootY", Spot.y + 0.05f);
            bodyMaterial.SetFloat("_Body", 0.34f);
        }
        else
        {
            // without the spirit's own material: a plain glow that adds its light
            bodyMaterial = Additive();
        }

        // a character of the game in the spirit's light; the plain figure when it cannot be made
        character = spiritLight ? MakeCharacter() : null;
        if (character)
        {
            body = character.transform;
            handsAt = new Vector3(0f, 1.08f * CharacterScale - Sunk, 0.5f * CharacterScale);
            Shine();
        }
        else
        {
            var bodyObject = new GameObject("Body");
            body = bodyObject.transform;
            body.SetParent(transform, false);
            bodyObject.AddComponent<MeshFilter>().sharedMesh = Shapes.Figure;
            var renderer = bodyObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = bodyMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            body.localScale = Vector3.one * (Tall / Shapes.FigureHeight);
        }

        // where the axe is held: before its chest, above its open hands
        hands = new GameObject("Hands").transform;
        hands.SetParent(transform, false);
        hands.localPosition = handsAt;

        // a soft glow behind the axe
        glowMaterial = Additive();
        var glowObject = new GameObject("Glow");
        glow = glowObject.transform;
        glow.SetParent(hands, false);
        glowObject.AddComponent<MeshFilter>().sharedMesh = Shapes.Quad;
        var gr = glowObject.AddComponent<MeshRenderer>();
        gr.sharedMaterial = glowMaterial;
        gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        gr.receiveShadows = false;
        glow.localScale = Vector3.one * 2.4f;

        if (!potato)
        {
            // a faint shaft of light over it, so the eye finds it from the stream's camera
            shaftMaterial = Additive();
            var shaftObject = new GameObject("Shaft");
            shaft = shaftObject.transform;
            shaft.SetParent(transform, false);
            shaftObject.AddComponent<MeshFilter>().sharedMesh = Shapes.Quad;
            var sr = shaftObject.AddComponent<MeshRenderer>();
            sr.sharedMaterial = shaftMaterial;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.receiveShadows = false;
            shaft.localScale = new Vector3(3.2f, 16f, 1f);
            Tint(shaftMaterial, Color.black);

            motes = Motes();
            var lampObject = new GameObject("Light");
            lampObject.transform.SetParent(transform, false);
            lampObject.transform.localPosition = new Vector3(0f, Tall * 0.6f, 0.9f);
            lamp = lampObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 12f;
            lamp.intensity = 0f;
            lamp.shadows = LightShadows.None;
        }
    }

    // the player's model, with every script but its look taken off before it wakes (as the gates' lost villager:
    // GateEscort.Make), a woman in a robe; null when it cannot be made
    private GameObject MakeCharacter()
    {
        var game = GameManager.Instance;
        if (!game || game.Players == null) return null;
        var holder = new GameObject("Spring spirit (asleep)");
        holder.SetActive(false);
        try
        {
            var field = typeof(PlayerManager).GetField("playerControllerPrefab", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var prefab = field != null ? field.GetValue(game.Players) as GameObject : null;
            if (!prefab) return null;
            var copy = Instantiate(prefab, holder.transform);
            copy.name = "Spirit of the Spring";
            var look = copy.GetComponentInChildren<SyntyPlayerAppearance>(true);
            if (!look) { Destroy(copy); return null; }
            for (var pass = 0; pass < 4; pass++)
            {
                var left = 0;
                foreach (var b in copy.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (!b || b is SyntyPlayerAppearance || b is MTAssets.SkinnedMeshCombiner) continue;
                    left++;
                    DestroyImmediate(b);
                }
                if (left == 0) break;
            }
            foreach (var c in copy.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var r in copy.GetComponentsInChildren<Rigidbody>(true)) r.isKinematic = true;
            foreach (var a in copy.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true)) a.enabled = false;

            copy.transform.SetParent(transform, false);
            copy.transform.localPosition = Vector3.down * Sunk;
            copy.transform.localRotation = Quaternion.identity;
            copy.transform.localScale = Vector3.one * CharacterScale;

            var appearance = RavenNest.SDK.BotPlayerGenerator.GenerateRandomSyntyAppearance();
            appearance.Gender = RavenNest.Models.Gender.Female;
            appearance.FacialHair = 0;
            appearance.HelmetVisible = false;
            look.SetAppearance(appearance, () => { Dress(game, look); Shine(); }, false);

            characterAnimator = copy.GetComponentInChildren<Animator>(true);
            if (characterAnimator)
            {
                // it stands and breathes, slowly
                characterAnimator.applyRootMotion = false;
                characterAnimator.speed = 0.45f;
                characterAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            return copy;
        }
        catch (System.Exception exc)
        {
            Shinobytes.Debug.LogWarning("The spirit of the spring could not be made as a character: " + exc.Message);
            return null;
        }
        finally
        {
            if (holder) Destroy(holder);
        }
    }

    // a mage's robe, put on the way a player's items are
    private static void Dress(GameManager game, SyntyPlayerAppearance look)
    {
        if (!look || !game || game.Items == null) return;
        foreach (var name in new[] { "Apprentice Robe", "Apprentice Robe Skirt" })
        {
            try
            {
                RavenNest.Models.Item item = null;
                foreach (var i in game.Items.GetItems()) if (i.Name == name) { item = i; break; }
                if (item == null) continue;
                var controller = game.Items.Create(item, false);
                if (!controller) continue;
                controller.transform.SetParent(look.transform, false);
                look.Equip(controller);
                if (controller && controller.transform.parent != look.transform)
                    controller.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            catch (System.Exception exc)
            {
                Shinobytes.Debug.LogWarning("The spirit of the spring: " + name + " could not be put on: " + exc.Message);
            }
        }

    }

    // every part of the character wears the spirit's light (again after its parts were merged: the look does that a
    // moment after it wakes)
    private void Shine()
    {
        if (!character || !bodyMaterial) return;
        foreach (var r in character.GetComponentsInChildren<Renderer>(true))
        {
            if (!r || r is ParticleSystemRenderer) continue;
            var count = Mathf.Max(1, r.sharedMaterials.Length);
            var same = true;
            foreach (var m in r.sharedMaterials) if (m != bodyMaterial) same = false;
            if (!same)
            {
                var all = new Material[count];
                for (var i = 0; i < count; i++) all[i] = bodyMaterial;
                r.sharedMaterials = all;
            }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (r is SkinnedMeshRenderer skinned) skinned.updateWhenOffscreen = true;
        }
    }

    private void Hold(PlayerController player, int axe)
    {
        forPlayer = player;
        leaving = -1f;
        color = Calm;
        until = Time.time + StaySeconds;
        flash = 1f;
        ClearAxes();
        AddAxe(axe, Vector3.zero, 0f);
        Tint(glowMaterial, AxeGlow[axe] * 0.0f);
        glowColor = AxeGlow[axe];
        Ripple(2.2f, 1.4f);
    }

    private void Give(PlayerController player)
    {
        forPlayer = player;
        leaving = -1f;
        color = Glad;
        flash = 1.6f;
        ClearAxes();
        // the golden and the silver one crossed, the plain one before them
        AddAxe(0, new Vector3(-0.32f, 0.1f, 0f), 24f);
        AddAxe(1, new Vector3(0.32f, 0.1f, 0f), -24f);
        AddAxe(2, new Vector3(0f, -0.35f, 0.25f), 0f);
        glowColor = Glad;
        Ripple(3f, 1.8f);
        if (motes) Burst(70);
        // it stays a moment with the three, then goes
        until = Time.time + 7f;
        leaveSeconds = 2.4f;
    }

    private Color glowColor = Color.white;

    private void AddAxe(int kind, Vector3 offset, float tilt)
    {
        var prefab = Resources.Load<GameObject>(AxePrefabs[kind]);
        if (!prefab) return;
        var holder = new GameObject("Axe " + kind);
        holder.transform.SetParent(hands, false);
        holder.transform.localPosition = offset;
        holder.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
        var axe = Instantiate(prefab, holder.transform);
        axe.name = prefab.name;
        foreach (var c in axe.GetComponentsInChildren<Collider>(true)) Destroy(c);
        // the prefab's own place is its fit in a hand: here it stands upright, its middle at the holder, head up
        // the model is thin along its x and longest along its haft (y): turned so its flat side faces whoever the
        // spirit looks at, leaning a little, centered on the holder, and a good deal over its size to read from the
        // stream's camera (but under the spirit's face)
        var turn = Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(0f, 0f, -18f);
        axe.transform.localRotation = turn;
        axe.transform.localPosition = Vector3.zero;
        var filter = axe.GetComponentInChildren<MeshFilter>();
        if (filter && filter.sharedMesh)
        {
            axe.transform.localScale = Vector3.one * AxeScale;
            axe.transform.localPosition = -(turn * filter.sharedMesh.bounds.center) * AxeScale;
        }
        foreach (var r in axe.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        axes.Add(holder);
    }

    private void ClearAxes()
    {
        foreach (var a in axes) if (a) Destroy(a);
        axes.Clear();
    }

    private void Leave(float seconds)
    {
        if (leaving >= 0f) return;
        leaving = Time.time;
        leaveSeconds = seconds;
        Ripple(2.6f, 1.2f);
    }

    // ---- Every frame --------------------------------------------------------------------------------------------

    private void Update()
    {
        var now = Time.time;
        var dt = Time.deltaTime;
        if (leaving < 0f && now >= until) Leave(leaveSeconds);

        var up = Smooth((now - born) / RiseSeconds);
        var down = leaving >= 0f ? 1f - Smooth((now - leaving) / leaveSeconds) : 1f;
        if (leaving >= 0f && now - leaving > leaveSeconds)
        {
            Destroy(gameObject);
            return;
        }
        var outOfWater = up * down;

        // it rises out of the water and sinks back into it, bobbing a little while it is out
        var bob = Mathf.Sin(now * 1.1f) * 0.06f;
        transform.position = Spot + Vector3.up * ((outOfWater - 1f) * Tall * 1.05f + bob * outOfWater + (character ? 0f : 0.15f));

        // the character's parts are merged and dressed a moment after it wakes: they keep the spirit's light
        if (character && now >= nextDress)
        {
            nextDress = now + (now - born < 6f ? 0.2f : 2f);
            Shine();
        }

        // it looks at the player it speaks to (when on the island), else at the camera
        var look = forPlayer && !forPlayer.isDestroyed && (forPlayer.Position - Spot).sqrMagnitude < 90f * 90f ? forPlayer.Position : (Camera.main ? Camera.main.transform.position : Spot + Vector3.forward);
        var dir = look - Spot;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.5f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), 1f - Mathf.Exp(-dt * 2.5f));

        shown = Color.Lerp(shown, color, 1f - Mathf.Exp(-dt * 4f));
        flash = Mathf.MoveTowards(flash, 0f, dt * 0.7f);
        var breathe = 0.9f + 0.1f * Mathf.Sin(now * 1.7f);
        if (bodyMaterial)
        {
            if (bodyMaterial.HasProperty("_Fade"))
            {
                bodyMaterial.SetColor("_Color", shown);
                bodyMaterial.SetFloat("_Bright", breathe + flash * 0.8f);
                // it rises out of the water and sinks into it (the shader shows nothing under the surface); only
                // the very end fades
                bodyMaterial.SetFloat("_Fade", Mathf.Clamp01(outOfWater * 4f));
            }
            else Tint(bodyMaterial, shown * 0.35f * outOfWater);
        }

        // the axe turns slowly in its hands, in a glow of its own metal
        hands.localRotation = Quaternion.Euler(0f, Mathf.Sin(now * 0.6f) * 22f, 0f);
        hands.localPosition = handsAt + Vector3.up * (Mathf.Sin(now * 1.4f + 1f) * 0.05f);
        if (glow)
        {
            if (Camera.main) glow.rotation = Camera.main.transform.rotation;
            Tint(glowMaterial, glowColor * (0.55f + flash * 0.5f) * outOfWater * breathe);
        }

        if (shaft)
        {
            // it stands over the water where the spirit is, turned to the camera round its height only
            shaft.position = new Vector3(Spot.x, Spot.y + 7.5f, Spot.z);
            var cam = Camera.main;
            if (cam)
            {
                var to = cam.transform.position - shaft.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f) shaft.rotation = Quaternion.LookRotation(-to.normalized, Vector3.up);
            }
            Tint(shaftMaterial, shown * (0.1f + flash * 0.12f) * outOfWater);
        }

        if (lamp)
        {
            lamp.color = Color.Lerp(shown, glowColor, 0.5f);
            lamp.intensity = 5f * outOfWater * (breathe + flash);
        }

        if (!potato && now >= nextRipple && outOfWater > 0.2f)
        {
            nextRipple = now + 1.6f;
            Ripple(1.5f, 1.8f);
        }

        if (motes && leaving < 0f && now >= nextMote)
        {
            nextMote = now + 0.09f;
            Mote();
        }
    }

    private void OnDestroy()
    {
        if (current == this) current = null;
        Destroy(bodyMaterial);
        Destroy(glowMaterial);
        Destroy(shaftMaterial);
    }

    private static float Smooth(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    // ---- Ripples and motes ----------------------------------------------------------------------------------------

    private void Ripple(float radius, float seconds)
    {
        var go = new GameObject("Spring Ripple");
        go.transform.position = new Vector3(Spot.x, Spot.y + 0.12f, Spot.z);
        go.AddComponent<RippleRing>().Begin(radius, seconds, Color.Lerp(shown, Color.white, 0.5f));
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
        main.maxParticles = 300;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.enabled = false;
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.2f), new GradientAlphaKey(0.6f, 0.7f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = Additive();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        ps.Play();
        return ps;
    }

    // a mote of light rising off the water round it
    private void Mote()
    {
        var a = Random.Range(0f, Mathf.PI * 2f);
        var r = Random.Range(0.4f, 2.2f);
        var p = new ParticleSystem.EmitParams
        {
            position = new Vector3(Spot.x + Mathf.Cos(a) * r, Spot.y + 0.1f, Spot.z + Mathf.Sin(a) * r),
            velocity = new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(0.5f, 1.1f), Random.Range(-0.1f, 0.1f)),
            startLifetime = Random.Range(1.6f, 2.8f),
            startSize = Random.Range(0.06f, 0.16f),
            startColor = Color.Lerp(shown, Color.white, 0.5f),
        };
        motes.Emit(p, 1);
    }

    private void Burst(int count)
    {
        for (var i = 0; i < count; i++)
        {
            var d = Random.onUnitSphere;
            d.y = Mathf.Abs(d.y);
            var p = new ParticleSystem.EmitParams
            {
                position = hands.position,
                velocity = d * Random.Range(1.5f, 4f),
                startLifetime = Random.Range(0.8f, 1.6f),
                startSize = Random.Range(0.08f, 0.2f),
                startColor = Color.Lerp(Glad, Color.white, 0.4f),
            };
            motes.Emit(p, 1);
        }
    }

    /// <summary>A ring on the water that widens and fades.</summary>
    private sealed class RippleRing : MonoBehaviour
    {
        private const int Points = 48;
        private static Material material;
        private LineRenderer line;
        private float born, seconds, radius;
        private Color color;

        public void Begin(float toRadius, float forSeconds, Color c)
        {
            radius = toRadius;
            seconds = forSeconds;
            color = c;
            born = Time.time;
            line = gameObject.AddComponent<LineRenderer>();
            line.loop = true;
            line.useWorldSpace = false;
            line.positionCount = Points;
            line.alignment = LineAlignment.TransformZ;
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            line.widthMultiplier = 0.07f;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            if (!material) material = Additive();
            line.sharedMaterial = material;
            Update();
        }

        private void Update()
        {
            var t = (Time.time - born) / seconds;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            var r = 0.5f + (radius - 0.5f) * Mathf.Sqrt(t);
            for (var i = 0; i < Points; i++)
            {
                var a = i / (float)Points * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
            }
            var c = color * (1f - t) * 0.8f;
            c.a = 1f - t;
            line.startColor = line.endColor = c;
        }
    }

    // ---- Materials and shapes -----------------------------------------------------------------------------------

    private static void Tint(Material m, Color c)
    {
        if (!m) return;
        c.a = 1f;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
    }

    private static Texture2D dot;

    // a soft dot that adds its light (the hero trail's material, as the tower's climbing light uses)
    private static Material Additive()
    {
        if (!dot)
        {
            const int S = 64;
            dot = new Texture2D(S, S, TextureFormat.RGBA32, false) { name = "Spring Spirit Dot", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var pixels = new Color32[S * S];
            for (var y = 0; y < S; y++)
            for (var x = 0; x < S; x++)
            {
                var dx = (x + 0.5f) / S * 2f - 1f;
                var dy = (y + 0.5f) / S * 2f - 1f;
                var d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                pixels[y * S + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Pow(1f - d, 2.2f)));
            }
            dot.SetPixels32(pixels);
            dot.Apply();
        }
        var template = Resources.Load<Material>("HeroTrail");
        var m = template ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default"));
        m.name = "Spring Spirit Light";
        m.hideFlags = HideFlags.DontSave;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", dot);
        m.mainTexture = dot;
        return m;
    }

    private static class Shapes
    {
        private static Mesh figure, quad;

        // the figure's outline from foot to crown: a wide robe that spreads on the water, a waist, shoulders, a neck
        // and a veiled head (height, radius)
        private static readonly Vector2[] Profile =
        {
            new Vector2(0.00f, 0.85f), new Vector2(0.06f, 0.70f), new Vector2(0.18f, 0.56f), new Vector2(0.40f, 0.44f),
            new Vector2(0.70f, 0.34f), new Vector2(0.95f, 0.27f), new Vector2(1.10f, 0.28f), new Vector2(1.22f, 0.33f),
            new Vector2(1.31f, 0.34f), new Vector2(1.38f, 0.27f), new Vector2(1.43f, 0.17f), new Vector2(1.47f, 0.15f),
            new Vector2(1.52f, 0.19f), new Vector2(1.59f, 0.235f), new Vector2(1.67f, 0.25f), new Vector2(1.75f, 0.22f),
            new Vector2(1.81f, 0.14f), new Vector2(1.85f, 0.0f),
        };

        public const float FigureHeight = 1.85f;

        public static Mesh Figure
        {
            get
            {
                if (figure) return figure;
                const int Around = 32;
                var vertices = new List<Vector3>();
                var normals = new List<Vector3>();
                var triangles = new List<int>();

                // the body: the outline turned round its axis, a little deeper than wide
                const float Depth = 0.82f;
                for (var i = 0; i < Profile.Length; i++)
                {
                    var before = Profile[Mathf.Max(0, i - 1)];
                    var after = Profile[Mathf.Min(Profile.Length - 1, i + 1)];
                    // the outline's slope gives the normal's lift
                    var slope = new Vector2(after.x - before.x, after.y - before.y).normalized; // (dHeight, dRadius)
                    for (var k = 0; k <= Around; k++)
                    {
                        var a = k / (float)Around * Mathf.PI * 2f;
                        vertices.Add(new Vector3(Mathf.Cos(a) * Profile[i].y, Profile[i].x, Mathf.Sin(a) * Profile[i].y * Depth));
                        normals.Add(new Vector3(Mathf.Cos(a) * slope.x, -slope.y, Mathf.Sin(a) * slope.x).normalized);
                    }
                }
                var row = Around + 1;
                for (var i = 0; i < Profile.Length - 1; i++)
                {
                    for (var k = 0; k < Around; k++)
                    {
                        var a = i * row + k;
                        var b = a + 1;
                        var c = a + row;
                        var d = c + 1;
                        triangles.Add(a); triangles.Add(c); triangles.Add(b);
                        triangles.Add(b); triangles.Add(c); triangles.Add(d);
                    }
                }

                // two arms reaching forward from the shoulders to open hands held together
                Arm(vertices, normals, triangles, new Vector3(-0.30f, 1.27f, 0.02f), new Vector3(-0.27f, 1.08f, 0.30f), new Vector3(-0.12f, 1.13f, 0.58f));
                Arm(vertices, normals, triangles, new Vector3(0.30f, 1.27f, 0.02f), new Vector3(0.27f, 1.08f, 0.30f), new Vector3(0.12f, 1.13f, 0.58f));

                figure = new Mesh { name = "Spring Spirit Figure", hideFlags = HideFlags.DontSave };
                figure.SetVertices(vertices);
                figure.SetNormals(normals);
                figure.SetTriangles(triangles, 0);
                figure.RecalculateBounds();
                return figure;
            }
        }

        // a sleeve: a tube from the shoulder over the elbow to the hand, widening into the sleeve's mouth
        private static void Arm(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, Vector3 shoulder, Vector3 elbow, Vector3 hand)
        {
            const int Around = 12;
            const int Along = 10;
            var first = vertices.Count;
            for (var i = 0; i <= Along; i++)
            {
                var t = i / (float)Along;
                // a curve through the three points
                var p = Vector3.Lerp(Vector3.Lerp(shoulder, elbow, t), Vector3.Lerp(elbow, hand, t), t);
                var ahead = Vector3.Lerp(Vector3.Lerp(shoulder, elbow, t + 0.05f), Vector3.Lerp(elbow, hand, t + 0.05f), t + 0.05f);
                var along = (ahead - p).normalized;
                var side = Vector3.Cross(Vector3.up, along).normalized;
                var up = Vector3.Cross(along, side);
                var radius = Mathf.Lerp(0.11f, 0.075f, t) + (t > 0.8f ? (t - 0.8f) * 0.25f : 0f);
                for (var k = 0; k <= Around; k++)
                {
                    var a = k / (float)Around * Mathf.PI * 2f;
                    var n = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    vertices.Add(p + n * radius);
                    normals.Add(n);
                }
            }
            var row = Around + 1;
            for (var i = 0; i < Along; i++)
            {
                for (var k = 0; k < Around; k++)
                {
                    var a = first + i * row + k;
                    var b = a + 1;
                    var c = a + row;
                    var d = c + 1;
                    triangles.Add(a); triangles.Add(b); triangles.Add(c);
                    triangles.Add(b); triangles.Add(d); triangles.Add(c);
                }
            }
        }

        public static Mesh Quad
        {
            get
            {
                if (quad) return quad;
                quad = new Mesh { name = "Spring Spirit Quad", hideFlags = HideFlags.DontSave };
                quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
                quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
                quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                quad.RecalculateNormals();
                quad.RecalculateBounds();
                return quad;
            }
        }
    }
}
