using UnityEngine;

namespace CellGame
{
    /// <summary>적을 감염시킨다. 감염 피해와 시간은 능력치를 따르고, 없으면 아래 값을 쓴다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/감염시키기", fileName = "Ability_Infect")]
    public class InfectAbility : TriggeredAbility
    {
        [Tooltip("켜면 화면 안의 모든 적이 감염된다")] public bool wholeScreen;
        [Tooltip("감염된 적에게서 이 거리 안의 적에게 옮는다. 0이면 옮지 않는다")] public float spreadRange;
        [Tooltip("감염된 적이 느려지는 정도 (%). '일정 시간마다'일 때만")] [Range(0f, 100f)] public float slowInfected;
        [Tooltip("능력치에 감염 피해가 없을 때 쓰는 값 (초당 %)")] public float fallbackPower = 6f;
        public float fallbackSeconds = 3f;

        protected override void Fire(AbilityEvent e, Vector2 from)
        {
            var world = CellWorld.Instance;
            float power = e.cell.Stats.Get(StatType.InfectPower), seconds = e.cell.Stats.Get(StatType.InfectDuration);
            if (power <= 0f) power = fallbackPower;
            if (seconds <= 0f) seconds = fallbackSeconds;

            if (slowInfected > 0f) world.ForEachEnemy(enemy => { if (enemy.Infected) enemy.Slow(slowInfected, interval + 0.1f); });
            if (wholeScreen)
            {
                world.ForEnemiesNear(CameraRig.Instance.Position, CameraRig.Instance.HalfDiagonal, enemy => enemy.InfectFrom(power, seconds));
                Feel.Instance.Shockwave(e.cell.Position, CameraRig.Instance.HalfDiagonal, new Color(0.55f, 1f, 0.25f), 0.7f);
            }
            if (spreadRange > 0f)
                world.ForEachEnemy(sick =>
                {
                    if (!sick.Infected) return;
                    world.ForEnemiesNear(sick.Position, sick.Radius + spreadRange, other =>
                    {
                        if (other.Infected) return;
                        WorldDraw.Instance.Zap(sick.Position, other.Position, 0.1f, new Color(0.55f, 1f, 0.25f), 0.2f);
                        other.InfectFrom(power, seconds);
                    });
                });
            if (trigger != AbilityTrigger.Interval && e.other is EnemyCell target) target.InfectFrom(power, seconds);
        }
    }
}
