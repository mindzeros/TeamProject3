using UnityEngine;

namespace CellGame
{
    /// <summary>주변에 다른 세포가 있으면 빨라진다. 적도 내 다른 세포도 센다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/주변 세포로 빨라지기", fileName = "Ability_NearbySpeed")]
    public class NearbySpeedAbility : CellAbility
    {
        [Tooltip("내 세포 가장자리에서 이만큼 안쪽을 본다")] public float range = 3.5f;
        [Tooltip("하나라도 있으면 더해지는 이동 속도 (%)")] public float anyPercent = 10f;
        [Tooltip("하나마다 더해지는 이동 속도 (%)")] public float eachPercent;
        [Tooltip("몇 개까지 세나")] public int maxCount = 10;

        public override float SpeedPercent(PlayerCell cell)
        {
            int n = CellWorld.Instance.CountNear(cell, range, eachPercent > 0f ? maxCount : 1);
            return n == 0 ? 0f : anyPercent + eachPercent * n;
        }
    }
}
