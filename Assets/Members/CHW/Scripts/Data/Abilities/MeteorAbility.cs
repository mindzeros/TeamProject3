using UnityEngine;

namespace CellGame
{
    /// <summary>화면 안의 적 머리 위로 무언가를 떨어뜨린다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/운석", fileName = "Ability_Meteor")]
    public class MeteorAbility : TriggeredAbility
    {
        [Tooltip("한 번에 떨어지는 수")] public int count = 3;
        public float radius = 2.2f;
        [Tooltip("떨어지기까지 걸리는 시간")] public float delay = 0.7f;
        public float damage = 6f;
        [Tooltip("내 세포 크기의 %")] public float ownPercent = 14f;
        [Tooltip("떨어진 자리에 남는 덩어리 수")] public int leaveDebris;
        public CellLook look;
        public Color color = new Color(1f, 0.55f, 0.2f);

        protected override void Fire(AbilityEvent e, Vector2 from)
        {
            var world = CellWorld.Instance;
            for (int i = 0; i < count; i++)
            {
                var target = world.RandomEnemyOnScreen();
                Vector2 at = target != null ? target.Position + target.Velocity * delay * 0.8f : e.cell.Position + Random.insideUnitCircle * 6f;
                world.Drop(e.cell, at, radius, delay + i * 0.12f, damage + e.cell.Size * ownPercent / 100f, look, color, leaveDebris);
            }
        }
    }
}
