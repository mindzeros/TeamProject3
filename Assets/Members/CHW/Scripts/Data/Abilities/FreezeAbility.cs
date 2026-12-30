using UnityEngine;

namespace CellGame
{
    /// <summary>적의 시간을 멈춘다. 움직임뿐 아니라 특기, 날아오던 탄, 보스의 패턴까지 모두 멈춘다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/시간 정지", fileName = "Ability_Freeze")]
    public class FreezeAbility : TriggeredAbility
    {
        [Tooltip("멈추는 시간 (초)")] public float seconds = 2f;
        public Color color = new Color(0.72f, 0.62f, 1f);

        protected override void Fire(AbilityEvent e, Vector2 from)
        {
            CellWorld.Instance.Freeze(seconds);
            CellWorld.Instance.ForEachEnemy(enemy => { if (enemy.OnScreen) enemy.Visual.Signal(color, seconds); });
            Feel.Instance.Shockwave(from, CameraRig.Instance.HalfDiagonal, color, 0.5f);
            Feel.Instance.Play(FeelEvent.TeleportOut, from, 1.2f, color, 0.7f);
        }
    }
}
