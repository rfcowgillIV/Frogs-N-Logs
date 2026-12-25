// FrogsFilters.shader (Nov 2026, rebuilt for URP): the looks in Pause > Graphics > Filter.
// Drawn by FrogsFilterFeature as one full-screen pass after everything else.
//   0 B&W   1 Night   2 Cartoon   3 Colour-blind friendly   4 Vintage   5 Retro
// Just for photo mode (PhotoMode.cs):
//   6 Golden hour   7 Dreamy   8 Bubblegum   9 Old photo
Shader "Hidden/FrogsFilters"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        float luma(float3 c) { return dot(c, float3(0.299, 0.587, 0.114)); }
        float3 src(float2 uv) { return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb; }
        ENDHLSL

        Pass { Name "BlackAndWhite"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag (Varyings i) : SV_Target { float g = saturate((luma(src(i.texcoord)) - 0.5) * 1.15 + 0.5); return half4(g, g, g, 1); }
            ENDHLSL }

        Pass { Name "Night"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag (Varyings i) : SV_Target
            {
                float l = luma(src(i.texcoord));
                float3 moon = lerp(float3(0.02, 0.04, 0.10), float3(0.55, 0.70, 1.0), pow(l, 0.9));
                float2 d = i.texcoord - 0.5;
                return half4(moon * saturate(1.15 - dot(d, d) * 2.2), 1);
            }
            ENDHLSL }

        Pass { Name "Cartoon"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag (Varyings i) : SV_Target
            {
                float2 t = (1.0 / max(_ScreenParams.xy, 1)) * 1.5;
                float3 c = src(i.texcoord);
                float lx = luma(src(i.texcoord + float2(t.x, 0))) - luma(src(i.texcoord - float2(t.x, 0)));
                float ly = luma(src(i.texcoord + float2(0, t.y))) - luma(src(i.texcoord - float2(0, t.y)));
                float edge = saturate(1 - smoothstep(0.12, 0.3, sqrt(lx * lx + ly * ly)));
                // Flat bands of light, but always in the right colour: splitting red, green and blue
                // separately turned dark wood red and green.
                float3 g = sqrt(saturate(c));
                float l = max(luma(g), 0.001);
                float3 bands = g * max(floor(l * 6 + 0.5), 0.6) / (6 * l);
                bands = saturate(lerp(luma(bands).xxx, bands, 1.35));
                return half4(bands * bands * edge, 1);
            }
            ENDHLSL }

        Pass { Name "ColorBlindFriendly"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag (Varyings i) : SV_Target
            {
                float3 c = src(i.texcoord);
                float3x3 sim = float3x3(0.625, 0.375, 0.0, 0.700, 0.300, 0.0, 0.000, 0.300, 0.700);
                float3 err = c - mul(sim, c);
                float3 fix = float3(0, err.r * 0.7 + err.g, err.r * 0.7 + err.b);
                return half4(saturate(c + fix), 1);
            }
            ENDHLSL }

        Pass { Name "Vintage"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag (Varyings i) : SV_Target
            {
                float3 c = src(i.texcoord);
                float3 sepia = float3(dot(c, float3(0.393, 0.769, 0.189)), dot(c, float3(0.349, 0.686, 0.168)), dot(c, float3(0.272, 0.534, 0.131)));
                float2 d = i.texcoord - 0.5;
                return half4(lerp(sepia, float3(0.95, 0.9, 0.8), 0.08) * saturate(1.1 - dot(d, d) * 1.6), 1);
            }
            ENDHLSL }

        Pass { Name "Retro"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag (Varyings i) : SV_Target
            {
                float rows = 240.0;
                float cols = rows * (_ScreenParams.x / max(_ScreenParams.y, 1));
                float2 uv = (floor(i.texcoord * float2(cols, rows)) + 0.5) / float2(cols, rows);
                float3 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).rgb;
                c = floor(sqrt(saturate(c)) * 8 + 0.5) / 8;
                return half4(c * c, 1);
            }
            ENDHLSL }

        // Low sun from the top left, warm grass, long shadows.
        Pass { Name "GoldenHour"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag (Varyings i) : SV_Target
            {
                float3 c = saturate(src(i.texcoord));
                float l = luma(c);
                c = float3(c.r * 1.16 + c.g * 0.34, c.g * 0.80 + c.r * 0.08, c.b * 0.62 + c.r * 0.05);
                c *= 1.0 - (1.0 - smoothstep(0.0, 0.30, l)) * float3(0.06, 0.24, 0.0);
                float2 d = i.texcoord - float2(0.06, 1.02);
                float sun = saturate(1.0 - length(d * float2(1.0, 0.8)) * 0.95);
                c = 1.0 - (1.0 - saturate(c)) * (1.0 - float3(1.0, 0.46, 0.18) * sun * sun * 0.50);
                float2 e = i.texcoord - 0.5;
                return half4(c * saturate(1.06 - dot(e, e) * 0.9), 1);
            }
            ENDHLSL }

        // Sharp in the middle, soft all round, and everything glows a bit.
        Pass { Name "Dreamy"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag (Varyings i) : SV_Target
            {
                float2 e = i.texcoord - 0.5, wide = float2(_ScreenParams.y / max(_ScreenParams.x, 1), 1.0);
                float away = length(e * float2(1.0, 1.1));
                float3 c = saturate(src(i.texcoord)), soft = c;
                float reach = lerp(0.006, 0.016, smoothstep(0.20, 0.60, away)), total = 1.0;
                [unroll] for (int k = 0; k < 20; k++)
                {
                    float a = k * 2.399963, r = sqrt((k + 0.5) / 20.0);
                    soft += saturate(src(i.texcoord + float2(cos(a), sin(a)) * r * reach * wide));
                    total += 1.0;
                }
                soft /= total;
                c = lerp(c, soft, smoothstep(0.24, 0.52, away));
                c = 1.0 - (1.0 - c) * (1.0 - soft * float3(0.30, 0.25, 0.32));
                return half4(lerp(c, c * float3(1.03, 0.98, 1.04) + 0.015, 0.8), 1);
            }
            ENDHLSL }

        // Mint grass, pink skies.
        Pass { Name "Bubblegum"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag (Varyings i) : SV_Target
            {
                float3 c = saturate(src(i.texcoord));
                float l = luma(c);
                float green = saturate((c.g - max(c.r, c.b)) * 3.2), blue = saturate((c.b - c.r) * 3.0);
                c = lerp(c, (l * float3(0.55, 1.45, 1.05) + float3(0.02, 0.05, 0.045)) * 0.8 + c * 0.2, green);
                c = lerp(c, l * float3(1.30, 0.86, 1.12) + float3(0.06, 0.0, 0.05), blue);
                return half4(saturate(c * float3(1.08, 0.99, 1.06) + float3(0.020, 0.006, 0.018)), 1);
            }
            ENDHLSL }

        // Found at the back of a drawer.
        Pass { Name "OldPhoto"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag (Varyings i) : SV_Target
            {
                float l = saturate((luma(saturate(src(i.texcoord))) - 0.012) * 1.12);
                float3 t = float3(0.020, 0.010, 0.006) + pow(max(l, 0.0001).xxx, float3(0.80, 1.0, 1.32)) * float3(0.93, 0.80, 0.60);
                float2 e = i.texcoord - 0.5;
                return half4(t * saturate(1.10 - dot(e, e) * 1.7), 1);
            }
            ENDHLSL }
    }
    Fallback Off
}
