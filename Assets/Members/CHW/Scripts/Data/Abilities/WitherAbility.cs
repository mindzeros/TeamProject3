using UnityEngine;

namespace CellGame
{
    /// <summary>나를 문 적이 잠시 쪼그라들었다가 서서히 돌아온다. 겹치지 않는다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/쪼그라들게 하기", fileName = "Ability_Wither")]
    public class WitherAbility : TriggeredAbility
    {
        [Tooltip("줄어드는 크기 (%)")] [Range(0f, 90f)] public float percent = 10f;
        [Tooltip("작은 상태로 있는 시간")] public float seconds = 3f;
        [Tooltip("원래대로 돌아오는 데 걸리는 시간")] public float returnSeconds = 2f;

        protected override void Fire(AbilityEvent e, Vector2 from)
        {
            if (e.other is EnemyCell enemy) enemy.Wither(percent, seconds, returnSeconds);
        }
    }
}
