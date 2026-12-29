using UnityEngine;

namespace CellGame
{
    /// <summary>내 편 탄을 쏜다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/탄 쏘기", fileName = "Ability_Shoot")]
    public class ShootAbility : TriggeredAbility
    {
        [Tooltip("한 번에 쏘는 수")] public int count = 3;
        [Tooltip("켜면 가까운 적을 노리고, 끄면 사방으로 퍼진다")] public bool aim = true;
        [Tooltip("노릴 때 벌어지는 전체 각도")] public float spread = 24f;
        [Tooltip("이 거리 안에 적이 있어야 쏜다")] public float range = 10f;
        public float speed = 13f;
        public float bulletRadius = 0.2f;
        public float life = 1.4f;

        [Header("피해 (둘을 더한다)")]
        public float damage = 3f;
        [Tooltip("내 세포 크기의 %")] public float ownPercent = 6f;

        protected override void Fire(AbilityEvent e, Vector2 from)
        {
            var world = CellWorld.Instance;
            float start = Random.value * 360f;
            if (aim)
            {
                var target = world.NearestEnemy(from, range + e.cell.Radius, e.other);
                if (target == null) return;
                Vector2 to = target.Position - from;
                start = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
            }
            float power = damage + e.cell.Size * ownPercent / 100f;
            for (int i = 0; i < count; i++)
            {
                float angle = aim ? start + (count > 1 ? spread * ((float)i / (count - 1) - 0.5f) : 0f) : start + 360f * i / count;
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.right;
                world.Bullets.FireFriendly(e.cell, from + dir * (atTarget ? 0.2f : e.cell.Radius), dir * speed, bulletRadius, power, life);
            }
            Feel.Instance.Play(FeelEvent.EnemyShoot, from, 0.6f, world.Player.CellColor, 1.4f);
        }
    }
}
