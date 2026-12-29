using UnityEngine;

namespace CellGame
{
    /// <summary>적이 죽은 자리에서 내 세포가 새로 태어난다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/부화", fileName = "Ability_Hatch")]
    public class HatchAbility : TriggeredAbility
    {
        [Tooltip("태어나는 세포의 크기: 그 적의 원래 크기의 %")] public float sizePercent = 30f;
        [Tooltip("내 세포가 이 수보다 많으면 태어나지 않는다")] public int maxCells = 24;
        [Tooltip("내 가장 큰 세포의 이 %보다 크게 태어나지 않는다")] public float biggestPercent = 60f;

        protected override void Fire(AbilityEvent e, Vector2 from)
        {
            CellWorld.Instance.Player.Hatch(e.at, e.amount * sizePercent / 100f, maxCells, biggestPercent);
        }
    }
}
