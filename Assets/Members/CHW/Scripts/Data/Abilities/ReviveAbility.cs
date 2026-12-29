using UnityEngine;

namespace CellGame
{
    /// <summary>죽을 만큼 맞아도 되살아난다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/되살아나기", fileName = "Ability_Revive")]
    public class ReviveAbility : CellAbility
    {
        [Tooltip("되살아날 때의 크기: 가장 컸던 크기의 %")] public float sizePercent = 60f;
        [Tooltip("다시 되살아날 수 있을 때까지 (초)")] public float cooldown = 60f;
        [Tooltip("되살아날 때 터지는 충격파")] public float burstRadius = 5f;
        [Tooltip("충격파 피해: 되살아난 크기의 %")] public float burstPercent = 40f;

        public override bool PreventDeath(PlayerCell cell)
        {
            if (!cell.TryUse(this, cooldown)) return false;
            cell.SetSize(Mathf.Max(cell.Size, cell.PeakSize * sizePercent / 100f));
            cell.Shield(1.2f);
            CellWorld.Instance.Burst(cell, cell.Position, cell.Radius + burstRadius, cell.Size * burstPercent / 100f, 14f, 60f, 1.5f, Palette.Amber, false);
            Feel.Instance.Revived(cell, cell.Radius + burstRadius);
            return true;
        }
    }
}
