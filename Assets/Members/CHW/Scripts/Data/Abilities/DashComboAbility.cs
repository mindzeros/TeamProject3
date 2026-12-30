using UnityEngine;

namespace CellGame
{
    /// <summary>대쉬로 맞힐 때마다 다음 대쉬가 더 아파진다. 한동안 못 맞히면 처음으로 돌아간다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/이어지는 대쉬", fileName = "Ability_DashCombo")]
    public class DashComboAbility : CellAbility
    {
        [Tooltip("적을 맞힐 때마다 대쉬 피해가 커지는 양 (%)")] public float percent = 8f;
        [Tooltip("여기까지만 쌓인다 (%)")] public float max = 80f;
        [Tooltip("마지막으로 맞힌 뒤 이만큼 지나면 사라진다 (초)")] public float seconds = 5f;

        [System.NonSerialized] float _now, _until;

        public override void On(AbilityEvent e)
        {
            if (e.trigger != AbilityTrigger.DashHit) return;
            float clock = CellWorld.Instance.Clock;
            _now = clock > _until || _until > clock + seconds ? percent : Mathf.Min(max, _now + percent);
            _until = clock + seconds;
        }

        public override float PowerPercent(PlayerCell cell, EnemyCell victim) =>
            cell.Dashing && CellWorld.Instance.Clock <= _until ? _now : 0f;
    }
}
