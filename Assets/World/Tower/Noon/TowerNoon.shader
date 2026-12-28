// Everything on the tower's floor 9 (the Everlasting Noon): marble, gold, cloth, leaves, water, clouds and the sun itself.
//
// Lit as Ravenfall/Tower Sea is, with the colour from a strip of swatches (its alpha: how much the swatch glows by itself;
// a swatch with an alpha of about 6 of 255 is a window, dark at noon and lit in the evening) and on top of that:
//   - grey veins in whatever is white (_Veins), gold that catches the light (_Gold),
//   - water: a pool's net of light (_Pool), a falling sheet's streaks (_Fall; its second uv is metres across and down),
//   - a sway from the mesh's second uv: x how far a vertex moves (m), y its phase (leaves, wheat, banners, awnings).
// _NoonCalm (TowerNoon sets it, 1 in potato mode) leaves the veins and the water's movement out.
// _NoonEvening (TowerNoon): 0 at noon, 1 once the emperor has fallen and the sun has set.
// _NoonLook (TowerNoon too: xyz whom the camera follows, w how open, 0 to 1): whatever stands between the camera and them
// opens in a round hole of dots, so a temple front or a cypress never hides the fight. Its shadow stays.
Shader "Ravenfall/Tower Noon"
{
    Properties
    {
        _MainTex("Swatches (alpha: glow)", 2D) = "white" {}
        _Glow("Glow", Range(0, 4)) = 1.6
        _Smoothness("Smoothness", Range(0, 1)) = 0.12
        _Veins("Marble veins", Range(0, 1)) = 0
        _Gold("Gold", Range(0, 1)) = 0
        _Pool("Pool", Range(0, 1)) = 0
        _Fall("Falling water", Range(0, 1)) = 0
        _Soft("Lit softly from every side (clouds)", Range(0, 1)) = 0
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
        half _Veins;
        half _Gold;
        half _Pool;
        half _Fall;
        half _Soft;
        float4 _SwayAxis;
        float4 _SwayAcross;
        float _SwayRate;
        float _Stays;
    CBUFFER_END

    float _NoonCalm;
    float _NoonEvening;
    float4 _NoonLook;

    // front: whether this is the face's outside. The camera can end up inside a temple (someone stands right behind it):
    // the insides of solid things (the ones with veins) open in a much wider hole than the rest
    void SeeThrough(float3 world, float2 pixel, bool front)
    {
        if (_NoonLook.w <= 0 || _Stays > 0 || world.y < _NoonLook.y + 0.5) return;
        float3 axis = _NoonLook.xyz - _WorldSpaceCameraPos;
        float3 to = world - _WorldSpaceCameraPos;
        float t = dot(to, axis) / max(dot(axis, axis), 1);
        if (t > 0.96) return;
        // a cone from the eye: the same round hole on the screen however near the thing in the way is
        float off = length(to - axis * t) / max(7.5 * t, 0.6);
        // and what hangs right before the lens (a branch, a banner) opens as wide
        off /= !front && _Veins > 0 && dot(to, to) < 576 ? 3.5 : 1 + 2.5 * (1 - smoothstep(6, 15, length(to)));
        float open = (1 - smoothstep(0.62, 1.0, off)) * _NoonLook.w * 0.93;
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
                half calm = saturate(_NoonCalm);
                half glow = texel.a;
                half3 emission = 0;
                // a window: somebody has lit a lamp, now that there is an evening to light one for
                if (glow > 0.01 && glow < 0.04) { emission = half3(1.0, 0.62, 0.24) * (1.5 * _NoonEvening); glow = 0; }

                if (_Veins > 0 && calm < 1 && away < 70)
                {
                    // only in the white stone; the plane it runs on follows the face
                    half white = smoothstep(0.42, 0.62, min(albedo.r, albedo.b));
                    float2 on = abs(normal.y) > 0.6 ? at : abs(normal.x) > abs(normal.z) ? float2(at.y, world.y) : float2(at.x, world.y);
                    float bend = SeaNoise(on * 0.55) * 5.2 + SeaNoise(on * 1.9 + 5.7) * 1.4;
                    half vein = 1 - smoothstep(0.0, 0.13, abs(sin(on.x * 0.62 + on.y * 0.85 + bend)));
                    vein *= smoothstep(0.42, 0.72, SeaNoise(on * 0.33 + 17.1));
                    albedo *= 1 - half3(0.17, 0.16, 0.13) * (vein * white * _Veins * saturate(1 - (away - 35) / 35));
                }
                if (_Pool > 0 && calm < 1)
                {
                    half net = SeaNet(at * 1.5, _Time.y * 0.8);
                    albedo = lerp(albedo, half3(0.80, 1.0, 0.98), saturate(net * 0.55) * _Pool);
                    float t = _Time.y * 0.7;
                    normal = normalize(normal + half3(SeaNoise(at * 1.1 + t) - 0.5, 0, SeaNoise(at * 1.1 + 9.1 - t) - 0.5) * 0.35);
                }
                if (_Fall > 0)
                {
                    float2 f = input.sway;
                    float down = f.y + _Time.y * (calm < 1 ? 5.5 : 0);
                    half streak = SeaNoise(float2(f.x * 3.1, -down * 0.42)) * 0.6 + SeaNoise(float2(f.x * 7.3 + 3.7, -down * 0.8)) * 0.4;
                    albedo = lerp(half3(0.10, 0.50, 0.62), half3(0.88, 0.99, 1.0), smoothstep(0.30, 0.70, streak));
                    glow = 0.16;
                }

                SurfaceData surfaceData = (SurfaceData)0;
                // gold let into the floor is worn: under a sun this high it would flare and hide whoever stands on it
                half worn = _Gold * smoothstep(0.80, 0.97, normal.y);
                surfaceData.albedo = albedo * (1 - 0.35 * _Gold);
                surfaceData.specular = lerp(half3(0.04, 0.04, 0.04), albedo * 0.75, _Gold * (1 - 0.9 * worn));
                surfaceData.smoothness = _Smoothness;
                surfaceData.normalTS = half3(0, 0, 1);
                surfaceData.occlusion = 1;
                surfaceData.emission = albedo * glow * _Glow + emission;
                if (_Gold > 0)
                {
                    // a made-up sky in the gold: bright above, warm below, so that it never goes flat brown in the shade
                    half3 seen = reflect(-GetWorldSpaceNormalizeViewDir(world), normal);
                    surfaceData.emission += albedo * _Gold * lerp(0.10, lerp(0.55, 0.12, worn), smoothstep(-0.2, 0.9, seen.y)) * lerp(1, half3(0.75, 0.45, 0.35), _NoonEvening);
                }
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

                // a cloud is lit through and through
                if (_Soft > 0) color.rgb = lerp(color.rgb, texel.rgb * lerp(half3(0.90, 0.95, 1.02), half3(1.0, 0.62, 0.50), _NoonEvening) * (0.80 + 0.22 * normal.y), _Soft);
                if (_Gold > 0) color.rgb = min(color.rgb, lerp(1.5, 0.95, worn));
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
