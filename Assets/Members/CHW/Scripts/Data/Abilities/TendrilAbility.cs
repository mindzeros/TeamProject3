using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 가까운 적에게 촉수를 꽂아 닿지 않고도 빨아들인다.
    /// 촉수 피해, 길이, 끈끈함, 갈래 능력치는 모든 촉수에 통하고, 촉수 수는 main을 켠 것(서큐버스의 촉수)에만 더해진다.
    /// </summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/촉수", fileName = "Ability_Tendril")]
    public class TendrilAbility : CellAbility
    {
        [Tooltip("서큐버스의 촉수면 켠다. '촉수 수' 능력치가 여기에 더해지고, 꽂을 적이 없을 때도 몸 밖에서 흐느적거린다")] public bool main;
        [Tooltip("동시에 꽂는 수")] public int count = 2;
        [Tooltip("보스와 거대 적이 아닌 적 하나에 꽂을 수 있는 최대 수")] public int perEnemy = 1;
        [Tooltip("내 세포 가장자리에서부터의 거리")] public float range = 4f;
        [Tooltip("하나가 1초에 빨아들이는 양: 고정값. 작을 때 답답하지 않게 한다")] public float flat;
        [Tooltip("하나가 1초에 빨아들이는 양: 내 세포 크기의 %")] public float ownPercent = 10f;
        [Tooltip("빨아들인 양 중 내 크기가 되는 비율 (%)")] public float healPercent = 55f;
        [Tooltip("꽂힌 적이 느려지는 정도 (%)")] [Range(0f, 100f)] public float slowPercent = 25f;
        [Tooltip("갈라진 촉수 끝이 옆의 적까지 닿는 거리")] public float forkRange = 3.2f;
        public float width = 0.16f;
        public Color color = new Color(1f, 0.31f, 0.63f);

        const float Step = 0.25f;
        static readonly List<EnemyCell> Found = new List<EnemyCell>();
        /// <summary>촉수마다 꽂힌 적. 갈라진 끝이 이미 꽂힌 적을 또 고르지 않게 한다.</summary>
        static readonly List<EnemyCell> Caught = new List<EnemyCell>();

        public int CountFor(StatSheet stats) => count + (main ? Mathf.RoundToInt(stats.Get(StatType.TendrilCount)) : 0);

        public override void Tick(PlayerCell cell, float dt)
        {
            var world = CellWorld.Instance;
            var stats = cell.Stats;
            int arms = CountFor(stats);
            float reach = range * stats.Multiplier(StatType.TendrilRange);
            float thick = width * Mathf.Min(1.8f, Mathf.Sqrt(stats.Multiplier(StatType.TendrilPower)));
            float perStep = (flat + cell.Size * ownPercent / 100f) * stats.Multiplier(StatType.TendrilPower) * Step;
            float slow = Mathf.Min(80f, slowPercent + stats.Get(StatType.TendrilSlow));
            int forks = Mathf.RoundToInt(stats.Get(StatType.TendrilFork));
            bool pull = stats.Has(StatType.TendrilPull);

            Found.Clear();
            Caught.Clear();
            world.ForEnemiesNear(cell.Position, cell.Radius + reach, e => { if (e.Alive) Found.Add(e); });
            Found.Sort((a, b) => (a.Position - cell.Position).sqrMagnitude.CompareTo((b.Position - cell.Position).sqrMagnitude));
            bool bite = cell.TryUse(this, Step);

            // 가까운 적부터 하나씩 꽂고, 남은 촉수는 처음부터 다시 돌며 겹쳐 꽂는다
            int used = 0;
            for (int lap = 0; used < arms && lap < arms; lap++)
            {
                int before = used;
                for (int i = 0; i < Found.Count && used < arms; i++)
                {
                    var enemy = Found[i];
                    if (!enemy.Alive || (lap >= perEnemy && !(enemy is BossCell) && !enemy.Giant)) continue;
                    if (lap == 0) Caught.Add(enemy);
                    Suck(world, cell, enemy, cell.Position, cell.Radius * 0.8f, used++, lap, perStep, slow, thick, pull, bite);
                }
                if (used == before) break;
            }
            int hooked = used;

            // 갈라지는 촉수: 꽂힌 적에게서 옆의 적으로 한 번 더 뻗는다
            for (int i = 0, roots = Caught.Count; forks > 0 && i < roots; i++)
            {
                var root = Caught[i];
                if (!root.Alive) continue;
                for (int k = 0; k < forks; k++)
                {
                    EnemyCell next = null;
                    float best = float.MaxValue;
                    world.ForEnemiesNear(root.Position, root.Radius + forkRange, e =>
                    {
                        float d = (e.Position - root.Position).sqrMagnitude;
                        if (e.Alive && d < best && !Caught.Contains(e)) { best = d; next = e; }
                    });
                    if (next == null) break;
                    Caught.Add(next);
                    Suck(world, cell, next, root.Position, root.Radius * 0.5f, used++, 0, perStep * 0.6f, slow, thick * 0.7f, pull, bite);
                }
            }

            if (main) for (int i = hooked; i < arms; i++) Sway(cell, i, arms, thick);
        }

        void Suck(CellWorld world, PlayerCell cell, EnemyCell enemy, Vector2 from, float skip, int index, int lap, float amount, float slow, float thick, bool pull, bool bite)
        {
            Vector2 dir = (enemy.Position - from).normalized, side = new Vector2(-dir.y, dir.x);
            // 여러 개가 한 적에게 꽂히면 부채처럼 벌어진다
            float spread = lap == 0 ? 0f : (lap % 2 == 0 ? 1f : -1f) * ((lap + 1) / 2) * 0.32f;
            Vector2 a = from + Turn(dir, spread * 1.6f) * skip, b = enemy.Position - Turn(dir, -spread) * (enemy.Radius * 0.6f);
            float wave = (Mathf.Sin(Time.time * 9f + index * 2.1f + cell.Id) * 0.4f + spread * 1.5f) * Mathf.Min(1f, (b - a).magnitude * 0.4f);
            Draw(a, b, side * wave, thick, color);
            float t = Mathf.Repeat(Time.time * 2.4f + index * 0.37f, 1f);
            WorldDraw.Instance.Disc(Along(b, a, side * wave, t), thick * 1.4f, Color.Lerp(color, Color.white, 0.5f));

            if (slow > 0f) enemy.Slow(slow, 0.2f);
            if (!bite) return;
            // 지배자의 촉수는 나보다 작은 적을 입 앞까지 끌고 온다
            float tug = pull && enemy.JudgeSize < cell.JudgeSize ? 3.2f : 0.6f;
            float lost = world.Hit(cell, enemy, amount, (cell.Position - enemy.Position).normalized * tug, color, false);
            cell.Grow(lost * healPercent / 100f);
        }

        /// <summary>꽂을 적이 없는 촉수는 몸 둘레에서 흐느적거린다.</summary>
        void Sway(PlayerCell cell, int index, int arms, float thick)
        {
            float time = Time.time + cell.Id * 0.7f;
            float angle = index * Mathf.PI * 2f / arms + time * 0.35f + Mathf.Sin(time * 1.7f + index * 1.9f) * 0.35f;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), side = new Vector2(-dir.y, dir.x);
            Vector2 a = cell.Position + dir * (cell.Radius * 0.85f), b = a + dir * (0.5f + cell.Radius * 0.45f) + side * (Mathf.Sin(time * 3.1f + index) * 0.35f);
            Draw(a, b, side * (Mathf.Sin(time * 4.3f + index * 1.3f) * 0.3f), thick, color.WithAlpha(0.75f));
        }

        /// <summary>몸 쪽이 굵고 끝으로 갈수록 가늘어지는 휜 줄기.</summary>
        static void Draw(Vector2 a, Vector2 b, Vector2 bend, float thick, Color color)
        {
            const int parts = 5;
            Vector2 last = a;
            for (int i = 1; i <= parts; i++)
            {
                float t = i / (float)parts;
                Vector2 next = Along(a, b, bend, t);
                WorldDraw.Instance.Line(last, next, thick * Mathf.Lerp(1.6f, 0.75f, t), color);
                last = next;
            }
        }

        static Vector2 Along(Vector2 a, Vector2 b, Vector2 bend, float t) => Vector2.Lerp(a, b, t) + bend * Mathf.Sin(t * Mathf.PI);

        static Vector2 Turn(Vector2 v, float angle)
        {
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
