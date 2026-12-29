// 화면 전환용 조리개. _Open 1이면 완전히 열림, 0이면 완전히 닫힘.
Shader "CellGame/UiIris"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Color", Color) = (0.06,0.015,0.02,1)
        _Edge ("Edge", Color) = (0.70,0.13,0.16,1)
        _Open ("Open", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            half4 _Color, _Edge;
            float _Open;

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv - 0.5;
                p.x *= _ScreenParams.x / _ScreenParams.y;
                float a = atan2(p.y, p.x) + _Open * 1.4;
                // 여덟 장의 날개가 만드는 살짝 각진 원
                float seg = 6.28318 / 8;
                float blade = cos(frac(a / seg) * seg - seg * 0.5);
                float r = length(p) * lerp(blade, 1, 0.45);
                float hole = _Open * 1.12;
                float solid = smoothstep(hole - 0.004, hole + 0.004, r);
                float edge = smoothstep(hole + 0.03, hole, r) * solid * step(0.001, _Open);
                return half4(lerp(_Color.rgb, _Edge.rgb, edge * 0.8), solid);
            }
            ENDHLSL
        }
    }
}
