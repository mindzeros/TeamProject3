using UnityEngine;

namespace CellGame
{
    /// <summary>뜯긴 만큼 상대에게 돌려준다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/가시", fileName = "Ability_Thorns")]
    public class ThornsAbility : TriggeredAbility
    {
        [Tooltip("돌려주는 양: 잃은 크기의 %")] public float returnPercent = 60f;
        [Tooltip("내 세포 크기의 %")] public float ownPercent;

        void Reset() => trigger = AbilityTrigger.Bitten;

        protected override void Fire(AbilityEvent e, Vector2 from)
        {
            if (!(e.other is EnemyCell enemy)) return;
            Vector2 dir = (enemy.Position - e.cell.Position).normalized;
            CellWorld.Instance.Hit(e.cell, enemy, e.amount * returnPercent / 100f + e.cell.Size * ownPercent / 100f, dir * 6f, Palette.Paper);
            enemy.Visual.Punch(-0.4f);
        }
    }
}
