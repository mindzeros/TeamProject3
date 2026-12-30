using UnityEngine;

namespace CellGame
{
    /// <summary>맵 특징이 실제로 벌어지는 장면. 맵을 고를 때 이름 위에 놓인다.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class TraitScene
    {
        static readonly SceneStage S = new SceneStage();
        /// <summary>어두운 쪽부터 밝은 쪽까지.</summary>
        static readonly int[] Skin = { 14, 15, 16, 17, 18 }, Bone = { 3, 4, 5, 6, 7 };

        /// <summary>장면이 없는 특징이면 false. 그때는 데이터에 넣은 아이콘을 쓴다.</summary>
        public static bool Draw(DotCanvas canvas, StageTrait trait, SceneCast cast, float time, bool moving)
        {
            S.c = canvas;
            S.cast = cast;
            S.me = CellWorld.Instance != null && CellWorld.Instance.Player.Look != null ? CellWorld.Instance.Player.Look : cast.me;
            S.x = S.y = 0f;
            S.s = 40f;
            S.t = time;
            S.on = moving;
            S.count = 0;
            switch (trait)
            {
                case StompTrait _: Stomp(canvas, cast); return true;
                case StampedeTrait _: Stampede(canvas); return true;
                case PillarTrait _: Pillars(canvas, cast); return true;
                case CurrentTrait _: Current(canvas); return true;
                case PuddleTrait _: Puddles(canvas); return true;
                case HeartbeatTrait _: Heartbeat(); return true;
                case FogTrait _: Fog(canvas); return true;
                case NerveTrait _: Nerve(); return true;
                default: return false;
            }
        }

        /// <summary>그림자가 먼저 보이고, 발이 내리꽂힌다.</summary>
        static void Stomp(DotCanvas c, SceneCast cast)
        {
            float p = S.Beat(0.7f, 0.2f), down = p < 0.45f ? 0f : p < 0.55f ? Mathf.Pow((p - 0.45f) * 10f, 2f) : p < 0.85f ? 1f : 1f - SceneStage.Ease((p - 0.85f) / 0.15f);
            S.Ring(0f, 0.18f, 0.86f, 0.045f, 18, down < 0.5f ? 14 : 0);
            S.Foe(0, 0.32f, 0.36f, down > 0.9f ? 0.12f : 0.2f, 0f, down > 0.9f ? 0.6f : 0f);
            if (down > 0.95f && p < 0.8f) S.Ring(0f, 0.18f, 0.9f + (p - 0.55f) * 1.4f, 0.06f, 18, 18);
            int lift = Mathf.RoundToInt((1f - down) * 16f);
            if (cast.foot != null)
            {
                c.Stamp(cast.foot, 2, 4 + lift / 3, 5 + lift / 4, null, 0);
                c.Stamp(cast.foot, 2, 0, -lift, Skin);
            }
        }

        /// <summary>떼 지어 한쪽으로 몰려간다.</summary>
        static void Stampede(DotCanvas c)
        {
            for (int i = 0; i < 9; i++)
            {
                float u = Mathf.Repeat(i * 0.37f + (S.on ? S.t * 0.55f : 0.1f), 1f), x = -50f + u * 100f, y = (DotCanvas.Hash(i, 5f) - 0.5f) * 46f - u * 8f, w = (S.on ? S.t * 14f : 0f) + i * 2f;
                Vector2 from = new Vector2(x, y);
                for (int j = 1; j < 13; j++)
                {
                    var to = new Vector2(x - j * 1.5f, y + Mathf.Sin(j * 0.6f + w) * 1.8f + j * 0.25f);
                    c.Line(from.x, from.y, to.x, to.y, j < 6 ? 28 : 27);
                    from = to;
                }
                c.Disc(x, y, 4.4f, 0);
                c.Disc(x, y, 3.4f, 28);
                c.Disc(x + 0.6f, y - 0.8f, 1.8f, 7);
            }
        }

        /// <summary>뼈 기둥이 길을 막는다. 적이 부딪혀 튕긴다.</summary>
        static void Pillars(DotCanvas c, SceneCast cast)
        {
            float p = S.Beat(0.8f, 0.35f), hit = 1f - Mathf.Abs(p * 2f - 1f);
            for (int i = 0; i < 3; i++)
            {
                int x = i == 0 ? -34 : i == 1 ? 4 : 36, y = i == 0 ? 12 : i == 1 ? -14 : 13, up = S.on && i == 1 && hit > 0.9f ? 1 : 0;
                if (cast.bone == null) { c.Disc(x, y, 17f, 0); c.Disc(x, y, 15.5f, 6); c.Disc(x, y, 8f, 4); continue; }
                c.Stamp(cast.bone, 4, x + 3, y + 4, null, 0);
                c.Stamp(cast.bone, 4, x + up, y, Bone);
                c.Disc(x + up, y, 7.5f, 3);
                c.Disc(x + up, y + 0.8f, 6f, 2);
                for (int k = 0; k < 7; k++) c.Disc(x + up + (DotCanvas.Hash(k, i) - 0.5f) * 9f, y + (DotCanvas.Hash(k, i + 5f) - 0.5f) * 9f, 1.3f, k % 2 == 0 ? 4 : 9);
            }
            S.Foe(1, SceneStage.Mix(-0.95f, -0.5f, hit), SceneStage.Mix(-0.75f, -0.45f, hit), 0.19f);
            if (S.on && hit > 0.9f) S.Hit(-0.36f, -0.4f, 0.2f);
        }

        /// <summary>물결이 모두를 한쪽으로 떠민다.</summary>
        static void Current(DotCanvas c)
        {
            float push = S.on ? 0.55f + 0.45f * Mathf.Sin(S.t * 2.6f) : 0.8f, flow = S.on ? S.t * 60f : 0f;
            for (int i = 0; i < 6; i++)
            {
                float y = -26f + i * 10f, start = -54f + Mathf.Repeat(i * 41f + flow, 60f) - 10f;
                for (int pass = 0; pass < 2; pass++)
                    for (float x = Mathf.Max(-54f, start); x < start + 62f && x < 54f; x += 1f)
                    {
                        float v = y + Mathf.Sin(x * 0.12f + i + flow * 0.03f) * 3.4f, k = (x - start) / 62f, r = (0.6f + 1.5f * k) * (0.6f + 0.4f * push);
                        if (pass == 0) c.Disc(x, v, r + 1.2f, 0); else c.Disc(x, v, r, k > 0.75f ? 7 : k > 0.35f ? 43 : 12);
                    }
                if (start + 62f < 54f) c.Tri(start + 60f, y - 5f + Mathf.Sin((start + 62f) * 0.12f + i + flow * 0.03f) * 3.4f, start + 60f, y + 5f + Mathf.Sin((start + 62f) * 0.12f + i + flow * 0.03f) * 3.4f, start + 69f, y + Mathf.Sin((start + 62f) * 0.12f + i + flow * 0.03f) * 3.4f, 7);
            }
            float drift = S.on ? Mathf.Repeat(S.t * 0.35f, 1f) : 0.4f;
            S.Foe(0, -1.1f + drift * 2.2f, -0.12f, 0.24f, 0f, 0f, 0.3f * push);
            S.Foe(2, -1.1f + Mathf.Repeat(drift + 0.55f, 1f) * 2.2f, 0.42f, 0.18f, 0f, 0f, 0.3f * push);
        }

        /// <summary>독 웅덩이에 발을 들인 적이 녹는다.</summary>
        static void Puddles(DotCanvas c)
        {
            Pool(c, 12f, 9f, 42f, 0);
            Pool(c, -36f, -13f, 19f, 1);
            Pool(c, 30f, -20f, 13f, 2);
            float p = S.Beat(0.35f, 0.55f), size = 0.32f * (1f - 0.5f * p);
            S.Foe(1, 0.28f, 0.1f + p * 0.1f, size, 0.8f);
            for (int i = 0; i < 4; i++) { float q = S.on ? Mathf.Repeat(S.t * 0.9f + i * 0.27f, 1f) : 0.3f + i * 0.15f; S.Disc(0.12f + i * 0.13f, 0.02f - q * 0.55f, 0.05f * (1.2f - q), i % 2 == 0 ? 23 : 22); }
        }

        static void Pool(DotCanvas c, float x, float y, float r, int seed)
        {
            for (int j = Mathf.FloorToInt(y - r * 0.6f); j <= y + r * 0.6f; j++)
                for (int i = Mathf.FloorToInt(x - r * 1.1f); i <= x + r * 1.1f; i++)
                {
                    float a = (i + 0.5f - x) / r, b = (j + 0.5f - y) / (r * 0.48f), turn = Mathf.Atan2(b, a), d = Mathf.Sqrt(a * a + b * b) - 0.06f * Mathf.Sin(turn * 5f + seed * 2f + (S.on ? S.t * 2f : 0f));
                    if (d > 1.06f) continue;
                    c.Px(i, j, d > 0.96f ? 0 : d > 0.84f ? 23 : DotCanvas.Gate(i, j) < (d - 0.3f) * 1.3f ? 22 : 21);
                }
            for (int i = 0; i < 4; i++)
            {
                float q = S.on ? Mathf.Repeat(S.t * 0.8f + i * 0.31f + seed * 0.2f, 1f) : 0.5f, u = x + (DotCanvas.Hash(i, seed) - 0.5f) * r * 1.2f, v = y + (DotCanvas.Hash(i, seed + 4f) - 0.5f) * r * 0.5f;
                if (q < 0.8f) c.Ring(u, v, 1f + q * 3f, 1f, 18);
            }
        }

        /// <summary>쿵 뛸 때마다 모두 밀려난다.</summary>
        static void Heartbeat()
        {
            float p = S.Beat(0.9f, 0.45f), kick = Mathf.Exp(-p * 7f), push = SceneStage.Ease(Mathf.Clamp01(p * 2.2f)) * (1f - SceneStage.Ease((p - 0.55f) / 0.45f));
            S.Wave(0f, 0f, 1.25f, p, 11);
            for (int i = 0; i < 4; i++) { float a = i * 1.57f + 0.6f, d = 0.72f + push * 0.32f; S.Foe(i, Mathf.Cos(a) * d * 1.15f, Mathf.Sin(a) * d * 0.72f, 0.16f, 0f, 0f, Mathf.Cos(a) * push * 0.4f, Mathf.Sin(a) * push * 0.4f); }
            S.Heart(0f, -0.04f, 0.4f + kick * 0.12f, 11, 12);
        }

        /// <summary>안개가 숨 쉬듯 넓어졌다 좁아진다. 가까운 곳만 보인다.</summary>
        static void Fog(DotCanvas c)
        {
            float open = 19f + (S.on ? Mathf.Sin(S.t * 1.8f) * 7f : 0f), drift = S.on ? S.t * 6f : 0f;
            S.Foe(0, 0.95f, -0.1f, 0.2f);
            S.Foe(2, -0.9f, 0.25f, 0.17f);
            S.Me(0f, 0f, 0.26f);
            for (int j = -34; j < 34; j++)
                for (int i = -54; i < 54; i++)
                {
                    float far = Mathf.Sqrt(i * i + j * j), edge = Mathf.Max(Mathf.Abs(i) / 54f, Mathf.Abs(j) / 34f), puff = Mathf.Sin((i + drift) * 0.13f + j * 0.05f) + Mathf.Sin(j * 0.19f - (i - drift) * 0.07f);
                    float thick = Mathf.Clamp01((far - open + puff * 2f) / 9f) * Mathf.Clamp01((1.06f - edge + puff * 0.06f) * 4f), gate = DotCanvas.Gate(i, j);
                    if (thick * 0.97f > gate) c.Px(i, j, puff > 0.7f ? 28 : puff > -0.5f ? 27 : 26);
                }
        }

        /// <summary>줄이 먼저 보이고, 그 자리에 번개가 친다.</summary>
        static void Nerve()
        {
            float p = S.Beat(0.8f, 0.8f);
            bool struck = p > 0.55f && p < 0.95f;
            for (int i = 0; i < 2; i++)
            {
                float v0 = i == 0 ? -0.62f : 0.66f, v1 = i == 0 ? 0.5f : -0.42f;
                if (struck) S.Bolt(-1.3f, v0, 1.3f, v1, i + 3);
                else for (int k = 0; k < 16; k += 2) S.Line(-1.3f + k * 0.1625f, SceneStage.Mix(v0, v1, k / 16f), -1.3f + (k + 1) * 0.1625f, SceneStage.Mix(v0, v1, (k + 1) / 16f), 32, 0.05f);
            }
            S.Foe(0, 0.16f, struck ? 0.06f : 0f, 0.24f, 0f, struck ? 0.8f : 0f);
            if (struck) S.Hit(0.06f, 0f, 0.34f);
        }
    }
}
