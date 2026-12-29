using UnityEngine;

namespace CellGame
{
    /// <summary>여러 화면에 똑같이 나오는 작은 그림들. 같은 뜻에는 늘 같은 그림을 쓴다.</summary>
    public static class FleshSigns
    {
        /// <summary>성장 포인트. 배 속에 모이는 먹이와 같은 호박색 알이다.</summary>
        public static void Growth(DotCanvas c, float x, float y, float r)
        {
            c.Disc(x, y, r + 1.2f, 0);
            c.Disc(x, y, r, 16);
            c.Disc(x, y - r * 0.08f, r * 0.92f, 17);
            c.Disc(x - r * 0.3f, y - r * 0.36f, r * 0.32f, 18);
        }

        /// <summary>뽑기권. 맵에 떨어져 있는 것과 같은 생김새다.</summary>
        /// <param name="used">다 쓴 자리는 테두리만 남는다</param>
        /// <param name="floor">이 등급 이상만 나오는 뽑기권. 등급의 색을 띠고, DNA 대신 "B+"나 "S"가 찍힌다</param>
        public static void Ticket(DotCanvas c, float x, float y, bool used = false, Grade floor = Grade.C)
        {
            int[] paper = Papers[(int)floor];
            int l = Mathf.RoundToInt(x) - 10, t = Mathf.RoundToInt(y) - 6;
            for (int j = -1; j <= 12; j++)
                for (int i = -1; i <= 21; i++)
                {
                    if (!Inside(i, j, 1)) continue;
                    bool body = Inside(i, j, 0);
                    c.Px(l + i, t + j, !body ? 0 : used ? 2 : paper[j < 2 ? 0 : j > 9 ? 2 : 1]);
                }
            if (used) return;
            if (floor != Grade.C) { Stamp(c, l + 10, t + 2, floor); return; }
            // 두 가닥이 꼬인 DNA
            for (int j = 2; j <= 9; j++)
            {
                float a = Mathf.Sin((j - 2) / 7f * Mathf.PI * 1.5f + 0.75f) * 2.6f;
                c.Px(l + 10 + Mathf.RoundToInt(a), t + j, 10);
                c.Px(l + 10 - Mathf.RoundToInt(a), t + j, 9);
                if (j % 2 == 1) for (int i = -Mathf.RoundToInt(Mathf.Abs(a)) + 1; i < Mathf.RoundToInt(Mathf.Abs(a)); i++) c.Px(l + 10 + i, t + j, 15);
            }
        }

        /// <summary>등급마다의 종이 색. 위, 가운데, 아래.</summary>
        static readonly int[][] Papers = { new[] { 18, 17, 16 }, new[] { 33, 32, 31 }, new[] { 43, 42, 41 }, new[] { 7, 18, 17 } };
        static readonly string[][] Letters =
        {
            null,
            new[] { "1111.", "1...1", "1...1", "1111.", "1...1", "1...1", "1111." },
            new[] { ".111.", "1...1", "1...1", "11111", "1...1", "1...1", "1...1" },
            new[] { ".1111", "1....", "1....", ".111.", "....1", "....1", "1111." },
        };

        /// <summary>뽑기권 가운데에 찍는 등급 글자. 더 높은 등급도 나올 수 있으면 +가 붙는다.</summary>
        static void Stamp(DotCanvas c, int x, int top, Grade floor)
        {
            string[] letter = Letters[(int)floor];
            bool plus = floor < Grade.S;
            int left = x - (plus ? 4 : 2);
            for (int j = 0; j < letter.Length; j++)
                for (int i = 0; i < letter[j].Length; i++)
                    if (letter[j][i] == '1') c.Px(left + i, top + j, 0);
            if (!plus) return;
            for (int k = -1; k <= 1; k++) { c.Px(left + 7 + k, top + 3, 0); c.Px(left + 7, top + 3 + k, 0); }
        }

        static bool Inside(int i, int j, int grow)
        {
            if (i < -grow || i > 20 + grow || j < -grow || j > 11 + grow) return false;
            // 양옆이 동그랗게 파여 있다
            float d = Mathf.Min((i + 1) * (i + 1), (i - 21) * (i - 21)) + (j - 5.5f) * (j - 5.5f);
            return d > (3.2f - grow) * (3.2f - grow);
        }

