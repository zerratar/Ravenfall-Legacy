// The sea that hangs over the tower's floor 8, seen from the bottom: the bright net of the waves, a paler window round
// where the sun stands, and the deep colour of the fog toward the horizon. Unlit, one sheet, only its underside drawn.
Shader "Ravenfall/Tower Sea Surface"
{
    Properties
    {
        _Deep("Deep", Color) = (0.05, 0.42, 0.50, 1)
        _Shallow("Shallow", Color) = (0.12, 0.72, 0.74, 1)
        [HDR] _Net("Net", Color) = (0.85, 1.15, 1.05, 1)
        _Scale("Size of the net", Float) = 0.42
        _Reach("Where it is all fog (m)", Float) = 190
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+1" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/World/Tower/Sea/SeaLight.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Deep;
                half4 _Shallow;
                half4 _Net;
                float _Scale;
                float _Reach;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vertex(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 at = SeaPlane(input.positionWS);
                float3 to = input.positionWS - _WorldSpaceCameraPos;
                float far = length(to.xz);
                float3 view = to / max(length(to), 0.01);
                half net = SeaNet(at * _Scale, _Time.y * 0.8) + 0.35 * SeaNet(at * _Scale * 2.3 + 17.0, _Time.y);
                half window = pow(saturate(dot(view, _MainLightPosition.xyz)), 5);
                half swell = SeaNoise(at * 0.03 + _Time.y * 0.05);
                half3 color = lerp(_Deep.rgb, _Shallow.rgb, saturate(swell * 0.7 + window * 0.8));
                color += _Net.rgb * net * (0.28 + window * 0.9);
                half fog = smoothstep(0.25, 1, far / _Reach);
                color = lerp(color, unity_FogColor.rgb, fog);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
