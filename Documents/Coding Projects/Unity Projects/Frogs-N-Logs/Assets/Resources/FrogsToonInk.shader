// FrogsToonInk.shader (Dec 2026, Storybook look): the cartoon shader plus a thin ink outline,
// like the drawings in a picture book. Only for characters, logs and flies (StoryModel.cs), so
// the hundreds of plants don't pay for a second pass.
Shader "Frogs/ToonInk"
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
        _InkWidth ("Ink outline width", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        UsePass "Frogs/Toon/FORWARDLIT"
        UsePass "Frogs/Toon/SHADOWCASTER"
        Pass
        {
            Name "Ink"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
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
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; half fog : TEXCOORD0; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(i.normalOS);
                // About a pixel and a half thick from any distance, but never chunky up close.
                float width = clamp(distance(ws, _WorldSpaceCameraPos) * 0.0016, 0.004, 0.045) * _InkWidth;
                o.positionCS = TransformWorldToHClip(ws + n * width);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag (Varyings i) : SV_Target { return half4(MixFog(_InkColor.rgb, i.fog), 1); }
            ENDHLSL
        }
    }
    Fallback Off
}
