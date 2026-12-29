using UnityEngine;

namespace CellGame
{
    /// <summary>덩어리 쪽으로 움직이는 동안 빨라진다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/덩어리로 달리기", fileName = "Ability_TowardDebris")]
    public class TowardDebrisAbility : CellAbility
    {
        [Tooltip("더해지는 이동 속도 (%)")] public float percent = 20f;
        [Tooltip("이 거리 안의 덩어리만 본다")] public float range = 12f;
        [Tooltip("덩어리 방향에서 이 각도 안으로 움직여야 한다")] public float angle = 40f;

        public override float SpeedPercent(PlayerCell cell)
        {
            if (cell.Velocity.sqrMagnitude < 0.04f) return 0f;
            foreach (var d in CellWorld.Instance.Debris.Items)
            {
                Vector2 to = d.Position - cell.Position;
                if (!d.Held && to.sqrMagnitude < range * range && Vector2.Angle(cell.Velocity, to) < angle) return percent;
            }
            return 0f;
        }
    }
}
