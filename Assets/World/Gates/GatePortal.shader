// A gate's portal (Dungeon/GatePortal.cs), drawn on flat shapes the game makes:
//   _Mode 0  the rift, on an upright square: a torn, flickering edge, energy swirling into a dark heart with faint
//            stars, the world behind it bent toward the heart (the camera's copy of the scene, _Scene 1), a rim and a
//            glow round it;
//   _Mode 1  the beam to the world tower, on a line (uv.x along it, 0 to 1 over _Length metres): a white core and
//            energy flowing toward the tower;
//   _Mode 2  the ring on the ground: two thin circles and a band of rune-like marks turning slowly.
// Premultiplied: what the rift covers it draws itself (alpha 1), the glows only add light (alpha 0).
Shader "Ravenfall/GatePortal"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.7, 0.3, 1)
        _Mode ("Mode (0 rift, 1 beam, 2 ground)", Float) = 0
        _Bright ("Brightness", Float) = 1
        _Fade ("Fade", Range(0, 1)) = 1
        _Scene ("Bend the scene behind", Range(0, 1)) = 1
        _Seed ("Seed", Float) = 0
        _Length ("Beam length (m)", Float) = 100
        _Broken ("Broken", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "GatePortal"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Mode;
                float _Bright;
                float _Fade;
                float _Scene;
                float _Seed;
                float _Length;
                float _Broken;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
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
                float a = Hash(i);
                float b = Hash(i + float2(1, 0));
                float c = Hash(i + float2(0, 1));
                float d = Hash(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float s = 0.0;
                float a = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    s += a * Noise(p);
                    p = p * 2.03 + float2(17.1, 9.7);
                    a *= 0.5;
                }
                return s;
            }

            float2 Rotate(float2 p, float a)
            {
                float s = sin(a);
                float c = cos(a);
                return float2(c * p.x - s * p.y, s * p.x + c * p.y);
            }

            half4 Rift(Varyings i)
            {
                float t = _Time.y;
                float2 p = (i.uv * 2.0 - 1.0) * 1.5;            // the rift's edge is near r = 1, the square reaches 1.5
                float r = length(p);
                float2 dir = r > 1e-4 ? p / r : float2(1, 0);
                float a = atan2(p.y, p.x);

                // the torn edge: noise round the circle (on its direction, so there is no seam), flickering
                float tear = Fbm(dir * 2.3 + float2(t * 0.35 + _Seed, -t * 0.27));
                float flicker = Noise(float2(a * 4.0 + _Seed, t * 9.0)) * 0.03;
                float edge = 1.0 + (tear - 0.5) * 0.22 + flicker;
                float inside = smoothstep(edge + 0.02, edge - 0.02, r);

                // energy swirling in: the plane turns faster toward the heart
                float spin = t * 0.6 + 2.6 * pow(saturate(1.0 - r), 1.5);
                float2 q = Rotate(p, spin);
                float swirl = saturate(Fbm(q * 2.4 + _Seed) * 1.7 - 0.38);
                float arms = 0.5 + 0.5 * sin(3.0 * a + 6.5 * log(r + 0.04) - t * 2.4);
                float energy = swirl * (0.3 + 0.7 * arms) * smoothstep(0.3, 0.95, r);

                // the world behind, bent toward the heart (only where the camera keeps a copy of the scene)
                float2 screen = GetNormalizedScreenSpaceUV(i.positionCS);
                float pull = pow(saturate(1.0 - r / 1.5), 2.0);
                float2 bend = (Rotate(p, pull * 2.2) - p) * 0.035 - p * pull * 0.02;
                half3 behind = _Scene > 0.5 ? SampleSceneColor(screen + bend) : half3(0, 0, 0);

                // the heart: dark, with the bent world fading into it and faint stars far in
                half3 deep = _Color.rgb * 0.06 + half3(0.01, 0.0, 0.02);
                half3 heart = lerp(behind * 0.35, deep, smoothstep(1.0, 0.45, r));
                float2 cell = floor(q * 13.0 + _Seed);
                float star = step(0.975, Hash(cell)) * (0.5 + 0.5 * sin(t * 3.0 + Hash(cell + 3.1) * 40.0));
                float starShape = saturate(1.0 - length(frac(q * 13.0 + _Seed) - 0.5) * 4.0);
                heart += half3(1, 1, 1) * star * starShape * smoothstep(0.9, 0.3, r) * 0.9;

                half3 hot = lerp(_Color.rgb, half3(1, 1, 1), 0.55);
                half3 inner = heart + _Color.rgb * energy * 1.5 * _Bright + hot * pow(energy, 3.0) * 0.8 * _Bright;

                // the rim, white hot at its middle, and the glow round the rift
                float d = (r - edge) / 0.04;
                float rim = exp(-d * d);
                float rimHot = exp(-d * d * 5.0);
                float outside = max(r - edge, 0.0);
                float halo = exp(-outside * 6.0) * (1.0 - inside) * smoothstep(1.5, 1.15, r);
                half3 glow = _Color.rgb * (rim * 2.2 + halo * 0.55) * _Bright + half3(1, 1, 1) * rimHot * 0.7 * _Bright;

                // round the rift the world is bent too, a little, and fades back to itself
                float lens = smoothstep(1.45, edge + 0.05, r) * (1.0 - inside) * 0.8 * _Scene;
                half3 col = inner * inside + behind * lens + glow;
                half alpha = saturate(inside + lens);
                return half4(col * _Fade, alpha * _Fade);
            }

            half4 Beam(Varyings i)
            {
                float t = _Time.y;
                float along = i.uv.x * _Length;                 // metres from the rift
                float v = i.uv.y * 2.0 - 1.0;
                float core = exp(-v * v * 28.0);
                float soft = exp(-v * v * 3.5);
                float flow = Fbm(float2(along * 0.05 - t * 1.6, v * 1.3 + _Seed));
                float bands = pow(0.5 + 0.5 * sin(along * 0.12 - t * 4.0), 6.0);
                half3 col = _Color.rgb * soft * (0.35 + flow * 0.9 + bands * 0.6) + lerp(_Color.rgb, half3(1, 1, 1), 0.45) * core * (0.5 + bands * 0.5);
                // it grows out of the rift and fades into the tower's wall
                float ends = smoothstep(0.0, 4.0, along) * smoothstep(0.0, 0.04, 1.0 - i.uv.x);
                return half4(col * _Bright * _Fade * ends * i.color.a, 0);
            }

            half4 Ground(Varyings i)
            {
                float t = _Time.y;
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);
                float a = atan2(p.y, p.x) / 6.28318 + 0.5;
                float ring1 = exp(-pow((r - 0.93) / 0.012, 2.0));
                float ring2 = exp(-pow((r - 0.72) / 0.010, 2.0));
                // the marks: short strokes in a band, a few missing, turning slowly
                float slots = 36.0;
                float turn = frac(a + t * 0.008 * (_Broken > 0.5 ? -3.0 : 1.0));
                float id = floor(turn * slots);
                float within = frac(turn * slots);
                float mark = step(0.35, Hash(float2(id, _Seed))) * smoothstep(0.08, 0.2, within) * smoothstep(0.8, 0.65, within);
                float band = smoothstep(0.75, 0.78, r) * smoothstep(0.9, 0.87, r);
                float strokes = mark * band * (0.6 + 0.4 * Noise(float2(id * 3.1, t * 2.0)));
                float wash = exp(-r * 2.5) * 0.25;
                float pulse = 0.8 + 0.2 * sin(t * 2.0);
                half3 col = _Color.rgb * (ring1 * 1.2 + ring2 * 0.8 + strokes * 1.4 + wash) * pulse * _Bright;
                return half4(col * _Fade * smoothstep(1.0, 0.97, r), 0);
            }

            half4 frag(Varyings i) : SV_Target
            {
                if (_Mode < 0.5) return Rift(i);
                if (_Mode < 1.5) return Beam(i);
                return Ground(i);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
