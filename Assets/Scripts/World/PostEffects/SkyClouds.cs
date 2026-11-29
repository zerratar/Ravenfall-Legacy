using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Volumetric clouds over the islands: a slab of cumulus, marched per pixel and lit by the sun through its own bulk,
/// drifting with the same wind as <see cref="CloudShadows"/>, with stars twinkling between them at night. On unless the
/// setting turns it off; potato mode turns it off as well (<see cref="Suppressed"/>). While it is off, the scene's
/// low-poly cloud meshes show instead.
/// </summary>
/// <remarks>
/// The pass is added to the game camera each frame from here, so no renderer asset carries it. It runs before URP's
/// own post processing, after the sea. The march is at half the screen's size; a ray that never reaches the slab (the
/// usual view, looking down at the islands from under it) ends at once, so it costs most when the camera looks at the
/// sky. Ported from FF3Unity's clouds.
/// </remarks>
public static class SkyClouds
{
    private static readonly int SlabId = Shader.PropertyToID("_CloudSlab");
    private static readonly int TowerId = Shader.PropertyToID("_CloudTower");
    private static readonly int DeckId = Shader.PropertyToID("_CloudDeck");
    private static readonly int DeckWayId = Shader.PropertyToID("_CloudDeckWay");
    private static readonly int ParamsId = Shader.PropertyToID("_CloudParams");
    private static readonly int WindId = Shader.PropertyToID("_CloudWind");
    private static readonly int SunDirId = Shader.PropertyToID("_CloudSunDir");
    private static readonly int SunColorId = Shader.PropertyToID("_CloudSunColor");
    private static readonly int SkyColorId = Shader.PropertyToID("_CloudSkyColor");
    private static readonly int ShadeColorId = Shader.PropertyToID("_CloudShadeColor");
    private static readonly int HazeColorId = Shader.PropertyToID("_CloudHazeColor");
    private static readonly int LookId = Shader.PropertyToID("_CloudLook");
    private static readonly int BufferId = Shader.PropertyToID("_SkyCloudBuffer");
    private static readonly int TexelId = Shader.PropertyToID("_SkyCloudTexel");
    private static readonly int TextMaskId = Shader.PropertyToID("_WorldTextMask");
    private static readonly int NightId = Shader.PropertyToID("_CloudNight");
    private static readonly int FlashId = Shader.PropertyToID("_CloudFlash");
    private static readonly int GroundFlashId = Shader.PropertyToID("_CloudGroundFlash");
    private static readonly int FrontId = Shader.PropertyToID("_CloudFront");
    private static readonly int FrontLookId = Shader.PropertyToID("_CloudFrontLook");
    private static DayNightCycle dayNight;

    /// <summary>The cloud layer's floor and ceiling, metres; where the scene's own cloud meshes float.</summary>
    public const float Floor = 230f, Ceiling = 480f;

    /// <summary>How big a puff is, metres.</summary>
    public const float PuffSize = 340f;

    /// <summary>How much of the sky is cloud, 0 to 1.</summary>
    public static float Coverage = 0.5f;

    /// <summary>
    /// A change of weather coming in from upwind (<see cref="Weather"/>): a point on the front's line, over the ground
    /// (x, z); beyond it the cover is <see cref="FrontCoverage"/> and the cloud <see cref="FrontDarker"/> times as
    /// bright. With no change coming the two sides are the same.
    /// </summary>
    public static Vector2 FrontAt;

    /// <summary>How much of the sky is cloud beyond the front, 0 to 1.</summary>
    public static float FrontCoverage = 0.5f;

    /// <summary>How bright the cloud is beyond the front against this side, 1 for the same.</summary>
    public static float FrontDarker = 1f;

    /// <summary>How wide a front is, metres: the cover changes over this much sky.</summary>
    public const float FrontWidth = 2000f;

    /// <summary>The wind, metres a second over the ground; the cloud shadows drift with it too.</summary>
    public static readonly Vector2 Wind = new Vector2(1.6f, 0.7f);

    /// <summary>
    /// Drawn over the clouds, after them: what must not sink behind them, as a lightning bolt would (it writes no depth
    /// for the march to stop at). Each mesh draws in world space with its material, which tests itself against the
    /// scene's depth (as the ambience particles' soft fade does).
    /// </summary>
    public static readonly List<(Mesh mesh, Material material)> Overlay = new List<(Mesh, Material)>();

    /// <summary>Lightning in the cloud just now: xyz where (m), w how bright; w 0 for none (set by <see cref="WeatherEffects"/>).</summary>
    public static Vector4 Flash;

