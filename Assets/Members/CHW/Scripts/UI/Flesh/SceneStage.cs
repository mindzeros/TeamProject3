using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 능력 장면을 그리는 도구. 자리와 크기는 전부 장면 반지름을 1로 본 값이고, 아래쪽이 +y다.
    /// 올려 두지 않은 동안에는 가장 알아보기 쉬운 순간에 멈춰 있다.
    /// </summary>
    public class SceneStage
    {
        public DotCanvas c;
        public SceneCast cast;
        public CellLook me;
        public float x, y, s, t;
        public bool on;
        /// <summary>실제 능력의 개수(발, 마리, 번). 0이면 장면마다의 기본값을 쓴다.</summary>
        public int count;

        const float Tau = Mathf.PI * 2f;

        /// <summary>0~1로 되풀이되는 진행. 멈춰 있을 때는 rest에 머문다.</summary>
        public float Beat(float rate, float rest) => on ? Mathf.Repeat(t * rate, 1f) : rest;
        public int N(int normal, int max = 12) => Mathf.Clamp(count > 0 ? count : normal, 1, max);
        public static float Ease(float v) => DotCanvas.Smooth(v);
        public static float Mix(float a, float b, float k) => Mathf.LerpUnclamped(a, b, k);
        public static float Cos(float a) => Mathf.Cos(a);
        public static float Sin(float a) => Mathf.Sin(a);
        float X(float u) => x + u * s;
        float Y(float v) => y + v * s;
        float D(float r, float least = 1f) => Mathf.Max(least, r * s);

        // ───────────────────────── 배우 ─────────────────────────

        public void Me(float u, float v, float r, float mouth = 0f, float dir = 0f, float bx = 0f, float by = 0f, float flash = 0f, int rim = 0)
        {
            CellSprite.Draw(c, me, X(u), Y(v), r * s, new CellSprite.Pose { time = 0.4f, bulge = new Vector2(bx, by), flash = flash, rim = rim });
            if (mouth > 0f) Flesh.Mouth(c, X(u), Y(v), r * s, mouth, dir);
        }

        public void Foe(int i, float u, float v, float r, float infect = 0f, float flash = 0f, float bx = 0f, float by = 0f) =>
            CellSprite.Draw(c, cast.foes[i % cast.foes.Length], X(u), Y(v), r * s, new CellSprite.Pose { time = (on ? t : 0.5f) + i, infect = infect, flash = flash, bulge = new Vector2(bx, by), rim = infect > 0.5f ? 22 : 0 });

        public void Giant(float u, float v, float r, float infect = 0f, float flash = 0f) =>
            CellSprite.Draw(c, cast.giant, X(u), Y(v), r * s, new CellSprite.Pose { time = on ? t * 0.6f : 0.5f, infect = infect, flash = flash });

        public void White(float u, float v, float r) => CellSprite.Draw(c, cast.white, X(u), Y(v), r * s, new CellSprite.Pose { time = on ? t : 0.4f });

        public void Chunk(int i, float u, float v, float r) =>
            CellSprite.Draw(c, cast.chunks[i % cast.chunks.Length], X(u), Y(v), r * s, new CellSprite.Pose { time = (on ? t * 3f : 0.6f) + i * 2f });

        // ───────────────────────── 선과 점 ─────────────────────────

        public void Line(float u0, float v0, float u1, float v1, int color, float w = 0f) => c.Line(X(u0), Y(v0), X(u1), Y(v1), color, w * s);
        public void Disc(float u, float v, float r, int color, float thin = 0f) => c.Disc(X(u), Y(v), D(r), color, thin);
        public void Ring(float u, float v, float r, float w, int color, int dash = 0, float turn = 0f) => c.Ring(X(u), Y(v), r * s, D(w), color, dash, turn);
        public void Arc(float u, float v, float r, float w, int color, float dir, float half) => c.Arc(X(u), Y(v), r * s, D(w), color, dir, half);
        public void Tri(float a, float b, float d, float e, float f, float g, int color) => c.Tri(X(a), Y(b), X(d), Y(e), X(f), Y(g), color);
        public void Pellet(float u, float v, float r = 0.06f) { c.Disc(X(u), Y(v) + 0.6f, D(r, 1.5f), 16); c.Pellet(X(u), Y(v), D(r, 1.5f), 17, 18); }
        public void Drop(float u, float v, float r, int color, int light) => c.Pellet(X(u), Y(v), D(r, 1.4f), color, light);

        /// <summary>뒤로 흐르는 선. 빠르게 움직인다는 뜻이다.</summary>
        public void Rush(float u, float v, float length, int lines = 4, float dir = 0f, float spread = 0.7f)
        {
            float du = -Cos(dir), dv = -Sin(dir);
            for (int i = 0; i < lines; i++)
            {
                float k = lines > 1 ? i / (lines - 1f) - 0.5f : 0f, off = k * spread, flow = on ? Mathf.Repeat(t * 3f + i * 0.37f, 1f) * 0.2f : 0f;
                float l = length * (1f - Mathf.Abs(k) * 0.9f), a = u - dv * off + du * flow, b = v + du * off + dv * flow;
                Line(a, b, a + du * l, b + dv * l, i % 2 == 0 ? 28 : 27, 0.04f);
            }
        }

        /// <summary>휘어서 날아가는 자리에 점이 이어진다.</summary>
        public void Path(float u0, float v0, float u1, float v1, float bend, int dots, int color = 28)
        {
            for (int i = 1; i < dots; i++) { Vector2 p = Curve(u0, v0, u1, v1, bend, i / (float)dots); Disc(p.x, p.y, 0.025f, color); }
        }

        public static Vector2 Curve(float u0, float v0, float u1, float v1, float bend, float k)
        {
            float mu = (u0 + u1) * 0.5f + (v1 - v0) * bend, mv = (v0 + v1) * 0.5f - (u1 - u0) * bend, q = 1f - k;
            return new Vector2(q * q * u0 + 2f * q * k * mu + k * k * u1, q * q * v0 + 2f * q * k * mv + k * k * v1);
        }

        // ───────────────────────── 일어나는 일 ─────────────────────────

        /// <summary>터짐. p가 0에서 1로 가는 동안 번쩍이고 퍼진다.</summary>
        public void Boom(float u, float v, float r, float p, bool sick = false)
        {
            if (p <= 0f || p >= 1f) return;
            int outer = sick ? 21 : 17, inner = sick ? 23 : 18;
            float k = Ease(p * 1.8f);
            if (p < 0.6f)
            {
                for (int i = 0; i < 9; i++) { float a = i * Tau / 9f + 0.4f, l = r * k * (i % 2 == 0 ? 1.15f : 0.85f), w = 0.2f; Tri(u + Cos(a - w) * r * k * 0.5f, v + Sin(a - w) * r * k * 0.5f, u + Cos(a + w) * r * k * 0.5f, v + Sin(a + w) * r * k * 0.5f, u + Cos(a) * l, v + Sin(a) * l, outer); }
                Disc(u, v, r * k * 0.66f, outer);
                Disc(u, v, r * k * 0.48f, inner);
                Disc(u, v, r * k * 0.26f, 7);
            }
            else Ring(u, v, r * (0.8f + p * 0.4f), 0.05f, outer, 12);
            for (int i = 0; i < 7; i++) { float a = i * 0.9f + 0.2f, l = r * (0.5f + p * 0.9f); Disc(u + Cos(a) * l, v + Sin(a) * l, 0.04f * (1.4f - p), i % 2 == 0 ? inner : outer); }
        }

        /// <summary>부딪힌 자리의 짧은 섬광.</summary>
        public void Hit(float u, float v, float r)
        {
            for (int i = 0; i < 8; i++) { float a = i * Tau / 8f + 0.2f, l = r * (i % 2 == 0 ? 1f : 0.6f), w = 0.24f; Tri(u + Cos(a - w) * r * 0.3f, v + Sin(a - w) * r * 0.3f, u + Cos(a + w) * r * 0.3f, v + Sin(a + w) * r * 0.3f, u + Cos(a) * l, v + Sin(a) * l, 18); }
            Disc(u, v, r * 0.36f, 7);
        }

        /// <summary>둥글게 퍼지는 물결.</summary>
        public void Wave(float u, float v, float r, float p, int color = 28, int rings = 2)
        {
            for (int i = 0; i < rings; i++) { float q = p - i * 0.22f; if (q > 0f) Ring(u, v, r * q, 0.06f * (1.3f - q), color, i == 0 ? 0 : 14); }
        }

        /// <summary>땅을 타고 납작하게 퍼지는 물결.</summary>
        public void Quake(float u, float v, float r, float p, int rings = 2)
        {
            for (int k = 0; k < rings; k++)
            {
                float q = p - k * 0.24f;
                if (q <= 0f) continue;
                int n = Mathf.CeilToInt(r * q * s * 5f);
                for (int i = 0; i < n; i++) { float a = i * Tau / n; Disc(u + Cos(a) * r * q, v + Sin(a) * r * q * 0.42f, 0.035f * (1.4f - q), k == 0 ? 18 : 17); }
            }
            for (int i = 0; i < 6; i++) { float a = i * Tau / 6f + 0.3f, l = r * Mathf.Min(1f, p * 1.2f), m = l * 0.55f, w = a + 0.22f; Line(u + Cos(a) * 0.12f, v + Sin(a) * 0.05f, u + Cos(w) * m, v + Sin(w) * m * 0.42f, 0, 0.05f); Line(u + Cos(w) * m, v + Sin(w) * m * 0.42f, u + Cos(a) * l * 0.85f, v + Sin(a) * l * 0.36f, 0, 0.03f); }
        }

        public void Bolt(float u0, float v0, float u1, float v1, int seed = 0)
        {
            const int n = 5;
            float pu = u0, pv = v0, du = -(v1 - v0), dv = u1 - u0;
            float shift = on ? Mathf.Floor(t * 14f) : 0f;
            for (int pass = 0; pass < 2; pass++)
            {
                pu = u0; pv = v0;
                for (int i = 1; i <= n; i++)
                {
                    float k = i / (float)n, w = i == n ? 0f : (DotCanvas.Hash(i + seed * 7f, shift) - 0.5f) * 0.55f, u = Mix(u0, u1, k) + du * w, v = Mix(v0, v1, k) + dv * w;
                    Line(pu, pv, u, v, pass == 0 ? 17 : 7, pass == 0 ? 0.09f : 0.02f);
                    pu = u; pv = v;
                }
            }
        }

        /// <summary>꿈틀거리는 촉수.</summary>
        public void Tentacle(float u0, float v0, float u1, float v1, float phase, float w = 0.1f, int dark = 40, int middle = 41, int light = 42)
        {
            float len = Mathf.Sqrt((u1 - u0) * (u1 - u0) + (v1 - v0) * (v1 - v0)), nu = -(v1 - v0) / Mathf.Max(0.01f, len), nv = (u1 - u0) / Mathf.Max(0.01f, len);
            int n = Mathf.Max(8, Mathf.CeilToInt(len * s));
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i <= n; i++)
                {
                    float k = i / (float)n, off = Sin(k * 7f + phase - (on ? t * 7f : 0f)) * 0.07f * Mathf.Min(1f, k * 3f), r = w * (1f - k * 0.55f);
                    float u = Mix(u0, u1, k) + nu * off, v = Mix(v0, v1, k) + nv * off;
                    if (pass == 0) c.Disc(X(u), Y(v), D(r) + 1f, 0);
                    else if (pass == 1) c.Disc(X(u), Y(v), D(r), i % 7 < 3 && s > 30f ? dark : middle);
                    else c.Disc(X(u) - r * s * 0.3f, Y(v) - r * s * 0.35f, D(r * 0.35f, 0.7f), light);
                }
        }

        /// <summary>몸에서 뻗은 팔. 끝이 손처럼 뭉툭하다.</summary>
        public void Arm(float u0, float v0, float u1, float v1, float bend, float w = 0.13f)
        {
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i <= 24; i++)
                {
                    float k = i / 24f, r = w * (1f + (k > 0.8f ? (k - 0.8f) * 2.2f : 0f));
                    Vector2 p = Curve(u0, v0, u1, v1, bend, k);
                    if (pass == 0) c.Disc(X(p.x), Y(p.y), D(r) + 1.1f, 0);
                    else if (pass == 1) c.Disc(X(p.x), Y(p.y), D(r), MeDark);
                    else c.Disc(X(p.x) - r * s * 0.25f, Y(p.y) - r * s * 0.3f, D(r * 0.55f), MeLight);
                }
        }

        /// <summary>지금 내 몸 색에 맞는 팔 색.</summary>
        int MeLight => _light;
        int MeDark => _dark;
        int _light = 22, _dark = 21;
        public void Tint(int dark, int light) { _dark = dark; _light = light; }

        /// <summary>단단한 껍질 조각.</summary>
        public void Plate(float u, float v, float r, float dir, float half, float w = 0.12f)
        {
            c.Arc(X(u), Y(v), r * s + 1.2f, D(w) + 2.4f, 0, dir, half + 0.05f);
            Arc(u, v, r, w, 27, dir, half);
            Arc(u, v, r, w * 0.45f, 28, dir, half);
            Arc(u, v, r - w * 0.75f, w * 0.25f, 26, dir, half);
        }

        /// <summary>Y자 항체. 백혈구가 쏜다.</summary>
        public void Antibody(float u, float v, float dir, float size = 0.16f)
        {
            float a = Cos(dir), b = Sin(dir);
            for (int pass = 0; pass < 2; pass++)
            {
                float w = pass == 0 ? size * 0.75f : size * 0.32f;
                int color = pass == 0 ? 0 : 28;
                Line(u - a * size, v - b * size, u, v, color, w);
                Line(u, v, u + Cos(dir - 0.7f) * size, v + Sin(dir - 0.7f) * size, color, w);
                Line(u, v, u + Cos(dir + 0.7f) * size, v + Sin(dir + 0.7f) * size, color, w);
            }
        }

        /// <summary>적이 쏜 탄.</summary>
        public void Shot(float u, float v, float r = 0.08f) { c.Disc(X(u), Y(v), D(r, 1.6f) + 1f, 0); c.Disc(X(u), Y(v), D(r, 1.6f), 11); c.Disc(X(u), Y(v), D(r * 0.5f), 12); }
        /// <summary>내가 쏜 포자.</summary>
        public void Spore(float u, float v, float r = 0.1f) { c.Disc(X(u), Y(v), D(r, 1.6f) + 1f, 0); c.Disc(X(u), Y(v), D(r, 1.6f), 22); c.Disc(X(u) - 0.5f, Y(v) - 0.5f, D(r * 0.5f), 7); }

        public void Shard(float u, float v, float dir, float size = 0.16f)
        {
            float a = Cos(dir), b = Sin(dir), w = size * 0.38f;
            Tri(u - a * size * 0.7f - b * w * 1.5f, v - b * size * 0.7f + a * w * 1.5f, u - a * size * 0.7f + b * w * 1.5f, v - b * size * 0.7f - a * w * 1.5f, u + a * size * 1.35f, v + b * size * 1.35f, 0);
            Tri(u - a * size * 0.5f - b * w, v - b * size * 0.5f + a * w, u - a * size * 0.5f + b * w, v - b * size * 0.5f - a * w, u + a * size, v + b * size, 27);
            Tri(u - a * size * 0.5f, v - b * size * 0.5f, u - a * size * 0.5f + b * w, v - b * size * 0.5f - a * w, u + a * size, v + b * size, 28);
        }

        /// <summary>뭉게구름 한 덩이.</summary>
        public void Puff(float u, float v, float r, int dark = 20, int middle = 21, int light = 22)
        {
            float px = X(u), py = Y(v), q = D(r);
            c.Disc(px, py, q, middle, 0.28f);
            c.Disc(px, py, q * 0.82f, middle);
            c.Disc(px - q * 0.2f, py - q * 0.25f, q * 0.5f, light, 0.4f);
            for (int j = Mathf.FloorToInt(py); j <= py + q * 0.8f; j++)
                for (int i = Mathf.FloorToInt(px - q * 0.8f); i <= px + q * 0.8f; i++)
                    if ((i - px) * (i - px) + (j - py) * (j - py) < q * q * 0.64f && DotCanvas.Gate(i, j) < (j - py) / q * 0.9f) c.Px(i, j, dark);
        }

        public void Cloud(float u, float v, float r, int puffs, float size, int dark = 20, int middle = 21, int light = 22)
        {
            for (int i = 0; i < puffs; i++) { float a = i * Tau / puffs + 0.3f, q = r * (0.88f + 0.18f * DotCanvas.Hash(i, 3f)); Puff(u + Cos(a) * q, v + Sin(a) * q * 0.86f, size * (0.75f + 0.5f * DotCanvas.Hash(i, 8f)), dark, middle, light); }
        }

        /// <summary>안쪽으로 감겨 드는 소용돌이.</summary>
        public void Swirl(float u, float v, float r, int color = 37, int light = 38)
        {
            float turn = on ? t * 4f : 0f;
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < 26; i++) { float q = i / 26f, a = k * Tau / 3f + q * 3.2f - turn, d = r * (1f - q * 0.75f); Disc(u + Cos(a) * d, v + Sin(a) * d, 0.02f + 0.045f * q, i % 3 == 0 ? light : color); }
        }

        /// <summary>당겨지는 방향을 보여 주는 선.</summary>
        public void Pull(float u, float v, float r, float to, int lines = 8, int color = 37)
        {
            float p = on ? Mathf.Repeat(t * 1.6f, 1f) : 0.35f;
            for (int i = 0; i < lines; i++) { float a = i * Tau / lines + 0.2f, d = Mix(r, to, p), l = Mix(d, r, 0.35f); Line(u + Cos(a) * d, v + Sin(a) * d, u + Cos(a) * l, v + Sin(a) * l, color, 0.03f); }
        }

        public void Crown(float u, float v, float w)
        {
            float h = w * 0.62f;
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? 1.3f / s : 0f;
                int color = pass == 0 ? 0 : 17;
                Tri(u - w * 0.5f - g, v + g, u - w * 0.5f - g, v - h - g * 2f, u - w * 0.08f + g, v + g, color);
                Tri(u - w * 0.34f - g, v + g, u, v - h * 1.25f - g * 2f, u + w * 0.34f + g, v + g, color);
                Tri(u + w * 0.5f + g, v + g, u + w * 0.5f + g, v - h - g * 2f, u + w * 0.08f - g, v + g, color);
            }
            Line(u - w * 0.45f, v - h * 0.08f, u + w * 0.42f, v - h * 0.08f, 18, w * 0.08f);
        }

        public void Heart(float u, float v, float r, int color = 42, int light = 43, bool line = true)
        {
            if (line) { c.Disc(X(u - r * 0.42f), Y(v - r * 0.2f), D(r * 0.55f) + 1f, 0); c.Disc(X(u + r * 0.42f), Y(v - r * 0.2f), D(r * 0.55f) + 1f, 0); Tri(u - r * 1.15f, v, u + r * 1.15f, v, u, v + r * 1.3f, 0); }
            Disc(u - r * 0.42f, v - r * 0.2f, r * 0.55f, color);
            Disc(u + r * 0.42f, v - r * 0.2f, r * 0.55f, color);
            Tri(u - r * 0.94f, v - r * 0.02f, u + r * 0.94f, v - r * 0.02f, u, v + r, color);
            Disc(u - r * 0.5f, v - r * 0.35f, r * 0.2f, light);
        }

        public void Clock(float u, float v, float r, float p)
        {
            Disc(u, v, r + 1.2f / s, 0);
            Disc(u, v, r, 5);
            Disc(u, v, r * 0.8f, 6);
            float a = p * Tau - Mathf.PI * 0.5f;
            Line(u, v, u + Cos(a) * r * 0.66f, v + Sin(a) * r * 0.66f, 1, r * 0.16f);
            Line(u, v, u + Cos(a / 6f - 1.2f) * r * 0.42f, v + Sin(a / 6f - 1.2f) * r * 0.42f, 1, r * 0.16f);
        }

        /// <summary>느려진 적 아래에 고인 끈끈이.</summary>
        public void Goo(float u, float v, float r, int color = 31, int light = 32)
        {
            for (int j = Mathf.FloorToInt(Y(v) - r * s * 0.45f); j <= Y(v) + r * s * 0.45f; j++)
                for (int i = Mathf.FloorToInt(X(u) - r * s); i <= X(u) + r * s; i++)
                {
                    float a = (i + 0.5f - X(u)) / (r * s), b = (j + 0.5f - Y(v)) / (r * s * 0.42f), d = a * a + b * b;
                    if (d <= 1f) c.Px(i, j, d > 0.72f ? light : color);
                }
        }

        public void Snow(float u, float v, float r)
        {
            for (int i = 0; i < 3; i++) { float a = i * Mathf.PI / 3f; Line(u - Cos(a) * r, v - Sin(a) * r, u + Cos(a) * r, v + Sin(a) * r, 33, r * 0.2f); }
            Disc(u, v, r * 0.25f, 7);
        }

        public void Eye(float u, float v, float r, float look, int iris = 42)
        {
            for (int j = Mathf.FloorToInt(Y(v) - r * s); j <= Y(v) + r * s; j++)
                for (int i = Mathf.FloorToInt(X(u) - r * s * 1.2f); i <= X(u) + r * s * 1.2f; i++)
                {
                    float a = Mathf.Abs((i + 0.5f - X(u)) / (r * s * 1.15f)), b = Mathf.Abs((j + 0.5f - Y(v)) / (r * s)), h = (1f - a * a) * 0.72f;
                    if (a < 1f && b < h) c.Px(i, j, b > h - 1.6f / (r * s) ? 0 : 7);
                }
            Disc(u + look * r * 0.4f, v, r * 0.44f, iris);
            Disc(u + look * r * 0.45f, v, r * 0.24f, 0);
            Disc(u + look * r * 0.45f - r * 0.12f, v - r * 0.14f, r * 0.1f, 7);
        }

        /// <summary>물어뜯긴 자국.</summary>
        public void Bitten(float u, float v, float r, float dir)
        {
            for (int i = -1; i <= 1; i++) { float a = dir + i * 0.42f; Disc(u + Cos(a) * r, v + Sin(a) * r, r * 0.27f, 1); }
            for (int i = 0; i < 4; i++) { float a = dir + (i - 1.5f) * 0.4f; Disc(u + Cos(a) * r * 1.2f, v + Sin(a) * r * 1.2f, r * 0.07f, 12); }
        }

        public void Fangs(float u, float v, float w, float h)
        {
            foreach (float k in new[] { -1f, 1f })
            {
                Tri(u + k * w * 0.5f - w * 0.26f, v - 1.4f / s, u + k * w * 0.5f + w * 0.26f, v - 1.4f / s, u + k * w * 0.42f, v + h + 2.4f / s, 0);
                Tri(u + k * w * 0.5f - w * 0.18f, v, u + k * w * 0.5f + w * 0.18f, v, u + k * w * 0.42f, v + h, 7);
                Tri(u + k * w * 0.42f, v, u + k * w * 0.5f + w * 0.18f, v, u + k * w * 0.42f, v + h, 5);
            }
        }

        public void Flame(float u, float v, float w, float h, int seed = 0)
        {
            for (int k = 0; k < 3; k++)
            {
                float q = 1f - k * 0.3f, sway = (on ? Sin(t * 9f + seed) : 0.4f) * w * 0.25f;
                int color = k == 0 ? 11 : k == 1 ? 17 : 18;
                Disc(u, v - w * 0.4f * q, w * 0.5f * q, color);
                Tri(u - w * 0.5f * q, v - w * 0.45f * q, u + w * 0.5f * q, v - w * 0.45f * q, u + sway, v - h * q, color);
            }
        }

        public void Spikes(float u, float v, float r, int n, float length, int color = 27, int light = 28, float turn = 0f)
        {
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < n; i++)
                {
                    float a = i * Tau / n + turn, w = pass == 0 ? 0.17f : 0.12f, l = r + length + (pass == 0 ? 2f / s : 0f);
                    Tri(u + Cos(a - w) * r * 0.92f, v + Sin(a - w) * r * 0.92f, u + Cos(a + w) * r * 0.92f, v + Sin(a + w) * r * 0.92f, u + Cos(a) * l, v + Sin(a) * l, pass == 0 ? 0 : i % 2 == 0 ? light : color);
                }
        }

        /// <summary>등 뒤에서 흔들리는 섬모.</summary>
        public void Tail(float u, float v, int hairs, float length, float dir = Mathf.PI)
        {
            for (int i = 0; i < hairs; i++)
            {
                float k = hairs > 1 ? i / (hairs - 1f) - 0.5f : 0f, a = dir + k * 1.3f, pu = u, pv = v;
                for (int j = 1; j <= 8; j++)
                {
                    float d = length * j / 8f, w = Sin(j * 0.9f - (on ? t * 14f : 0f) + i) * 0.07f * j / 8f, nu = u + Cos(a) * d - Sin(a) * w, nv = v + Sin(a) * d + Cos(a) * w;
                    Line(pu, pv, nu, nv, j < 5 ? MeDark : MeLight, 0.07f * (1.2f - j / 10f));
                    pu = nu; pv = nv;
                }
            }
        }
    }
}
