using System;
using System.Collections.Generic;
using UnityEngine;
using static CellGame.SceneStage;

namespace CellGame
{
    /// <summary>
    /// 능력이 실제로 일어나는 장면. 아이콘 대신 먹이의 막 안에 들어간다. 글을 읽지 않아도 무슨 능력인지 보여야 한다.
    /// 이름표는 "가지 파일.노드 id" 또는 "Dna.파일 이름"이다. 여기에 없는 능력은 데이터에 넣은 아이콘이 대신 나온다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class AbilityScene
    {
        static readonly SceneStage Stage = new SceneStage();
        static readonly Dictionary<TechNode, string> Keys = new Dictionary<TechNode, string>();

        public static bool Has(string key) => key != null && Scenes.ContainsKey(key);

        public static string KeyOf(TechNode node, GameDatabase db)
        {
            if (!string.IsNullOrEmpty(node.scene)) return node.scene;
            if (Keys.TryGetValue(node, out string key)) return key;
            Keys.Clear();
            foreach (var tech in db.techs) if (tech != null) foreach (var n in tech.nodes) Keys[n] = (tech.type == TechType.None ? "Common" : tech.type.ToString()) + "." + n.id;
            return Keys.TryGetValue(node, out key) ? key : null;
        }

        public static string KeyOf(DnaData dna) => !string.IsNullOrEmpty(dna.scene) ? dna.scene : "Dna." + (dna.name.StartsWith("DNA_") ? dna.name.Substring(6) : dna.name);

        /// <summary>장면에 나오는 개수. 등급이 높아 네 발을 쏘면 그림에서도 네 발이 나간다.</summary>
        public static int CountOf(IReadOnlyList<StatModifier> stats, IReadOnlyList<CellAbility> abilities)
        {
            if (abilities != null) foreach (var ability in abilities)
                foreach (string name in new[] { "count", "jumps", "ring" })
                    if (ability != null && ability.GetType().GetField(name)?.GetValue(ability) is int n && n > 0) return n;
            foreach (var m in stats)
                if (m.stat == StatType.ThrowCount || m.stat == StatType.ThrowPierce || m.stat == StatType.ThrowBounce || m.stat == StatType.DashCharges || m.stat == StatType.TendrilCount) return Mathf.RoundToInt(m.value);
            return 0;
        }

        /// <param name="moving">올려 둔 동안에만 움직인다</param>
        public static void Draw(DotCanvas canvas, string key, SceneCast cast, CellLook me, TechType tech, int count, float x, float y, float s, float time, bool moving)
        {
            if (!Scenes.TryGetValue(key, out var scene) || cast == null) return;
            Stage.c = canvas;
            Stage.cast = cast;
            Stage.me = me != null ? me : cast.me;
            Stage.x = x;
            Stage.y = y;
            Stage.s = s;
            Stage.t = time;
            Stage.on = moving;
            Stage.count = count;
            switch (tech)
            {
                case TechType.White: Stage.Tint(32, 33); break;
                case TechType.Red: Stage.Tint(10, 11); break;
                case TechType.Succubus: Stage.Tint(41, 42); break;
                default: Stage.Tint(21, 22); break;
            }
            scene(Stage);
        }

        const float Pi = Mathf.PI, Tau = Mathf.PI * 2f;

        // ───────────────────────── 여러 능력이 같이 쓰는 장면 ─────────────────────────

        /// <summary>내가 던진 덩어리들이 부채꼴로 날아간다.</summary>
        static void Toss(SceneStage a, int n, float spread, float size)
        {
            float p = a.Beat(0.9f, 0.62f), fly = Ease((p - 0.2f) / 0.6f);
            for (int i = 0; i < n; i++)
            {
                float dir = n > 1 ? (i / (n - 1f) - 0.5f) * spread : 0f, d = Mix(0.3f, 1.05f, fly);
                if (fly > 0f) a.Rush(-0.55f + Cos(dir) * (d - 0.12f), Sin(dir) * (d - 0.12f), 0.42f * fly, 3, dir, size * 1.5f);
                a.Chunk(i, -0.55f + Cos(dir) * d, Sin(dir) * d, size);
            }
            a.Arm(-0.55f, 0.1f, Mix(-0.62f, -0.05f, Ease(p * 4f)), Mix(-0.5f, 0.12f, Ease(p * 4f)), 0.25f, 0.1f);
            a.Me(-0.62f, 0.05f, 0.42f);
        }

        /// <summary>대쉬. 뒤로 긴 선이 남고 앞으로 늘어난다.</summary>
        static void Charge(SceneStage a, float from, float to, float p, float size = 0.4f)
        {
            float u = Mix(from, to, Ease(p));
            a.Rush(u - size * 0.7f, 0f, 0.3f + 0.7f * p, 5, 0f, size * 1.7f);
            a.Me(u, 0f, size, 0f, 0f, 0.35f * (1f - Mathf.Abs(p - 0.5f)));
        }

        static void Orbiters(SceneStage a, int n, float r, float size, Action<int, float, float, float> draw)
        {
            float turn = a.on ? a.t * 2.4f : -0.5f;
            a.Ring(0f, 0f, r + 0.02f, 0.03f, 36, 26, turn * 0.1f);
            for (int i = 0; i < n; i++) { float q = turn + i * Tau / n; draw(i, Cos(q) * r, Sin(q) * r, size); }
        }

        /// <summary>적들이 가장자리로 밀려난다.</summary>
        static void PushedOut(SceneStage a, int n, float p, float size, float from = 0.5f, float to = 0.8f, float turn = 0.4f)
        {
            for (int i = 0; i < n; i++) { float q = i * Tau / n + turn, d = Mix(from, to, Ease(p * 1.4f)); a.Foe(i, Cos(q) * d, Sin(q) * d, size, 0f, p > 0.15f && p < 0.35f ? 0.8f : 0f, Cos(q) * 0.2f, Sin(q) * 0.2f); }
        }

        static void Tentacles(SceneStage a, int n, float me, float reach, bool feed = true)
        {
            for (int i = 0; i < n; i++)
            {
                float q = i * Tau / n - 0.35f, u = Cos(q) * reach, v = Sin(q) * reach;
                if (i < 4) a.Foe(i, u, v, 0.23f, 0f, 0f, -Cos(q) * 0.2f, -Sin(q) * 0.2f);
                a.Tentacle(Cos(q) * me * 0.7f, Sin(q) * me * 0.7f, u * 0.86f, v * 0.86f, i * 1.7f, 0.09f);
                if (!feed) continue;
                float p = a.Beat(1.2f, 0.4f), d = Mix(reach * 0.8f, me * 0.6f, Mathf.Repeat(p + i * 0.3f, 1f));
                a.Drop(Cos(q) * d, Sin(q) * d, 0.055f, 11, 12);
            }
            a.Me(0f, 0f, me);
        }

        /// <summary>내 피가 흐르듯 상대의 크기가 나에게 온다.</summary>
        static void Suck(SceneStage a, float u0, float v0, float u1, float v1, int drops, float bend = 0.15f, float size = 0.07f)
        {
            float p = a.Beat(1.1f, 0.3f);
            for (int i = 0; i < drops; i++) { float k = Mathf.Repeat(p + i / (float)drops, 1f); Vector2 q = Curve(u0, v0, u1, v1, bend, k); a.Drop(q.x, q.y, size * (1.25f - k * 0.5f), 10, 12); }
        }

        static void Pellets(SceneStage a, int n, float from, float to)
        {
            float p = a.Beat(0.9f, 0.45f);
            for (int i = 0; i < n; i++) { float k = Mathf.Repeat(p + DotCanvas.Hash(i, 2f), 1f), q = i * 2.4f, d = Mix(from, to, k * k); a.Pellet(Cos(q) * d, Sin(q) * d, 0.055f); }
        }

        static void Asleep(SceneStage a, float u, float v, float r) { a.Ring(u, v, r, 0.05f, 11, 14); }

        static readonly Dictionary<string, Action<SceneStage>> Scenes = new Dictionary<string, Action<SceneStage>>
        {
            // ───────────────────────── 공용 변이 ─────────────────────────
            ["Common.c_judge"] = a => { float p = a.Beat(0.8f, 0.7f); a.Ring(-0.2f, 0f, 0.62f + 0.1f * Ease(p), 0.05f, 18, 18); a.Ring(-0.2f, 0f, 0.74f + 0.14f * Ease(p), 0.04f, 17, 18, 0.03f); a.Me(-0.2f, 0f, 0.52f, 0.35f); a.Foe(0, 0.72f + (a.on ? Sin(a.t * 40f) * 0.02f : 0f), 0.12f, 0.24f); },
            ["Common.c_bite"] = a => { float p = a.Beat(1.5f, 0.75f); bool bit = p > 0.5f; a.Foe(0, 0.42f, 0f, 0.5f); if (bit) a.Bitten(0.42f, 0f, 0.5f, Pi); a.Me(-0.42f + (bit ? 0f : 0.1f), 0f, 0.5f, bit ? 0.3f : 0.75f); if (bit) for (int i = 0; i < 5; i++) { float q = Pi * 0.5f + (i - 2f) * 0.55f; a.Drop(0.02f + Cos(q) * 0.2f, -0.5f - (p - 0.5f) * 0.5f + Sin(q) * 0.22f, 0.07f, 11, 12); } },
            ["Common.c_speed"] = a => { a.Tail(-0.05f, 0f, 7, 0.95f); a.Me(0.28f, 0f, 0.48f, 0f, 0f, 0.15f); },
            ["Common.c_shell"] = a => { a.Me(0f, 0f, 0.5f); a.Plate(0f, 0f, 0.7f, 0f, Pi, 0.17f); if (a.on) { float p = a.Beat(1.2f, 0f); a.Shot(Mix(1f, 0.74f, Mathf.Min(1f, p * 2f)), Mix(0f, 0.6f, Mathf.Max(0f, p - 0.5f) * 2f)); } else a.Shot(0.84f, 0f); },
            ["Common.c_heal"] = a => { float p = a.Beat(0.7f, 0.45f); Asleep(a, 0f, 0f, 0.72f); a.Me(0f, 0f, Mix(0.36f, 0.68f, Ease(p))); for (int i = 0; i < 6; i++) { float q = i * Tau / 6f + 0.3f, d = Mix(0.95f, 0.5f, Mathf.Repeat(p * 2f + i * 0.17f, 1f)); a.Drop(Cos(q) * d, Sin(q) * d, 0.06f, 22, 23); } },
            ["Common.c_dash"] = a => { float p = a.Beat(1.1f, 0.8f); bool hit = p > 0.7f; a.Foe(1, 0.55f + (hit ? (p - 0.7f) * 0.8f : 0f), 0f, 0.36f, 0f, hit && a.on ? 0.7f : 0f); Charge(a, -0.6f, 0.02f, Mathf.Min(1f, p / 0.7f), 0.46f); if (hit) a.Hit(0.3f, -0.02f, 0.3f); },
            ["Common.c_cool"] = a => { float p = a.Beat(0.6f, 0.4f); for (int i = 0; i < 6; i++) { float k = Mathf.Repeat(p + i / 6f, 1f), r = 0.06f + 0.1f * k; float u = 0.2f + k * 0.55f + Sin(i * 2f) * 0.12f, v = 0f - k * 0.85f + Cos(i * 3f) * 0.08f; a.Ring(u, v, r, 0.03f, 28); a.Disc(u - r * 0.4f, v - r * 0.4f, 0.02f, 7); } a.Me(-0.28f, 0.2f, 0.48f, 0.3f, -0.6f); },
            ["Common.c_far"] = a => { float p = a.Beat(0.8f, 1f); a.Ring(-0.72f, 0.28f, 0.22f, 0.05f, 28, 10); a.Path(-0.72f, 0.28f, 0.62f, 0.1f, 0.55f, 13); Vector2 q = Curve(-0.72f, 0.28f, 0.6f, 0.1f, 0.55f, Ease(p)); a.Me(q.x, q.y, 0.36f, 0f, 0f, 0.25f, 0.1f); },
            ["Common.c_arm"] = a => { float lift = a.on ? Sin(a.t * 5f) * 0.08f : 0f; a.Chunk(0, 0.36f, -0.5f + lift, 0.3f); a.Arm(-0.2f, 0.3f, 0.28f, -0.28f + lift, -0.45f, 0.22f); a.Me(-0.3f, 0.34f, 0.48f); },
            ["Common.c_grab"] = a => { float p = a.on ? 0.5f + 0.5f * Sin(a.t * 5f) : 0.8f; a.Foe(1, 0.42f, -0.05f, 0.44f); a.Arm(-0.4f, 0.1f, 0.4f, Mix(-0.72f, -0.52f, p), -0.3f, 0.11f); a.Arm(-0.4f, 0.1f, 0.4f, Mix(0.66f, 0.45f, p), 0.3f, 0.11f); a.Me(-0.58f, 0.05f, 0.38f); },
            ["Common.c_more"] = a => Toss(a, a.N(1) + 1, 0.9f, 0.2f),
            ["Common.c_wind"] = a => { float q = a.on ? a.t * 9f : -0.7f; a.Arc(0f, 0.1f, 0.78f, 0.05f, 28, q - 1.3f, 1.1f); a.Arc(0f, 0.1f, 0.66f, 0.03f, 27, q - 1.1f, 0.9f); a.Arm(0f, 0.1f, Cos(q) * 0.6f, 0.1f + Sin(q) * 0.6f, 0.1f, 0.1f); a.Chunk(1, Cos(q) * 0.72f, 0.1f + Sin(q) * 0.72f, 0.24f); a.Me(0f, 0.1f, 0.36f); },
            ["Common.c_xp"] = a => { Pellets(a, 12, 1f, 0.45f); a.Me(0f, 0f, 0.5f); a.Disc(0f, 0.02f, 0.34f, 19); for (int i = 0; i < 9; i++) { float q = i * 2.4f, d = Mathf.Sqrt(i / 9f) * 0.26f; a.Pellet(Cos(q) * d, 0.02f + Sin(q) * d, 0.075f); } },
            ["Common.c_boss"] = a => { float p = a.Beat(1.4f, 0.7f); a.Giant(0.62f, 0f, 0.92f); a.Bitten(0.62f, 0f, 0.86f, Pi); a.Me(-0.52f + (p > 0.5f ? 0f : 0.12f), 0f, 0.32f, p > 0.5f ? 0.3f : 0.8f); },
            ["Common.c_shot"] = a => { float p = a.Beat(1.1f, 0.55f); a.Foe(0, 0.66f, -0.28f, 0.28f, 0f, a.on && p > 0.85f ? 0.8f : 0f); a.Me(-0.5f, 0.2f, 0.42f); a.Path(-0.2f, 0.08f, 0.5f, -0.22f, 0f, 7, 21); a.Spore(Mix(-0.2f, 0.5f, p), Mix(0.08f, -0.22f, p), 0.13f); },
            ["Common.c_pulse"] = a => { float p = a.Beat(1f, 0.75f); a.Wave(0f, 0f, 0.95f, p, 18, 2); PushedOut(a, 4, p, 0.2f, 0.62f, 0.76f); a.Me(0f, 0f, 0.34f * (p < 0.15f ? 1.15f : 1f)); },
            ["Common.c_moon"] = a => { Orbiters(a, a.N(1), 0.72f, 0.2f, (i, u, v, r) => a.Chunk(i, u, v, r)); a.Me(0f, 0f, 0.42f); },
            ["Common.c_static"] = a => { int n = a.N(2, 6); a.Boom(-0.55f, 0f, 0.4f, a.Beat(1.3f, 0.3f)); for (int i = 0; i < n; i++) { float q = n > 1 ? (i / (n - 1f) - 0.5f) * 2f : 0f, u = 0.55f - Mathf.Abs(q) * 0.2f, v = q * 0.66f; a.Foe(i, u, v, 0.24f, 0f, a.on ? 0.3f : 0f); a.Bolt(-0.45f, 0f, u - 0.14f, v, i); } },
            ["Common.c_drop"] = a => { float p = a.Beat(1.1f, 0.6f), y = Mix(-0.95f, 0.05f, p * p); a.Foe(0, 0f, 0.5f, 0.34f, 0f, 0f, 0f, p > 0.85f ? -0.3f : 0f); a.Rush(0f, y - 0.2f, 0.5f, 4, Pi * 0.5f, 0.5f); a.Chunk(0, 0f, y, 0.32f); if (p > 0.85f) a.Hit(0f, 0.25f, 0.3f); },
            ["Common.c_shove"] = a => { float p = a.Beat(1f, 0.6f); a.Wave(0f, 0f, 0.8f, p, 28, 1); PushedOut(a, 5, p, 0.19f, 0.45f, 0.78f); a.Me(0f, 0f, 0.34f, 0f, 0f, 0f, 0f, p < 0.25f ? 0.6f : 0f, 11); for (int i = 0; i < 4; i++) { float q = i * 1.6f + 0.8f; a.Drop(Cos(q) * 0.45f, Sin(q) * 0.45f, 0.05f, 10, 12); } },

            // ───────────────────────── 연구 ─────────────────────────
            ["Meta.Growth"] = a => { float p = a.Beat(1.1f, 0.35f); a.Ring(-0.28f, 0f, 0.7f, 0.05f, 18, 16); a.Me(-0.28f, 0f, 0.5f + 0.08f * Ease(p), 0.45f + 0.3f * Mathf.Abs(Sin(p * Tau))); for (int i = 0; i < 4; i++) { float u = -0.05f + (i + 1f - p) * 0.3f; if (u > 0f) a.Pellet(u, 0f, 0.1f); } },
            ["Meta.Absorb"] = a => Scenes["Common.c_bite"](a),
            ["Meta.Resist"] = a => Scenes["White.thick"](a),
            ["Meta.Bullet"] = a => Scenes["Common.c_shell"](a),
            ["Meta.Recover"] = a => Scenes["Common.c_heal"](a),
            ["Meta.StartSize"] = a => { float p = a.Beat(0.7f, 1f); a.Me(-0.66f, 0.42f, 0.2f); a.Path(-0.48f, 0.3f, -0.2f, 0.12f, 0.2f, 4, 18); a.Me(0.24f, -0.06f, Mix(0.24f, 0.64f, Ease(p * 1.5f))); },
            ["Meta.Speed"] = a => Scenes["Common.c_speed"](a),
            ["Meta.Cooldown"] = a => Scenes["Common.c_cool"](a),
            ["Meta.Strike"] = a => Scenes["Common.c_dash"](a),
            ["Meta.Boss"] = a => Scenes["Common.c_boss"](a),
            ["Meta.Xp"] = a => Scenes["Common.c_xp"](a),
            ["Meta.Point"] = a => { a.Me(0f, 0f, 0.86f); a.Disc(0f, 0.02f, 0.52f, 19); FleshSigns.Growth(a.c, a.x, a.y + (a.on ? Sin(a.t * 6f) * a.s * 0.06f : 0f), a.s * 0.36f); },
            ["Meta.Luck"] = a => { Flesh.PreyBody(a.c, a.x, a.y, Grade.S, a.s * 0.64f, a.on ? 1f : 0f, a.t); FleshSigns.Helix(a.c, a.x, a.y, a.s * 0.44f, a.s * 0.2f, a.on ? a.t * 4f : 0.6f); },
            ["Meta.Reward"] = a => { float up = a.on ? Sin(a.t * 6f) * 1.4f : 0f; FleshSigns.Research(a.c, a.x - a.s * 0.4f, a.y + 1f - up, a.s / 17f); FleshSigns.Research(a.c, a.x + a.s * 0.34f, a.y - 1f + up, a.s / 17f); },
            ["Meta.Ticket"] = a => { float up = a.on ? Sin(a.t * 6f) * 1.5f : 0f; float u = Mathf.Max(4f, a.s * 0.2f), v = Mathf.Max(7f, a.s * 0.36f); FleshSigns.Ticket(a.c, a.x - u, a.y - v - up); FleshSigns.Ticket(a.c, a.x + u, a.y + v + up); },
            ["Meta.StageTicket"] = a => { float p = a.Beat(0.9f, 0.45f); a.Boom(0f, 0.1f, 0.95f, Mathf.Clamp(p, 0.05f, 0.95f)); FleshSigns.Ticket(a.c, a.x, a.y + a.s * (0.1f - 0.3f * Sin(Mathf.Clamp01(p) * Pi))); },
            // 합성에서 나올 뽑기권. 아직 아무것도 넣지 않았으면 빈 자리만 보인다
            ["Ticket.None"] = a => FleshSigns.Ticket(a.c, a.x, a.y, true),
            ["Ticket.C"] = a => FleshSigns.Ticket(a.c, a.x, a.y),
            ["Ticket.B"] = a => FleshSigns.Ticket(a.c, a.x, a.y, false, Grade.B),
            ["Ticket.A"] = a => FleshSigns.Ticket(a.c, a.x, a.y, false, Grade.A),
            ["Ticket.S"] = a => FleshSigns.Ticket(a.c, a.x, a.y, false, Grade.S),

            // ───────────────────────── 백혈구 ─────────────────────────
            ["White.devour"] = a => { float p = a.Beat(1.3f, 0.35f), open = Mix(0.95f, 0.35f, Ease((p - 0.5f) * 4f)); float u = Mix(0.75f, 0.12f, Ease(p * 2f)); a.Me(-0.18f, 0f, 0.74f, open); if (p < 0.62f) a.Foe(0, u, 0f, 0.27f); },
            ["White.eat"] = a => { float p = a.Beat(1.2f, 0.4f); a.Me(-0.42f, 0f, 0.52f, 0.5f + 0.3f * Mathf.Abs(Sin(p * Pi * 2f))); for (int i = 0; i < 4; i++) { float u = -0.2f + (i + 1f - p) * 0.34f; if (u > -0.16f) a.Foe(i, u, Sin(i * 2f) * 0.06f, 0.15f); } },
            ["White.judge"] = a => { float p = a.on ? 0.5f + 0.5f * Sin(a.t * 4f) : 0.7f; for (int i = 0; i < 12; i++) { float q = i * Tau / 12f; a.Line(-0.25f + Cos(q) * 0.62f, Sin(q) * 0.62f, -0.25f + Cos(q) * (0.76f + 0.1f * p), Sin(q) * (0.76f + 0.1f * p), 18, 0.05f); } a.Me(-0.25f, 0f, 0.55f); a.Foe(0, 0.72f + (a.on ? Sin(a.t * 45f) * 0.02f : 0f), 0.35f, 0.17f); a.Foe(1, 0.78f, -0.28f + (a.on ? Sin(a.t * 38f) * 0.02f : 0f), 0.15f); },
            ["White.teeth"] = a => { float p = a.Beat(2f, 0.2f); bool shut = p > 0.55f; float open = shut ? 0.42f : 0.9f; a.Me(-0.1f, 0f, 0.86f); Flesh.Mouth(a.c, a.x - 0.1f * a.s, a.y, 0.86f * a.s, open); for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 5; i++) { float d = 0.3f + i * 0.13f, q = k * open * 0.72f; a.Tri(-0.34f + Cos(q) * d - 0.05f, Sin(q) * d, -0.34f + Cos(q) * d + 0.05f, Sin(q) * d, -0.34f + Cos(q) * d, Sin(q) * d - k * 0.13f, 6); } a.Foe(0, 0.52f, 0f, 0.22f); },
            ["White.whole"] = a => { float p = a.on ? 0.5f + 0.5f * Sin(a.t * 4f) : 0.5f; a.Me(0f, 0f, 0.82f + 0.03f * p, 0f, 0f, 0.1f, 0.15f); a.Disc(0.06f, 0.14f, 0.5f, 1); a.Foe(1, 0.06f + (a.on ? Sin(a.t * 9f) * 0.03f : 0f), 0.14f, 0.44f); a.Arc(0.06f, 0.14f, 0.54f, 0.06f, 33, -2.2f, 0.9f); },
            ["White.heavy"] = a => { float p = a.Beat(1.3f, 0.9f), up = p < 0.6f ? Sin(p / 0.6f * Pi) * 0.25f : 0f; bool down = p > 0.6f; a.Line(-0.95f, 0.62f, 0.95f, 0.62f, 28, 0.05f); if (down) { float q = (p - 0.6f) * 2f; for (int i = -1; i <= 1; i += 2) { a.Puff(i * (0.55f + q * 0.25f), 0.52f, 0.17f, 3, 4, 5); a.Puff(i * (0.75f + q * 0.2f), 0.46f, 0.1f, 3, 4, 5); a.Line(i * 0.2f, 0.66f, i * 0.42f, 0.84f, 28, 0.04f); a.Line(i * 0.42f, 0.84f, i * 0.36f, 0.95f, 28, 0.03f); } } a.Me(0f, -0.02f - up, 0.6f, 0f, 0f, 0f, down ? 0.12f : 0f); },
            ["White.hunt"] = a => { a.Boom(-0.62f, 0.34f, 0.3f, a.Beat(1f, 0.35f)); a.Rush(-0.3f, -0.1f, 0.42f, 4, -0.25f, 0.6f); a.Me(0f, -0.12f, 0.4f, 0.5f, -0.2f, 0.25f, -0.05f); a.Foe(0, 0.68f + (a.on ? Sin(a.t * 12f) * 0.05f : 0f), -0.36f, 0.22f); },
            ["White.prey"] = a => { float p = a.Beat(1.3f, 0.7f); bool bite = p > 0.45f; a.Giant(0.35f, 0.2f, 0.86f); a.Me(-0.36f, -0.34f, 0.44f, bite ? 0.35f : 0.85f, 0.55f); if (bite) for (int i = 0; i < 6; i++) { float q = -0.3f + i * 0.45f, d = 0.24f + (p - 0.45f) * 0.6f; a.Drop(0.02f + Cos(q - 1.2f) * d, -0.08f + Sin(q - 1.2f) * d, 0.08f, 11, 12); } },
            ["White.quake"] = a => { float p = a.Beat(0.9f, 0.85f); a.Quake(0f, 0.18f, 0.95f, p); for (int i = 0; i < 3; i++) { float q = i * Tau / 3f + 0.5f; a.Foe(i, Cos(q) * 0.7f, 0.05f + Sin(q) * 0.36f - Mathf.Abs(Sin(p * Pi)) * 0.12f, 0.17f); } a.Boom(0f, 0.02f, 0.42f, Mathf.Min(0.55f, p + 0.12f)); },
            ["White.maw"] = a => { a.Swirl(0f, 0f, 0.98f); float p = a.Beat(0.7f, 0.4f); for (int i = 0; i < 3; i++) { float k = Mathf.Repeat(p + i / 3f, 1f), q = i * Tau / 3f + k * 2f, d = Mix(0.9f, 0.45f, k); a.Foe(i, Cos(q) * d, Sin(q) * d, 0.18f * (1f - k * 0.4f)); } a.Me(0f, 0f, 0.42f, 0.8f, 0.2f); },
            ["White.king"] = a => { a.Me(0f, 0.18f, 0.62f); a.Crown(0f, -0.4f, 0.62f); if (a.on) for (int i = 0; i < 6; i++) { float q = i * Tau / 6f + a.t; a.Drop(Cos(q) * 0.85f, 0.15f + Sin(q) * 0.72f, 0.04f, 17, 18); } },
            ["White.macro"] = a => { float p = a.Beat(1f, 0.3f); a.Me(-0.12f, 0f, 0.96f, Mix(0.9f, 0.5f, Ease((p - 0.6f) * 4f))); for (int i = 0; i < 4; i++) a.Foe(i, 0.3f + 0.24f * Cos(i * 1.7f) - p * 0.2f, (i - 1.5f) * 0.2f, 0.16f); },
            ["White.judgement"] = a => { float p = a.Beat(0.8f, 0.9f); a.Quake(0f, 0.3f, 1f, p, 3); for (int i = 0; i < 5; i++) { float q = i * Tau / 5f; a.Foe(i, Cos(q) * 0.72f, 0.18f + Sin(q) * 0.36f - Sin(p * Pi) * 0.3f, 0.13f); } a.Me(0f, p < 0.2f ? -0.5f + p * 2.5f : 0f, 0.46f, 0f, 0f, 0f, 0.15f); },
            ["White.bulwark"] = a => { float p = a.Beat(1.3f, 0.3f); a.Me(-0.3f, 0f, 0.44f); for (int i = -1; i <= 1; i++) a.Plate(-0.3f, 0f, 0.78f, i * 0.62f, 0.27f, 0.2f); for (int i = -1; i <= 1; i++) a.Shot(Mix(0.98f, 0.62f, p), i * 0.4f, 0.09f); },
            ["White.thick"] = a => { Flesh.Round(a.c, a.x, a.y, 0.92f * a.s, new Flesh.Skin { light = 33, middle = 32, dark = 31, fill = 30, shade = -1, line = 0, thick = 0.36f * a.s }, 0.03f * a.s, 4, a.on ? a.t * 2f : 0f); a.Me(0f, 0f, 0.5f); },
            ["White.heal"] = a => { float p = a.Beat(0.8f, 0.3f), gap = 1f - Ease(p * 1.2f); a.Me(0f, 0f, 0.7f); for (int i = 0; i < 5; i++) { float q = -0.5f + (i - 2f) * 0.22f; a.Disc(Cos(q) * 0.72f, Sin(q) * 0.72f, 0.24f * gap, 1); } a.Arc(0f, 0f, 0.72f, 0.05f, 11, -0.5f, 0.62f); for (int i = 0; i < 4; i++) { float q = -0.9f + i * 0.28f, d = Mix(0.98f, 0.62f, Mathf.Repeat(p + i * 0.25f, 1f)); a.Drop(Cos(q) * d, Sin(q) * d, 0.07f, 32, 7); } },
            ["White.turret"] = a => { float p = a.Beat(1.3f, 0.6f); a.Foe(0, 0.7f, -0.3f, 0.26f, 0f, a.on && p > 0.85f ? 0.8f : 0f); a.Me(-0.46f, 0.22f, 0.46f); float d = Mix(0.4f, 1.05f, p), q = -0.42f; a.Antibody(-0.46f + Cos(q) * d, 0.22f + Sin(q) * d, q, 0.2f); },
            ["White.mirror"] = a => { float p = a.Beat(1.1f, 0.75f); a.Me(-0.4f, 0f, 0.46f); a.Plate(-0.4f, 0f, 0.7f, 0f, 1.1f, 0.12f); a.Path(0.3f, 0f, 0.95f, -0.62f, 0f, 6, 12); a.Path(0.3f, 0f, 0.95f, 0.62f, 0f, 6, 28); bool back = p > 0.5f; float k = back ? (p - 0.5f) * 2f : 1f - p * 2f; if (back) a.Spore(Mix(0.32f, 0.92f, k), Mix(0f, 0.6f, k), 0.1f); else a.Shot(Mix(0.32f, 0.92f, k), Mix(0f, -0.6f, k), 0.1f); if (p > 0.45f && p < 0.65f) a.Hit(0.32f, 0f, 0.2f); },
            ["White.thorn"] = a => { float p = a.Beat(1.4f, 0.7f); a.Spikes(-0.25f, 0f, 0.46f, 14, 0.28f); a.Me(-0.25f, 0f, 0.46f); a.Foe(1, 0.66f + (p > 0.5f ? 0.06f : 0f), 0f, 0.28f, 0f, p > 0.5f && a.on ? 0.5f : 0f); for (int i = 0; i < 4; i++) a.Drop(0.5f + i * 0.08f, -0.34f - i * 0.05f - p * 0.1f, 0.055f, 10, 12); },
            ["White.panic"] = a => { float p = a.Beat(1f, 0.55f); a.Boom(0f, 0f, 0.62f, Mathf.Clamp(p, 0.05f, 0.55f)); PushedOut(a, 5, p, 0.18f, 0.5f, 0.82f); a.Me(0f, 0f, 0.26f, 0f, 0f, 0f, 0f, 0f, 11); },
            ["White.fan"] = a => { int n = a.N(5, 11); float p = a.Beat(1.1f, 0.6f); a.Me(-0.58f, 0f, 0.4f); for (int i = 0; i < n; i++) { float q = n > 1 ? (i / (n - 1f) - 0.5f) * 1.5f : 0f, d = Mix(0.4f, 1.35f, p); a.Antibody(-0.58f + Cos(q) * d, Sin(q) * d, q, 0.15f); } },
            ["White.iron"] = a => { float turn = a.on ? a.t * 0.8f : 0f; a.Me(0f, 0f, 0.4f); for (int i = 0; i < 6; i++) a.Plate(0f, 0f, 0.62f, i * Tau / 6f + turn, 0.44f, 0.18f); for (int i = 0; i < 6; i++) a.Plate(0f, 0f, 0.88f, (i + 0.5f) * Tau / 6f + turn, 0.44f, 0.18f); },
            ["White.storm"] = a => { int n = a.N(8, 14); float p = a.Beat(1.1f, 0.6f); for (int i = 0; i < n; i++) { float q = i * Tau / n + 0.2f, d = Mix(0.35f, 0.95f, p); a.Antibody(Cos(q) * d, Sin(q) * d, q, 0.15f); } a.Me(0f, 0f, 0.4f); },
            ["White.rebirth"] = a => { float p = a.Beat(0.6f, 0.75f), k = Ease(p * 1.4f); Flesh.Round(a.c, a.x, a.y + 0.12f * a.s, 0.72f * a.s, Flesh.Dead(0.1f * a.s, 0f), 0.02f * a.s, 5); for (int i = 0; i < 4; i++) { float q = -Pi * 0.5f + (i - 1.5f) * 0.4f; a.Tri(Cos(q - 0.2f) * 0.76f, 0.12f + Sin(q - 0.2f) * 0.76f, Cos(q + 0.2f) * 0.76f, 0.12f + Sin(q + 0.2f) * 0.76f, Cos(q) * 0.42f, 0.12f + Sin(q) * 0.42f, 1); } a.Me(0f, Mix(0.2f, -0.24f, k), Mix(0.2f, 0.44f, k)); },
            ["White.fortress"] = a => { Orbiters(a, a.N(4, 8), 0.72f, 0.2f, (i, u, v, r) => a.White(u, v, r)); float p = a.Beat(1.6f, 0.6f); for (int i = 0; i < 3; i++) { float q = i * Tau / 3f - 0.3f, d = Mix(0.4f, 1f, Mathf.Repeat(p + i * 0.33f, 1f)); a.Antibody(Cos(q) * d, Sin(q) * d, q, 0.14f); } a.Me(0f, 0f, 0.42f); },
            ["White.citadel"] = a => { a.Plate(0f, 0f, 0.92f, 0f, Pi, 0.12f); a.Spikes(0f, 0f, 0.66f, 8, 0.16f, 26, 27, 0.4f); a.Plate(0f, 0f, 0.7f, 0f, Pi, 0.14f); a.Me(0f, 0f, 0.48f, 0f, 0f, 0f, 0f, a.on ? 0.25f + 0.25f * Sin(a.t * 5f) : 0f, 18); },
            ["White.run"] = a => { Charge(a, -0.5f, -0.1f, a.Beat(1.4f, 0.7f), 0.44f); a.Foe(0, 0.66f + (a.on ? Sin(a.t * 16f) * 0.04f : 0f), -0.12f, 0.22f); a.Path(0.8f, -0.1f, 1f, -0.3f, 0.2f, 3, 27); },
            ["White.legs"] = a => { for (int i = 0; i < 6; i++) { float k = i / 5f - 0.5f, step = a.on ? Sin(a.t * 16f + i * 1.9f) * 0.14f : (i % 2 == 0 ? 0.12f : -0.12f); a.Arm(k * 0.6f, 0.05f, k * 1.35f + step, 0.76f, k * 0.3f, 0.08f); } a.Rush(-0.42f, -0.25f, 0.42f, 3, 0f, 0.5f); a.Me(0.05f, -0.16f, 0.5f, 0f, 0f, 0.12f); },
            ["White.rush"] = a => { float p = a.Beat(1.2f, 0.3f); bool go = p > 0.55f; if (go) { a.Boom(-0.55f, 0f, 0.4f, (p - 0.5f) * 1.4f); a.Rush(-0.05f, 0f, 0.9f, 5, 0f, 0.7f); a.Me(0.35f, 0f, 0.46f, 0f, 0f, 0.45f); } else { a.Me(-0.18f, 0f, 0.5f, 0f, 0f, -0.35f); for (int i = 0; i < 3; i++) a.Arc(-0.18f, 0f, 0.66f + i * 0.13f, 0.05f, 28, Pi, 0.7f - i * 0.14f); a.Tri(0.62f, -0.16f, 0.62f, 0.16f, 0.88f, 0f, 28); } },
            ["White.breath"] = a => { float p = a.Beat(0.7f, 0.7f); a.Ring(0f, 0f, 0.86f, 0.14f, 25); a.Arc(0f, 0f, 0.86f, 0.14f, 28, -Pi * 0.5f + p * Pi, p * Pi); a.Me(0f, 0f, 0.52f * (1f + 0.06f * Sin(p * Tau))); },
            ["White.again"] = a => { int n = a.N(1, 4) + 1; float p = a.Beat(0.8f, 0.92f) * n; Vector2 at = new Vector2(-0.8f, 0.4f), last = at; for (int i = 0; i < n; i++) { var to = new Vector2(Mix(-0.8f, 0.55f, (i + 1f) / n), i % 2 == 0 ? -0.42f : 0.4f); float k = Ease(p - i); a.Path(at.x, at.y, to.x, to.y, 0f, 6); a.Ring(at.x, at.y, 0.2f, 0.05f, 28, 9); if (p > i) last = Vector2.Lerp(at, to, k); at = to; } a.Me(last.x, last.y, 0.34f); },
            ["White.crash"] = a => { float p = a.Beat(1.1f, 0.85f); if (p > 0.55f) a.Foe(1, 0.72f, 0f, 0.3f, 0f, 0.8f); else a.Foe(1, 0.6f, 0f, 0.3f); Charge(a, -0.65f, -0.12f, Mathf.Min(1f, p * 1.8f), 0.4f); if (p > 0.55f) a.Boom(0.34f, 0f, 0.62f, (p - 0.5f) * 1.1f); },
            ["White.inertia"] = a => { float p = a.Beat(1.2f, 0.9f); for (int i = 0; i < 7; i++) { float v = (i - 3f) * 0.16f; a.Line(-0.98f + Mathf.Abs(v) * 0.6f, v, 0f, v, i % 2 == 0 ? 28 : 27, 0.045f); } a.Foe(1, 0.72f, 0f, 0.36f, 0f, 0f, 0f, 0.4f); a.Me(Mix(-0.4f, 0.1f, Ease(p * 1.2f)), 0f, 0.42f, 0f, 0f, 0.3f); if (p > 0.75f) a.Hit(0.45f, 0f, 0.36f); },
            ["White.instinct"] = a => { a.Path(-0.35f, 0.3f, 0.66f, -0.4f, 0.45f, 9, 18); a.Foe(0, 0.68f, -0.42f, 0.24f); a.Me(-0.42f, 0.3f, 0.46f); a.Eye(-0.34f, 0.2f, 0.26f, 0.7f, 17); },
            ["White.armor"] = a => { float p = a.Beat(1.1f, 0.8f), u = Mix(-0.5f, -0.05f, Ease(p * 1.3f)); a.Foe(1, 0.72f + Mathf.Max(0f, p - 0.7f) * 0.5f, 0f, 0.3f); a.Rush(u - 0.34f, 0f, 0.5f, 5, 0f, 0.7f); a.Me(u, 0f, 0.44f); a.Plate(u - 0.06f, 0f, 0.62f, 0f, 0.95f, 0.22f); if (p > 0.72f) a.Hit(0.52f, 0f, 0.24f); },
            ["White.shard"] = a => { int n = a.N(6, 12); float p = a.Beat(1.1f, 0.7f); for (int i = 0; i < n; i++) { float q = Pi + (n > 1 ? (i / (n - 1f) - 0.5f) * 2.6f : 0f), d = 0.25f + p * 0.8f; a.Shard(0.2f + Cos(q) * d, Sin(q) * d, q, 0.15f); } a.Me(0.42f, 0f, 0.4f, 0f, 0f, 0.3f); },
            ["White.stream"] = a => { float flow = a.on ? a.t * 6f : 0f; for (int k = -2; k <= 2; k++) for (int i = 0; i < 40; i++) { float u = -1f + i * 0.05f, v = k * 0.3f + Sin(u * 4f - flow + k) * 0.09f; a.Disc(u, v, 0.05f, (i + k * 3 + (int)(flow * 2f)) % 7 < 2 ? 12 : 10); } a.Me(0.05f, Sin(-flow) * 0.06f, 0.46f, 0f, 0f, 0.2f); },
            ["White.comet"] = a => { float p = a.on ? Sin(a.t * 30f) * 0.02f : 0f; for (int i = 0; i < 8; i++) { float k = i / 7f; a.Disc(-0.95f + k * 1.05f, 0.62f - k * 0.6f + (a.on ? Sin(a.t * 14f + i) * 0.04f : 0f), 0.1f + k * 0.34f, k < 0.4f ? 10 : k < 0.7f ? 11 : 17); } for (int i = 0; i < 6; i++) { float k = i / 5f; a.Disc(-0.6f + k * 0.8f, 0.42f - k * 0.46f, 0.05f + k * 0.26f, 18); } a.Me(0.36f + p, -0.24f, 0.44f, 0f, 0f, 0.15f, -0.1f); },
            ["White.endless"] = a => { float q = a.on ? a.t * 5f : 0.4f; for (int i = 14; i > 0; i--) { float k = q - i * 0.36f; a.Disc(Cos(k) * 0.66f, Sin(k * 2f) * 0.4f, 0.05f + 0.012f * (14 - i), i > 7 ? 27 : 28); } a.Me(Cos(q) * 0.66f, Sin(q * 2f) * 0.4f, 0.32f); },

            // ───────────────────────── 적혈구 ─────────────────────────
            ["Red.arm"] = a => { float p = a.Beat(1.1f, 0.8f), k = Ease((p - 0.25f) * 1.8f); a.Foe(1, 0.76f, -0.1f, 0.26f, 0f, a.on && p > 0.8f ? 0.8f : 0f); a.Arm(-0.5f, 0.2f, Mix(-0.7f, 0.05f, Ease(p * 4f)), Mix(-0.7f, -0.05f, Ease(p * 4f)), 0.3f, 0.2f); if (p > 0.2f) { a.Rush(Mix(0f, 0.42f, k), -0.1f, 0.55f, 5, 0f, 0.5f); a.Chunk(0, Mix(0f, 0.5f, k), -0.1f, 0.27f); } if (p > 0.78f) a.Hit(0.66f, -0.1f, 0.26f); a.Me(-0.55f, 0.25f, 0.46f); },
            ["Red.reach"] = a => { float p = a.on ? 0.5f + 0.5f * Sin(a.t * 4f) : 1f; a.Chunk(1, 0.72f, -0.36f, 0.26f); a.Arm(-0.6f, 0.4f, Mix(0.1f, 0.6f, p), Mix(0f, -0.3f, p), 0.18f, 0.09f); a.Me(-0.62f, 0.42f, 0.36f); },
            ["Red.hands"] = a => { float w = a.on ? Sin(a.t * 14f) : 1f; a.Rush(-0.35f, 0.15f, 0.5f, 4, 0f, 0.6f); a.Arm(0f, 0.05f, 0.3f + w * 0.35f, -0.4f, -0.3f, 0.1f); a.Arm(0f, 0.2f, 0.3f - w * 0.35f, 0.55f, 0.3f, 0.1f); a.Chunk(0, 0.4f + w * 0.38f, -0.45f, 0.17f); a.Chunk(1, 0.4f - w * 0.38f, 0.6f, 0.17f); a.Me(0f, 0.12f, 0.4f, 0f, 0f, 0.15f); },
            ["Red.both"] = a => Toss(a, a.N(1) + 1, 0.75f, 0.23f),
            ["Red.pierce"] = a => { int n = Mathf.Min(5, a.N(2) + 1); float p = a.Beat(1f, 1f), u = Mix(-0.95f, 0.86f, p); a.Line(-0.98f, 0f, u, 0f, 28, 0.07f); for (int i = 0; i < n; i++) { float at = -0.6f + (i + 0.5f) * 1.25f / n; a.Foe(i, at, 0f, Mathf.Min(0.34f, 0.7f / n), 0f, a.on && Mathf.Abs(u - at) < 0.12f ? 0.8f : 0f); if (u > at) { a.Disc(at, 0f, 0.09f, 0); a.Line(at - 0.1f, 0f, at + 0.1f, 0f, 28, 0.05f); } } a.Chunk(0, u, 0f, 0.17f); },
            ["Red.blood"] = a => { float p = a.Beat(1.1f, 0.62f); if (p < 0.4f) { float u = Mix(-0.8f, 0.2f, p * 2.5f); a.Foe(1, 0.45f, 0f, 0.32f); a.Rush(u - 0.15f, 0f, 0.4f, 3, 0f, 0.3f); a.Chunk(0, u, 0f, 0.24f); } else { a.Foe(0, 0.72f, -0.4f, 0.18f); a.Foe(1, 0.66f, 0.5f, 0.18f); a.Boom(0.12f, 0f, 0.86f, p - 0.32f); for (int i = 0; i < 6; i++) { float q = i * Tau / 6f + 0.4f, d = 0.35f + (p - 0.4f) * 0.9f; a.Drop(0.12f + Cos(q) * d, Sin(q) * d, 0.1f, 10, 12); } } },
            ["Red.auto"] = a => { float p = a.Beat(0.9f, 0.6f); a.Me(-0.42f, 0.3f, 0.46f); a.Clock(-0.42f, 0.3f, 0.26f, p); a.Foe(0, 0.7f, -0.42f, 0.22f); Vector2 q = Curve(-0.3f, -0.1f, 0.62f, -0.36f, 0.4f, p); a.Path(-0.3f, -0.1f, 0.62f, -0.36f, 0.4f, 8); a.Chunk(0, q.x, q.y, 0.2f); },
            ["Red.copy"] = a => { float p = a.Beat(0.8f, 1f), d = 0.42f * Ease(p); a.Chunk(0, -d, 0f, 0.42f); a.Chunk(0, d, 0f, 0.42f); if (p > 0.8f) for (int i = 0; i < 5; i++) a.Line(0f, -0.4f + i * 0.2f, 0f, -0.32f + i * 0.2f, 28, 0.04f); a.Arc(0f, 0f, 0.86f, 0.05f, 28, -Pi * 0.5f, 0.5f); a.Tri(0.36f, -0.88f, 0.5f, -0.62f, 0.62f, -0.82f, 28); },
            ["Red.cata"] = a => { float p = a.Beat(0.8f, 0.55f); a.Path(-0.5f, -0.3f, 0.85f, 0.6f, 0.75f, 12); Vector2 q = Curve(-0.5f, -0.3f, 0.85f, 0.6f, 0.75f, p); a.Arm(-0.6f, 0.4f, Mix(-0.95f, -0.35f, Ease(p * 4f)), -0.35f, 0.2f, 0.16f); a.Chunk(1, q.x, q.y, 0.36f); a.Me(-0.6f, 0.5f, 0.36f); },
            ["Red.fan2"] = a => Toss(a, a.N(2) + 1, 1.35f, 0.18f),
            ["Red.attract"] = a => { a.Pull(0f, 0f, 1f, 0.45f, 10, 27); float p = a.Beat(0.8f, 0.35f); for (int i = 0; i < 4; i++) { float q = i * Tau / 4f + 0.6f, d = Mix(0.98f, 0.52f, Mathf.Repeat(p + i * 0.25f, 1f)); a.Chunk(i, Cos(q) * d, Sin(q) * d, 0.17f); a.Pellet(Cos(q + 0.8f) * d, Sin(q + 0.8f) * d); } a.Me(0f, 0f, 0.42f); },
            ["Red.meteor"] = a => { float p = a.Beat(1f, 0.5f); for (int i = 0; i < 4; i++) { float k = Mathf.Repeat(p + i * 0.27f, 1f), u = -0.62f + i * 0.4f + k * 0.12f, v = Mix(-0.95f, 0.5f, k); for (int j = 1; j < 5; j++) a.Disc(u - j * 0.04f, v - j * 0.13f, 0.15f - j * 0.025f, j < 3 ? 17 : 11); a.Chunk(i, u, v, 0.19f); } a.Foe(0, -0.35f, 0.72f, 0.22f); a.Foe(1, 0.4f, 0.72f, 0.22f); },
            ["Red.gatling"] = a => { float p = a.Beat(2.6f, 0.4f); a.Me(-0.62f, 0f, 0.4f, 0.5f); for (int i = 0; i < 5; i++) { float u = -0.25f + (i + p) * 0.28f; a.Rush(u - 0.08f, 0f, 0.14f, 2, 0f, 0.14f); a.Chunk(i, u, (i % 2 == 0 ? 0.05f : -0.05f), 0.14f); } },
            ["Red.grip"] = a => { float p = a.on ? 0.5f + 0.5f * Sin(a.t * 6f) : 1f; a.Foe(1, 0.15f, 0f, 0.42f - 0.05f * p, 0f, 0f, 0f, 0.35f * p); for (int k = -1; k <= 1; k += 2) { a.Arm(-0.9f, 0f, 0.15f, k * (0.52f - 0.12f * p), -k * 0.55f, 0.15f); a.Line(0.42f, k * 0.5f, 0.6f, k * 0.7f, 28, 0.05f); a.Line(0.15f, k * 0.66f, 0.17f, k * 0.86f, 28, 0.05f); } },
            ["Red.lift"] = a => { float up = a.on ? Sin(a.t * 5f) * 0.05f : 0f; a.Foe(1, 0f, -0.36f + up, 0.52f); a.Arm(-0.18f, 0.5f, -0.4f, 0.02f + up, -0.3f, 0.11f); a.Arm(0.18f, 0.5f, 0.4f, 0.02f + up, 0.3f, 0.11f); a.Me(0f, 0.62f, 0.34f, 0f, 0f, 0f, 0f); },
            ["Red.wind"] = a => { float p = a.Beat(0.7f, 0.85f); a.Ring(0.34f, -0.25f, 0.4f + 0.18f * p, 0.05f, 18, 16, p); a.Arc(0.34f, -0.25f, 0.72f, 0.1f, 17, -Pi * 0.5f + p * Pi, p * Pi); a.Arm(-0.45f, 0.35f, 0.2f, -0.12f, -0.2f, 0.13f); a.Chunk(0, 0.34f + (a.on ? Sin(a.t * 40f) * 0.02f * p : 0f), -0.25f, 0.28f); a.Me(-0.5f, 0.42f, 0.4f); },
            ["Red.swing"] = a => { float p = a.Beat(1.2f, 0.75f), q = Mix(-1.9f, 0.9f, Ease(p * 1.3f)); for (int i = 0; i < 9; i++) a.Arc(-0.35f, 0.2f, 0.95f - i * 0.02f, 0.03f, i < 4 ? 28 : 27, q - 0.65f, 0.6f - i * 0.03f); a.Foe(0, 0.4f, -0.3f, 0.22f, 0f, p > 0.5f && a.on ? 0.7f : 0f); a.Foe(1, 0.55f, 0.35f, 0.2f); a.Arm(-0.35f, 0.2f, -0.35f + Cos(q) * 0.72f, 0.2f + Sin(q) * 0.72f, 0f, 0.1f); a.Chunk(0, -0.35f + Cos(q) * 0.86f, 0.2f + Sin(q) * 0.86f, 0.24f); a.Me(-0.4f, 0.25f, 0.38f); },
            ["Red.bounce"] = a => { int n = Mathf.Min(5, a.N(2) + 1); float p = a.Beat(0.7f, 0.98f) * (n + 0.2f); Vector2 at = new Vector2(-0.95f, 0.2f), ball = at; for (int i = 0; i < n; i++) { var to = new Vector2(Mix(-0.5f, 0.72f, n > 1 ? i / (n - 1f) : 1f), i % 2 == 0 ? -0.42f : 0.42f); a.Path(at.x, at.y, to.x, to.y, 0f, 6, 28); if (p > i) ball = Vector2.Lerp(at, to, Mathf.Min(1f, p - i)); a.Foe(i, to.x, to.y + (i % 2 == 0 ? -0.2f : 0.2f), 0.24f); at = to; } a.Chunk(0, ball.x, ball.y, 0.18f); a.Hit(ball.x, ball.y, 0.14f); },
            ["Red.back"] = a => { float p = a.Beat(0.8f, 0.72f), q = p * Tau - Pi; a.Me(-0.62f, 0.1f, 0.36f); for (int i = 0; i < 20; i++) { float k = i / 19f * Tau - Pi; if (i > 1 && i < 18) a.Disc(0.1f + Cos(k) * 0.62f, 0.02f + Sin(k) * 0.46f, 0.03f, k > q ? 25 : 28); } a.Foe(0, 0.72f, 0.02f, 0.22f); a.Tri(-0.5f, 0.34f, -0.22f, 0.36f, -0.34f, 0.12f, 28); a.Chunk(0, 0.1f + Cos(q) * 0.62f, 0.02f + Sin(q) * 0.46f, 0.21f); },
            ["Red.guard"] = a => { float p = a.Beat(1.3f, 0.5f); a.Me(-0.55f, 0f, 0.4f); a.Arm(-0.4f, 0.1f, 0f, 0.1f, 0.2f, 0.1f); a.Foe(1, 0.12f, 0f, 0.42f, 0f, a.on && p > 0.8f ? 0.6f : 0f); for (int i = -1; i <= 1; i++) a.Shot(Mix(1f, 0.56f, Mathf.Repeat(p + i * 0.2f, 1f)), i * 0.32f, 0.09f); },
            ["Red.clot"] = a => { float p = a.Beat(0.8f, 0.6f); a.Goo(0f, 0.1f, 0.95f, 9, 10); a.Hit(0f, 0f, 0.2f); a.Chunk(0, 0f, -0.05f, 0.27f); for (int i = 0; i < 4; i++) { float q = i * Tau / 4f + 0.7f, u = Cos(q) * 0.66f, v = 0.08f + Sin(q) * 0.42f; a.Line(0f, 0f, u, v, 11, 0.06f); a.Foe(i, u + (a.on ? Sin(a.t * 3f + i) * 0.02f : 0f), v, 0.2f); } },
            ["Red.wreck"] = a => { float p = a.Beat(1f, 0.75f), u = Mix(-0.9f, 0f, Ease(p * 1.6f)); bool hit = p > 0.6f; if (!hit) a.Giant(0.55f, 0f, 0.55f); else for (int i = 0; i < 7; i++) { float q = (i - 3f) * 0.42f, d = 0.45f + (p - 0.6f) * 0.9f; a.Tri(Cos(q) * d + 0.1f, Sin(q) * d - 0.1f, Cos(q) * d + 0.3f, Sin(q) * d + 0.02f, Cos(q) * d + 0.12f, Sin(q) * d + 0.14f, i % 2 == 0 ? 37 : 36); } if (hit) a.Hit(0.3f, 0f, 0.42f); a.Rush(u - 0.3f, 0f, 0.6f, 5, 0f, 0.7f); a.Chunk(1, u, 0f, 0.46f); },
            ["Red.splinter"] = a => { int n = a.N(5, 12); float p = a.Beat(1.1f, 0.7f); a.Hit(-0.1f, 0f, 0.36f); a.Chunk(0, -0.1f, 0f, 0.26f); for (int i = 0; i < n; i++) { float q = i * Tau / n + 0.3f, d = 0.3f + p * 0.6f; a.Shard(-0.1f + Cos(q) * d, Sin(q) * d, q, 0.17f); } },
            ["Red.juggle"] = a => { int n = a.N(3, 6); float p = a.Beat(0.8f, 0.1f); for (int i = 0; i < n; i++) { float k = Mathf.Repeat(p + i / (float)n, 1f), q = Pi + k * Pi; a.Chunk(i, Cos(q) * 0.68f, 0.1f + Sin(q) * 0.82f, 0.2f); } a.Path(-0.68f, 0.1f, 0.68f, 0.1f, 1f, 14, 27); a.Arm(-0.1f, 0.5f, -0.62f, 0.2f, -0.3f, 0.09f); a.Arm(0.1f, 0.5f, 0.62f, 0.2f, 0.3f, 0.09f); a.Me(0f, 0.55f, 0.38f); },
            ["Red.giant"] = a => { float p = a.Beat(0.8f, 0.4f), q = Mix(-0.2f, -2.6f, Ease(p * 1.2f)); a.Arc(-0.1f, 0.55f, 0.95f, 0.05f, 28, (q - 0.2f) * 0.5f, Mathf.Abs(q) * 0.45f); a.Giant(-0.1f + Cos(q) * 0.62f, 0.5f + Sin(q) * 0.72f, 0.52f); a.Arm(-0.1f, 0.6f, -0.1f + Cos(q) * 0.3f, 0.55f + Sin(q) * 0.36f, 0.1f, 0.12f); a.Me(-0.1f, 0.68f, 0.28f); },
            ["Red.storm"] = a => { int n = a.N(8, 12); float p = a.Beat(0.9f, 0.7f); for (int i = 0; i < n; i++) { float q = i * Tau / n + p * 0.7f, d = Mix(0.35f, 0.92f, p); a.Rush(Cos(q) * (d - 0.1f), Sin(q) * (d - 0.1f), 0.2f, 2, q, 0.16f); a.Chunk(i, Cos(q) * d, Sin(q) * d, 0.16f); } a.Me(0f, 0f, 0.4f); },

            // ───────────────────────── 서큐버스 ─────────────────────────
            ["Succubus.vampire"] = a => { a.Foe(1, 0.4f, 0f, 0.58f); a.Me(-0.5f, 0f, 0.44f); a.Fangs(-0.1f, -0.12f, 0.3f, 0.3f); Suck(a, 0.3f, 0.3f, -0.5f, 0.3f, 4, 0.3f, 0.08f); },
            ["Succubus.fangs"] = a => { float p = a.on ? Mathf.Abs(Sin(a.t * 5f)) * 0.12f : 0f; a.Foe(1, 0f, 0.72f, 0.58f); a.Me(0f, -0.62f, 0.72f); a.Fangs(0f, -0.26f + p, 0.9f, 0.86f); a.Drop(-0.4f, 0.72f, 0.07f, 10, 12); a.Drop(0.36f, 0.78f, 0.07f, 10, 12); },
            ["Succubus.hunger"] = a => { float p = a.Beat(0.8f, 0.7f); a.Ring(-0.2f, 0f, 0.36f, 0.05f, 11, 12); a.Me(-0.2f, 0f, Mix(0.36f, 0.62f, Ease(p))); Suck(a, 0.95f, -0.2f, 0f, 0f, 3, -0.2f, 0.13f); a.Heart(-0.2f, 0f, 0.22f); },
            ["Succubus.bold"] = a => { float p = a.on ? Mathf.Abs(Sin(a.t * 4f)) * 0.06f : 0.05f; a.Giant(0.42f, 0.05f, 0.94f); a.Ring(-0.66f, 0.1f, 0.34f, 0.04f, 18, 12); a.Me(-0.66f + p, 0.1f, 0.26f); a.Tentacle(-0.5f + p, 0.05f, -0.12f, 0f, 0f, 0.07f); },
            ["Succubus.twice"] = a => { a.Foe(1, 0.6f, 0f, 0.38f); a.Me(-0.52f, 0f, 0.44f); Suck(a, 0.42f, -0.16f, -0.3f, -0.18f, 4, 0.4f, 0.08f); Suck(a, 0.42f, 0.16f, -0.3f, 0.18f, 4, -0.4f, 0.08f); },
            ["Succubus.arms"] = a => Tentacles(a, a.N(3, 8), 0.4f, 0.8f),
            ["Succubus.thick"] = a => { a.Foe(1, 0.62f, 0f, 0.3f, 0f, 0f, -0.25f); a.Tentacle(-0.4f, 0f, 0.5f, 0f, 0f, 0.24f); a.Me(-0.6f, 0f, 0.4f); Suck(a, 0.36f, 0f, -0.3f, 0f, 3, 0f, 0.08f); },
            ["Succubus.long"] = a => { a.Foe(0, 0.72f, -0.62f, 0.19f, 0f, 0f, -0.2f, 0.2f); a.Ring(-0.6f, 0.58f, 0.46f, 0.04f, 3, 14); a.Tentacle(-0.5f, 0.48f, 0.64f, -0.54f, 0f, 0.09f); a.Me(-0.6f, 0.58f, 0.3f); },
            ["Succubus.sticky"] = a => { a.Goo(0.36f, 0.36f, 0.5f, 40, 41); a.Foe(1, 0.36f + (a.on ? Sin(a.t * 26f) * 0.015f : 0f), 0f, 0.36f); a.Tentacle(-0.4f, -0.1f, 0.62f, -0.34f, 0f, 0.09f); a.Tentacle(-0.4f, 0.14f, 0.62f, 0.32f, 2f, 0.09f); a.Me(-0.58f, 0f, 0.36f); },
            ["Succubus.fork"] = a => { a.Tentacle(-0.5f, 0f, 0.02f, 0f, 0f, 0.13f); a.Tentacle(0.02f, 0f, 0.62f, -0.5f, 1f, 0.08f); a.Tentacle(0.02f, 0f, 0.62f, 0.5f, 2.4f, 0.08f); a.Foe(1, 0.04f, 0f, 0.24f); a.Foe(0, 0.68f, -0.54f, 0.2f); a.Foe(2, 0.68f, 0.54f, 0.2f); a.Me(-0.62f, 0f, 0.34f); },
            ["Succubus.greed"] = a => { float p = a.Beat(0.7f, 0.9f); a.Me(0f, 0f, Mix(0.55f, 0.9f, Ease(p))); a.Ring(0f, 0f, 0.62f, 0.06f, 7, 20); for (int i = 0; i < 4; i++) { float q = i * Tau / 4f + Pi * 0.25f, d = 0.72f + 0.06f * p; a.Tri(Cos(q) * d - Sin(q) * 0.08f, Sin(q) * d + Cos(q) * 0.08f, Cos(q) * d + Sin(q) * 0.08f, Sin(q) * d - Cos(q) * 0.08f, Cos(q) * (d + 0.13f), Sin(q) * (d + 0.13f), 7); } },
            ["Succubus.bigprey"] = a => { a.Giant(0.25f, 0.28f, 0.86f); for (int i = 0; i < 4; i++) { float q = 0.15f + i * 0.42f; a.Tentacle(-0.4f, -0.42f, -0.4f + Cos(q) * 0.95f, -0.42f + Sin(q) * 0.95f, i * 2f, 0.08f); } a.Me(-0.45f, -0.45f, 0.4f, 0.5f, 0.8f); },
            ["Succubus.coat"] = a => { a.Me(0f, 0f, 0.56f); a.Ring(0f, 0f, 0.84f, 0.26f, 9); a.Ring(0f, 0f, 0.8f, 0.16f, 10); a.Arc(0f, 0f, 0.76f, 0.07f, 12, -2.3f, 0.8f); for (int i = 0; i < 5; i++) { float u = -0.5f + i * 0.25f, l = a.on ? Mathf.Repeat(a.t * 0.8f + i * 0.31f, 1f) * 0.2f : 0.1f + 0.05f * (i % 3); float v = Mathf.Sqrt(Mathf.Max(0f, 0.7f - u * u)); a.Line(u, v, u, v + l, 10, 0.1f); a.Disc(u, v + l, 0.06f, 11); } },
            ["Succubus.bloodrun"] = a => { for (int i = 0; i < 9; i++) { float k = i / 8f; a.Goo(-0.95f + k * 1.05f, 0.35f + Sin(k * 7f - (a.on ? a.t * 9f : 0f)) * 0.06f, 0.09f + k * 0.12f, 9, 10); } a.Rush(-0.05f, -0.05f, 0.7f, 4, 0f, 0.6f); a.Me(0.34f, 0f, 0.46f, 0f, 0f, 0.35f); },
            ["Succubus.bundle"] = a => { int n = a.N(5, 9); a.Foe(1, 0.62f, 0f, 0.3f, 0f, 0f, -0.2f); for (int i = 0; i < n; i++) { float k = n > 1 ? i / (n - 1f) - 0.5f : 0f; a.Tentacle(-0.45f, k * 0.5f, 0.52f, k * 0.42f, i * 1.3f, 0.07f); } a.Me(-0.58f, 0f, 0.42f); },
            ["Succubus.queen"] = a => { for (int i = 0; i < 4; i++) { float q = i * Tau / 4f + 0.35f, u = Cos(q) * 0.82f, v = 0.12f + Sin(q) * 0.7f; a.Foe(i, u, v, 0.17f); Suck(a, u * 0.8f, v * 0.8f, 0f, 0.15f, 2, 0f, 0.06f); } a.Me(0f, 0.14f, 0.48f); a.Crown(0f, -0.32f, 0.56f); },
            ["Succubus.abyss"] = a => { a.Disc(0f, 0f, 1f, 39); for (int i = 0; i < 9; i++) { float q = i * Tau / 9f + 0.2f, w = q + 0.5f; a.Tentacle(Cos(q) * 1.02f, Sin(q) * 1.02f, Cos(w) * 0.34f, Sin(w) * 0.34f, i * 2.1f, 0.12f); } a.Foe(0, 0f, 0f, 0.27f, 0f, 0f, 0f, a.on ? Sin(a.t * 12f) * 0.15f : 0f); },
            ["Succubus.charm"] = a => { a.Me(0f, 0.05f, 0.38f); for (int i = 0; i < 4; i++) { float q = i * Tau / 4f + 0.7f + (a.on ? a.t * 0.4f : 0f), u = Cos(q) * 0.7f, v = Sin(q) * 0.66f; a.Foe(i, u, v, 0.2f); a.Heart(u + 0.12f, v - 0.24f - (a.on ? Mathf.Repeat(a.t + i * 0.3f, 1f) * 0.1f : 0f), 0.1f); } },
            ["Succubus.scent"] = a => { a.Cloud(0f, 0f, 0.62f + (a.on ? Sin(a.t * 2f) * 0.05f : 0f), 9, 0.24f, 40, 41, 42); a.Foe(0, 0.7f, -0.4f, 0.19f); a.Foe(2, -0.62f, 0.5f, 0.18f); a.Me(0f, 0f, 0.4f); },
            ["Succubus.skin"] = a => { float p = a.Beat(1.1f, 0.62f); a.Me(-0.15f, 0.15f, 0.64f); a.Arc(-0.15f, 0.15f, 0.56f, 0.09f, 7, -2.3f, 0.5f); a.Disc(-0.5f, 0f, 0.05f, 7); float q = Mix(-1.7f, 0.2f, p); a.Arc(-0.15f, 0.15f, 0.84f, 0.04f, 28, Mix(-1.7f, q, 0.5f), (q + 1.7f) * 0.5f); a.Foe(0, -0.15f + Cos(q) * 0.88f, 0.15f + Sin(q) * 0.88f, 0.21f); },
            ["Succubus.walk"] = a => { float p = a.Beat(1f, 0.6f); a.Foe(0, -0.1f, -0.7f, 0.26f, 0f, 0f, 0f, 0.15f); a.Foe(1, 0.1f, 0.7f, 0.26f, 0f, 0f, 0f, -0.15f); a.Rush(-0.05f, 0f, 0.8f, 4, 0f, 0.5f); for (int i = 0; i < 3; i++) a.Heart(-0.85f + i * 0.26f, 0.05f + (i % 2 == 0 ? -0.1f : 0.1f), 0.08f); a.Me(Mix(0.2f, 0.4f, p), 0f, 0.34f, 0f, 0f, 0.3f); },
            ["Succubus.heartpull"] = a => { a.Pull(0f, 0f, 1f, 0.5f, 10, 42); float p = a.Beat(0.7f, 0.3f); for (int i = 0; i < 3; i++) { float q = i * Tau / 3f + 0.5f, d = Mix(0.85f, 0.6f, p); a.Foe(i, Cos(q) * d, Sin(q) * d, 0.21f, 0f, 0f, -Cos(q) * 0.3f, -Sin(q) * 0.3f); } a.Heart(0f, -0.04f, 0.42f * (a.on ? 1f + 0.08f * Sin(a.t * 9f) : 1f)); },
            ["Succubus.open"] = a => { float r = 0.66f + (a.on ? Sin(a.t * 5f) * 0.04f : 0f); a.Goo(0f, 0.42f, 0.7f, 40, 41); a.Foe(1, 0f, 0f, 0.44f); a.Ring(0f, 0f, r, 0.06f, 18); foreach (float q in new[] { 0f, Pi * 0.5f, Pi, -Pi * 0.5f }) a.Line(Cos(q) * 0.3f, Sin(q) * 0.3f, Cos(q) * 0.9f, Sin(q) * 0.9f, 18, 0.06f); a.Heart(0.5f, -0.58f, 0.12f); },
            ["Succubus.mirror2"] = a => { int n = a.N(2, 5); float p = a.Beat(1.1f, 0.7f); a.Me(-0.3f, 0f, 0.56f); a.Eye(-0.24f, 0f, 0.42f, 0.8f); a.Shot(Mix(0.95f, 0.35f, Mathf.Min(1f, p * 2f)), -0.05f, 0.09f); for (int i = 0; i < n; i++) { float q = n > 1 ? (i / (n - 1f) - 0.5f) * 1.5f : 0f, d = 0.65f + Mathf.Max(0f, p - 0.5f) * 0.9f; a.Spore(-0.3f + Cos(q) * d, Sin(q) * d, 0.08f); } },
            ["Succubus.kiss"] = a => { float p = a.on ? Mathf.Abs(Sin(a.t * 4f)) * 0.04f : 0f; a.Foe(1, 0.46f - p, 0f, 0.46f, 0f, 0f, -0.15f); a.Me(-0.46f + p, 0f, 0.46f, 0f, 0f, 0.15f); a.Heart(0f, -0.05f, 0.24f); for (int i = 0; i < 5; i++) { float k = Mathf.Repeat((a.on ? a.t : 0.3f) + i * 0.2f, 1f); a.Drop(0.12f - k * 0.3f, 0.36f + Sin(i * 2f) * 0.1f, 0.05f, 10, 12); } },
            ["Succubus.deep"] = a => { for (int i = 4; i >= 0; i--) { float r = 0.95f - i * 0.17f + (a.on ? 0.03f * Sin(a.t * 4f - i) : 0f); a.Heart(0f, -0.12f, r * 0.82f, i % 2 == 0 ? 40 : 41, i % 2 == 0 ? 40 : 41, false); } a.Foe(1, 0f, 0.02f, 0.26f); },
            ["Succubus.steal"] = a => { float p = a.Beat(0.7f, 0.6f); a.Ring(0.55f, 0f, 0.42f, 0.05f, 11, 14); a.Foe(1, 0.55f, 0f, Mix(0.4f, 0.2f, Ease(p))); a.Ring(-0.42f, 0f, 0.38f, 0.05f, 28, 14); a.Me(-0.42f, 0f, Mix(0.38f, 0.56f, Ease(p))); a.Tri(0.24f, -0.12f, 0.24f, 0.12f, 0.06f, 0f, 12); },
            ["Succubus.shove"] = a => { float p = a.Beat(1f, 0.6f); a.Wave(-0.2f, 0f, 0.95f, p, 42, 2); for (int i = 0; i < 3; i++) { float q = (i - 1f) * 0.75f, d = Mix(0.55f, 1f, Ease(p * 1.4f)); a.Foe(i, -0.2f + Cos(q) * d, Sin(q) * d, 0.2f, 0f, 0f, 0.3f); } a.Arm(-0.25f, 0f, 0.2f, -0.22f, -0.3f, 0.09f); a.Arm(-0.25f, 0f, 0.2f, 0.22f, 0.3f, 0.09f); a.Me(-0.35f, 0f, 0.38f); },
            ["Succubus.blackheart"] = a => { a.Swirl(0f, 0f, 1f, 40, 41); float p = a.Beat(0.6f, 0.35f); for (int i = 0; i < 4; i++) { float k = Mathf.Repeat(p + i / 4f, 1f), q = i * Tau / 4f + k * 2f, d = Mix(0.95f, 0.45f, k); a.Foe(i, Cos(q) * d, Sin(q) * d, 0.16f * (1f - k * 0.5f)); } a.Heart(0f, -0.06f, 0.46f, 0, 39); a.Ring(0f, 0f, 0.62f, 0.04f, 41, 18, a.on ? a.t * 0.2f : 0f); },
            ["Succubus.ruler"] = a => { for (int i = 0; i < 4; i++) { float u = (i - 1.5f) * 0.46f; a.Tentacle(0f, -0.1f, u, 0.56f, i, 0.045f); a.Foe(i, u, 0.7f, 0.18f, 0f, 0f, 0f, 0.3f); } a.Me(0f, -0.12f, 0.46f); a.Crown(0f, -0.54f, 0.5f); },

            // ───────────────────────── 좀비 ─────────────────────────
            ["Zombie.plague"] = a => { float p = a.Beat(0.8f, 0.6f); a.Me(-0.44f, 0f, 0.46f); a.Foe(1, 0.42f, 0f, 0.42f, Mathf.Clamp01(p * 1.2f)); for (int i = 0; i < 6; i++) { float q = (i - 2.5f) * 0.3f; a.Drop(-0.02f + Cos(q) * 0.12f * p, Sin(q) * 0.5f, 0.06f, 21, 23); } },
            ["Zombie.rot"] = a => { float p = a.Beat(1.5f, 0.7f); bool bite = p > 0.55f; a.Foe(1, 0.5f, 0f, 0.42f, bite ? 1f : 0.2f); a.Me(-0.3f, 0f, 0.66f, bite ? 0.35f : 0.8f); for (int i = 0; i < 4; i++) a.Drop(0.2f + i * 0.05f, 0.5f + Mathf.Repeat((a.on ? a.t : 0.4f) + i * 0.27f, 1f) * 0.35f, 0.06f, 21, 23); },
            ["Zombie.sticky2"] = a => { float p = a.Beat(0.35f, 0.6f); a.Foe(1, 0f, 0f, 0.5f, 1f); a.Ring(0f, 0f, 0.9f, 0.14f, 20); a.Arc(0f, 0f, 0.9f, 0.14f, 22, -Pi * 0.5f + p * Pi, p * Pi); a.Clock(0.56f, -0.56f, 0.24f, p); },
            ["Zombie.toxic"] = a => { float p = a.Beat(0.8f, 0.6f); a.Ring(0.42f, 0f, 0.46f, 0.05f, 11, 14); a.Me(-0.42f, 0.05f, 0.5f); a.Bitten(-0.42f, 0.05f, 0.48f, 0f); a.Foe(1, 0.42f, 0f, Mix(0.44f, 0.26f, Ease(p)), 1f); a.Flame(0.42f, -0.24f, 0f, 0f); for (int i = 0; i < 3; i++) a.Drop(0.24f + i * 0.18f, 0.55f + i % 2 * 0.1f, 0.07f, 21, 23); },
            ["Zombie.air"] = a =>
            {
                float p = a.Beat(0.7f, 0.55f);
                bool hit = a.on && p > 0.72f;
                for (int i = 0; i < 2; i++)
                {
                    float bu = i == 0 ? 0.62f : 0.66f, bv = i == 0 ? -0.5f : 0.46f;
                    for (int q = 0; q < 6; q++) { float k = a.on ? p * 1.4f - q * 0.13f : 0.14f + q * 0.15f; if (k < 0f || k > 1f) continue; Vector2 at = Curve(-0.12f, 0.04f, bu - 0.12f, bv, i == 0 ? 0.3f : -0.3f, k); a.Drop(at.x, at.y, 0.05f + 0.03f * (1f - q / 6f), q % 2 == 0 ? 22 : 21, 23); }
                }
                a.Foe(1, -0.42f, 0.04f, 0.46f, 1f);
                a.Foe(1, 0.62f, -0.5f, hit ? 0.3f : 0.27f, hit ? 1f : a.on ? 0f : 0.8f);
                a.Foe(2, 0.66f, 0.46f, hit ? 0.27f : 0.24f, hit ? 1f : 0f);
            },
            ["Zombie.numb"] = a => { a.Goo(0f, 0.42f, 0.9f); a.Foe(1, (a.on ? Sin(a.t * 50f) * 0.015f : 0f), 0f, 0.5f, 1f); for (int k = -1; k <= 1; k += 2) { a.Bolt(k * 0.6f, -0.62f, k * 0.86f, -0.1f, k + 3); a.Bolt(k * 0.86f, -0.05f, k * 0.62f, 0.4f, k + 5); } },
            ["Zombie.corpse"] = a => { float p = a.Beat(1f, 0.45f); for (int i = 0; i < 4; i++) { float q = i * Tau / 4f + 0.7f; a.Foe(i, Cos(q) * 0.76f, Sin(q) * 0.76f, 0.21f, p > 0.4f ? 1f : 0f); } a.Boom(0f, 0f, 0.74f, Mathf.Clamp(p, 0.04f, 0.98f), true); if (p < 0.25f) a.Foe(1, 0f, 0f, 0.42f, 1f); },
            ["Zombie.weak"] = a =>
            {
                float p = a.Beat(1.5f, 0.5f), open = p < 0.5f ? Mix(0.32f, 0.82f, Ease(p * 2f)) : Mix(0.82f, 0.24f, Ease((p - 0.5f) * 5f));
                bool bite = p > 0.6f;
                float u = 0.5f - (bite ? 0.08f : 0f);
                a.Me(-0.3f, 0f, 0.64f, open);
                a.Foe(1, u, 0.02f, 0.38f, 1f);
                a.Line(u - 0.3f, -0.14f, u - 0.1f, 0.02f, 18, 0.045f); a.Line(u - 0.1f, 0.02f, u - 0.2f, 0.12f, 18, 0.045f); a.Line(u - 0.2f, 0.12f, u + 0.04f, 0.26f, 18, 0.045f);
                for (int i = 0; i < 6; i++) { float q = -1.1f + i * 0.44f, d = 0.34f + (bite ? (p - 0.6f) * 1.1f : 0.06f) + 0.1f * DotCanvas.Hash(i); a.Disc(0.3f + Cos(q) * d, Sin(q) * d * 1.3f, 0.05f, i % 2 == 0 ? 18 : 22); }
            },
            ["Zombie.poison"] = a => { float p = a.Beat(0.9f, 0.6f); a.Foe(1, 0f, 0.36f, 0.5f, 1f); for (int i = 0; i < 5; i++) a.Disc(-0.4f + i * 0.2f, 0.02f + Mathf.Abs(i - 2) * 0.1f, 0.1f + 0.04f * (i % 2), 1); float v = Mix(-0.8f, -0.08f, p * p); a.Tri(-0.17f, v, 0.17f, v, 0f, v - 0.42f, 0); a.Disc(0f, v + 0.05f, 0.23f, 0); a.Tri(-0.13f, v, 0.13f, v, 0f, v - 0.34f, 22); a.Disc(0f, v + 0.05f, 0.19f, 22); a.Disc(-0.06f, v, 0.06f, 23); for (int i = -1; i <= 1; i += 2) a.Drop(i * 0.42f, 0.1f - p * 0.3f, 0.06f, 21, 23); },
            ["Zombie.hatch"] = a => { float p = a.Beat(0.7f, 0.8f), k = Ease(p * 1.3f); a.Foe(1, 0f, 0.3f, 0.58f, 1f); a.Tri(-0.42f, 0.02f, 0.42f, 0.02f, 0f, 0.5f, 1); for (int i = -1; i <= 1; i += 2) a.Line(i * 0.2f, 0.1f, i * 0.4f, 0.34f, 1, 0.05f); a.Me(0f, Mix(0.25f, -0.36f, k), Mix(0.18f, 0.4f, k)); },
            ["Zombie.cloud"] = a =>
            {
                float p = a.Beat(0.55f, 0.62f), r = Mix(0.42f, 0.84f, Ease(p * 1.3f));
                for (int i = 0; i < 11; i++) { float q = i * Tau / 11f + 0.3f, d = r * (0.88f + 0.18f * DotCanvas.Hash(i, 3f)); a.Puff(Cos(q) * d, Sin(q) * d * 0.86f, (0.17f + 0.09f * DotCanvas.Hash(i, 8f)) * (a.on ? 1.15f - p * 0.45f : 1f)); }
                a.Foe(1, 0.7f, -0.42f, 0.19f, r > 0.7f ? 1f : 0f);
                a.Foe(2, -0.66f, 0.46f, 0.17f, r > 0.7f ? 1f : 0f);
                a.Me(0f, 0f, 0.4f * (a.on && p < 0.15f ? 1.12f : 1f));
            },
            ["Zombie.pandemic"] = a => { float p = a.Beat(0.6f, 0.62f); int n = 0; for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) { float u = i * 0.42f + (j & 1) * 0.21f, v = j * 0.38f, d = Mathf.Sqrt(u * u + v * v); a.Foe(n++, u, v, 0.18f, d < p * 1.7f ? 1f : 0f); } if (a.on) a.Ring(0f, 0f, p * 1.7f, 0.07f, 23); },
            ["Zombie.lord"] = a => { float p = a.Beat(0.7f, 0.9f); for (int i = 0; i < 4; i++) { float u = (i - 1.5f) * 0.48f, k = Ease(p * 1.6f - i * 0.12f); a.Goo(u, 0.82f, 0.2f, 20, 21); a.Me(u, Mix(1.02f, 0.62f, k), 0.18f); } a.Me(0f, -0.08f, 0.46f); a.Crown(0f, -0.5f, 0.5f); },
            ["Zombie.horde"] = a => { for (int i = 0; i < 11; i++) { float q = i * 2.4f, d = Mathf.Sqrt((i + 0.3f) / 11f) * 0.78f, w = a.on ? Sin(a.t * 8f + i) * 0.03f : 0f; a.Me(Cos(q) * d + w, Sin(q) * d, 0.2f + 0.05f * DotCanvas.Hash(i, 4f)); } },
            ["Zombie.runz"] = a => { for (int i = 0; i < 3; i++) { float u = -0.3f + i * 0.45f - (i == 1 ? 0.2f : 0f), v = (i - 1f) * 0.52f, w = a.on ? Mathf.Abs(Sin(a.t * 12f + i)) * 0.07f : 0f; a.Rush(u - 0.2f, v - w, 0.46f, 3, 0f, 0.34f); a.Me(u, v - w, 0.27f, 0f, 0f, 0.3f); } },
            ["Zombie.flesh"] = a => { for (int i = 0; i < 7; i++) { float q = i * Tau / 7f + 0.2f, w = a.on ? Sin(a.t * 6f + i * 2f) * 0.07f : (i % 2 == 0 ? 0.06f : -0.03f); a.Me(Cos(q) * (0.5f + w), Sin(q) * (0.5f + w), 0.24f); } a.Me(0f, 0f, 0.5f); },
            ["Zombie.pack"] = a => { float p = a.on ? Mathf.Abs(Sin(a.t * 6f)) * 0.08f : 0.06f; a.Foe(1, 0f, 0f, 0.42f, 0f, 0f); for (int i = 0; i < 5; i++) { float q = i * Tau / 5f - 0.3f, d = 0.76f - p; a.Me(Cos(q) * d, Sin(q) * d, 0.24f, 0.55f, q + Pi); } },
            ["Zombie.net"] = a => { var at = new[] { new Vector2(-0.72f, 0.5f), new Vector2(0.74f, 0.42f), new Vector2(0f, -0.74f) }; a.Foe(1, (a.on ? Sin(a.t * 22f) * 0.02f : 0f), 0.05f, 0.28f); for (int i = 0; i < 3; i++) { Vector2 p = at[i], q = at[(i + 1) % 3]; a.Tentacle(p.x, p.y, q.x, q.y, i, 0.06f, 20, 21, 22); a.Line(p.x, p.y, (q.x + at[(i + 2) % 3].x) * 0.5f, (q.y + at[(i + 2) % 3].y) * 0.5f, 22, 0.035f); } foreach (var p in at) a.Me(p.x, p.y, 0.26f); },
            ["Zombie.popz"] = a => { float p = a.Beat(1f, 0.4f); a.Foe(0, 0.72f, -0.36f, 0.22f, p > 0.4f ? 1f : 0f); a.Foe(2, 0.62f, 0.52f, 0.2f, p > 0.4f ? 1f : 0f); if (p < 0.2f) a.Me(-0.2f, 0f, 0.44f * (1f + p)); a.Boom(-0.2f, 0f, 0.72f, Mathf.Clamp(p, 0.02f, 0.98f), true); for (int i = 0; i < 6; i++) { float q = i * Tau / 6f + 0.2f, d = 0.3f + p * 0.55f; a.Drop(-0.2f + Cos(q) * d, Sin(q) * d, 0.12f, 21, 23); } },
            ["Zombie.burstz"] = a => { float p = a.Beat(0.9f, 0.7f), d = 0.16f + 0.42f * Ease(p); a.Boom(0f, 0f, 0.86f, Mathf.Clamp(p * 0.8f, 0.05f, 0.55f)); a.Me(-d, 0f, 0.36f, 0f, 0f, -0.15f); a.Me(d, 0f, 0.36f, 0f, 0f, 0.15f); },
            ["Zombie.brood"] = a => { float p = a.Beat(0.6f, 0.75f); a.Ring(0f, 0f, 0.86f, 0.05f, 3, 18); for (int i = 0; i < 6; i++) { float q = i * Tau / 6f + 0.3f; a.Drop(Cos(q) * 0.8f, Sin(q) * 0.8f, 0.08f, 3, 5); } Flesh.Round(a.c, a.x, a.y, 0.6f * a.s, Flesh.Mine(0.08f * a.s), 0.02f * a.s, 4, a.on ? a.t * 5f : 0f); a.Me(0f, 0f, Mix(0.2f, 0.46f, Ease(p))); },
            ["Zombie.flood"] = a => { float p = a.Beat(0.8f, 0.3f); for (int i = 0; i < 16; i++) { float k = Mathf.Repeat(p + DotCanvas.Hash(i, 6f), 1f), u = -0.95f + k * 1.9f, v = -0.75f + k * 1.1f + (DotCanvas.Hash(i, 9f) - 0.5f) * 0.95f; a.Me(u, v, 0.16f + 0.05f * DotCanvas.Hash(i, 1f), 0f, 0f, 0.2f, 0.12f); } },
            ["Zombie.swarmrun"] = a => { float p = a.Beat(1f, 0.5f); a.Foe(0, 0.72f, -0.1f, 0.24f); for (int i = 0; i < 5; i++) { float v = (i - 2f) * 0.36f, k = Mathf.Repeat(p + i * 0.23f, 1f), u = -0.75f + k * 0.8f, w = Mix(v, -0.1f, k * 0.6f); a.Rush(u - 0.14f, w, 0.26f, 2, 0f, 0.14f); a.Me(u, w, 0.19f, 0f, 0f, 0.3f); } },
            ["Zombie.tough"] = a => { float p = a.on ? 1f + 0.12f * Mathf.Abs(Sin(a.t * 5f)) : 1f; a.Me(0f, 0.05f, 0.74f); a.Disc(0f, 0.05f, 0.46f, 1); for (int i = 0; i < 6; i++) { float q = i * Tau / 6f + 0.3f; a.Tri(Cos(q - 0.2f) * 0.44f, 0.05f + Sin(q - 0.2f) * 0.44f, Cos(q + 0.2f) * 0.44f, 0.05f + Sin(q + 0.2f) * 0.44f, Cos(q) * 0.7f, 0.05f + Sin(q) * 0.7f, 1); } a.Heart(0f, 0f, 0.3f * p, 11, 12); },
            ["Zombie.army"] = a => { for (int j = 0; j < 3; j++) for (int i = 0; i < 5 - j; i++) { float w = a.on ? Mathf.Abs(Sin(a.t * 7f + i + j)) * 0.05f : 0f; a.Me((i - (4 - j) * 0.5f) * 0.38f, 0.74f - j * 0.34f - w, 0.18f); } a.Me(0f, -0.3f, 0.32f); a.Crown(0f, -0.6f, 0.42f); },
            ["Zombie.web"] = a => { for (int i = 0; i < 6; i++) { float q = i * Tau / 6f + 0.3f, w = q + Tau / 6f; a.Tentacle(0f, 0f, Cos(q) * 0.8f, Sin(q) * 0.8f, i, 0.05f, 20, 21, 22); a.Tentacle(Cos(q) * 0.8f, Sin(q) * 0.8f, Cos(w) * 0.8f, Sin(w) * 0.8f, i, 0.05f, 20, 21, 22); a.Tentacle(Cos(q) * 0.45f, Sin(q) * 0.45f, Cos(w) * 0.45f, Sin(w) * 0.45f, i, 0.035f, 20, 21, 22); } for (int i = 0; i < 6; i++) { float q = i * Tau / 6f + 0.3f; a.Me(Cos(q) * 0.8f, Sin(q) * 0.8f, 0.2f); } a.Foe(1, 0.26f + (a.on ? Sin(a.t * 30f) * 0.02f : 0f), 0.26f, 0.17f); a.Foe(0, -0.3f, 0.05f + (a.on ? Sin(a.t * 26f) * 0.02f : 0f), 0.15f); a.Me(0f, 0f, 0.24f); },