    private static readonly int ShadowLightToWorldId = Shader.PropertyToID("_CloudShadowLightToWorld");
    private static readonly int ShadowWindowId = Shader.PropertyToID("_CloudShadowWindow");
    private static readonly int BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias");

    // the clouds' shadow on the sun: a window round the game camera, in the light's space
    private const int ShadowSize = 256;
    private const float ShadowWindow = 3000f;
    private const int ShadowEvery = 4;   // frames between redraws; the clouds move a few metres a second

    private static Material material;
    private static Pass pass;
    private static RenderTexture shadowMap;
    private static CommandBuffer shadowCommands;
    private static int shadowDrawnAt = -1000;
    private static Vector2 shadowCentre;
    private static readonly List<Renderer> meshClouds = new List<Renderer>();
    private static bool meshCloudsShown = true;
    private static bool meshCloudsFound;

    /// <summary>
    ///     A cloud layer of a place's own, in place of the sky's (a tower place high in the sky has its cloud sea under
    ///     it): where it lies, how much of it is cloud, how big a puff is, how dark it is, and the haze it melts into.
    ///     Set every frame by whoever owns the place (TowerManager); null for the sky's own.
    /// </summary>
    public struct Layer
    {
        public float Floor, Ceiling, Coverage, PuffSize;
        /// <summary>0 for white cumulus, 1 for a storm's heavy grey.</summary>
        public float Dark;
        /// <summary>How far out the haze starts (m) and how quickly it thickens (per m).</summary>
        public float HazeStart, HazeRate;
        public Color HazeColor;
        /// <summary>How bright the cloud is against the sky's (1 the same): a place's light is often dimmer than the world's.</summary>
        public float Brightness;
    }

    /// <summary>The place's own cloud layer this frame, or null for the sky's (<see cref="Layer"/>).</summary>
    public static Layer? Place;

    /// <summary>
    ///     A bank of cloud that stays where it is whatever the weather: round the top of the tower in the main world
    ///     (WorldTower sets it), so the tower goes up into cloud on a clear day too. x and y where (the world's x and
    ///     z), z how wide (m), w the height it stands from (m); z 0 for none.
    /// </summary>
    public static Vector4 Tower;

    /// <summary>
    ///     The tower's deck: a wide field of cloud in thin layers, there whatever the weather, that the tower rises into
    ///     (WorldTower sets it, beside <see cref="Tower"/>). x how far it reaches behind the tower (m), y how far to each
    ///     side (m), z the metres between its layers, w the lowest layer's height (m); x 0 for none.
    /// </summary>
    public static Vector4 TowerDeck;

    /// <summary>The deck's way: x and y the way behind the tower (unit, the world's x and z), z how far it reaches in front of it (m), w how many layers.</summary>
    public static Vector4 TowerDeckWay;

    /// <summary>
    ///     About the color a cloud of the sky shows in this light and weather (linear), from the same sun, sky and
    ///     darkness the march uses: what something fading into the cloud should fade toward (the world tower's top).
    /// </summary>
    public static Color LitColor { get; private set; } = new Color(0.8f, 0.82f, 0.86f);

    /// <summary>The setting: volumetric clouds on or off.</summary>
    public static bool Enabled { get; set; } = true;

    /// <summary>Off for now (potato mode), whatever the setting.</summary>
    public static bool Suppressed { get; set; }

    /// <summary>The clouds are drawn: the setting is on and nothing holds them back.</summary>
    public static bool Active => Enabled && !Suppressed;

    /// <summary>The cloud shadows' texture while the clouds draw it, for <see cref="CloudShadows"/> to take off the sun.</summary>
    public static Texture ShadowMap => shadowMap;

    private static bool EnsureMaterial()
    {
        if (material) return true;
        var shader = Resources.Load<Shader>("SkyClouds");
        if (!shader || !shader.isSupported) return false;
        material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        return true;
    }

