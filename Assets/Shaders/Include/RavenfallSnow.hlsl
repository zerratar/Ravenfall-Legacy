#ifndef RAVENFALL_SNOW_INCLUDED
#define RAVENFALL_SNOW_INCLUDED

// The winter festival's snow lying on the islands (Weather.cs, docs/winter-festival-design.md): how much lies, 0 to 1,
// and a place it never settles (the mangrove island: its centre's x and z in .xy, its radius in .w; 0 for none).
// Up-facing surfaces whiten first and most, so walls and trunks stay dark and it reads as snow, not paint. While it
// builds it lies in patches (low ground first, by noise), then everywhere; it melts at the waterline.
float _RavenfallSnow;
float4 _RavenfallSnowClear;

#define RAVENFALL_SNOW_WHITE half3(0.74, 0.8, 0.86)

float RavenfallSnowHash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float RavenfallSnowNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = RavenfallSnowHash(i);
    float b = RavenfallSnowHash(i + float2(1, 0));
    float c = RavenfallSnowHash(i + float2(0, 1));
    float d = RavenfallSnowHash(i + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

// How white a surface is, 0 to 1: from facing up at least fromUp (the normal's y) to fully at fullUp.
half RavenfallSnowAmount(float3 positionWS, half3 normalWS, half fromUp, half fullUp)
{
    if (_RavenfallSnow <= 0.001) return 0;
    half up = smoothstep(fromUp, fullUp, normalWS.y);
    float2 d = positionWS.xz - _RavenfallSnowClear.xy;
    half clear = _RavenfallSnowClear.w > 0 ? smoothstep(_RavenfallSnowClear.w * 0.8, _RavenfallSnowClear.w, length(d)) : 1;
    float n = RavenfallSnowNoise(positionWS.xz * 0.11) * 0.7 + RavenfallSnowNoise(positionWS.xz * 0.9) * 0.3;
    half build = _RavenfallSnow * 1.35 - 0.1;
    half patches = smoothstep(n - 0.12, n + 0.12, build);
    half aboveSea = smoothstep(-3.0, -2.2, positionWS.y);
    return up * clear * patches * aboveSea;
}

// For the Lit shader graph's Custom Function node (Assets/Shaders/Lit.shadergraph): the colour with the snow on it.
void RavenfallSnowLit_float(float3 Albedo, float3 PositionWS, float3 NormalWS, out float3 Out)
{
    Out = lerp(Albedo, RAVENFALL_SNOW_WHITE, RavenfallSnowAmount(PositionWS, normalize(NormalWS), 0.4, 0.8));
}

void RavenfallSnowLit_half(half3 Albedo, float3 PositionWS, half3 NormalWS, out half3 Out)
{
    Out = lerp(Albedo, RAVENFALL_SNOW_WHITE, RavenfallSnowAmount(PositionWS, normalize(NormalWS), 0.4, 0.8));
}

#endif
