using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// UI의 재료. 종이나 상자 대신 전부 막으로 된 살점이다. 밝은 크림색 막은 누를 수 있는 것, 어두운 뼈 색 막은 보기만 하는 것이다.
    /// 등급은 막에서 돋은 것의 모양과 색으로 나뉜다: C 매끈한 막, B 하늘색 섬모, A 분홍 혹, S 금빛 뿔.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Flesh
    {
        /// <summary>막 하나의 색과 두께. 색은 Palette.Dots의 번호이고 -1이면 그리지 않는다.</summary>
        public struct Skin
        {
            public int light, middle, dark, fill, shade, line;
            /// <summary>돋은 것의 색. 0이면 막과 같은 색이다.</summary>
            public int tipLight, tipMiddle, tipDark;
            public float thick, depth;
        }

        /// <summary>등급마다의 반지름 (도트).</summary>
        static readonly float[] Radius = { 25f, 36f, 50f, 70f };
        static readonly float[] Thick = { 2f, 3f, 4f, 5f };

        static readonly int[] TipLight = { 6, 33, 43, 18 }, TipMiddle = { 5, 32, 42, 17 }, TipDark = { 4, 31, 41, 16 }, StillFill = { 0, 29, 39, 13 };

        /// <summary>등급 글자의 색. 돋은 것과 같은 색이다.</summary>
        public static Color ColorOf(Grade grade) => Palette.Dots[TipMiddle[(int)grade]];

        public static float RadiusOf(Grade grade) => Radius[(int)grade];

        /// <summary>돌기까지 넣은 반지름.</summary>
        public static float ReachOf(Grade grade, float radius) => radius + (grade == Grade.S ? radius * 0.42f + 4f : grade == Grade.A ? radius * 0.33f + 2f : grade == Grade.B ? radius * 0.17f + 2f : 3f);

        /// <summary>먹이. 누를 수 있는 것은 모두 이 크림색 막이다. 마우스를 올리면 더 밝아진다.</summary>
        public static Skin Prey(float thick, float depth, bool lit = false) => new Skin { light = lit ? 7 : 6, middle = lit ? 7 : 5, dark = lit ? 5 : 4, fill = 1, shade = 0, line = 0, thick = thick, depth = depth };
        /// <summary>내 몸.</summary>
        public static Skin Mine(float thick, float depth = 0f) => new Skin { light = 23, middle = 22, dark = 21, fill = 19, shade = -1, line = 0, thick = thick, depth = depth };
        /// <summary>아직 먹을 수 없는 것.</summary>
        public static Skin Dead(float thick, float depth) => new Skin { light = 4, middle = 3, dark = 2, fill = 1, shade = 0, line = 0, thick = thick, depth = depth };

        /// <summary>아직 열지 않은 시작 노드. 붉은 조직에 묻히지 않게 차가운 청록이다.</summary>
        public static Skin Asleep(float thick, float depth, bool lit) => new Skin { light = lit ? 27 : 26, middle = lit ? 26 : 25, dark = 25, fill = 24, shade = -1, line = 0, thick = thick, depth = depth };

        /// <summary>누를 수 없고 보기만 하는 것. 어두운 뼈 색이다.</summary>
        public static Skin Still(float thick, float depth) => new Skin { light = 4, middle = 3, dark = 2, fill = 0, shade = -1, line = 0, thick = thick, depth = depth };
        /// <summary>보기만 하는 DNA. 막까지 등급 색이라 목록에서 한눈에 갈린다.</summary>
        public static Skin Still(float thick, float depth, Grade grade)
        {
            var skin = Still(thick, depth);
            if (grade == Grade.C) return skin;
            int i = (int)grade;
            skin.light = TipLight[i];
            skin.middle = TipMiddle[i];
            skin.dark = TipDark[i];
            skin.fill = StillFill[i];
            return skin;
        }

        /// <summary>돋은 것에 등급 색을 입힌다.</summary>
        public static Skin Grown(Skin skin, Grade grade)
        {
            skin.tipLight = TipLight[(int)grade];
            skin.tipMiddle = TipMiddle[(int)grade];
            skin.tipDark = TipDark[(int)grade];
            return skin;
        }

        // ───────────────────────── 막 ─────────────────────────

        /// <param name="d">막 바깥선까지의 거리. 안쪽이 음수</param>
        /// <param name="nx">바깥을 가리키는 방향</param>
        static int Wall(in Skin s, float d, float nx, float ny, float gate)
        {
            if (d > 1.2f) return -1;
            if (d > 0f) return s.line;
            float lit = -nx * 0.55f - ny * 0.8f;
            if (d > -s.thick)
            {
                float v = 0.5f + lit * 0.45f;
                return v > gate * 0.8f + 0.3f ? s.light : v > gate * 0.8f ? s.middle : s.dark;
            }
            if (d > -s.thick - 1f) return s.dark;
            if (s.shade >= 0 && s.depth > 0f && (-d - s.thick) / s.depth < 0.35f + gate * 0.65f - Mathf.Max(0f, -lit) * 0.3f) return s.shade;
            return s.fill;
        }

        /// <summary>동그란 막. 가장자리가 조금 일그러져 있다.</summary>
        public static void Round(DotCanvas c, float x, float y, float r, in Skin skin, float wobble = 0f, int waves = 3, float phase = 0f)
        {
            float reach = r + wobble + 2f;
            for (int j = Mathf.FloorToInt(y - reach); j <= y + reach; j++)
                for (int i = Mathf.FloorToInt(x - reach); i <= x + reach; i++)
                {
                    float a = i + 0.5f - x, b = j + 0.5f - y, far = Mathf.Sqrt(a * a + b * b);
                    if (far > reach) continue;
                    float d = far - r;
                    if (wobble > 0f && d > -reach * 0.6f)
                    {
                        float angle = Mathf.Atan2(b, a);
                        d -= wobble * (Mathf.Sin(angle * waves + phase) * 0.6f + Mathf.Sin(angle * (waves + 2) - phase * 1.3f) * 0.4f);
                    }
                    float inv = far > 0.01f ? 1f / far : 0f;
                    c.Px(i, j, Wall(skin, d, a * inv, b * inv, DotCanvas.Gate(i, j)));
                }
        }

        /// <summary>한 색으로 채운 알약 판. 가장자리는 한 도트짜리 선 하나뿐이다.</summary>
        public static void Plate(DotCanvas c, float w, float h, int fill, int line)
        {
            float r = h * 0.5f, side = Mathf.Max(0f, w * 0.5f - r);
            bool In(int i, int j)
            {
                float a = Mathf.Max(0f, Mathf.Abs(i + 0.5f) - side), b = j + 0.5f;
                return a * a + b * b <= r * r;
            }
            int x = Mathf.CeilToInt(w * 0.5f), y = Mathf.CeilToInt(r);
            for (int j = -y; j < y; j++)
                for (int i = -x; i < x; i++)
                    if (In(i, j)) c.Px(i, j, In(i - 1, j) && In(i + 1, j) && In(i, j - 1) && In(i, j + 1) ? fill : line);
        }

        // ───────────────────────── 등급 ─────────────────────────

        /// <summary>등급이 겉모습으로 드러나는 막. 안쪽 장면은 따로 그린다.</summary>
        /// <param name="turn">돌기가 돌아간 정도 (라디안)</param>
        public static void Body(DotCanvas c, float x, float y, float r, Grade grade, in Skin skin, float turn = 0.3f, float phase = 0f)
        {
            float k = r / Radius[(int)grade];
            bool own = skin.tipMiddle > 0;
            int light = own ? skin.tipLight : skin.light, middle = own ? skin.tipMiddle : skin.middle, dark = own ? skin.tipDark : skin.dark;
            if (grade == Grade.B)
            {
                int count = r > 24f ? 26 : 16;
                float length = Mathf.Max(3f, 6f * k), w = Mathf.Max(1f, 1.6f * k);
                for (int i = 0; i < count; i++)
                {
                    float a = i * Mathf.PI * 2f / count + turn, b = a + 0.12f;
                    c.Line(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, x + Mathf.Cos(b) * (r + length), y + Mathf.Sin(b) * (r + length), i % 2 == 0 ? light : middle, w);
                }
            }
            else if (grade == Grade.A)
            {
                int count = r > 30f ? 13 : 9;
                float length = Mathf.Max(4.5f, 11f * k), stalk = Mathf.Max(2f, 5f * k), knob = Mathf.Max(1.9f, 4.3f * k);
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < count; i++)
                    {
                        float a = i * Mathf.PI * 2f / count + turn, u = Mathf.Cos(a), v = Mathf.Sin(a), l = r + length;
                        if (pass == 0) { c.Line(x + u * r, y + v * r, x + u * l, y + v * l, 0, stalk + 2f); c.Disc(x + u * l, y + v * l, knob + 1.1f, 0); continue; }
                        c.Line(x + u * r, y + v * r, x + u * l, y + v * l, dark, stalk);
                        c.Disc(x + u * l, y + v * l, knob, middle);
                        c.Disc(x + u * l - knob * 0.25f, y + v * l - knob * 0.25f, knob * 0.45f, light);
                    }
            }
            else if (grade == Grade.S)
            {
                const int count = 11;
                float half = r * 0.2f, foot = r - Mathf.Min(3f, r * 0.12f);
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < count; i++)
                    {
                        float a = i * Mathf.PI * 2f / count + turn, u = Mathf.Cos(a), v = Mathf.Sin(a), l = r * (i % 2 == 1 ? 1.27f : 1.42f) + (r < 30f ? 1.5f : 0f);
                        if (pass == 0) { Horn(c, x, y, u, v, foot, half + 1.6f, l + 3f, 0); continue; }
                        Horn(c, x, y, u, v, foot, half, l, dark);
                        // 빛은 왼쪽 위에서 온다. 뿔의 그쪽 반만 밝다
                        float lit = v * 0.6f - u * 0.8f, s = lit > 0f ? 1f : -1f;
                        c.Tri(x + u * foot - v * half * s, y + v * foot + u * half * s, x + u * foot, y + v * foot, x + u * l, y + v * l, Mathf.Abs(lit) > 0.45f ? light : middle);
                    }
            }
            Round(c, x, y, r, skin, r * 0.025f, 3, phase);
        }

        static void Horn(DotCanvas c, float x, float y, float u, float v, float foot, float half, float tip, int color) =>
            c.Tri(x + u * foot - v * half, y + v * foot + u * half, x + u * foot + v * half, y + v * foot - u * half, x + u * tip, y + v * tip, color);

        /// <summary>화면에서 고르는 크기의 먹이 막. 안쪽 장면을 그릴 반지름을 돌려준다.</summary>
        /// <param name="still">누를 수 없는 것이면 뼈 색 막이 된다</param>
        public static float PreyBody(DotCanvas c, float x, float y, Grade grade, float radius, float hot, float time, bool still = false)
        {
            bool on = hot > 0.4f;
            float r = radius * (1f + hot * 0.07f), thick = Mathf.Max(1.5f, Thick[(int)grade] * Mathf.Min(1f, radius / Radius[(int)grade] + 0.15f));
            Body(c, x, y, r, grade, Grown(still ? Still(thick, r * 0.3f, grade) : Prey(thick, r * 0.3f, on), grade), 0.3f + (on ? time * 0.25f : 0f), (int)grade * 2 + (on ? time * 2f : 0f));
            return r - thick - 1f;
        }

        // ───────────────────────── 넓은 막 ─────────────────────────

        /// <summary>넓은 막의 네모난 정도. 2면 타원이다.</summary>
        public const float Square = 2.75f;
        static float[] _u = new float[0], _uq = new float[0];

        /// <summary>글과 그림을 함께 품는 넓은 막. 안쪽이 조용해서 글자가 그대로 읽힌다.</summary>
        /// <param name="a">반너비</param>
        /// <param name="b">반높이</param>
        /// <param name="tip">돋은 것의 크기</param>
        /// <param name="jelly">빛 받는 쪽의 젤과 소기관을 그린다</param>
        public static void Sac(DotCanvas c, float x, float y, float a, float b, Grade grade, in Skin skin, float wobble, float phase, float tip = 1f, bool jelly = true, float square = Square)
        {
            if (grade != Grade.C) Tips(c, x, y, a - 1f, b - 1f, grade, skin, tip, square);
            int x0 = Mathf.FloorToInt(x - a - wobble - 3f), wide = Mathf.CeilToInt((a + wobble + 3f) * 2f) + 1;
            if (_u.Length < wide) { _u = new float[wide]; _uq = new float[wide]; }
            for (int i = 0; i < wide; i++)
            {
                float u = Mathf.Abs(x0 + i + 0.5f - x) / a;
                _uq[i] = Mathf.Pow(u, square - 1f);
                _u[i] = _uq[i] * u;
            }
            float small = Mathf.Min(a, b), deep = skin.thick + skin.depth + wobble + 2f;
            float inside = Mathf.Pow(Mathf.Max(0f, 1f - deep / small), square), outside = Mathf.Pow(1f + (wobble + 3f) / small, square);
            for (int j = Mathf.FloorToInt(y - b - wobble - 3f); j <= y + b + wobble + 3f; j++)
            {
                float t = j + 0.5f - y, v = Mathf.Abs(t) / b, vq = Mathf.Pow(v, square - 1f), vn = vq * v, gy = vq / b;
                for (int i = 0; i < wide; i++)
                {
                    float kn = _u[i] + vn;
                    if (kn > outside) continue;
                    int px = x0 + i;
                    float s = px + 0.5f - x;
                    if (kn >= inside)
                    {
                        float k = Mathf.Pow(kn, 1f / square), gx = _uq[i] / a, g = Mathf.Sqrt(gx * gx + gy * gy), d = (k - 1f) * kn / (k * g), turn = Mathf.Atan2(t / b, s / a);
                        d -= wobble * (Mathf.Sin(turn * 3f + phase) * 0.6f + Mathf.Sin(turn * 5f + phase * 2.1f) * 0.4f);
                        int color = Wall(skin, d, gx / g * Mathf.Sign(s), gy / g * Mathf.Sign(t), DotCanvas.Gate(px, j));
                        if (color != skin.fill || !jelly) { c.Px(px, j, color); continue; }
                    }
                    float glow = 0f;
                    if (jelly) { float p = (s + a * 0.45f) / (a * 1.1f), q = (t + b * 0.62f) / (b * 0.62f); glow = p * p + q * q; }
                    c.Px(px, j, jelly && glow < 1f && (1f - Mathf.Sqrt(glow)) * 0.8f > DotCanvas.Gate(px, j) ? 2 : skin.fill);
                }
            }
            if (!jelly) return;
            float m = small / 93f;
            c.Disc(x - a * 0.7f, y - b * 0.62f, 5f * m, 6);
            c.Disc(x - a * 0.58f, y - b * 0.76f, 2.4f * m, 6);
            c.Disc(x + a * 0.74f, y - b * 0.3f, 4f * m, 2);
            c.Disc(x + a * 0.66f, y - b * 0.5f, 2.5f * m, 2);
            c.Disc(x - a * 0.78f, y + b * 0.18f, 3f * m, 2);
        }

        /// <summary>막 안쪽인지. 1보다 작으면 안이다.</summary>
        public static float InSac(float x, float y, float a, float b, float square = Square) =>
            Mathf.Pow(Mathf.Pow(Mathf.Abs(x) / a, square) + Mathf.Pow(Mathf.Abs(y) / b, square), 1f / square);

        static readonly Vector4[] Around = new Vector4[241];
        static readonly float[] Along = new float[241];

        /// <summary>둘레를 따라 같은 간격으로 돋은 것들.</summary>
        static void Tips(DotCanvas c, float x, float y, float a, float b, Grade grade, in Skin skin, float k, float square)
        {
            int steps = Around.Length - 1;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)(i % steps) / steps * Mathf.PI * 2f - Mathf.PI * 0.5f, u = Mathf.Cos(t), v = Mathf.Sin(t), e = 2f / square;
                float px = a * Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), e), py = b * Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), e);
                Vector2 n = new Vector2(Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(px) / a, square - 1f) / a, Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(py) / b, square - 1f) / b).normalized;
                Around[i] = new Vector4(x + px, y + py, n.x, n.y);
                Along[i] = i == 0 ? 0f : Along[i - 1] + Vector2.Distance(Around[i], Around[i - 1]);
            }
            float total = Along[steps];
            int count = Mathf.Max(6, Mathf.RoundToInt(total / (grade == Grade.B ? 9f : grade == Grade.A ? 25f : 33f) / k));
            bool own = skin.tipMiddle > 0;
            int light = own ? skin.tipLight : skin.light, middle = own ? skin.tipMiddle : skin.middle, dark = own ? skin.tipDark : skin.dark;
            for (int pass = 0; pass < 2; pass++)
            {
                int j = 0;
                for (int i = 0; i < count; i++)
                {
                    float at = (i + 0.5f) / count * total;
                    while (j < steps && Along[j] < at) j++;
                    float px = Around[j].x, py = Around[j].y, nx = Around[j].z, ny = Around[j].w, tx = -ny, ty = nx;
                    if (grade == Grade.B)
                    {
                        float l = (i % 2 == 1 ? 5f : 7f) * Mathf.Max(0.7f, k);
                        c.Line(px, py, px + nx * l + tx * 1.5f, py + ny * l + ty * 1.5f, pass == 0 ? 0 : nx + ny < 0f ? light : middle, pass == 0 ? 3f : 1f);
                    }
                    else if (grade == Grade.A)
                    {
                        float l = 7f * k, r = 4.6f * k, u = px + nx * (l + 1f), v = py + ny * (l + 1f);
                        c.Line(px, py, px + nx * l, py + ny * l, pass == 0 ? 0 : dark, pass == 0 ? 4f : 2f);
                        c.Disc(u, v, pass == 0 ? r + 1f : r, pass == 0 ? 0 : middle);
                        if (pass == 1) c.Disc(u - 1.2f * k, v - 1.4f * k, 1.8f * k, light);
                    }
                    else
                    {
                        float l = (i % 2 == 1 ? 16f : 24f) * k, w = 7.5f * k, fx = px - nx * 2f, fy = py - ny * 2f;
                        if (pass == 0) { c.Tri(fx - tx * (w + 1.6f), fy - ty * (w + 1.6f), fx + tx * (w + 1.6f), fy + ty * (w + 1.6f), px + nx * (l + 3f), py + ny * (l + 3f), 0); continue; }
                        c.Tri(fx - tx * w, fy - ty * w, fx + tx * w, fy + ty * w, px + nx * l, py + ny * l, middle);
                        // 빛은 왼쪽 위에서 온다
                        float side = tx * -0.6f + ty * -0.8f > 0f ? 1f : -1f;
                        c.Tri(fx + tx * w * side, fy + ty * w * side, fx, fy, px + nx * l, py + ny * l, light);
                    }
                }
            }
        }

        // ───────────────────────── 입 ─────────────────────────

        /// <summary>이빨 달린 입.</summary>
        /// <param name="open">벌린 정도 (라디안)</param>
        public static void Mouth(DotCanvas c, float cx, float cy, float r, float open, float dir = 0f)
        {
            float ox = cx - Mathf.Cos(dir) * r * 0.28f, oy = cy - Mathf.Sin(dir) * r * 0.28f;
            for (int y = Mathf.FloorToInt(cy - r - 1f); y <= cy + r + 1f; y++)
                for (int x = Mathf.FloorToInt(cx - r - 1f); x <= cx + r + 1f; x++)
                {
                    float u = x + 0.5f - cx, v = y + 0.5f - cy;
                    if (u * u + v * v > (r + 0.6f) * (r + 0.6f)) continue;
                    float a = x + 0.5f - ox, b = y + 0.5f - oy, d = Mathf.Sqrt(a * a + b * b);
                    float q = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(b, a) - dir + Mathf.PI, Mathf.PI * 2f) - Mathf.PI);
                    if (q < open) c.Px(x, y, (open - q) * d < 1.6f ? 1 : d < r * 0.5f + DotCanvas.Gate(x, y) * r * 0.35f ? 0 : 8);
                }
            int n = r > 16f ? 4 : 3;
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < n; i++)
                {
                    float d = r * (0.42f + i * 0.8f / n), a = dir + s * open, u = Mathf.Cos(a), v = Mathf.Sin(a), half = r * 0.4f / n, h = Mathf.Min(r * 0.3f, d * Mathf.Sin(open) * 0.72f);
                    float x = ox + u * d, y = oy + v * d;
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > r * r * 1.04f) continue;
                    c.Tri(x - u * half, y - v * half, x + u * half, y + v * half, x + s * v * h, y - s * u * h, 7);
                }
        }
    }
}