    /// <summary>
    /// Puts the clouds' own shadows on the sun as its cookie: a window round the game camera, drawn every few frames
    /// from the same cloud as the sky shows, so the shadow on the ground is the shadow of the cloud overhead. False
    /// (and nothing done) while the clouds are off, when <see cref="CloudShadows"/> draws its own.
    /// </summary>
    public static bool DrawShadows(ScriptableRenderContext context, Light sun, UniversalAdditionalLightData sunData, float strength)
    {
        if (!Active || !sun || sunData == null || !EnsureMaterial()) return false;
        if (!shadowMap)
        {
            shadowMap = new RenderTexture(ShadowSize, ShadowSize, GraphicsFormat.R8_UNorm, GraphicsFormat.None)
            {
                name = "Cloud Shadows (from the clouds)",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            shadowMap.Create();
            shadowDrawnAt = -1000;
        }
        shadowCommands ??= new CommandBuffer { name = "Cloud Shadows" };

        if (Time.frameCount - shadowDrawnAt >= ShadowEvery)
        {
            shadowDrawnAt = Time.frameCount;
            var lightToWorld = sun.transform.localToWorldMatrix;
            var focus = Camera.main ? Camera.main.transform.position : Vector3.zero;
            var centre = lightToWorld.inverse.MultiplyPoint3x4(focus);
            // on whole texels, so the shadows hold still under a moving camera
            var texel = ShadowWindow / ShadowSize;
            shadowCentre = new Vector2(Mathf.Round(centre.x / texel) * texel, Mathf.Round(centre.y / texel) * texel);

            Set(material);
            material.SetMatrix(ShadowLightToWorldId, lightToWorld);
            material.SetVector(ShadowWindowId, new Vector4(shadowCentre.x, shadowCentre.y, ShadowWindow, strength));
            shadowCommands.Clear();
            shadowCommands.SetRenderTarget(shadowMap);
            shadowCommands.SetGlobalVector(BlitScaleBiasId, new Vector4(1f, 1f, 0f, 0f));
            shadowCommands.DrawProcedural(Matrix4x4.identity, material, 2, MeshTopology.Triangles, 3);
            context.ExecuteCommandBuffer(shadowCommands);
        }

        if (sun.cookie != shadowMap) sun.cookie = shadowMap;
        sunData.lightCookieSize = new Vector2(ShadowWindow, ShadowWindow);
        sunData.lightCookieOffset = shadowCentre;
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        meshClouds.Clear();
        meshCloudsFound = false;
        meshCloudsShown = true;
        RenderPipelineManager.beginCameraRendering -= BeforeCamera;
        RenderPipelineManager.beginCameraRendering += BeforeCamera;
        PlaySession.Ending += () =>
        {
            RenderPipelineManager.beginCameraRendering -= BeforeCamera;
            ShowMeshClouds(true);
            meshClouds.Clear();
            Overlay.Clear();
            Place = null;
            meshCloudsFound = false;
        };
    }

    private static void BeforeCamera(ScriptableRenderContext context, Camera camera)
    {
        var on = Enabled && !Suppressed;
        ShowMeshClouds(!on);
        // a camera clearing to a flat colour (a building's or a player's preview) draws no sky, so no clouds either
        if (!on || camera.cameraType != CameraType.Game || camera.orthographic || camera.clearFlags == CameraClearFlags.SolidColor) return;
        if (!EnsureMaterial()) return;
        Set(material);

        var data = camera.GetUniversalAdditionalCameraData();
        if (data == null || data.scriptableRenderer == null) return;
        pass ??= new Pass();
        pass.material = material;
        data.scriptableRenderer.EnqueuePass(pass);
    }

    /// <summary>
    /// The scene's low-poly clouds (meshes drawn with the Cloud shader graph) show only while these are off, as the
    /// cheap stand-in.
    /// </summary>
    private static void ShowMeshClouds(bool show)
    {
        if (!meshCloudsFound)
        {
            meshCloudsFound = true;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                var m = r.sharedMaterial;
                if (m && m.shader && m.shader.name == "Shader Graphs/Cloud") meshClouds.Add(r);
            }
        }
        if (show == meshCloudsShown) return;
        meshCloudsShown = show;
        foreach (var r in meshClouds) if (r) r.enabled = show;
    }

    /// <summary>How much it is night, 0 by day to 1 in the dark, from the cycle's light: how much the stars show.</summary>
    private static float Night()
    {
        if (!dayNight) dayNight = Object.FindAnyObjectByType<DayNightCycle>();
        var sun = RenderSettings.sun;
        if (!dayNight || !dayNight.DayLight || !dayNight.NightLight || !sun) return 0f;
        // the cycle's own daylight, not the sun's brightness, which the weather dims too
        var day = dayNight.Daylight;
        var t = Mathf.Clamp01((day - 0.1f) / 0.35f);
        return 1f - t * t * (3f - 2f * t);
    }

