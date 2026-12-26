// Everything on the sea floor of the tower's floor 8 (the Sunken Fleet): sand, wrecks, coral, kelp, fish and the whale.
//
// Lit as Ravenfall/Foliage is, with the colour from a strip of swatches (its alpha: how much the swatch glows by itself)
// and on top of that what makes it look under water:
//   - the net of light the waves above throw on whatever faces up (_Caustics), only where the sun reaches,
//   - the whale's shadow sliding over the ground (_SeaWhale: xz where, zw its heading; _SeaWhaleSize: x length, y strength),
//   - ripples in the sand (_Ripple), growth on the tops of old wood and stone (_Growth),
//   - a sway from the mesh's second uv: x how far a vertex moves (m), y its phase (in the sand x is how much silt lies on it). Kelp, sails, fish and the whale's tail
//     are the same movement along other axes.
// _SeaCalm (TowerSea sets it, 1 in potato mode) leaves the net of light and the ripples out.
// _SeaLook (TowerSea too: xyz whom the camera follows, w how open, 0 to 1): whatever stands between the camera and them opens in a
// round hole of dots, so tall kelp, a house front or a hull never hides the fight. Its shadow stays.
Shader "Ravenfall/Tower Sea"
{
    Properties
    {
        _MainTex("Swatches (alpha: glow)", 2D) = "white" {}
        _Glow("Glow", Range(0, 4)) = 1.6
        _Smoothness("Smoothness", Range(0, 1)) = 0.12
        _Caustics("Net of light", Range(0, 2)) = 0.8
        _Ripple("Sand ripples", Range(0, 1)) = 0
        _Growth("Growth on top", Range(0, 1)) = 0
        _GrowthColor("Growth colour", Color) = (0.27, 0.42, 0.22, 1)
        _SwayAxis("Sway along", Vector) = (0, 0, 0, 0)
        _SwayAcross("Sway across", Vector) = (0, 0, 0, 0)
        _Stays ("Never opened by the hole before the camera (a monster)", Float) = 0
        _SwayRate("Sway rate", Float) = 1
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

    CBUFFER_START(UnityPerMaterial)
        float4 _MainTex_ST;
        half _Glow;
        half _Smoothness;
        half _Caustics;
        half _Ripple;
        half _Growth;
        half4 _GrowthColor;
        float4 _SwayAxis;
        float4 _SwayAcross;
        float _SwayRate;
        float _Stays;
    CBUFFER_END

    float _SeaCalm;
    float4 _SeaWhale;
    float4 _SeaWhaleSize;
    float4 _SeaLook;

    // front: whether this is the face's outside. The camera can end up inside a lighthouse or a rock (someone stands right
    // behind it): the insides of solid things (the ones with growth on top) open in a much wider hole than the rest
    void SeeThrough(float3 world, float2 pixel, bool front)
    {
        if (_SeaLook.w <= 0 || _Stays > 0 || world.y < _SeaLook.y + 0.5) return;
        float3 axis = _SeaLook.xyz - _WorldSpaceCameraPos;
        float3 to = world - _WorldSpaceCameraPos;
        float t = dot(to, axis) / max(dot(axis, axis), 1);
        if (t > 0.96) return;
        // a cone from the eye: the same round hole on the screen however near the thing in the way is
        float off = length(to - axis * t) / max(7.5 * t, 0.6);
        // and what hangs right before the lens (a leaf of kelp) opens as wide
        off /= !front && _Growth > 0 && dot(to, to) < 576 ? 3.5 : 1 + 2.5 * (1 - smoothstep(6, 15, length(to)));
        float open = (1 - smoothstep(0.62, 1.0, off)) * _SeaLook.w * 0.93;
        clip(frac(52.9829189 * frac(dot(floor(pixel), float2(0.06711056, 0.00583715)))) - open);
    }

    struct Attributes
    {
        float4 positionOS : POSITION;
        float3 normalOS : NORMAL;
        float2 uv : TEXCOORD0;
        float2 sway : TEXCOORD1;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    float3 Sway(Attributes input)
    {
        float3 p = input.positionOS.xyz;
        if (_SwayRate > 0 && input.sway.x > 0)
        {
            float a = _Time.y * _SwayRate + input.sway.y;
            p += _SwayAxis.xyz * ((sin(a) + 0.3 * sin(a * 1.73 + 1.1)) * input.sway.x);
            p += _SwayAcross.xyz * (cos(a * 0.71 + 0.6) * input.sway.x);
        }
        return TransformObjectToWorld(p);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
            #include "Assets/World/Tower/Sea/SeaLight.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float2 sway : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionWS = Sway(input);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.sway = input.sway;
                return output;
            }

            half4 Fragment(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SeeThrough(input.positionWS, input.positionCS.xy, front);
                half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float3 world = input.positionWS;
                half3 normal = normalize(input.normalWS);
                if (!front) normal = -normal;
                float2 at = SeaPlane(world);
                float away = distance(world, _WorldSpaceCameraPos);
                half3 albedo = texel.rgb;
                half calm = saturate(_SeaCalm);

                if (_Ripple > 0)
                {
                    // wide patches of paler and darker sand, and the ripples the water combs into it
                    half patches = SeaNoise(at * 0.045) * 0.65 + SeaNoise(at * 0.13 + 7.3) * 0.35;
                    albedo *= lerp(half3(0.84, 0.86, 0.88), half3(1.08, 1.05, 1.0), smoothstep(0.25, 0.75, patches));
                    // silt and bare rock where the sand runs out (the sand does not sway: its second uv says how much)
                    albedo = lerp(albedo, half3(0.115, 0.185, 0.185) * (0.7 + patches * 0.6), saturate(input.sway.x + (patches - 0.5) * 0.5 * step(0.01, input.sway.x)));
                    if (calm < 1)
                    {
                        float bend = SeaNoise(at * 0.07 + 3.1) * 9 + SeaNoise(at * 0.21) * 2.2;
                        float along = at.y * 1.75 + at.x * 0.55 + bend;
                        half strength = _Ripple * smoothstep(0.15, 0.6, SeaNoise(at * 0.055 + 21.7)) * saturate(1 - (away - 30) / 45);
                        half wave = cos(along);
                        normal = normalize(normal + half3(0.30, 0, 1) * wave * 0.17 * strength);
                        albedo *= 1 + sin(along) * 0.055 * strength;
                    }
                }
                if (_Growth > 0)
                {
                    half patch = SeaNoise(at * 0.55 + world.y * 0.4) * 0.6 + SeaNoise(at * 1.9 + 4.2) * 0.4;
                    half grown = _Growth * smoothstep(0.35, 0.95, normal.y) * smoothstep(0.42, 0.58, patch);
                    albedo = lerp(albedo, _GrowthColor.rgb * (0.75 + patch * 0.5), grown * (1 - texel.a));
                }

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.specular = half3(0.04, 0.05, 0.05);
                surfaceData.smoothness = _Smoothness;
                surfaceData.normalTS = half3(0, 0, 1);
                surfaceData.occlusion = 1;
                surfaceData.emission = texel.rgb * texel.a * _Glow;
                surfaceData.alpha = 1;

                InputData inputData = (InputData)0;
                inputData.positionWS = world;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normal;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(world);
                inputData.shadowCoord = TransformWorldToShadowCoord(world);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);
                inputData.preExposureMultiplier = 1;

                GIParams giParams = (GIParams)0;
                giParams.positionWS = world;
                giParams.normalWS = normal;
                giParams.viewDirWS = inputData.viewDirectionWS;
                giParams.positionSS = input.positionCS.xy;
                giParams.isSurfaceTypeTransparent = false;
                InitializeBakedGI(giParams, inputData.bakedGI, inputData.shadowMask);

                half4 color = (half4)UniversalFragmentPBR(inputData, surfaceData,
                    true, true, false, false, true, false, true);

                half up = saturate(normal.y * 1.25 - 0.15);
                half whale = SeaWhaleShadow(world, _SeaWhale, _SeaWhaleSize) * up;
                color.rgb *= 1 - whale * 0.55;
                if (_Caustics > 0 && calm < 1 && up > 0)
                {
                    Light sun = GetMainLight(inputData.shadowCoord, world, inputData.shadowMask);
                    // slanting with the sun, so the net climbs over a hull instead of running down it in stripes
                    float2 cast = at - sun.direction.xz / max(sun.direction.y, 0.3) * world.y;
                    half net = SeaNet(cast, _Time.y) * saturate(1 - (away - 50) / 70);
                    color.rgb += albedo * sun.color * (net * _Caustics * up * sun.shadowAttenuation * (1 - whale));
                }
                // the light does not reach the bottom of a trench
                half gloom = saturate((-world.y - 1.5) / 13);
                color.rgb = lerp(color.rgb, half3(0.012, 0.10, 0.135), gloom * 0.86 * (1 - texel.a));
                color.rgb = BlendDistanceFog(color.rgb, input.positionCS);
                color.a = 1;
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            float4 ShadowVertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = Sway(input);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                return ApplyShadowClamping(positionCS);
            }

            half4 ShadowFragment() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            DepthVaryings DepthVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                DepthVaryings output;
                output.positionWS = Sway(input);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half DepthFragment(DepthVaryings input, bool front : SV_IsFrontFace) : SV_Target
            {
                SeeThrough(input.positionWS, input.positionCS.xy, front);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex NormalsVertex
            #pragma fragment NormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing

            struct NormalsVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            NormalsVaryings NormalsVertex(Attributes input)
            {
                NormalsVaryings output = (NormalsVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionWS = Sway(input);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 NormalsFragment(NormalsVaryings input, bool front : SV_IsFrontFace) : SV_Target
            {
                SeeThrough(input.positionWS, input.positionCS.xy, front);
                half3 normalWS = normalize(input.normalWS) * (front ? 1 : -1);
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
                half3 packedNormalWS = PackFloat2To888(saturate(octNormalWS * 0.5 + 0.5));
                return half4(packedNormalWS, 0.0);
            #else
                return half4(normalWS, 0.0);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack Off
}
