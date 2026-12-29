using UnityEngine;

namespace CellGame
{
    /// <summary>어떤 일이 일어난 뒤 잠깐 빨라진다. 분열했을 때는 갈라진 둘 다 빨라진다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/잠깐 빨라지기", fileName = "Ability_SpeedBuff")]
    public class SpeedBuffAbility : TriggeredAbility
    {
        [Tooltip("더해지는 이동 속도 (%)")] public float percent = 40f;
        public float seconds = 2f;

        protected override void Fire(AbilityEvent e, Vector2 from)
        {
            e.cell.Boost(this, percent, seconds);
            if (trigger == AbilityTrigger.Split && e.other is PlayerCell child) child.Boost(this, percent, seconds);
        }
    }
}