    private static void Set(Material m)
    {
        var place = Place;
        if (place.HasValue)
        {
            var l = place.Value;
            m.SetVector(SlabId, new Vector4(l.Floor, l.Ceiling, l.Coverage, l.PuffSize));
        }
        else m.SetVector(SlabId, new Vector4(Floor, Ceiling, Coverage, PuffSize));
        m.SetVector(TowerId, place.HasValue ? Vector4.zero : Tower);
        m.SetVector(DeckId, place.HasValue || Tower.z <= 0f ? Vector4.zero : TowerDeck);
        m.SetVector(DeckWayId, TowerDeckWay);
        // a place keeps its own light day and night: no stars in its clouds
        m.SetFloat(NightId, place.HasValue ? 0f : Night());
        // a storm cloud is thicker and darker all through (Weather.Dark)
        var dark = place.HasValue ? place.Value.Dark : Weather.Dark;
        m.SetVector(ParamsId, new Vector4(0.85f * (1f + 0.5f * dark), 24f, 1f, 0.6f));
        m.SetVector(FlashId, Flash);
        m.SetFloat(GroundFlashId, place.HasValue ? 0f : Weather.Flash);
        var upwind = -Wind.normalized;
        m.SetVector(FrontId, new Vector4(FrontAt.x, FrontAt.y, upwind.x, upwind.y));
        // a place's layer has no weather front coming in: the same cover on both sides
        m.SetVector(FrontLookId, place.HasValue ? new Vector4(place.Value.Coverage, FrontWidth, 1f, 0f) : new Vector4(FrontCoverage, FrontWidth, FrontDarker, 0f));
        var t = Time.time;
        // a little haze, so the far cloud melts into the horizon
        m.SetVector(WindId, place.HasValue
            ? new Vector4(Wind.x * t, Wind.y * t, place.Value.HazeRate, place.Value.HazeStart)
            : new Vector4(Wind.x * t, Wind.y * t, 0.00022f, 600f));
        var bright = place.HasValue && place.Value.Brightness > 0f ? place.Value.Brightness : 1f;
        m.SetVector(LookId, new Vector4(bright, bright, 0.45f, 0f));

        var sun = RenderSettings.sun;
        if (sun && sun.isActiveAndEnabled)
        {
            var colour = sun.color.linear;
            if (sun.useColorTemperature) colour *= Mathf.CorrelatedColorTemperatureToRGB(sun.colorTemperature).linear;
            m.SetVector(SunDirId, -sun.transform.forward);
            m.SetVector(SunColorId, colour * Mathf.Clamp(sun.intensity, 0f, 6f) * 0.75f * (1f - 0.6f * dark));
        }
        else
        {
            m.SetVector(SunDirId, Vector3.up);
            m.SetVector(SunColorId, Vector4.zero);
        }

        // the sky's own colour on the tops, and in the shade the same, deeper: a cloud's belly is lit by the sky round
        // it, so it stays blue-grey rather than going muddy
        var tri = RenderSettings.ambientMode == AmbientMode.Trilight;
        var sky = tri ? RenderSettings.ambientSkyColor.linear : RenderSettings.ambientLight.linear;
        var equator = tri ? RenderSettings.ambientEquatorColor.linear : RenderSettings.ambientLight.linear;
        m.SetVector(SkyColorId, Color.Lerp(sky, equator, 0.3f) * (0.85f * (1f - 0.55f * dark)));
        m.SetVector(ShadeColorId, Color.Lerp(sky, equator, 0.5f) * (0.4f * (1f - 0.7f * dark)));
        if (!place.HasValue)
        {
            // a cloud's body as the march lights it, about: half the sun's (greyed) light and the ambient between the
            // shade's and the tops'
            var sunLit = (Color)(Vector4)m.GetVector(SunColorId);
            var grey = sunLit.r * 0.3f + sunLit.g * 0.59f + sunLit.b * 0.11f;
            var sunMix = Color.Lerp(sunLit, new Color(grey, grey, grey), 0.5f);
            var ambient = Color.Lerp(Color.Lerp(sky, equator, 0.5f) * (0.4f * (1f - 0.7f * dark)), Color.Lerp(sky, equator, 0.3f) * (0.85f * (1f - 0.55f * dark)), 0.5f);
            var lit = sunMix * 0.45f + ambient;
            LitColor = new Color(lit.r, lit.g, lit.b, 1f);
        }
        m.SetVector(HazeColorId, place.HasValue ? (Vector4)place.Value.HazeColor.linear : (Vector4)(Color.Lerp(sky, equator, 0.7f) * (0.95f * (1f - 0.3f * dark))));
    }

    private sealed class Pass : ScriptableRenderPass
    {
        public Material material;

        private sealed class OverlayData
        {
            public readonly List<(Mesh mesh, Material material)> items = new List<(Mesh, Material)>();
        }

        private sealed class CompositeData
        {
            public Material material;
            public TextureHandle source;
            public TextureHandle clouds;
            public TextureHandle textMask;
            public bool hasTextMask;
            public Vector4 texel;
        }

        private sealed class TextMaskData
        {
            public RendererListHandle list;
        }

