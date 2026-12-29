// 굵은 글꼴을 작은 도트로 줄이면 획이 뭉친다. 도트 한 칸이 글자로 얼마나 찼는지 재서, 거의 다 찬 칸만 찍는다.
Shader "CellGame/DotFont"
{
    Properties
    {
        [HideInInspector] _MainTex ("Font", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        _Cut ("Cut", Range(0.1, 0.95)) = 0.7
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct Attributes { float3 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 at : TEXCOORD1; };

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST, _Color, _ClipRect;
                float _Cut;
            CBUFFER_END
            float _CellGameDot;

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                o.color = v.color * _Color;
                o.at = v.positionOS.xy;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float s = max(1, _CellGameDot) / 3.0;
                float2 u = ddx(i.uv) * s, v = ddy(i.uv) * s;
                float full = 0;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                        full += SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv + u * x + v * y, 0).a;
                half4 c = i.color;
                #ifdef UNITY_UI_CLIP_RECT
                    float2 inside = step(_ClipRect.xy, i.at) * step(i.at, _ClipRect.zw);
                    c.a *= inside.x * inside.y;
                #endif
                clip(full / 9.0 - _Cut);
                return c;
            }
            ENDHLSL
        }
    }
}
