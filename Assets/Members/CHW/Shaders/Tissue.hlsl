// 현미경으로 본 인체 조직의 무늬. 전투 배경과 메뉴 배경이 같은 무늬를 쓴다.
#ifndef CELLGAME_TISSUE_INCLUDED
#define CELLGAME_TISSUE_INCLUDED

struct TissueLook { half3 dark; half3 mid; half3 vein; float2 stretch; float scale; float width; };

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
float2 Grain(float2 p, TissueLook look)
{
    float amount = length(look.stretch);
    if (amount > 0.001) { float2 dir = look.stretch / amount; p -= dir * dot(p, dir) * min(amount, 0.85); }
    return p / max(look.scale, 0.1);
}

/// w: 월드 좌표, eye: 카메라 자리 (뒤쪽 겹이 천천히 따라오게 한다)
half3 Tissue(TissueLook look, float2 w, float2 eye, float t, float pulse, float gate)
{
    float2 cam = Grain(eye, look);
    float2 g = Grain(w, look);
    float2 light = normalize(float2(-0.6, 0.8));
    float2 warp = float2(Noise(g * 0.2 + t * 0.02), Noise(g * 0.2 + 40 - t * 0.017)) - 0.5;

    // 1. 맨 뒤: 천천히 따라오는 큰 조직. 두 색뿐이다
    float2 deep = g * 0.55 + cam * 0.45;
    Tile far = Cells(deep * 0.15 + warp * 0.6, t * 0.04);
    half3 c = lerp(look.dark, look.mid, 0.10);
    c = lerp(c, lerp(look.dark, look.mid, 0.30 + 0.12 * step(0.5, far.id)), step(0.10, far.wall));

    // 2. 가운데: 세포막. 빛 쪽 면은 밝고 반대쪽은 어두워서 도톰해 보인다
    float2 q = (g * 0.94 + cam * 0.06) * 0.25 + warp * 0.5;
    Tile near = Cells(q, t * 0.07);
    float thick = (0.030 + 0.022 * near.id) * look.width;
    float lit = dot(near.side, light);
    float wall = step(near.wall, thick);
    float shade = step(near.wall, thick * 2.6) * (1 - wall) * step(lit, 0.1);
    c = lerp(c, look.dark, shade * 0.75);
    half3 wallColor = lerp(look.mid, look.vein, lit > 0.35 ? 0.14 : lit > -0.4 ? 0.34 : 0.58);
    if (_CellGameShade > 0.5)
    {
        // 점무늬 명암: 막이 뒤쪽 조직에 드리운 그림자가 멀어질수록 점점이 흩어지고, 막도 빛 쪽에서 그늘 쪽으로 서서히 바뀐다
        half3 tissue = lerp(look.dark, look.mid, 0.30 + 0.12 * step(0.5, far.id));
        c = lerp(lerp(look.dark, look.mid, 0.10), tissue, step(gate, saturate((far.wall - 0.02) / 0.16)));
        float shadow = saturate(1 - (near.wall - thick) / (thick * 5.5)) * saturate(0.75 - lit * 0.8);
        c = lerp(c, look.dark * 0.5, step(gate, shadow * 0.95));
        float tone = saturate(0.5 - lit * 0.45 + (0.5 - saturate(near.wall / thick)) * 0.5);
        wallColor = lerp(look.mid, look.vein, tone > gate ? 0.58 : 0.2);
    }
    c = lerp(c, wallColor, wall);

    // 3. 막을 타고 흐르는 피: 심장 박동에 맞춰 밝은 덩어리가 지나간다
    float2 along = float2(-near.side.y, near.side.x);
    along *= sign(along.x + 0.001);
    float flow = frac(dot(q, along) * 0.55 - t * 0.16 + near.id);
    float blood = wall * step(near.wall, thick * 0.55) * step(flow, 0.10 + 0.10 * pulse);
    c = lerp(c, look.vein * 1.15, blood * 0.85);

    // 4. 세포핵: 어두운 원과 빛 받는 초승달
    float size = 0.10 + near.id * 0.06;
    float has = step(0.45, near.id);
    float core = step(near.d, size) * has;
    float moon = core * step(size * 0.92, length(near.toCore + light * size * 0.42) ) ;
    c = lerp(c, lerp(look.dark, look.mid, 0.12), core);
    c = lerp(c, lerp(look.dark, look.mid, 0.72), moon);
    return c;
}

// 현미경 렌즈: 화면 가운데는 그대로 두고 가장자리로 갈수록 어두워진다. 배경에만 걸어서 적과 탄은 그대로 보인다
half3 Lens(half3 c, int2 cell, float gate)
{
    float2 fromCenter = (cell + 0.5) * max(1, _CellGameDot) / (_ScaledScreenParams.y * 0.5) - float2(_ScaledScreenParams.x / _ScaledScreenParams.y, 1);
    float k = saturate((length(fromCenter) - 0.95) / 0.75);
    k = smoothstep(0, 1, saturate(k + (gate - 0.5) * 0.34 * step(0.001, k))) * _CellGameLens;
    // 어두워지면서 색이 바래 보이지 않게 채도를 조금 올린다
    float grey = dot(c, half3(0.3, 0.55, 0.15));
    return max(0, lerp(grey.xxx, c, 1 + k * 0.6)) * (1 - 0.97 * k);
}

#endif