        private static readonly ShaderTagId[] TextPasses =
        {
            new ShaderTagId("SRPDefaultUnlit"), new ShaderTagId("UniversalForward"), new ShaderTagId("UniversalForwardOnly"),
        };

        public Pass()
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = true;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer || !material) return;

            var source = resources.activeColorTexture;
            var full = renderGraph.GetTextureDesc(source);
            full.depthBufferBits = DepthBits.None;
            full.msaaSamples = MSAASamples.None;
            full.clearBuffer = false;

            // the march, at half size, into colour and transmittance
            var half = full;
            half.width = Mathf.Max(1, full.width / 2);
            half.height = Mathf.Max(1, full.height / 2);
            half.format = GraphicsFormat.R16G16B16A16_SFloat;
            half.name = "Sky Clouds March";
            var buffer = renderGraph.CreateTexture(half);
            renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, buffer, material, 0), "Sky Clouds March");

            // where world text covers the screen (WorldTextMask): the composite keeps the scene there
            var textMask = TextureHandle.nullHandle;
            var maskShader = WorldTextMask.Shader;
            if (maskShader && resources.cameraDepthTexture.IsValid())
            {
                var renderingData = frameData.Get<UniversalRenderingData>();
                var cameraData = frameData.Get<UniversalCameraData>();
                var lightData = frameData.Get<UniversalLightData>();
                var drawing = RenderingUtils.CreateDrawingSettings(new List<ShaderTagId>(TextPasses), renderingData, cameraData, lightData, SortingCriteria.CommonTransparent);
                drawing.overrideShader = maskShader;
                drawing.overrideShaderPassIndex = 0;
                var filtering = new FilteringSettings(RenderQueueRange.transparent) { renderingLayerMask = WorldTextMask.Bit };
                var list = renderGraph.CreateRendererList(new RendererListParams(renderingData.cullResults, drawing, filtering));

                var maskDesc = full;
                maskDesc.format = GraphicsFormat.R8_UNorm;
                maskDesc.clearBuffer = true;
                maskDesc.clearColor = Color.clear;
                maskDesc.name = "World Text Mask";
                textMask = renderGraph.CreateTexture(maskDesc);
                using var builder = renderGraph.AddRasterRenderPass<TextMaskData>("World Text Mask", out var data);
                data.list = list;
                builder.UseRendererList(list);
                builder.UseTexture(resources.cameraDepthTexture);
                builder.SetRenderAttachment(textMask, 0);
                builder.AllowPassCulling(false);
                builder.SetRenderFunc((TextMaskData d, RasterGraphContext context) => context.cmd.DrawRendererList(d.list));
            }

            full.name = "Sky Clouds";
            var target = renderGraph.CreateTexture(full);
            using (var builder = renderGraph.AddRasterRenderPass<CompositeData>("Sky Clouds Composite", out var data))
            {
                data.material = material;
                data.source = source;
                data.clouds = buffer;
                data.texel = new Vector4(1f / half.width, 1f / half.height, 0f, 0f);
                data.textMask = textMask;
                data.hasTextMask = textMask.IsValid();
                builder.UseTexture(source);
                builder.UseTexture(buffer);
                if (data.hasTextMask) builder.UseTexture(textMask);
                builder.SetRenderAttachment(target, 0);
                builder.SetRenderFunc((CompositeData d, RasterGraphContext context) =>
                {
                    RTHandle clouds = d.clouds;
                    d.material.SetTexture(BufferId, clouds);
                    d.material.SetVector(TexelId, d.texel);
                    if (d.hasTextMask) d.material.SetTexture(TextMaskId, (RTHandle)d.textMask);
                    else d.material.SetTexture(TextMaskId, Texture2D.blackTexture);
                    Blitter.BlitTexture(context.cmd, d.source, new Vector4(1f, 1f, 0f, 0f), d.material, 1);
                });
            }
            if (Overlay.Count > 0)
            {
                using var builder = renderGraph.AddRasterRenderPass<OverlayData>("Sky Clouds Overlay", out var data);
                data.items.Clear();
                data.items.AddRange(Overlay);
                if (resources.cameraDepthTexture.IsValid()) builder.UseTexture(resources.cameraDepthTexture);
                builder.SetRenderAttachment(target, 0);
                builder.AllowPassCulling(false);
                builder.SetRenderFunc((OverlayData d, RasterGraphContext context) =>
                {
                    foreach (var (mesh, overlayMaterial) in d.items)
                        if (mesh && overlayMaterial) context.cmd.DrawMesh(mesh, Matrix4x4.identity, overlayMaterial, 0, 0);
                });
            }
            resources.cameraColor = target;
        }
    }
}
