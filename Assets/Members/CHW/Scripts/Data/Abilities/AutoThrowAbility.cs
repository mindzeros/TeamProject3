using UnityEngine;

namespace CellGame
{
    /// <summary>가까운 적에게 덩어리를 저절로 던진다. 던지기 능력치(피해, 수, 관통)를 그대로 따른다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/자동 던지기", fileName = "Ability_AutoThrow")]
    public class AutoThrowAbility : TriggeredAbility
    {
        public float range = 11f;
        [Tooltip("직접 던질 때의 피해 대비 (%)")] public float powerPercent = 70f;
        [Tooltip("0보다 크면 노리지 않고 사방으로 이만큼 던진다")] public int ring;

        protected override void Fire(AbilityEvent e, Vector2 from)
        {
            var target = CellWorld.Instance.NearestEnemy(e.cell.Position, range + e.cell.Radius, null);
            if (target == null) return;
            if (ring > 0) { CellWorld.Instance.Player.Thrower.ThrowRing(e.cell, ring, powerPercent / 100f); return; }
            Vector2 lead = target.Position + target.Velocity * 0.2f;
            CellWorld.Instance.Player.Thrower.ThrowFree(e.cell, (lead - e.cell.Position).normalized, powerPercent / 100f);
        }
    }
}
