using UnityEngine;

namespace CellGame
{
    /// <summary>가까워지면 몸을 웅크렸다가 튀어 나간다.</summary>
    [CreateAssetMenu(menuName = "세포게임/적 특기/덮치기", fileName = "Trait_Lunge")]
    public class LungeTrait : EnemyTrait
    {
        [Tooltip("이 거리 안에 내 세포가 있으면 웅크린다")] public float range = 6f;
        [Tooltip("웅크리는 시간. 이때 피한다")] public float windup = 0.6f;
        [Tooltip("튀어 나가는 거리")] public float distance = 7f;
        [Tooltip("다시 웅크리기까지")] public float cooldown = 3f;
        [Tooltip("켜면 자기보다 작은 상대에게만 덮친다")] public bool onlySmaller = true;
        public Color color = new Color(1f, 0.25f, 0.2f);

        public override void Begin(EnemyCell enemy, TraitMemory m) { m.timer = Random.Range(0.3f, 1f) * Rest(cooldown); m.step = 0; }

        public override void Tick(EnemyCell enemy, TraitMemory m, float dt)
        {
            m.timer -= dt;
            var target = CellWorld.Instance.Player.Nearest(enemy.Position, out float d);
            if (m.step == 0)
            {
                if (m.timer > 0f || target == null || !enemy.OnScreen || d - target.Radius - enemy.Radius > range) return;
                if (onlySmaller && target.JudgeSize > enemy.JudgeSize) return;
                m.step = 1;
                m.timer = windup;
                m.dir = (target.Position - enemy.Position).normalized;
                enemy.Visual.Signal(color, windup);
                return;
            }

            // 웅크리는 동안은 제자리에 멈추고, 나갈 길을 바닥에 보여 준다
            if (target != null && m.timer > windup * 0.35f) m.dir = Vector2.Lerp(m.dir, (target.Position - enemy.Position).normalized, dt * 6f).normalized;
            enemy.Brake(0.1f);
            enemy.Visual.Pull(-m.dir, 0.3f);
            WorldDraw.Instance.WarnLine(enemy.Position, enemy.Position + m.dir * (enemy.Radius + distance), enemy.Radius * 1.6f, color, 1f - m.timer / windup);
            if (m.timer > 0f) return;

            m.step = 0;
            m.timer = Rest(cooldown);
            enemy.Knock = m.dir * (distance * 5.2f);
            enemy.Visual.Pull(m.dir, 0.42f);
            Feel.Instance.Play(FeelEvent.Lunge, enemy.Position, enemy.Giant ? 1.3f : 0.6f, color);
        }
    }
}
