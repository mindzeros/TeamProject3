using UnityEngine;

namespace CellGame
{
    /// <summary>조건이 맞는 동안 피해가 커진다. 조건을 여러 개 채우면 모두 더해진다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/조건부 피해", fileName = "Ability_Power")]
    public class PowerAbility : CellAbility
    {
        [Tooltip("내 세포 하나마다 (%)")] public float perCell;
        [Tooltip("위 값의 최대치 (%)")] public float perCellMax = 80f;
        [Tooltip("내 세포가 하나뿐일 때 (%)")] public float whenAlone;
        [Tooltip("감염된 상대에게 (%)")] public float againstInfected;
        [Tooltip("느려진 상대에게 (%)")] public float againstSlowed;
        [Tooltip("나보다 큰 상대에게 (%)")] public float againstBigger;
        [Tooltip("대쉬하는 동안 (%)")] public float whileDashing;

        public override float PowerPercent(PlayerCell cell, EnemyCell victim)
        {
            float sum = 0f;
            int cells = CellWorld.Instance.Player.Cells.Count;
            if (perCell > 0f) sum += Mathf.Min(perCellMax, perCell * cells);
            if (cells == 1) sum += whenAlone;
            if (victim.Infected) sum += againstInfected;
            if (victim.Slowed) sum += againstSlowed;
            if (victim.JudgeSize > cell.JudgeSize) sum += againstBigger;
            if (cell.Dashing) sum += whileDashing;
            return sum;
        }
    }
}
