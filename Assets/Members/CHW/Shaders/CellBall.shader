// 세포를 입체 공으로 그린다. 돌기(3D 방향) → 반투명한 몸 → 안쪽에서 따로 도는 세포핵 순서로 겹친다.
// 전투의 세포와 메뉴의 세포 그림이 같은 셰이더를 쓴다.
Shader "CellGame/CellBall"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
        _CoreTex ("Core", 2D) = "black" {}
        _Inner ("Inner", Color) = (0.5,0.9,1,1)
        _Outer ("Outer", Color) = (0.8,0.25,0.3,1)
        _Spike ("Spike", Color) = (1,0,0,1)
        _SpikeShape ("Spike count, length, width, tip", Vector) = (0,0.3,0.08,1.2)
        _Rot0 ("Rot0", Vector) = (1,0,0,0)
        _Rot1 ("Rot1", Vector) = (0,1,0,0)
        _Rot2 ("Rot2", Vector) = (0,0,1,0)
        _Lag ("Core lag", Vector) = (0,0,0,0)
        _Bulge ("Bulge", Vector) = (0,0,0,0)
        _Flash ("Flash", Color) = (1,1,1,0)
        _RimColor ("Rim", Color) = (1,1,1,0)
        _Wobble ("Wobble", Float) = 0.03
        _Phase ("Phase", Float) = 0
        _Infect ("Infect", Range(0,1)) = 0
        _Gaze ("Small glint for eyes", Range(0,1)) = 0
        _Boost ("Brightness", Float) = 1
        _Clock ("Menu clock", Float) = 0
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _ClipRect ("Clip", Vector) = (-32767,-32767,32767,32767)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Dots.hlsl"
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ CELL_PORTRAIT
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; float2 local : TEXCOORD1; nointerpolation float2 center : TEXCOORD2; };

            TEXTURE2D(_CoreTex); SAMPLER(sampler_CoreTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Inner, _Outer, _Spike, _Flash, _RimColor, _Color;
                float4 _SpikeShape, _Rot0, _Rot1, _Rot2, _Lag, _Bulge, _ClipRect;
                float _Wobble, _Phase, _Infect, _Gaze, _Boost, _Clock;
            CBUFFER_END

            // CellVisual.SpriteFill과 같은 값
            #define FILL 0.78

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                o.local = v.positionOS.xy;
                #if defined(CELL_PORTRAIT)
                    o.color = v.color;
                    o.center = 0;
                #else
                    o.color = v.color * _Color * unity_SpriteColor;
                    float4 mid = TransformObjectToHClip(float3(0, 0, 0));
                    float2 at = mid.xy / mid.w * 0.5 + 0.5;
                    #if UNITY_UV_STARTS_AT_TOP
                        at.y = 1 - at.y;
                    #endif
                    o.center = at * _ScaledScreenParams.xy;
                #endif
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x), lerp(Hash(i + float2(0,1)), Hash(i + float2(1,1)), f.x), f.y);
            }

            static float gate = 0.5;

            // 빛을 네 단계로 끊는다. 단계가 바뀌는 곳은 점무늬로 이어진다
            float Band(float3 n)
            {
                float d = saturate(dot(n, normalize(float3(-0.48, 0.62, 0.62))) * 0.62 + 0.38);
                float b = min(3, floor(d * 4 + (gate - 0.5) * 0.9));
                return b < 1 ? 0.38 : b < 2 ? 0.66 : b < 3 ? 1.0 : 1.3;
            }

            // 공 표면의 한 점을 세포핵 그림의 좌표로 바꾼다. 앞뒤 반구가 옆선에서 이어진다
            half4 Core(float3 n)
            {
                float polar = acos(clamp(abs(n.z), 0, 1)) / 1.5707963;
                float2 dir = n.xy / max(length(n.xy), 0.0001);
                return SAMPLE_TEXTURE2D_LOD(_CoreTex, sampler_CoreTex, dir * polar * 0.5 + 0.5, 0);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                #if defined(UNITY_UI_CLIP_RECT)
                    float2 inClip = step(_ClipRect.xy, i.local) * step(i.local, _ClipRect.zw);
                    clip(inClip.x * inClip.y - 0.5);
                #endif

                // 점무늬는 세포에 붙어서 같이 움직인다. 화면에 붙이면 세포가 지나갈 때마다 어른거린다
                gate = DotGate(DotCell(i.positionCS.xy) - DotCell(i.center));

                #if defined(CELL_PORTRAIT)
                    float t = _Clock;
                #else
                    float t = _Time.y;
                #endif
                float3x3 rot = float3x3(_Rot0.xyz, _Rot1.xyz, _Rot2.xyz);
                #if defined(CELL_PORTRAIT)
                    float ca = cos(t * 0.7 + _Phase), sa = sin(t * 0.7 + _Phase), cb = 0.921, sb = 0.389;
                    rot = mul(float3x3(1,0,0, 0,cb,-sb, 0,sb,cb), float3x3(ca,0,sa, 0,1,0, -sa,0,ca));
                #endif

                float2 p = (i.uv - 0.5) * 2;
                float r = length(p);
                float a = atan2(p.y, p.x);

                // 출렁임과 늘어남
                float wave = sin(a * 3 + t * 1.9 + _Phase) * 0.5 + sin(a * 5 - t * 2.6 + _Phase * 1.7) * 0.32 + sin(a * 2 + t * 1.1 - _Phase) * 0.4;
                float edge = smoothstep(0.1, FILL, r);
                float stretch = 1 + _Wobble * wave * edge;
                float amount = length(_Bulge.xy);
                if (amount > 0.001)
                {
                    float along = dot(p / max(r, 0.001), _Bulge.xy / amount);
                    float front = saturate(along);
                    stretch += amount * front * front * front * 0.75 * edge;
                    stretch -= amount * 0.28 * (1 - abs(along)) * edge;
                }
                float2 q = p / stretch;
                float len = length(q);

                int count = (int)_SpikeShape.x;
                float rb = count > 0 ? FILL * (1 - _SpikeShape.y) : FILL;
                float dotSize = abs(ddx(p.x)) + abs(ddy(p.x));
                dotSize = max(dotSize * max(1, _CellGameDot), 0.001);

                half3 col = 0;
                float alpha = 0;
                float depth = -9;

                // 1. 돌기: 공 표면에 고르게 박힌 막대들
                for (int s = 0; s < count; s++)
                {
                    float y = 1 - 2 * (s + 0.5) / count;
                    float ring = sqrt(saturate(1 - y * y));
                    float ph = s * 2.399963;
                    float3 d = mul(rot, float3(cos(ph) * ring, y, sin(ph) * ring));
                    float len01 = 0.86 + 0.14 * sin(s * 5.1 + 1);
                    float2 from = d.xy * rb * 0.8, to = d.xy * FILL * len01;
                    float2 seg = to - from;
                    float h = saturate(dot(q - from, seg) / max(dot(seg, seg), 0.00001));
                    float2 off = q - from - seg * h;
                    float w = max(_SpikeShape.z * lerp(1, _SpikeShape.w, h) * FILL, dotSize * 0.62);
                    float dist = length(off);
                    if (dist > w) continue;
                    float bump = sqrt(saturate(1 - dist * dist / (w * w)));
                    float z = d.z * lerp(rb * 0.8, FILL, h) + bump * w;
                    if (z < depth) continue;
                    depth = z;
                    float3 n = normalize(float3(off / w, bump + 0.15));
                    col = lerp(_Spike.rgb, lerp(_Spike.rgb, 1, 0.45), step(0.72, h)) * Band(n) * lerp(0.5, 1, saturate(z / FILL * 0.8 + 0.6));
                    col = lerp(col, _RimColor.rgb, _RimColor.a * 0.6 * step(0.55, h));
                    alpha = 1;
                }

                // 2. 몸
                float zBody = len < rb ? sqrt(rb * rb - len * len) : -10;
                if (zBody > depth)
                {
                    float3 n = float3(q, zBody) / rb;
                    float band = Band(n);
                    half3 gel = lerp(_Outer.rgb, _Inner.rgb, smoothstep(0.15, 0.95, n.z));

                    // 3. 안쪽에서 따로 도는 세포핵. 뒤쪽 무늬는 어둡게 비친다
                    float ri = rb * 0.88;
                    float2 qi = q - _Lag.xy * rb;
                    float li = length(qi);
                    if (li < ri)
                    {
                        float3 ni = float3(qi, sqrt(ri * ri - li * li)) / ri;
                        half4 behind = Core(mul(float3(ni.xy, -ni.z), rot));
                        half4 front = Core(mul(ni, rot));
                        gel = lerp(gel, behind.rgb * 0.62, behind.a * 0.42);
                        gel = lerp(gel, front.rgb, front.a);
                    }
                    col = gel * band;

                    float3 h = normalize(float3(-0.42, 0.55, 1.35));
                    if (dot(n, h) > lerp(0.972, 0.996, _Gaze)) col = lerp(col, 1, 0.8);

                    // 감염: 초록 반점
                    if (_Infect > 0.001)
                    {
                        float3 l = mul(n, rot);
                        float spot = step(1.2 - _Infect * 0.4, Noise(l.xy * 4 + l.z * 3 + _Phase + t * 0.3) + 0.2);
                        col = lerp(col, lerp(col * half3(0.85, 0.95, 0.7), half3(0.35, 0.8, 0.05) * band, spot), _Infect);
                    }

                    // 테두리는 항상 도트 한 칸 이상
                    float thick = max(0.07, dotSize * 1.5 / rb);
                    float rim = step(1 - thick, len / rb);
                    col = lerp(col, lerp(col * 0.55, _RimColor.rgb, _RimColor.a), rim);
                    alpha = 1;
                }

                col *= _Boost;
                col = lerp(col, _Flash.rgb * 1.3, _Flash.a);
                return half4(col, alpha) * i.color;
            }
            ENDHLSL
        }
    }
}
