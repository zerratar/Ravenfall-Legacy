// The lava lakes of the tower's forge floor (floor 5: the Ash Road, the Slag Pits, the Crucible).
//
// One flat sheet under the land, drawn from the world position alone, so it never tiles: plates of dark crust
// drifting on the melt, bright cracks between them, and pools where the crust has not formed. The plates are the
// cells of a warped cell noise; a wide, slow field of heat decides how much crust there is (thick plates with
// hairline cracks where it is cool, thin ones with wide cracks where it is hot, open melt where it is hottest), so
// no two stretches of a lake look alike. Everything creeps: the plates drift, the heat wanders, the cracks breathe.
//
// It was a 256 px texture of 49 cells laid eleven times across the lake: the same cells over and over, standing
// still (the crowd's play in the Crucible, 2026-12-02).
//
// Unlit and glowing by itself; the cracks sit just over 1 so they bloom a little and the lake does not.
Shader "Ravenfall/Tower Lava"
{
    Properties
    {
        _CrustColor("Crust (cool)", Color) = (0.07, 0.035, 0.03, 1)
        _CrustWarm("Crust (warm)", Color) = (0.34, 0.06, 0.015, 1)
        [HDR] _MeltColor("Open melt", Color) = (1.0, 0.33, 0.045, 1)
        [HDR] _CrackColor("Cracks", Color) = (1.25, 0.86, 0.26, 1)
        _CellSize("Plate size (m)", Float) = 5.5
        _Warp("Plate raggedness", Range(0, 2)) = 0.85
        _Crust("Crust amount", Range(0, 1)) = 0.6
        _HeatSize("Heat field size (m)", Float) = 46
        _Drift("Drift (m/s, xz)", Vector) = (0.10, 0.06, 0, 0)
        _Breath("Breathing", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CrustColor;
                half4 _CrustWarm;
                half4 _MeltColor;
                half4 _CrackColor;
                float _CellSize;
                half _Warp;
                half _Crust;
                float _HeatSize;
                float4 _Drift;
                half _Breath;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fog : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float2 Hash2(float2 p)
            {
                float n = Hash(p);
                return float2(n, Hash(p + n * 37.7 + 11.3));
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            // the distance to the nearest plate's middle and to the border with the next one; the plates' middles
            // wander a little in their cells with time, so the cracks open and close
            // (z: a number of the nearest plate's own, 0 to 1)
            float3 Cells(float2 p, float t)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float f1 = 8, f2 = 8, id = 0;
                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 g = float2(x, y);
                        float2 h = Hash2(i + g);
                        float2 o = 0.5 + 0.38 * sin(t * (0.25 + h.x * 0.35) + 6.2831 * h);
                        float d = length(g + o - f);
                        if (d < f1) { f2 = f1; f1 = d; id = h.y; }
                        else if (d < f2) f2 = d;
                    }
                }
                return float3(f1, f2 - f1, id);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float t = _Time.y;
                // the scene stands far from the world's middle: keep the numbers small
                float2 world = input.positionWS.xz - floor(input.positionWS.xz / 4096.0) * 4096.0;
                float2 drift = _Drift.xy * t;

                // the wide field of heat, wandering slowly
                float2 hp = (world + drift * 2.5) / _HeatSize;
                float heat = Noise(hp) * 0.6 + Noise(hp * 2.3 + 5.7 - t * 0.011) * 0.4;

                // the plates: cells bent by a slower noise, drifting
                float2 p = (world + drift) / _CellSize;
                float2 bend = float2(Noise(p * 0.55 + 3.1 + t * 0.02), Noise(p * 0.55 + 9.4 - t * 0.017)) - 0.5;
                float3 cell = Cells(p + bend * _Warp, t);

                // how much crust here: thick where the field is cool, none where it is hottest
                float crust = smoothstep(0.38, 0.62, (1 - heat) + (_Crust - 0.5));
                // the cracks: hairlines in thick crust, wide in thin
                float width = lerp(0.30, 0.05, crust);
                float crack = 1 - smoothstep(width * 0.2, width, cell.y);
                // each plate a shade of its own, warmer at its rim where the melt shows under it
                float rim = exp(-cell.y * 7.0);
                half3 plate = lerp(_CrustColor.rgb, _CrustWarm.rgb, saturate(cell.z * 0.6 + rim * 0.55 + (1 - crust) * 0.5));
                half3 melt = _MeltColor.rgb * (0.65 + 0.45 * Noise(p * 1.3 - drift * 0.4 + 31.0));

                // the cracks glow dull where the crust is thick and bright where it thins
                float breath = 1 - _Breath + _Breath * (0.5 + 0.5 * sin(t * 0.7 + heat * 9.0 + cell.z * 6.0));
                half3 seam = lerp(_MeltColor.rgb * 0.85, _CrackColor.rgb, saturate(1.2 - crust * 1.1)) * breath;
                half3 color = lerp(melt, plate, crust);
                // (no net of seams over open melt: there are no plates there)
                color = lerp(color, seam, crack * saturate(crust * 2.5 + 0.12));

                color = MixFog(color, input.fog);
                return half4(color, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
