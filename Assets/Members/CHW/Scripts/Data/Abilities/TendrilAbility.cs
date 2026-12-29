using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>가까운 적에게 촉수를 꽂아 닿지 않고도 빨아들인다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/촉수", fileName = "Ability_Tendril")]
    public class TendrilAbility : CellAbility
    {
        [Tooltip("동시에 꽂는 수")] public int count = 2;
        [Tooltip("내 세포 가장자리에서부터의 거리")] public float range = 4f;
        [Tooltip("하나가 1초에 빨아들이는 양: 내 세포 크기의 %")] public float ownPercent = 10f;
        [Tooltip("빨아들인 양 중 내 크기가 되는 비율 (%)")] public float healPercent = 55f;
        [Tooltip("꽂힌 적이 느려지는 정도 (%)")] [Range(0f, 100f)] public float slowPercent = 25f;
        public float width = 0.16f;
        public Color color = new Color(1f, 0.31f, 0.63f);

        const float Step = 0.25f;
        static readonly List<EnemyCell> Found = new List<EnemyCell>();

        public override void Tick(PlayerCell cell, float dt)
        {
            var world = CellWorld.Instance;
            Found.Clear();
            world.ForEnemiesNear(cell.Position, cell.Radius + range, e => Found.Add(e));
            Found.Sort((a, b) => (a.Position - cell.Position).sqrMagnitude.CompareTo((b.Position - cell.Position).sqrMagnitude));
            bool bite = cell.TryUse(this, Step);
            for (int i = 0; i < Found.Count && i < count; i++)
            {
                var enemy = Found[i];
                if (!enemy.Alive) continue;
                Vector2 dir = (enemy.Position - cell.Position).normalized, side = new Vector2(-dir.y, dir.x);
                Vector2 a = cell.Position + dir * (cell.Radius * 0.8f), b = enemy.Position - dir * (enemy.Radius * 0.6f);
                Vector2 m = (a + b) * 0.5f + side * (Mathf.Sin(Time.time * 11f + i * 2f + cell.Id) * 0.35f);
                WorldDraw.Instance.Line(a, m, width * 1.3f, color);
                WorldDraw.Instance.Line(m, b, width, color);
                // 빨려 오는 덩어리
                float t = Mathf.Repeat(Time.time * 2.4f + i * 0.4f, 1f);
                WorldDraw.Instance.Disc(Vector2.Lerp(b, a, t), width * 1.4f, Color.Lerp(color, Color.white, 0.5f));
                if (slowPercent > 0f) enemy.Slow(slowPercent, 0.2f);
                if (!bite) continue;
                float lost = world.Hit(cell, enemy, cell.Size * ownPercent / 100f * Step, -dir * 0.6f, color, false);
                cell.Grow(lost * healPercent / 100f);
            }
        }
    }
}
