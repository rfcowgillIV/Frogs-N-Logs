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

// Sunlight falling through leaves: about 1, darker in the shade, a little brighter in the sun.
half StoryDapple(float2 xz)
{
    float2 p = xz * _FrogsDapple.y + float2(_Time.y * _FrogsDapple.z, sin(_Time.y * 0.3) * 0.12);
    float n = StoryNoise(p) * 0.62 + StoryNoise(p * 2.7 + 7.3) * 0.38;
    half s = smoothstep(0.34, 0.60, n);
    return lerp(1.0, lerp(0.70, 1.10, s), _FrogsDapple.x);
}
#endif
