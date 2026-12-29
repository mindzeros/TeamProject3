using UnityEngine;

namespace CellGame
{
    /// <summary>뜯어낼 때마다 일정 확률로 한 번 더 뜯어낸다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/연속 뜯기", fileName = "Ability_DoubleBite")]
    public class DoubleBiteAbility : TriggeredAbility
    {
        [Tooltip("추가로 뜯는 양. 원래 뜯은 양의 %")] public float extraPercent = 80f;

        protected override void Fire(AbilityEvent e, Vector2 from)
        {
            if (!(e.other is EnemyCell victim) || !victim.Alive) return;
            float taken = CellWorld.Instance.Hit(e.cell, victim, e.amount * extraPercent / 100f, Vector2.zero, Palette.Amber);
            e.cell.Grow(taken * CellWorld.Instance.Config.absorbEfficiency);
            Feel.Instance.Play(FeelEvent.Bite, victim.Position, 0.8f, Palette.Amber);
        }
    }
}
