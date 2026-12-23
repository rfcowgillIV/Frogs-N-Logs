// FrogsStoryOverlay.shader (Dec 2026, Storybook look): two soft see-through effects.
//   _Mode 0  a shadow painted on the ground (the eagle's, StoryEagle.cs)
//   _Mode 1  sunbeams slanting across the view (StoryLight.cs)
Shader "Frogs/StoryOverlay"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Color", Color) = (0, 0, 0, 0.5)
        _Mode ("0 shadow, 1 sunbeams", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Blend", Float) = 10
        [Enum(UnityEngine.Rendering.CompareFunction)] _Test ("Depth test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-5" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Overlay"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha [_Dst]
            ZWrite Off
            ZTest [_Test]
            Cull Off
            Offset -2, -2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Mode;
                float _Dst;
                float _Test;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                if (_Mode < 0.5) return half4(_BaseColor.rgb, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a);
                // Beams fan out from beyond the top left corner.
                float2 d = i.uv - float2(-0.15, 1.30);
                float angle = atan2(d.x, -d.y) * 9.0, t = _Time.y * 0.12;
                float beams = (sin(angle * 2.1 + t) * 0.5 + 0.5) * (sin(angle * 3.7 - t * 1.6 + 1.7) * 0.5 + 0.5);
                float fade = saturate(1.25 - length(d) * 0.82);
                return half4(_BaseColor.rgb, smoothstep(0.12, 0.85, beams) * fade * fade * _BaseColor.a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
