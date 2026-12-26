// The light of the sea overhead, shared by the sea floor (TowerSea.shader) and the surface (TowerSeaSurface.shader).
#ifndef RAVENFALL_SEA_LIGHT
#define RAVENFALL_SEA_LIGHT

float SeaHash(float2 p)
{
    // whole numbers far from the middle lose their fractions below: wrapped first, or the noise falls apart in squares
    p -= 289.0 * floor(p / 289.0);
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float2 SeaHash2(float2 p)
{
    float n = SeaHash(p);
    return float2(n, SeaHash(p + n * 37.7 + 11.3));
}

float SeaNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(SeaHash(i), SeaHash(i + float2(1, 0)), f.x), lerp(SeaHash(i + float2(0, 1)), SeaHash(i + float2(1, 1)), f.x), f.y);
}

// the places stand far from the world's middle: smaller numbers for the noise, and no seam through a place
float2 SeaPlane(float3 world)
{
    return world.xz + float2(300.0, 6300.0);
}

// the net of light under waves: the borders of cells whose middles wander, thin and bright, swelling where they meet
half SeaNet(float2 at, float time)
{
    float2 p = at * 0.36;
    p += (float2(SeaNoise(p * 0.8 + time * 0.10), SeaNoise(p * 0.8 + 9.7 - time * 0.08)) - 0.5) * 1.1;
    float2 i = floor(p);
    float2 f = frac(p);
    float f1 = 8, f2 = 8, f3 = 8;
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            float2 g = float2(x, y);
            float2 h = SeaHash2(i + g);
            float2 o = 0.5 + 0.42 * sin(time * (0.45 + h.x * 0.5) + 6.2831 * h);
            float d = length(g + o - f);
            if (d < f1) { f3 = f2; f2 = f1; f1 = d; }
            else if (d < f2) { f3 = f2; f2 = d; }
            else if (d < f3) f3 = d;
        }
    }
    half border = 1 - smoothstep(0.0, 0.17, f2 - f1);
    half knot = 1 - smoothstep(0.0, 0.42, f3 - f1);
    // parts of the net dim and brighten as the waves pass
    half swell = 0.12 + 1.15 * smoothstep(0.22, 0.8, SeaNoise(at * 0.05 + float2(time * 0.09, -time * 0.06)));
    return (border * border * 0.75 + knot * knot * 0.9) * swell;
}

// a whale from below: a long body, two fins and a tail, soft at the edges (0 none, 1 full)
half SeaWhaleShadow(float3 world, float4 whale, float4 size)
{
    if (size.y <= 0) return 0;
    float2 to = world.xz - whale.xy;
    float along = dot(to, whale.zw) / size.x;
    float across = abs(dot(to, float2(whale.w, -whale.z))) / size.x;
    if (abs(along) > 0.8 || across > 0.5) return 0;
    // the body: widest a third from the head, thin at the tail
    float t = saturate((along + 0.5));
    float wide = 0.125 * pow(saturate(1 - pow(abs(t - 0.66) / (t > 0.66 ? 0.36 : 0.72), 2.2)), 0.7);
    float d = across - wide;
    // the fins, swept back
    float2 fin = float2(along - 0.13 + across * 0.75, across - 0.17);
    d = min(d, max(abs(fin.x) - 0.045, abs(fin.y) - 0.13));
    // the tail's two flukes
    float2 fluke = float2(along + 0.50 + across * 0.45, across - 0.06);
    d = min(d, max(abs(fluke.x) - 0.05 * saturate(1.2 - across * 4), abs(fluke.y) - 0.11));
    return (1 - smoothstep(-0.018, 0.035, d)) * size.y;
}
#endif
