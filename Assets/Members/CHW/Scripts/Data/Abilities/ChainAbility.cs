using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>번개가 가까운 적에게서 적으로 튄다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/번개", fileName = "Ability_Chain")]
    public class ChainAbility : TriggeredAbility
    {
        [Tooltip("몇 마리까지 튀나")] public int jumps = 5;
        [Tooltip("한 번에 튀는 거리")] public float range = 6f;
        public float damage = 3f;
        [Tooltip("내 세포 크기의 %")] public float ownPercent = 5f;
        [Tooltip("그 일의 크기의 %")] public float amountPercent = 60f;
        public Color color = new Color(0.78f, 0.88f, 1f);

        public override float PowerPercent(PlayerCell cell, EnemyCell victim) => 0f;

        protected override void Fire(AbilityEvent e, Vector2 from)
        {
            var world = CellWorld.Instance;
            var done = new HashSet<int>();
            if (e.other != null) done.Add(e.other.Id);
            Vector2 at = e.trigger == AbilityTrigger.Interval ? e.cell.Position : e.at;
            float power = damage + e.cell.Size * ownPercent / 100f + e.amount * amountPercent / 100f;
            for (int i = 0; i < jumps; i++)
            {
                EnemyCell next = null;
                float best = float.MaxValue;
                world.ForEnemiesNear(at, range, enemy =>
                {
                    float d = (enemy.Position - at).sqrMagnitude;
                    if (d < best && !done.Contains(enemy.Id)) { best = d; next = enemy; }
                });
                if (next == null) break;
                done.Add(next.Id);
                WorldDraw.Instance.Zap(at, next.Position, 0.16f, color, 0.16f);
                at = next.Position;
                world.Hit(e.cell, next, power, Vector2.zero, color);
            }
            if (done.Count > (e.other != null ? 1 : 0)) Feel.Instance.Play(FeelEvent.Zap, at, 0.7f, color);
        }
    }
}
