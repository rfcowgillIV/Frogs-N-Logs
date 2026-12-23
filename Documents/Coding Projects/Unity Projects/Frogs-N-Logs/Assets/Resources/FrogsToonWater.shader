// FrogsToonWater.shader (Nov 2026): cartoon pond water for URP. Replaces the 2017 Standard
// Assets water, which drew the whole scene two extra times per frame for reflections.
// This is one cheap pass: a deep-to-shallow colour gradient, drifting ripple bands, little
// sparkles and soft waves - no extra cameras at all.
Shader "Frogs/ToonWater"
{
    Properties
    {
        _ShallowColor ("Shallow", Color) = (0.30, 0.86, 0.80, 0.50)
        _DeepColor ("Deep", Color) = (0.02, 0.44, 0.60, 0.93)
        _RippleColor ("Ripples", Color) = (0.88, 0.97, 1, 0.9)
        _RippleScale ("Ripple size", Float) = 1.3
        _Speed ("Speed", Float) = 0.6
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ToonWater"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _RippleColor;
                float _RippleScale;
                float _Speed;
            CBUFFER_END

            #include "FrogsStory.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half fog : TEXCOORD1; };

            Varyings vert (Attributes i)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                ws.y += 0.012 * sin(ws.x * 0.7 + _Time.y * _Speed * 2.0) * cos(ws.z * 0.6 + _Time.y * _Speed * 1.7);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // Wavy net of light, like sun on the bottom of a stream.
            half Net(float2 p, float t)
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

            half4 frag (Varyings i) : SV_Target
            {
                // Dec 2026 (Storybook look): the water knows how deep it is, so it's clear at the
                // edge with a soft line of foam, and a rich teal in the middle.
                float2 xz = i.positionWS.xz;
                float t = _Time.y * _Speed;
                float depth = _FrogsHeightArea.w > 0.0 ? i.positionWS.y - StoryGround(xz) : 0.4;
                float wob = (StoryNoise(xz * 1.7 + t * 0.5) - 0.5) * 0.03;
                half deep = smoothstep(0.02, 0.24, depth + wob);
                half4 col = lerp(_ShallowColor, _DeepColor, deep);
                float pools = StoryNoise(xz * 0.23 + float2(t * 0.08, -t * 0.05));
                col.rgb *= 0.90 + 0.22 * pools;

                float px = length(fwidth(xz)) * 1.3;                       // metres per pixel
                half fine = saturate(1.5 - px * 9.0);                      // fade detail far away
                half net = Net(xz * _RippleScale * 0.75 + wob * 3.0, t * 1.4) * fine
                         * smoothstep(0.30, 0.78, StoryNoise(xz * 0.55 + t * 0.22)); // comes and goes, like light through leaves
                half foam = 1.0 - smoothstep(0.006, 0.016, abs(depth - 0.020 + wob * 0.35));
                // rings around whatever is splashing about
                half ring = 0.0;
                for (int k = 0; k < 8; k++)
                {
                    float4 p = _FrogsPushers[k];
                    if (p.w <= 0.0) continue;
                    float d = distance(xz, p.xz);
                    ring = max(ring, smoothstep(0.80, 0.98, sin(d * 7.0 - _Time.y * 5.0)) * saturate(1.0 - d / (p.w * 2.1)));
                }
                float2 cell = floor(xz * 3.3);
                half sparkle = step(0.985, StoryHash(cell)) * pow(0.5 + 0.5 * sin(t * 6.0 + StoryHash(cell + 3.1) * 6.28), 3.0)
                             * smoothstep(0.35, 0.10, length(frac(xz * 3.3) - 0.5)) * fine;
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half sky = pow(1.0 - saturate(v.y), 3.0) * 0.45;
                col.rgb = lerp(col.rgb, half3(0.60, 0.86, 0.95), sky * 0.7);
                half glint = saturate(net * 0.13 * (0.4 + 0.6 * deep) + foam * 0.75 + ring * 0.55 + sparkle);
                col.rgb = lerp(col.rgb, _RippleColor.rgb, glint);
                col.a = saturate(lerp(col.a * 0.75, col.a, deep) + glint * 0.35 + sky * 0.3);
                col.a *= smoothstep(-0.002, 0.012, depth + wob * 0.15);      // no hard edge on the bank
                Light l = GetMainLight();
                col.rgb *= lerp(0.6, 1.1, saturate(l.direction.y)) * l.color * lerp(1.0, StoryDapple(xz), 0.5);
                col.rgb = MixFog(col.rgb, i.fog);
                return col;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
