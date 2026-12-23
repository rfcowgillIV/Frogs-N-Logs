// FrogsGrass.shader (Dec 2026, Storybook look): blades of grass that sway in the wind, part
// around the frog and flatten under rolling logs. One plain opaque pass (StoryGrass.cs).
// Vertex colour: r = how far up the blade (0 root, 1 tip), g = random, b = dry or fresh.
Shader "Frogs/Grass"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        Pass
        {
            Name "Grass"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "FrogsStory.hlsl"
            half4 _FrogsGrassLow, _FrogsGrassHigh, _FrogsGrassDry;
            float4 _FrogsGrassShape; // height scale, wind strength, wind speed, 0

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 data : TEXCOORD0; float3 positionWS : TEXCOORD1; half fog : TEXCOORD2; };

            Varyings vert (Attributes i)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                float up = i.color.r;
                float2 root = ws.xz;
                float t = _Time.y * _FrogsGrassShape.z;
                // gusts roll across the meadow
                float gust = sin(root.x * 0.35 + root.y * 0.22 + t) * 0.6 + sin(root.x * 0.9 - t * 1.7 + i.color.g * 6.28) * 0.4;
                float2 bend = float2(0.13, 0.07) * gust * _FrogsGrassShape.y;
                float flat_ = 0.0;
                for (int k = 0; k < 8; k++)
                {
                    float4 p = _FrogsPushers[k];
                    if (p.w <= 0.0) continue;
                    float2 d = root - p.xz;
                    float len = max(length(d), 0.001);
                    float push = saturate(1.0 - len / p.w);
                    push *= push;
                    bend += d / len * push * 0.45;
                    flat_ = max(flat_, push);
                }
                ws.xz += bend * up * up;
                float mown = _FrogsMownOn > 0.0 ? SAMPLE_TEXTURE2D_LOD(_FrogsMown, sampler_FrogsMown, root * _FrogsMownOn + 0.5, 0).r : 0.0;
                flat_ = max(flat_, mown * 0.78);
                // alpha = this blade's height in metres: shorten it for snow, flatten it under logs
                ws.y -= up * i.color.a * (1.0 - _FrogsGrassShape.x * (1.0 - flat_ * 0.85));
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.data = i.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half up = i.data.r;
                half3 tip = lerp(_FrogsGrassHigh.rgb, _FrogsGrassDry.rgb, i.data.b);
                half3 col = lerp(_FrogsGrassLow.rgb, tip, up) * (0.86 + 0.28 * i.data.g);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half lit = l.shadowAttenuation;
                half3 ramp = lerp(half3(0.47, 0.52, 0.67), half3(1.05, 1.0, 0.92), lit) * StoryDapple(i.positionWS.xz);
                col = col * (l.color * ramp * 0.9 + SampleSH(half3(0, 1, 0)) * 0.55);
                return half4(MixFog(StoryLamps(i.positionWS, col), i.fog), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
