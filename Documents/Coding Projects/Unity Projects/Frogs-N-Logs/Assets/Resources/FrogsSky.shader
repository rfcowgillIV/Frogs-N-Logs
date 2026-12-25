// FrogsSky.shader (Dec 2026, Storybook look): a painted sky for the start screen and the low
// camera views - a soft gradient, puffy drifting clouds, and stars with a big moon at Night.
// Colours come from Storybook.cs, one set for each level.
Shader "Frogs/Sky"
{
    Properties { }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            Name "Sky"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FrogsStory.hlsl"
            half4 _FrogsSkyTop, _FrogsSkyLow, _FrogsSkyCloud; // cloud alpha = how cloudy
            float4 _FrogsSkyNight;                            // stars, moon, 0, 0

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.dir = i.positionOS.xyz;
                return o;
            }
            float Puffs (float2 p) { return StoryNoise(p * 1.1) * 0.55 + StoryNoise(p * 2.6 + 3.7) * 0.30 + StoryNoise(p * 5.7 + 9.1) * 0.15; }
            half4 frag (Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                half3 col = lerp(_FrogsSkyLow.rgb, _FrogsSkyTop.rgb, smoothstep(0.0, 0.45, up));
                // clouds: flattened puffs that drift slowly round
                float around = atan2(d.x, d.z);
                float2 p = float2(around * 3.2 + _Time.y * 0.006, up * 9.0);
                float puff = Puffs(p);
                // Due south the two ends of the sky meet: fade one into the other, or the clouds are cut
                // off by a straight line.
                float seam = saturate((around - 2.44) / 0.70);
                if (seam > 0.0) puff = lerp(puff, Puffs(p - float2(6.2831853 * 3.2, 0.0)), smoothstep(0.0, 1.0, seam));
                float band = smoothstep(0.02, 0.10, up) * smoothstep(0.62, 0.22, up);
                half cloud = smoothstep(0.50, 0.60, puff * lerp(0.75, 1.0, band)) * band * _FrogsSkyCloud.a;
                half under = smoothstep(0.50, 0.78, puff);
                col = lerp(col, lerp(_FrogsSkyCloud.rgb * half3(0.88, 0.94, 1.0), _FrogsSkyCloud.rgb, under), cloud);
                // stars and a moon
                float2 cell = float2(around * 26.0, d.y * 40.0), id = floor(cell);
                float star = step(0.93, StoryHash(id)) * smoothstep(0.16, 0.02, length(frac(cell) - 0.5)) * (0.6 + 0.4 * sin(_Time.y * 2.0 + StoryHash(id + 5.0) * 6.28));
                col += star * _FrogsSkyNight.x * (1.0 - cloud) * smoothstep(0.03, 0.2, up);
                float m = distance(d, normalize(float3(-0.40, 0.30, 0.86)));
                col = lerp(col, half3(1.0, 0.97, 0.84), smoothstep(0.105, 0.098, m) * _FrogsSkyNight.y);
                col += half3(0.45, 0.52, 0.70) * saturate(1.0 - m * 2.2) * saturate(1.0 - m * 2.2) * 0.55 * _FrogsSkyNight.y;
                return half4(max(col, 0.0), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
