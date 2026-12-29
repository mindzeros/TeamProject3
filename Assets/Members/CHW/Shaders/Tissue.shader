// 현미경 배경. 세 겹을 서로 다른 속도로 움직여서 깊이를 만든다: 흐린 큰 조직 → 얇은 세포막 → 막을 타고 흐르는 피.
// 색은 전부 단계로 끊어서, 도트 처리를 지나도 얼룩이 남지 않는다. 월드 좌표로 그린다.
Shader "CellGame/Tissue"
{
    Properties
    {
        _Dark ("Dark", Color) = (0.10,0.02,0.03,1)
        _Mid ("Mid", Color) = (0.33,0.06,0.08,1)
        _Line ("Line", Color) = (0.62,0.16,0.14,1)
        _ArenaRadius ("Arena Radius", Float) = 30
        _Pulse ("Pulse", Range(0,1)) = 0
        _Scale ("Scale", Float) = 1
        _Stretch ("Stretch", Vector) = (0,0,0,0)
        _LineWidth ("Line Width", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Dots.hlsl"
            #include "Tissue.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes { float3 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 world : TEXCOORD0; };

            CBUFFER_START(UnityPerMaterial)
                half4 _Dark;
                half4 _Mid;
                half4 _Line;
                float _ArenaRadius;
                float _Pulse;
                float _Scale;
                float4 _Stretch;
                float _LineWidth;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(w);
                o.world = w.xy;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                int2 cell = DotCell(i.positionCS.xy);
                float gate = DotGate(BackdropCell(i.positionCS.xy));
                float t = _Time.y;
                float2 w = i.world;
                TissueLook look;
                look.dark = _Dark.rgb;
                look.mid = _Mid.rgb;
                look.vein = _Line.rgb;
                look.stretch = _Stretch.xy;
                look.scale = _Scale;
                look.width = _LineWidth;
                half3 c = Tissue(look, w, _WorldSpaceCameraPos.xy, t, _Pulse, gate);

                // 맵 바깥: 겹겹이 쌓인 두꺼운 벽
                float angle = atan2(w.y, w.x);
                float d = length(w) - _ArenaRadius + (Noise(w * 0.45) - 0.5) * 1.4 + sin(angle * 26 + t * 0.5) * 0.14;
                float layer = frac(d * 0.42 - t * 0.03 + Noise(w * 0.3 + 9) * 0.5);
                float fade = d < 2.5 ? 1 : d < 5.5 ? 0.62 : d < 8 ? 0.34 : 0.12;
                half3 flesh = lerp(_Dark.rgb, layer < 0.3 && d < 8 ? lerp(_Mid.rgb, _Line.rgb, 0.45) : _Mid.rgb, fade);
                c = lerp(c, _Dark.rgb * 0.8, step(-1.1, d) * 0.7);
                c = lerp(c, flesh, step(0, d));
                c = lerp(c, lerp(_Mid.rgb, _Line.rgb, 0.8 + 0.2 * _Pulse), step(abs(d - 0.16), 0.16));

                return half4(Lens(c, cell, gate), 1);
            }
            ENDHLSL
        }
    }
}
