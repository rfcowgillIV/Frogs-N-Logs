// FrogsToon.shader (Nov 2026, rebuilt for URP): the cartoon look for everything in the pond.
// Soft two-tone "cel" shading from the sun, a bright rim around the edges, a little sparkle
// on top, real shadows (cast and received), ambient sky light and fog. Works with textures
// (the frog, trees, rocks) or plain colours (the snake, hats). Leaves use the cutout setting.
// SRP Batcher compatible, so hundreds of plants cost very little.
// Dec 2026 (Storybook look): softer shading with cool shadows, colours painted onto the model
// itself (StoryModel.cs), and a painted ground with sun dapples, sandy banks and bare patches.
Shader "Frogs/Toon"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _Cutoff ("Alpha cutoff (leaves)", Range(0, 1)) = 0
        _Shine ("Shine", Range(0, 1)) = 0.2
        _RimStrength ("Rim light", Range(0, 1)) = 0.25
        _ShadeLevel ("Shadow brightness", Range(0, 1)) = 0.55
        _Recolor ("Skin recolour (alpha = amount)", Color) = (1, 1, 1, 0)
        _VertexTint ("Use the model's painted colours", Range(0, 1)) = 0
        _RecolorGain ("Skin recolour brightness", Float) = 4.2
        _Painterly ("Painted ground", Range(0, 1)) = 0
        _InkColor ("Ink outline", Color) = (0.10, 0.05, 0.025, 1)
        _InkWidth ("Ink outline width", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Cutoff;
            half _Shine;
            half _RimStrength;
            half _ShadeLevel;
            half _Cull;
            half4 _Recolor;
            half4 _InkColor;
            half _VertexTint;
            half _RecolorGain;
            half _Painterly;
            half _InkWidth;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "FrogsStory.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half fog : TEXCOORD3;
                half4 color : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert (Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fog = ComputeFogFactor(p.positionCS.z);
                o.color = half4(SRGBToLinear(saturate(i.color.rgb)), saturate(i.color.a)); // (some plants carry odd vertex colours)
                return o;
            }

            half4 frag (Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                clip(tex.a - _Cutoff);
                tex.rgb *= lerp(half3(1, 1, 1), i.color.rgb, _VertexTint);
                // Skins (Nov 2026): recolour the texture instead of multiplying it, so a dark
                // green frog can really turn pink or gold. Keeps the spots and shading.
                half lum = dot(tex.rgb, half3(0.3, 0.59, 0.11));
                tex.rgb = lerp(tex.rgb, saturate(lum * _RecolorGain) * _Recolor.rgb, _Recolor.a * lerp(1.0, i.color.a, _VertexTint));
                float3 n = normalize(i.normalWS) * (frontFace ? 1 : -1);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half ndl = dot(n, l.direction);
                half lit = smoothstep(-0.04, 0.30, ndl) * l.shadowAttenuation;   // soft storybook edge
                half3 ramp = lerp(half3(0.86, 0.94, 1.22) * _ShadeLevel, half3(1.05, 1.0, 0.92), lit); // cool shade, warm light
                if (_Painterly > 0.0)
                {
                    float2 xz = i.positionWS.xz;
                    // big soft patches of lighter and darker colour, like washes of paint
                    float wash = StoryNoise(xz * 0.11) * 0.6 + StoryNoise(xz * 0.37 + 5.1) * 0.4;
                    half4 paint = _FrogsPaintOn > 0.0 ? SAMPLE_TEXTURE2D(_FrogsPaint, sampler_FrogsPaint, xz * _FrogsPaintOn + 0.5) : half4(0, 0, 0, 0);
                    half grain = 0.86 + 0.28 * StoryNoise(xz * 5.0);
                    // freshly mown stripes
                    if (_FrogsMownOn > 0.0) tex.rgb = lerp(tex.rgb, tex.rgb * half3(1.30, 1.24, 0.95) * (frac(xz.y / 3.0) < 0.5 ? 1.0 : 0.88), SAMPLE_TEXTURE2D(_FrogsMown, sampler_FrogsMown, xz * _FrogsMownOn + 0.5).r);
                    tex.rgb = lerp(tex.rgb, paint.rgb * grain, paint.a);
                    tex.rgb *= lerp(half3(0.74, 0.86, 0.80), half3(1.18, 1.12, 0.92), smoothstep(0.25, 0.75, wash));
                    if (_FrogsHeightArea.w > 0.0)
                    {
                        // sandy, pebbly banks around the water, and a few worn patches of earth
                        float above = i.positionWS.y - _FrogsHeightRange.z;
                        float rough = StoryNoise(xz * 2.6) * 0.10 + StoryNoise(xz * 7.0) * 0.05;
                        half bank = 1.0 - smoothstep(0.016, 0.042, above + (rough - 0.07) * 0.16);
                        half worn = smoothstep(0.84, 0.95, StoryNoise(xz * 0.21 + 31.7) + rough) * 0.55;
                        half pebble = 0.80 + 0.36 * StoryNoise(xz * 9.0);
                        half amount = saturate(max(bank, worn)) * _FrogsShore.a;
                        tex.rgb = lerp(tex.rgb, _FrogsShore.rgb * pebble, amount * _Painterly);
                    }
                    ramp *= StoryDapple(xz);
                }
                half3 ambient = SampleSH(n);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half rim = pow(1.0 - saturate(dot(n, v)), 3.0) * _RimStrength * (0.4 + 0.6 * lit);
                half3 h = normalize(l.direction + v);
                half spec = smoothstep(0.955, 0.985, dot(n, h)) * _Shine * lit;
                half3 col = tex.rgb * (l.color * ramp * 0.9 + ambient * 0.55) + (rim + spec) * l.color;
                col = MixFog(StoryLamps(i.positionWS, col), i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert (Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                float3 positionWS = TransformObjectToWorld(i.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(i.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.positionCS = positionCS;
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a;
                clip(a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
