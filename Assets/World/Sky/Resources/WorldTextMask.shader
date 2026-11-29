// Where world text covers the screen (WorldTextMask, SkyClouds): drawn as an override shader over TextMesh Pro's own
// materials, so their font atlas, colours and outline come along. Writes the text's coverage (its glyphs, with the
// outline, times its alpha) into a one channel mask; text behind something solid writes nothing. The clouds'
// composite keeps the scene as it was wherever the mask says text, so names and numbers over the sky stay readable.
Shader "Hidden/Ravenfall/WorldTextMask"
{
    Properties
    {
        _MainTex ("Font Atlas", 2D) = "white" {}
        _FaceColor ("Face Color", Color) = (1, 1, 1, 1)
        _OutlineWidth ("Outline Thickness", Range(0, 1)) = 0
        _FaceDilate ("Face Dilate", Range(-1, 1)) = 0
        _WeightNormal ("Weight Normal", float) = 0
        _ScaleRatioA ("Scale RatioA", float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "World Text Mask"
            Cull Off
            ZWrite Off
            ZTest Always
            BlendOp Max
            Blend One One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            half4 _FaceColor;
            float _OutlineWidth;
            float _FaceDilate;
            float _WeightNormal;
            float _ScaleRatioA;

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float4 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 screen : TEXCOORD1;
                float eye : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.color = input.color;
                o.uv = input.uv.xy;
                o.screen = ComputeScreenPos(o.positionCS);
                o.eye = -TransformWorldToView(ws).z;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // behind a wall, a roof or a hill: no text to keep there
                float2 suv = input.screen.xy / input.screen.w;
                float scene = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                if (input.eye > scene + 0.05) return 0;

                // the glyph's edge in the distance field, pushed out by its weight and outline as TextMesh Pro does
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                float edge = 0.5 - (_WeightNormal * 0.25 + _FaceDilate) * _ScaleRatioA * 0.5 - _OutlineWidth * _ScaleRatioA * 0.5;
                float w = max(fwidth(a), 1e-4);
                float coverage = saturate((a - edge) / w + 0.5);
                return half4(coverage * input.color.a * _FaceColor.a, 0, 0, 0);
            }
            ENDHLSL
        }
    }
}
