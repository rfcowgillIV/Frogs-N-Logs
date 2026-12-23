// FrogsStory.hlsl (Dec 2026, Storybook look): bits shared by the ground, grass and water.
#ifndef FROGS_STORY_INCLUDED
#define FROGS_STORY_INCLUDED

// Set by Storybook.cs.
TEXTURE2D(_FrogsHeight); SAMPLER(sampler_FrogsHeight);
float4 _FrogsHeightArea;   // x, z of the corner; 1 / size in metres; 1 when the map is ready
float4 _FrogsHeightRange;  // lowest height, height range, water level, 0
float4 _FrogsDapple;       // strength, size, drift speed, 0
float4 _FrogsPushers[8];   // things that bend the grass and ripple the water: position, radius
half4 _FrogsShore;         // colour of the sandy bank (alpha = strength)
// Chapter 2 (World.cs)
float4 _FrogsGloom;        // the light left when no lamp is near; alpha = how dark this place is
float4 _FrogsLampAt[8];    // lamps: position, reach in metres
float4 _FrogsLampColor[8];
float4 _FrogsFlow;         // the river: speed along x and z, where the waterfall is, 1 when flowing
TEXTURE2D(_FrogsPaint); SAMPLER(sampler_FrogsPaint);   // roads, paths and patios painted on the ground
float _FrogsPaintOn;       // 1 / the width it covers in metres (0 = none)
TEXTURE2D(_FrogsMown); SAMPLER(sampler_FrogsMown);     // where the lawnmower has been
float _FrogsMownOn;        // 1 / the width it covers in metres (0 = none)

float StoryHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float StoryNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(StoryHash(i), StoryHash(i + float2(1, 0)), f.x),
                lerp(StoryHash(i + float2(0, 1)), StoryHash(i + 1.0), f.x), f.y);
}

// Ground height at a spot (the pond's banks and depth come from this).
float StoryGround(float2 xz)
{
    float2 uv = (xz - _FrogsHeightArea.xy) * _FrogsHeightArea.z;
    return _FrogsHeightRange.x + SAMPLE_TEXTURE2D_LOD(_FrogsHeight, sampler_FrogsHeight, uv, 0).r * _FrogsHeightRange.y;
}

// Dark places: only what's near a lamp shows.
half3 StoryLamps(float3 ws, half3 col)
{
    if (_FrogsGloom.a <= 0.0) return col;
    float3 light = _FrogsGloom.rgb;
    for (int k = 0; k < 8; k++)
    {
        float4 p = _FrogsLampAt[k];
        if (p.w <= 0.0) continue;
        float d = saturate(1.0 - distance(ws, p.xyz) / p.w);
        light += _FrogsLampColor[k].rgb * d * d * (3.0 - 2.0 * d);
    }
    return lerp(col, col * light, _FrogsGloom.a);
}

// Wavy net of light, like sun on the bottom of a stream.
half StoryNet(float2 p, float t)
{
    float2 cell = floor(p), f = frac(p);
    float a = 8.0, b = 8.0;
    for (int y = -1; y <= 1; y++)
    for (int x = -1; x <= 1; x++)
    {
        float2 g = float2(x, y);
        float2 o = float2(StoryHash(cell + g), StoryHash(cell + g + 19.7));
        o = 0.5 + 0.42 * sin(t + 6.2831 * o);
        float d = length(g + o - f);
        if (d < a) { b = a; a = d; } else if (d < b) b = d;
    }
    return 1.0 - smoothstep(0.0, 0.11, b - a);
}

// Sunlight falling through leaves: about 1, darker in the shade, a little brighter in the sun.
half StoryDapple(float2 xz)
{
    if (_FrogsDapple.w > 0.5) // the bottom of the pond
        return 0.80 + 0.45 * StoryNet(xz * 0.55 + sin(_Time.y * 0.35) * 0.3, _Time.y * 1.3) * _FrogsDapple.x;
    float2 p = xz * _FrogsDapple.y + float2(_Time.y * _FrogsDapple.z, sin(_Time.y * 0.3) * 0.12);
    float n = StoryNoise(p) * 0.62 + StoryNoise(p * 2.7 + 7.3) * 0.38;
    half s = smoothstep(0.34, 0.60, n);
    return lerp(1.0, lerp(0.70, 1.10, s), _FrogsDapple.x);
}
#endif