            // ───────────────────────── DNA ─────────────────────────
            ["Dna.After"] = a => { float p = a.Beat(1f, 0.7f); for (int i = 3; i > 0; i--) { float u = 0.42f - i * 0.36f * Ease(p); a.Disc(u, 0f, 0.42f, i == 1 ? 27 : i == 2 ? 26 : 25, 0.4f + i * 0.12f); } a.Shot(-0.55f, 0f, 0.09f); a.Me(0.42f, 0f, 0.42f, 0f, 0f, 0.2f); },
            ["Dna.Burst"] = a => { float p = a.Beat(0.9f, 0.5f); a.Boom(-0.5f, 0.3f, 0.52f, Mathf.Clamp(p * 1.1f, 0.05f, 0.95f)); a.Boom(0.25f, -0.35f, 0.5f, Mathf.Clamp(p * 1.1f - 0.12f, 0.05f, 0.95f)); a.Boom(0.62f, 0.45f, 0.42f, Mathf.Clamp(p * 1.1f - 0.24f, 0.05f, 0.95f)); },
            ["Dna.Core"] = a => { a.Me(0f, 0f, 0.84f); a.Disc(0f, 0f, 0.5f, 0); a.Disc(0f, 0f, 0.46f, 17); a.Disc(-0.03f, -0.04f, 0.36f * (a.on ? 1f + 0.06f * Sin(a.t * 6f) : 1f), 18); a.Disc(-0.12f, -0.14f, 0.12f, 7); },
            ["Dna.Fatal"] = a => { float p = a.Beat(1.3f, 0.6f); a.Foe(1, 0.15f, 0.12f, 0.56f); a.Line(-0.35f, -0.42f, 0.6f, 0.62f, 0, 0.16f); a.Line(-0.35f, -0.42f, 0.6f, 0.62f, 18, 0.09f); float d = Mix(-0.9f, -0.35f, Ease(p * 2f)); a.Tri(d - 0.12f, d + 0.12f, d + 0.12f, d - 0.12f, d + 0.62f, d + 0.62f, 28); a.Tri(d, d, d + 0.12f, d - 0.12f, d + 0.62f, d + 0.62f, 7); a.Line(d - 0.2f, d + 0.16f, d + 0.16f, d - 0.2f, 15, 0.1f); a.Line(d, d, d - 0.2f, d - 0.2f, 14, 0.1f); },
            ["Dna.Frenzy"] = a => { float p = a.on ? Sin(a.t * 14f) * 0.04f : 0f; for (int i = 0; i < 3; i++) { float q = i * Tau / 3f - 0.5f, u = Cos(q) * 0.46f, v = Sin(q) * 0.46f; a.Spikes(u, v, 0.34f, 9, 0.16f, 10, 11, a.on ? a.t : 0f); a.Me(u + p, v, 0.34f, 0.6f, q, 0f, 0f, 0f, 11); } },
            ["Dna.Frost"] = a => { a.Ring(0f, 0f, 0.92f, 0.05f, 33, 20, a.on ? a.t * 0.05f : 0f); a.Me(0f, 0f, 0.36f); for (int i = 0; i < 3; i++) { float q = i * Tau / 3f + 0.4f; a.Goo(Cos(q) * 0.66f, Sin(q) * 0.66f + 0.14f, 0.28f, 32, 33); a.Foe(i, Cos(q) * 0.66f, Sin(q) * 0.66f, 0.21f); a.Snow(Cos(q + 1f) * 0.66f, Sin(q + 1f) * 0.66f + (a.on ? Mathf.Repeat(a.t * 0.5f + i * 0.3f, 1f) * 0.15f : 0f), 0.16f); } },
            ["Dna.Impact"] = a => Scenes["White.inertia"](a),
            ["Dna.Merge"] = a => { float p = a.Beat(0.9f, 0.55f), d = Mix(0.62f, 0f, Ease(p * 1.8f)); if (p > 0.4f) a.Boom(0f, 0f, 0.95f, Mathf.Min(0.95f, p - 0.32f)); if (d > 0.05f) { a.Me(-d, 0f, 0.36f, 0f, 0f, 0.3f); a.Me(d, 0f, 0.36f, 0f, 0f, -0.3f); } else a.Me(0f, 0f, 0.42f); for (int k = -1; k <= 1; k += 2) a.Tri(k * 0.95f, -0.12f, k * 0.95f, 0.12f, k * 0.76f, 0f, 28); },
            ["Dna.Mirror"] = a => { int n = a.N(2, 6); float p = a.Beat(1.1f, 0.7f); a.Me(-0.45f, 0f, 0.42f); a.Plate(-0.45f, 0f, 0.64f, 0f, 1.1f, 0.12f); a.Shot(Mix(0.95f, 0.3f, Mathf.Min(1f, p * 2f)), -0.42f + 0.4f * Mathf.Min(1f, p * 2f), 0.09f); for (int i = 0; i < n; i++) { float q = 0.15f + (n > 1 ? i / (n - 1f) * 0.9f : 0.4f), d = 0.72f + Mathf.Max(0f, p - 0.4f) * 1.1f; a.Spore(-0.45f + Cos(q) * d, Sin(q) * d, 0.08f); } },
            ["Dna.Plague"] = a => Scenes["Zombie.rot"](a),
            ["Dna.Rain"] = a => Scenes["Red.meteor"](a),
            ["Dna.Rebel"] = a => { float p = a.on ? Mathf.Abs(Sin(a.t * 6f)) * 0.08f : 0.06f; a.Giant(0.18f, -0.2f - p, 0.76f, 0f, 0f); a.Me(-0.42f, 0.62f, 0.3f, 0.55f, -0.8f); a.Hit(-0.24f, 0.32f, 0.26f); a.Line(-0.86f, 0.9f, 0.3f, 0.9f, 28, 0.04f); },
            ["Dna.Regen"] = a => Scenes["White.heal"](a),
            ["Dna.Spore"] = a => { float p = a.Beat(1.5f, 0.4f); a.Foe(1, 0.74f, 0f, 0.24f, 0f, a.on ? 0.3f : 0f); a.Me(-0.56f, 0f, 0.42f, 0.55f); for (int i = 0; i < 9; i++) { float k = Mathf.Repeat(p + i / 9f, 1f); a.Spore(-0.3f + k * 0.92f, Sin(i * 2.3f) * 0.3f * (1f - k), 0.07f + 0.03f * (i % 2)); } },
            ["Dna.Stem"] = a => { a.Goo(0f, 0.12f, 0.34f); a.Foe(1, 0f, 0f + (a.on ? Sin(a.t * 20f) * 0.015f : 0f), 0.25f); a.Tentacle(-0.6f, -0.3f, 0.6f, 0.3f, 0f, 0.1f, 20, 21, 22); a.Me(-0.64f, -0.32f, 0.33f); a.Me(0.64f, 0.32f, 0.33f); },
            ["Dna.Twin"] = a => Scenes["White.again"](a),
            ["Dna.Vamp"] = a => Tentacles(a, a.N(3, 8), 0.38f, 0.8f),
            ["Dna.Venom"] = a => Scenes["Zombie.toxic"](a),
            ["Dna.Bomb"] = a => { float p = a.Beat(0.9f, 0.42f); PushedOut(a, 4, p, 0.18f, 0.6f, 0.82f); a.Boom(0f, 0f, 0.72f, Mathf.Clamp(p, 0.04f, 0.98f)); if (p < 0.3f || !a.on) a.Me(0f, 0f, 0.28f, 0f, 0f, 0f, 0f, 0f, 11); },
            ["Dna.Cancer"] = a => { float p = a.Beat(0.7f, 0.6f); a.Ring(0f, 0f, 0.78f, 0.05f, 11, 16); a.Foe(1, 0f, 0f, Mix(0.72f, 0.42f, Ease(p))); for (int i = 0; i < 6; i++) { float q = i * Tau / 6f + 0.3f, d = Mix(0.56f, 0.34f, Ease(p)); a.Disc(Cos(q) * d, Sin(q) * d, 0.14f, 0); a.Disc(Cos(q) * d, Sin(q) * d, 0.12f, 35); a.Disc(Cos(q) * d - 0.03f, Sin(q) * d - 0.03f, 0.05f, 37); } },
            ["Dna.Capillary"] = a => { for (int i = 0; i < 6; i++) { float q = i * Tau / 6f + 0.2f; a.Tentacle(0f, 0f, Cos(q) * 1.02f, Sin(q) * 1.02f, i, 0.06f, 9, 10, 12); float k = a.Beat(0.9f, 0.5f), d = Mix(1f, 0.4f, Mathf.Repeat(k + i * 0.21f, 1f)); a.Pellet(Cos(q) * d, Sin(q) * d, 0.09f); } a.Me(0f, 0f, 0.36f); },
            ["Dna.Clone"] = a => Scenes["Red.copy"](a),
            ["Dna.Crit"] = a => { a.Foe(1, 0f, 0.2f, 0.66f); float r = 0.2f + (a.on ? Mathf.Abs(Sin(a.t * 5f)) * 0.05f : 0f); a.Disc(0.14f, 0.12f, 0.11f, 11); a.Ring(0.14f, 0.12f, r + 0.1f, 0.06f, 18); a.Eye(-0.35f, -0.55f, 0.42f, 0.8f, 17); a.Path(-0.2f, -0.45f, 0.1f, 0.06f, 0f, 4, 18); },
            ["Dna.Enzyme"] = a => Scenes["Common.c_bite"](a),
            ["Dna.Fist"] = a => Scenes["White.heavy"](a),
            ["Dna.Gallop"] = a => Scenes["White.hunt"](a),
            ["Dna.H"] = a => { float p = a.Beat(1f, 0.7f); a.Ring(-0.72f, -0.3f, 0.2f, 0.05f, 22, 9); a.Ring(-0.72f, 0.3f, 0.2f, 0.05f, 22, 9); a.Path(-0.6f, -0.25f, -0.1f, 0f, 0f, 4, 22); a.Path(-0.6f, 0.25f, -0.1f, 0f, 0f, 4, 22); a.Rush(0.05f, 0f, 0.4f, 4, 0f, 0.7f); a.Me(Mix(0.25f, 0.42f, p), 0f, 0.46f, 0f, 0f, 0.3f); },
            ["Dna.Horn"] = a => { float p = a.Beat(1.2f, 0.6f); a.Me(-0.5f, 0f, 0.46f, 0.85f); for (int i = 0; i < 3; i++) a.Arc(-0.5f, 0f, 0.6f + (i + p) * 0.22f, 0.07f, i == 1 ? 18 : 17, 0f, 0.72f); a.Foe(0, 0.76f + p * 0.1f, -0.36f, 0.19f, 0f, 0f, 0.3f); a.Foe(1, 0.76f + p * 0.1f, 0.36f, 0.19f, 0f, 0f, 0.3f); },
            ["Dna.Hound"] = a => { float p = a.on ? Mathf.Abs(Sin(a.t * 7f)) * 0.06f : 0.04f; a.Giant(0.5f, 0f, 0.8f); for (int i = 0; i < 3; i++) { float q = Pi + (i - 1f) * 0.55f; a.Me(0.5f + Cos(q) * (1.04f - p), Sin(q) * (1.04f - p), 0.2f, 0.6f, q + Pi); } },
            ["Dna.Hunter"] = a => { float p = a.Beat(1f, 0.5f); a.Foe(1, 0.35f, -0.05f, 0.5f); for (int i = 0; i < 3; i++) { a.Line(0.05f + i * 0.2f, -0.45f, 0.28f + i * 0.2f, 0.36f, 0, 0.12f); a.Line(0.05f + i * 0.2f, -0.45f, 0.28f + i * 0.2f, 0.36f, 12, 0.05f); } for (int i = 0; i < 4; i++) { float k = Mathf.Repeat(p + i * 0.25f, 1f); a.Drop(Mix(0.1f, -0.55f, k), 0.3f + Sin(k * Pi) * 0.25f, 0.07f, 22, 23); } a.Me(-0.62f, 0.1f, 0.34f); },
            ["Dna.Moon"] = a => { Orbiters(a, 1, 0.72f, 0.24f, (i, u, v, r) => a.Chunk(i, u, v, r)); a.Me(0f, 0f, 0.4f); },
            ["Dna.Poly"] = a => { float p = a.Beat(1.2f, 0.6f); for (int i = 0; i < 5; i++) { float q = 0.7f + i * 1.1f; a.Foe(i, -0.05f + Cos(q) * 0.76f, Sin(q) * 0.72f, 0.18f); } a.Rush(-0.18f, 0f, 0.4f, 4, 0f, 0.6f); a.Me(0.1f + p * 0.1f, 0f, 0.38f, 0f, 0f, 0.3f); },
            ["Dna.Shard"] = a => { int n = a.N(4, 10); float p = a.Beat(1.1f, 0.7f); a.Foe(1, 0.35f, 0f, 0.3f); Charge(a, -0.7f, -0.2f, 1f, 0.36f); a.Hit(0.1f, 0f, 0.2f); for (int i = 0; i < n; i++) { float q = n > 1 ? (i / (n - 1f) - 0.5f) * 2.4f : 0f, d = 0.42f + p * 0.42f; a.Shard(0.1f + Cos(q) * d, Sin(q) * d, q, 0.15f); } },
            ["Dna.Shell"] = a => Scenes["Common.c_shell"](a),
            ["Dna.Slip"] = a => Scenes["Succubus.skin"](a),
            ["Dna.Static"] = a => Scenes["Common.c_static"](a),
            ["Dna.Thorn"] = a => Scenes["White.thorn"](a),
            ["Dna.Z"] = a => { float p = a.Beat(1f, 0.8f), k = Ease(p * 1.3f); a.Ring(-0.6f, 0f, 0.28f, 0.05f, 22, 10); for (int i = -1; i <= 1; i += 2) { float u = Mix(-0.5f, 0.42f, k), v = i * 0.42f * k; a.Rush(u - 0.2f, v, 0.55f * k, 3, i * 0.35f, 0.36f); a.Me(u, v, 0.28f, 0f, 0f, 0.25f, i * 0.1f); } },
            ["Dna.Beat"] = a => { a.Me(0f, 0f, 0.8f); a.Heart(0f, -0.04f, 0.4f * (a.on ? 1f + 0.12f * Mathf.Abs(Sin(a.t * 5f)) : 1f), 11, 12); },
            ["Dna.Berry"] = a => { a.Foe(0, 0.66f, 0.44f, 0.26f); for (int i = 0; i < 6; i++) { float q = i * Tau / 6f, d = i == 0 ? 0f : 0.24f; a.Disc(-0.3f + Cos(q) * d, 0.02f + Sin(q) * d, 0.21f, 0); } for (int i = 0; i < 7; i++) { float q = i * Tau / 6f, d = i == 6 ? 0f : 0.24f; a.Disc(-0.3f + Cos(q) * d, 0.02f + Sin(q) * d, 0.17f, 10); a.Disc(-0.35f + Cos(q) * d, -0.04f + Sin(q) * d, 0.05f, 12); } a.Tri(-0.42f, -0.36f, -0.06f, -0.66f, -0.18f, -0.3f, 21); a.Rush(0.3f, 0.32f, 0.36f, 3, 0.5f, 0.3f); },
            ["Dna.Bone"] = a => { a.Me(0f, 0f, 0.82f); float q = a.on ? Sin(a.t * 3f) * 0.12f : 0f; for (int pass = 0; pass < 2; pass++) { float g = pass == 0 ? 0.05f : 0f; int color = pass == 0 ? 0 : 6; a.Line(-0.34f, 0.24f + q, 0.34f, -0.24f - q, color, 0.2f + g); foreach (var p in new[] { new Vector2(-0.44f, 0.18f + q), new Vector2(-0.32f, 0.36f + q), new Vector2(0.44f, -0.18f - q), new Vector2(0.32f, -0.36f - q) }) a.Disc(p.x, p.y, 0.14f + g, color); } },
            ["Dna.Coward"] = a => { float w = a.on ? Sin(a.t * 40f) * 0.02f : 0f; a.Foe(1, 0.6f, -0.05f, 0.36f, 0f, 0f, -0.25f); a.Disc(-0.45f + w, 0.1f, 0.42f, 28, 0.5f); a.Me(-0.62f + w, 0.12f, 0.27f); for (int i = 0; i < 2; i++) a.Drop(-0.3f + i * 0.12f, -0.3f + i * 0.08f, 0.05f, 32, 7); },
            ["Dna.Film"] = a => { a.Me(0f, 0f, 0.46f); a.Ring(0f, 0f, 0.8f, 0.06f, 28); a.Arc(0f, 0f, 0.7f, 0.05f, 7, -2.3f, 0.45f); a.Disc(-0.3f, -0.6f, 0.04f, 7); },
            ["Dna.Go"] = a => { float p = a.Beat(1.1f, 0.6f); a.Chunk(0, 0.68f, -0.1f, 0.26f); a.Path(0.2f, 0f, 0.5f, -0.06f, 0f, 4, 18); a.Rush(Mix(-0.4f, -0.2f, p) - 0.25f, 0.05f, 0.5f, 4, 0f, 0.6f); a.Me(Mix(-0.4f, -0.2f, p), 0.05f, 0.4f, 0f, 0f, 0.35f); },
            ["Dna.Hasty"] = a => { float p = a.Beat(1.6f, 0.75f); a.Me(-0.25f, 0.1f, 0.52f, 0f, 0f, -0.25f * p); a.Clock(0.42f, -0.36f, 0.42f, p); for (int i = 0; i < 3; i++) a.Arc(0.42f, -0.36f, 0.56f + i * 0.09f, 0.04f, 28, 0.2f, 0.35f); },
            ["Dna.Hormone"] = a => { float p = a.Beat(0.7f, 0.8f); a.Me(0f, 0.1f, Mix(0.5f, 0.62f, Ease(p))); for (int i = -1; i <= 1; i++) { float v = -0.7f + Mathf.Abs(i) * 0.14f - p * 0.08f; a.Tri(i * 0.46f - 0.14f, v + 0.13f, i * 0.46f + 0.14f, v + 0.13f, i * 0.46f, v - 0.07f, 17); a.Line(i * 0.46f, v + 0.1f, i * 0.46f, v + 0.24f, 17, 0.07f); } },
            ["Dna.Jab"] = a => { float p = a.Beat(2.2f, 0.7f), k = Ease(p * 2f); a.Foe(1, 0.7f, 0f, 0.3f, 0f, a.on && p > 0.45f ? 0.5f : 0f); a.Arm(-0.45f, 0f, Mix(-0.05f, 0.34f, k), 0f, 0.02f, 0.13f); a.Me(-0.56f, 0f, 0.4f); if (p > 0.4f) a.Hit(0.46f, -0.02f, 0.2f); },
            ["Dna.Leap"] = a => Scenes["Common.c_far"](a),
            ["Dna.Light"] = a => { float w = a.on ? Sin(a.t * 3f) * 0.08f : 0f; a.Me(-0.2f + w, 0.3f, 0.42f); for (int pass = 0; pass < 2; pass++) for (int i = 0; i < 12; i++) { float k = i / 11f, u = -0.12f + k * 0.72f + w, v = -0.05f - k * 0.72f, l = 0.24f * Sin(Mathf.Min(1f, k * 1.25f) * Pi * 0.85f + 0.2f); a.Line(u - l * 0.7f, v - l * 0.7f, u + l * 0.7f, v + l * 0.7f, pass == 0 ? 0 : i % 3 == 0 ? 28 : 7, pass == 0 ? 0.12f : 0.06f); } a.Line(-0.16f + w, 0f, 0.6f + w, -0.76f, 4, 0.04f); },
            ["Dna.Lucky"] = a => { float q0 = a.on ? Sin(a.t * 3f) * 0.2f : 0f; a.Line(0.02f, 0.1f, 0.26f, 0.86f, 20, 0.1f); for (int i = 0; i < 4; i++) { float q = i * Tau / 4f + Pi * 0.25f + q0, u = Cos(q) * 0.36f, v = -0.12f + Sin(q) * 0.36f; a.Disc(u - Sin(q) * 0.13f, v + Cos(q) * 0.13f, 0.27f, 0); a.Disc(u + Sin(q) * 0.13f, v - Cos(q) * 0.13f, 0.27f, 0); } for (int i = 0; i < 4; i++) { float q = i * Tau / 4f + Pi * 0.25f + q0, u = Cos(q) * 0.36f, v = -0.12f + Sin(q) * 0.36f; a.Disc(u - Sin(q) * 0.13f, v + Cos(q) * 0.13f, 0.22f, 21); a.Disc(u + Sin(q) * 0.13f, v - Cos(q) * 0.13f, 0.22f, 21); a.Line(0f, -0.12f, u * 1.2f, -0.12f + (v + 0.12f) * 1.2f, 22, 0.06f); } },
            ["Dna.Memory"] = a => Scenes["Common.c_xp"](a),
            ["Dna.Moist"] = a => { a.Me(0f, 0.1f, 0.62f); for (int i = 0; i < 6; i++) { float q = -Pi * 0.5f + (i - 2.5f) * 0.55f, k = Mathf.Repeat((a.on ? a.t * 0.6f : 0.4f) + i * 0.17f, 1f), d = 0.66f + k * 0.2f; a.Drop(Cos(q) * d, 0.1f + Sin(q) * d, 0.09f * (1.1f - k * 0.4f), 32, 7); } a.Arc(0f, 0.1f, 0.5f, 0.07f, 28, -2.2f, 0.5f); },
            ["Dna.Mouth"] = a => { float open = 0.75f + (a.on ? Sin(a.t * 5f) * 0.22f : 0.12f); a.Me(-0.08f, 0f, 0.84f, open); a.Foe(1, 0.42f, 0f, 0.24f); },
            ["Dna.Nibble"] = a => { float p = a.Beat(3f, 0.6f); a.Foe(1, 0.45f, 0f, 0.5f); for (int i = 0; i < 3; i++) a.Disc(-0.02f + Mathf.Abs(i - 1) * 0.05f, (i - 1f) * 0.19f, 0.1f, 1); a.Me(-0.48f + (p > 0.5f ? 0.06f : 0f), 0f, 0.36f, p > 0.5f ? 0.22f : 0.45f); },
            ["Dna.Puff"] = a => { float p = a.on ? 0.5f + 0.5f * Sin(a.t * 4f) : 1f; a.Ring(0f, 0f, 0.52f, 0.05f, 28, 16); a.Me(0f, 0f, Mix(0.6f, 0.8f, p)); for (int k = -1; k <= 1; k += 2) { a.Arc(0f, 0f, 0.96f, 0.05f, 28, k < 0 ? Pi : 0f, 0.35f); } },
            ["Dna.React"] = a => { float p = a.Beat(0.8f, 0.8f); a.Wave(0f, 0f, 0.9f, p, 32, 2); for (int i = 0; i < 3; i++) { float q = i * Tau / 3f + 0.2f; a.Goo(Cos(q) * 0.7f, Sin(q) * 0.7f + 0.12f, 0.24f); a.Foe(i, Cos(q) * 0.7f, Sin(q) * 0.7f, 0.19f); } a.Me(0f, 0f, 0.32f); },
            ["Dna.Rubber"] = a => { float p = a.on ? Mathf.Abs(Sin(a.t * 6f)) : 0.5f, x = Mix(-0.1f, 0.12f, p); for (int i = 0; i < 9; i++) a.Line(Mix(-0.95f, x - 0.3f, i / 9f), i % 2 == 0 ? -0.22f : 0.22f, Mix(-0.95f, x - 0.3f, (i + 1) / 9f), i % 2 == 0 ? 0.22f : -0.22f, i % 2 == 0 ? 28 : 27, 0.07f); a.Me(x, 0f, 0.4f, 0f, 0f, -0.2f + 0.4f * p); a.Foe(1, 0.72f + p * 0.12f, 0f, 0.24f); },
            ["Dna.Sticky"] = a => { a.Me(0f, 0f, 0.5f); for (int i = 0; i < 11; i++) { float q = i * Tau / 11f, d = 0.62f + (a.on ? Sin(a.t * 4f + i) * 0.02f : 0f); a.Line(Cos(q) * 0.46f, Sin(q) * 0.46f, Cos(q) * d, Sin(q) * d, 22, 0.08f); a.Pellet(Cos(q) * (d + 0.1f), Sin(q) * (d + 0.1f), 0.1f); } },
            ["Dna.Tail"] = a => { a.Tail(0.1f, 0f, 1, 1.15f); a.Tail(0.1f, 0.03f, 1, 1.1f); a.Me(0.36f, 0f, 0.44f, 0f, 0f, 0.12f); },
            ["Dna.Comet"] = a => Scenes["White.comet"](a),
            ["Dna.Glutton"] = a => { float p = a.Beat(1.8f, 0.2f), o = p < 0.5f ? 0.8f : 0.4f; a.Me(0f, 0f, 0.62f); Flesh.Mouth(a.c, a.x + 0.1f * a.s, a.y, 0.52f * a.s, o, 0f); Flesh.Mouth(a.c, a.x - 0.1f * a.s, a.y, 0.52f * a.s, 1.2f - o, Pi); a.Foe(1, 0.8f, 0f, 0.22f); a.Foe(0, -0.8f, 0f, 0.22f); },
            ["Dna.Hole"] = a => { a.Swirl(0f, 0f, 1f, 36, 38); a.Pull(0f, 0f, 1f, 0.4f, 12, 37); float p = a.Beat(0.6f, 0.4f); for (int i = 0; i < 5; i++) { float k = Mathf.Repeat(p + i / 5f, 1f), q = i * Tau / 5f + k * 2.4f, d = Mix(0.98f, 0.36f, k); if (i % 2 == 0) a.Foe(i, Cos(q) * d, Sin(q) * d, 0.17f * (1f - k * 0.5f)); else a.Chunk(i, Cos(q) * d, Sin(q) * d, 0.13f * (1f - k * 0.5f)); } a.Disc(0f, 0f, 0.38f, 38); a.Disc(0f, 0f, 0.33f, 0); },
            ["Dna.Legion"] = a => Scenes["Zombie.brood"](a),
            ["Dna.Orbit"] = a => { Orbiters(a, a.N(3, 8), 0.74f, 0.23f, (i, u, v, r) => a.Chunk(i, u, v, r)); a.Me(0f, 0f, 0.38f); },
            ["Dna.Phoenix"] = a => { for (int i = 0; i < 9; i++) { float q = -Pi * 0.5f + (i - 4f) * 0.42f; a.Flame(Cos(q) * 0.5f, 0.3f + Sin(q) * 0.42f, 0.36f, 0.5f + 0.22f * (4 - Mathf.Abs(i - 4)) * 0.4f, i); } a.Me(0f, 0.22f, 0.46f, 0f, 0f, 0f, 0f, a.on ? 0.3f + 0.3f * Sin(a.t * 8f) : 0f, 18); },
            ["Dna.Reaper"] = a => { float p = a.Beat(1.1f, 0.75f), q = Mix(-2.3f, -0.4f, Ease(p * 1.6f)); a.Foe(1, 0.35f, 0.42f, 0.4f, 0f, p > 0.55f && a.on ? 0.8f : 0f); float hu = -0.45f + Cos(q) * 1.05f, hv = 0.55f + Sin(q) * 1.05f; a.Line(-0.5f, 0.6f, hu, hv, 0, 0.13f); a.Line(-0.5f, 0.6f, hu, hv, 15, 0.08f); for (int i = 0; i < 12; i++) { float k = i / 11f, w = q + 0.12f + k * 1.0f, d = 1.05f + Sin(k * Pi) * 0.12f; a.Disc(-0.45f + Cos(w) * d, 0.55f + Sin(w) * d, 0.12f * (1f - k * 0.85f) + 0.02f, i < 9 ? 28 : 7); } a.Me(-0.58f, 0.62f, 0.32f); },
            ["Dna.Stop"] = a => { float p = a.Beat(0.3f, 0.12f); for (int i = 0; i < 5; i++) { float q = i * Tau / 5f + 0.3f; a.Foe(i, Cos(q) * 0.76f, Sin(q) * 0.76f, 0.19f); a.Disc(Cos(q) * 0.76f, Sin(q) * 0.76f, 0.22f, 32, 0.6f); } a.Clock(0f, 0f, 0.44f, p); a.Line(-0.12f, -0.16f, -0.12f, 0.16f, 10, 0.1f); a.Line(0.12f, -0.16f, 0.12f, 0.16f, 10, 0.1f); },
            ["Dna.Storm"] = a => { int n = a.N(4, 8); for (int i = 0; i < n; i++) { float q = i * Tau / n - 0.4f; a.Foe(i, Cos(q) * 0.76f, Sin(q) * 0.76f, 0.2f); a.Bolt(Cos(q) * 0.2f, Sin(q) * 0.2f, Cos(q) * 0.68f, Sin(q) * 0.68f, i); } a.Me(0f, 0f, 0.36f, 0f, 0f, 0f, 0f, 0f, 18); },
            ["Dna.Sun"] = a => { float w = a.on ? a.t * 0.5f : 0f; for (int i = 0; i < 12; i++) { float q = i * Tau / 12f + w; a.Tri(Cos(q - 0.13f) * 0.5f, Sin(q - 0.13f) * 0.5f, Cos(q + 0.13f) * 0.5f, Sin(q + 0.13f) * 0.5f, Cos(q) * (i % 2 == 0 ? 0.98f : 0.76f), Sin(q) * (i % 2 == 0 ? 0.98f : 0.76f), i % 2 == 0 ? 17 : 18); } a.Disc(0f, 0f, 0.54f, 17); a.Disc(0f, 0f, 0.48f, 18); a.Me(0f, 0f, 0.38f); for (int i = 0; i < 2; i++) { float q = 0.8f + i * Pi; a.Foe(i, Cos(q) * 0.8f, Sin(q) * 0.8f, 0.18f, 0f, 0.3f); a.Flame(Cos(q) * 0.8f, Sin(q) * 0.8f - 0.06f, 0.2f, 0.34f, i); } },
            ["Dna.Titan"] = a => { a.Me(0f, 0.38f, 0.98f); a.Foe(0, -0.62f, -0.68f, 0.14f); a.Foe(1, 0.6f, -0.72f, 0.13f); a.Foe(2, 0.1f, -0.84f, 0.11f); a.Crown(0f, -0.42f, 0.4f); },
        };
    }
}
