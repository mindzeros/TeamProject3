// 메뉴 뒤에 깔리는 조직. 전투 배경과 같은 무늬를 화면 도트 좌표로 그린다.
// 맵을 고를 때는 화면이 두꺼운 세포막으로 갈라져 조직이 셋까지 나란히 보인다.
Shader "CellGame/TissueUi"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        _Size ("Size", Vector) = (640,360,0,0)
        _Border ("Borders", Vector) = (9999,9999,0,0)
        _Clock ("Clock", Vector) = (0,0,0,0)
        _Dim ("Dim", Vector) = (0,0,0,0)
        _Zoom ("Zoom", Float) = 1.2
        _Pale ("Pale", Float) = 0
        _Dark0 ("Dark 0", Color) = (0,0,0,1)
        _Mid0 ("Mid 0", Color) = (0,0,0,1)
        _Vein0 ("Vein 0", Color) = (0,0,0,1)
        _Grain0 ("Grain 0", Vector) = (0,0,1,1)
        _Dark1 ("Dark 1", Color) = (0,0,0,1)
        _Mid1 ("Mid 1", Color) = (0,0,0,1)
        _Vein1 ("Vein 1", Color) = (0,0,0,1)
        _Grain1 ("Grain 1", Vector) = (0,0,1,1)
        _Dark2 ("Dark 2", Color) = (0,0,0,1)
        _Mid2 ("Mid 2", Color) = (0,0,0,1)
        _Vein2 ("Vein 2", Color) = (0,0,0,1)
        _Grain2 ("Grain 2", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Dots.hlsl"
            #include "Tissue.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST, _Color, _Size, _Border, _Clock, _Dim;
                half4 _Dark0, _Mid0, _Vein0, _Dark1, _Mid1, _Vein1, _Dark2, _Mid2, _Vein2;
                float4 _Grain0, _Grain1, _Grain2;
                float _Zoom, _Pale;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                return o;
            }

            TissueLook Look(half4 dark, half4 mid, half4 vein, float4 grain)
            {
                TissueLook l;
                l.dark = dark.rgb;
                l.mid = mid.rgb;
                l.vein = vein.rgb;
                l.stretch = grain.xy;
                l.scale = grain.z;
                l.width = grain.w;
                return l;
            }

            // 갈라진 막의 구불거림. TissueGraphic.Bend와 똑같아야 눌린 곳과 보이는 곳이 맞는다
            float Bend(float2 p, float which)
            {
                return 9 * sin(p.y * 0.045 + 1.3 + which * 2.1) + 5 * sin(p.y * 0.093 + 0.4 - which * 1.2) + 2.5 * sin(p.x * 0.06 + p.y * 0.05) + (p.y - 180) * (which < 0.5 ? 0.16 : -0.16);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                int2 cell = DotCell(i.positionCS.xy);
                float gate = DotGate(cell);
                // 가운데가 (320, 180)이고 아래로 갈수록 커지는 도트 좌표
                float2 p = floor((float2(i.uv.x, 1 - i.uv.y) - 0.5) * _Size.xy) + 0.5 + float2(320, 180);

                float a = p.x + Bend(p, 0) - _Border.x, b = p.x + Bend(p, 1) - _Border.y;
                int at = a < 0 ? 0 : b < 0 ? 1 : 2;
                TissueLook look = Look(_Dark0, _Mid0, _Vein0, _Grain0);
                float t = _Clock.x, dim = _Dim.x;
                if (at == 1) { look = Look(_Dark1, _Mid1, _Vein1, _Grain1); t = _Clock.y; dim = _Dim.y; }
                if (at == 2) { look = Look(_Dark2, _Mid2, _Vein2, _Grain2); t = _Clock.z; dim = _Dim.z; }

                float2 seed = float2(3.7 + at * 13.1, 8.2 - at * 7.3);
                float2 world = float2(p.x - 320, 180 - p.y) / (18 * _Zoom) + seed;
                half3 c = Tissue(look, world, seed, t, 0, gate);
                c = lerp(c, dot(c, half3(0.3, 0.59, 0.11)) * half3(1.35, 0.8, 0.8), _Pale) * (1 - dim);

                // 이웃한 조직 사이의 두꺼운 막. 양쪽이 제 색의 막을 한 겹씩 갖는다
                float near = abs(a) < abs(b) ? a : b, d = abs(near);
                float deep = saturate(1 - (d - 8) / 26) * 0.95;
                c = lerp(c, look.dark * 0.4, step(gate, deep));
                if (d < 8.2)
                {
                    float tone = near < 0 ? saturate((d - 1) / 6) : saturate(1.15 - (d - 1) / 5);
                    c = lerp(look.mid, look.vein, tone > gate ? 0.62 : 0.12);
                    if (d < 1 || d > 7) c = half3(0.006, 0.002, 0.003);
                }
                return half4(Lens(c, cell, gate), 1);
            }
            ENDHLSL
        }
    }
}
