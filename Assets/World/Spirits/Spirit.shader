// A spirit's body (Game/Fun/SpringSpirit.cs): a figure of light, put on a character of the game (or any mesh). Bright
// at its outline (a rim), faint in the middle, a slow shimmer running up it, and fading out toward the water it stands
// in, so it seems to rise out of the water's mist. Heights are the world's: _FootY is where it fades to nothing (the
// water's surface), _Height how far up the fade and the shimmer are measured. Premultiplied, both sides drawn.
Shader "Ravenfall/Spirit"
{
    Properties
    {
        _Color ("Color", Color) = (0.6, 0.9, 1, 1)
        _Bright ("Brightness", Float) = 1
        _Fade ("Fade", Range(0, 1)) = 1
        _FootY ("Foot (world height it fades out at)", Float) = 0
        _Height ("Height (m)", Float) = 2.6
        _Body ("Body (how solid the middle is)", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        // its depth first, without color: only its nearest surface is drawn after, so a character's many parts (hair,
        // face, clothes, arms) do not shine through one another
        Pass
        {
            Name "SpiritDepth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Bright;
                float _Fade;
                float _FootY;
                float _Height;
                float _Body;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float y : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.y = ws.y;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // nothing under the water writes depth (it is not drawn either)
                clip(i.y - _FootY - 0.02);
                clip(_Fade - 0.05);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Spirit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Bright;
                float _Fade;
                float _FootY;
                float _Height;
                float _Body;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceViewDir(ws);
                o.positionWS = ws;
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float up = i.positionWS.y - _FootY;
                clip(up - 0.02);
                float3 n = normalize(i.normalWS);
                float3 v = normalize(i.viewWS);
                float facing = saturate(abs(dot(n, v)));
                float rim = pow(1.0 - facing, 1.6);
                float h = saturate(up / max(_Height, 0.01));
                // the shimmer: soft bands of light running up it
                float shimmer = Noise(float2((i.positionWS.x + i.positionWS.z) * 2.2, i.positionWS.y * 2.4 - _Time.y * 0.9));
                // it comes out of the water's mist: nothing at the surface, whole a little above it
                float foot = smoothstep(0.0, 0.3, h);
                float body = _Body * (0.65 + shimmer * 0.7) + facing * 0.06;
                float light = (rim * 1.7 + body) * foot;
                half3 hot = lerp(_Color.rgb, half3(1, 1, 1), saturate(rim * 0.75 + h * 0.12));
                half3 col = hot * light * _Bright;
                half alpha = saturate(body * 1.3 + rim * 0.45) * foot;
                return half4(col * _Fade, alpha * _Fade);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
