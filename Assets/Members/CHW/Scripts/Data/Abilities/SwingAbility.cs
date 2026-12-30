using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>던지기로 붙잡고 있는 것을 무기나 방패로 쓴다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/휘두르기", fileName = "Ability_Swing")]
    public class SwingAbility : CellAbility
    {
        [Header("때리기 (피해가 둘 다 0이면 때리지 않는다)")]
        public float damage = 4f;
        [Tooltip("내 세포 크기의 %")] public float ownPercent = 14f;
        [Tooltip("같은 적을 다시 때리기까지의 시간")] public float hitInterval = 0.35f;
        public float push = 10f;

        [Header("막기")]
        [Tooltip("붙잡은 것에 닿은 적의 탄이 사라진다. 그만큼 붙잡은 것이 깎인다 (GameConfig의 guardWear)")] public bool blockBullets;
        [Tooltip("막는 넓이: 붙잡은 것 반지름의 배수")] public float blockRadius = 1.5f;

        [System.NonSerialized] Dictionary<int, float> _next;

        public override void Tick(PlayerCell cell, float dt)
        {
            var world = CellWorld.Instance;
            var thrower = world.Player.Thrower;
            if (thrower.Hand != cell) return;
            Vector2 at = thrower.HeldPosition;
            float r = thrower.HeldRadius;

            if (blockBullets)
            {
                // 막을 때마다 붙잡은 것이 깎이고, 다 깎이면 부서진다
                thrower.Wear(world.Bullets.Erase(at, r * blockRadius + 0.3f, world.Player.CellColor));
                if (thrower.Hand != cell) return;
            }
            if (damage <= 0f && ownPercent <= 0f) return;

            _next ??= new Dictionary<int, float>();
            if (_next.Count > 200) _next.Clear();
            world.ForEnemiesNear(at, r + 0.2f, enemy =>
            {
                if (_next.TryGetValue(enemy.Id, out float t) && Time.time < t) return;
                _next[enemy.Id] = Time.time + hitInterval;
                world.Hit(cell, enemy, damage + cell.Size * ownPercent / 100f, (enemy.Position - cell.Position).normalized * push, Palette.Amber);
                Feel.Instance.Play(FeelEvent.Clash, at, 0.9f, Palette.Amber);
            });
        }
    }
}
