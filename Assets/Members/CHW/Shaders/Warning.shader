// 한 도트 단위로 두께를 유지한다. 바깥 테두리가 판정 경계이고 안쪽만 움직인다.
Shader "CellGame/Warning"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Shape ("Half length, radius, progress, mark", Vector) = (0, 20, 0, 0)
        _Ink ("Ink", Color) = (1, 0.1, 0.08, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            CBUFFER_START(UnityPerMaterial)
                float4 _Shape;
                half4 _Ink;
            CBUFFER_END
            struct Vertex { float3 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Pixel { float4 pos : SV_POSITION; float2 at : TEXCOORD0; };

            Pixel Vert(Vertex v)
            {
                Pixel o;
                o.pos = TransformObjectToHClip(v.pos);
                o.at = (v.uv * 2.0 - 1.0) * float2(_Shape.x + _Shape.y, _Shape.y);
                return o;
            }

            half4 Frag(Pixel i) : SV_Target
            {
                float len = _Shape.x, r = _Shape.y, t = _Shape.z, mark = _Shape.w;
                float2 p = i.at;
                float d = length(float2(max(abs(p.x) - len, 0.0), p.y));
                clip(r - d);
                float stroke = clamp(r * 0.105, 1.15, 2.0);
                float edge = step(r - stroke, d);
                float peak = smoothstep(0.74, 1.0, t);
                float wave = 0.5 - 0.5 * cos(6.283185 * t * (1.0 + 1.5 * t));
                float fill = 1.0 - smoothstep(r * t - 0.6, r * t + 0.6, d);
                float detail = 0.0;
                if (mark < 0.5) // 폭발
                {
                    detail = step(abs(d - r * t), 0.8) * 0.65;
                }
                else if (mark < 1.5) // 돌진 방향으로 흐르는 갈매기표와 점
                {
                    float spacing = clamp(r * 1.7, 15.0, 34.0);
                    float x = (frac((p.x + len) / spacing - 2.0 * t + 0.5) - 0.5) * spacing;
                    float arrow = step(abs(x + abs(p.y) * 0.72), 1.25) * step(abs(p.y), min(r * 0.48, 6.0));
                    float bead = step(length(float2(x - spacing * 0.32, p.y)), 1.45);
                    detail = max(arrow, bead) * step(d, r - 2.0);
                }
                else if (mark < 2.5) // 착지
                {
                    detail = step(abs(d - r * (1.0 - t)), 1.15);
                    fill = 1.0 - fill;
                }
                else // 조준선
                {
                    detail = step(d, 0.65 + peak) * (0.65 + peak * 0.35);
                }
                // 밝은 혈관을 가로지를 때도 외곽이 묻히지 않도록 안쪽 한 도트를 어둡게 막는다.
                float keyline = step(5.0, r) * step(r - stroke - 1.2, d) * (1.0 - edge);
                half3 ink = lerp(_Ink.rgb, half3(0.84, 0.02, 0.035), 0.65);
                ink = lerp(ink, half3(1.0, 0.40, 0.25), detail * 0.8);
                ink = lerp(ink, half3(1.0, 0.055, 0.065) + half3(0.0, 0.20, 0.13) * (0.30 * wave + peak), edge);
                ink = lerp(ink, half3(0.036, 0.003, 0.008), keyline);
                float alpha = max(0.10 + fill * 0.19 + peak * 0.10, max(0.84 * detail, edge * 0.97));
                alpha = max(alpha, keyline * 0.9);
                return half4(ink, alpha);
            }
            ENDHLSL
        }
    }
}
