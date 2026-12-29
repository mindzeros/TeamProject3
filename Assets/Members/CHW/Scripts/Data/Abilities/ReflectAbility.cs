using UnityEngine;

namespace CellGame
{
    /// <summary>맞은 탄을 내 편 탄으로 바꿔 가까운 적에게 되쏜다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/탄 되쏘기", fileName = "Ability_Reflect")]
    public class ReflectAbility : TriggeredAbility
    {
        [Tooltip("되쏘는 탄의 피해: 내 세포 크기의 %")] public float ownPercent = 10f;
        public int count = 1;
        public float speed = 15f;

        void Reset() => trigger = AbilityTrigger.BulletHit;

        protected override void Fire(AbilityEvent e, Vector2 from)
        {
            var world = CellWorld.Instance;
            var target = world.NearestEnemy(e.at, 20f, null);
            Vector2 dir = ((target != null ? target.Position : e.at) - e.cell.Position).normalized;
            for (int i = 0; i < count; i++)
            {
                Vector2 d = Quaternion.Euler(0f, 0f, (i - (count - 1) * 0.5f) * 12f) * dir;
                world.Bullets.FireFriendly(e.cell, e.at, d * speed, 0.24f, e.cell.Size * ownPercent / 100f, 2f);
            }
            Feel.Instance.Play(FeelEvent.Clash, e.at, 0.7f, world.Player.CellColor, 1.5f);
        }
    }
}
