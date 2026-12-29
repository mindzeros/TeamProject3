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

            float2 Hash2(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }
            float Hash(float2 p) { return frac(sin(dot(p, float2(41.3, 289.1))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x), lerp(Hash(i + float2(0,1)), Hash(i + float2(1,1)), f.x), f.y);
            }

            // d: 세포핵까지 거리, wall: 세포막까지 거리, id: 세포마다 다른 값, side: 가장 가까운 막이 있는 방향
            struct Tile { float d; float wall; float id; float2 side; float2 toCore; };
            Tile Cells(float2 p, float time)
            {
                float2 n = floor(p), f = frac(p);
                float2 best = 0, bestCell = 0;
                float d1 = 8;
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    float2 g = float2(x, y);
                    float2 r = g + 0.5 + 0.36 * sin(time + 6.2831 * Hash2(n + g)) - f;
                    float d = dot(r, r);
                    if (d < d1) { d1 = d; best = r; bestCell = n + g; }
                }
                Tile o;
                o.wall = 8;
                o.side = 0;
                for (int j = -2; j <= 2; j++)
                for (int k = -2; k <= 2; k++)
                {
                    float2 g = float2(k, j) + bestCell - n;
                    float2 r = g + 0.5 + 0.36 * sin(time + 6.2831 * Hash2(n + g)) - f;
                    if (dot(best - r, best - r) <= 0.0001) continue;
                    float2 across = normalize(r - best);
                    float e = dot(0.5 * (best + r), across);
                    if (e < o.wall) { o.wall = e; o.side = across; }
                }
                o.d = sqrt(d1);
                o.id = Hash(bestCell);
                o.toCore = best;
                return o;
            }

            // 맵마다 무늬 크기와 결이 다르다: 결 방향으로 눌러서 읽으면 그 방향으로 길쭉한 조직이 된다
            float2 Grain(float2 p)
            {
                float amount = length(_Stretch.xy);
                if (amount > 0.001) { float2 dir = _Stretch.xy / amount; p -= dir * dot(p, dir) * min(amount, 0.85); }
                return p / max(_Scale, 0.1);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 w = i.world;
                float2 cam = Grain(_WorldSpaceCameraPos.xy);
                float2 g = Grain(w);
                float2 light = normalize(float2(-0.6, 0.8));
                float2 warp = float2(Noise(g * 0.2 + t * 0.02), Noise(g * 0.2 + 40 - t * 0.017)) - 0.5;

                // 1. 맨 뒤: 천천히 따라오는 큰 조직. 두 색뿐이다
                float2 deep = g * 0.55 + cam * 0.45;
                Tile far = Cells(deep * 0.15 + warp * 0.6, t * 0.04);
                half3 c = lerp(_Dark.rgb, _Mid.rgb, 0.10);
                c = lerp(c, lerp(_Dark.rgb, _Mid.rgb, 0.30 + 0.12 * step(0.5, far.id)), step(0.10, far.wall));

                // 2. 가운데: 세포막. 빛 쪽 면은 밝고 반대쪽은 어두워서 도톰해 보인다
                float2 q = (g * 0.94 + cam * 0.06) * 0.25 + warp * 0.5;
                Tile near = Cells(q, t * 0.07);
                float thick = (0.030 + 0.022 * near.id) * _LineWidth;
                float lit = dot(near.side, light);
                float wall = step(near.wall, thick);
                float shade = step(near.wall, thick * 2.6) * (1 - wall) * step(lit, 0.1);
                c = lerp(c, _Dark.rgb, shade * 0.75);
                half3 wallColor = lerp(_Mid.rgb, _Line.rgb, lit > 0.35 ? 0.14 : lit > -0.4 ? 0.34 : 0.58);
                c = lerp(c, wallColor, wall);

                // 3. 막을 타고 흐르는 피: 심장 박동에 맞춰 밝은 덩어리가 지나간다
                float2 along = float2(-near.side.y, near.side.x);
                along *= sign(along.x + 0.001);
                float flow = frac(dot(q, along) * 0.55 - t * 0.16 + near.id);
                float blood = wall * step(near.wall, thick * 0.55) * step(flow, 0.10 + 0.10 * _Pulse);
                c = lerp(c, _Line.rgb * 1.15, blood * 0.85);

                // 4. 세포핵: 어두운 원과 빛 받는 초승달
                float size = 0.10 + near.id * 0.06;
                float has = step(0.45, near.id);
                float core = step(near.d, size) * has;
                float moon = core * step(size * 0.92, length(near.toCore + light * size * 0.42) ) ;
                c = lerp(c, lerp(_Dark.rgb, _Mid.rgb, 0.12), core);
                c = lerp(c, lerp(_Dark.rgb, _Mid.rgb, 0.72), moon);

                // 맵 바깥: 겹겹이 쌓인 두꺼운 벽
                float angle = atan2(w.y, w.x);
                float d = length(w) - _ArenaRadius + (Noise(w * 0.45) - 0.5) * 1.4 + sin(angle * 26 + t * 0.5) * 0.14;
                float layer = frac(d * 0.42 - t * 0.03 + Noise(w * 0.3 + 9) * 0.5);
                float fade = d < 2.5 ? 1 : d < 5.5 ? 0.62 : d < 8 ? 0.34 : 0.12;
                half3 flesh = lerp(_Dark.rgb, layer < 0.3 && d < 8 ? lerp(_Mid.rgb, _Line.rgb, 0.45) : _Mid.rgb, fade);
                c = lerp(c, _Dark.rgb * 0.8, step(-1.1, d) * 0.7);
                c = lerp(c, flesh, step(0, d));
                c = lerp(c, lerp(_Mid.rgb, _Line.rgb, 0.8 + 0.2 * _Pulse), step(abs(d - 0.16), 0.16));

                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