        /// <summary>도는 DNA 두 가닥. 뒤로 돌아간 알은 작고 어둡게 그려 깊이를 만든다.</summary>
        /// <param name="split">1에 가까울수록 두 가닥이 벌어진다</param>
        public static void Helix(DotCanvas c, float x, float y, float high, float wide, float angle, float split = 0f, bool dead = false)
        {
            int rungs = Mathf.Clamp(Mathf.RoundToInt(high * 0.18f), 5, 11);
            float ball = Mathf.Max(1.3f, high * 0.11f), half = wide * (1f + split * 2.2f);
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < rungs; i++)
                {
                    float v = y + ((i + 0.5f) / rungs * 2f - 1f) * high, a = angle + i * 0.56f, u = Mathf.Cos(a) * half, z = Mathf.Sin(a);
                    if (pass == 1)
                    {
                        if (split < 0.05f) c.Line(x - u, v, x + u, v, dead ? 2 : 4, Mathf.Max(1f, ball * 0.6f));
                        continue;
                    }
                    float side = pass == 0 ? -1f : 1f;
                    // 앞쪽 가닥과 뒤쪽 가닥이 번갈아 바뀐다
                    if (z * side > 0f) Bead(c, x + u, v, z, ball, true, dead);
                    if (-z * side > 0f) Bead(c, x - u, v, -z, ball, false, dead);
                }
        }

        static void Bead(DotCanvas c, float x, float y, float z, float ball, bool amber, bool dead)
        {
            float r = ball * (0.8f + 0.3f * z);
            bool front = z > 0f;
            c.Disc(x, y, r + 1f, 0);
            c.Disc(x, y, r, dead ? (front ? 3 : 2) : amber ? (front ? 17 : 15) : front ? 5 : 3);
            if (r > 1.6f) c.Disc(x - r * 0.3f, y - r * 0.35f, r * 0.45f, dead ? (front ? 4 : 3) : amber ? (front ? 18 : 16) : front ? 7 : 4);
        }

        /// <summary>내 세포 수.</summary>
        public static void Cells(DotCanvas c, float x, float y)
        {
            for (int i = 0; i < 3; i++)
            {
                float u = x + (i == 0 ? 3f : i == 1 ? -3f : 6f), v = y + (i == 0 ? -2f : i == 1 ? 3f : 5f), r = i == 0 ? 4.2f : i == 1 ? 3f : 2.6f;
                c.Disc(u, v, r + 1f, 0);
                c.Disc(u, v, r, 22);
                c.Px(u - 1f, v - 1f, 7);
            }
        }

        /// <summary>연구 데이터. 푸른 액체가 든 시험관이다.</summary>
        public static void Research(DotCanvas c, float x, float y, float s = 1f)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? 1.2f : 0f;
                c.Line(x - 4f * s, y + 5f * s, x + 4f * s, y - 5f * s, pass == 0 ? 0 : 33, 6.5f * s + g * 2f);
                if (pass == 0) continue;
                c.Line(x - 4f * s, y + 5f * s, x + 1f * s, y - 1f * s, 27, 4.4f * s);
                c.Line(x - 4.6f * s, y + 3.6f * s, x + 1f * s, y - 3.6f * s, 7, 1f);
                c.Line(x + 2f * s, y - 8f * s, x + 7f * s, y - 4f * s, 5, 2.4f * s);
            }
        }

        /// <summary>위험도. 찬 이빨이 많을수록 위험하다.</summary>
        /// <param name="x">첫 이빨의 가운데</param>
        public static void Danger(DotCanvas c, float x, float y, int level, int total = 5, float gap = 12f)
        {
            for (int i = 0; i < total; i++)
            {
                float u = x + i * gap;
                bool on = i < level;
                c.Tri(u - 6f, y - 6f, u + 6f, y - 6f, u, y + 8f, 0);
                c.Tri(u - 4f, y - 5f, u + 4f, y - 5f, u, y + 5f, on ? 10 : 2);
                if (on) c.Tri(u - 4f, y - 5f, u, y - 5f, u, y + 5f, 11);
            }
        }

        /// <summary>몇 번째 맵인지. 지나온 곳은 삼킨 초록 알, 남은 곳은 뼈빛 점, 마지막은 뇌다.</summary>
        public static void Steps(DotCanvas c, float x, float y, int total, int now, float gap = 15f)
        {
            for (int i = 0; i < total; i++)
            {
                float u = x + (i - (total - 1) * 0.5f) * gap;
                if (i == total - 1) { Brain(c, u, y, i == now); continue; }
                c.Disc(u, y, i == now ? 6f : 4.4f, 0);
                if (i < now) { c.Disc(u, y, 3.4f, 21); continue; }
                c.Disc(u, y, i == now ? 4.8f : 3f, i == now ? 22 : 5);
                if (i == now) c.Disc(u - 1f, y - 1f, 1.6f, 7);
            }
        }

        static void Brain(DotCanvas c, float x, float y, bool now)
        {
            float k = now ? 1.25f : 1f;
            for (int pass = 0; pass < 2; pass++)
                foreach (var p in new[] { new Vector2(-3f, -2f), new Vector2(1f, -3f), new Vector2(4f, 0f), new Vector2(2f, 3f), new Vector2(-2f, 3f) })
                    c.Disc(x + p.x * k, y + p.y * k, 3.4f * k + (pass == 0 ? 1.2f : 0f), pass == 0 ? 0 : 42);
            c.Line(x - 2f * k, y - 1f, x, y + 1f, 41);
            c.Line(x, y + 1f, x + 4f * k, y - 1f, 41);
        }
    }
}
