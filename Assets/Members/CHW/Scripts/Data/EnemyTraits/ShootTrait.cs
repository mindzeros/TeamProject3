using UnityEngine;

namespace CellGame
{
    public enum ShootPattern
    {
        [InspectorName("나를 노림")] Aimed,
        [InspectorName("사방으로")] Ring,
        [InspectorName("빙글빙글")] Spiral,
    }

    /// <summary>탄을 쏜다.</summary>
    [CreateAssetMenu(menuName = "세포게임/적 특기/탄 쏘기", fileName = "Trait_Shoot")]
    public class ShootTrait : EnemyTrait
    {
        public ShootPattern pattern;
        [Tooltip("몇 초마다 쏘나")] public float interval = 2.6f;
        [Tooltip("한 번에 이어서 쏘는 횟수")] public int volleys = 1;
        [Tooltip("이어서 쏠 때의 간격")] public float volleyGap = 0.14f;
        [Tooltip("한 발에 나가는 탄 수")] public int count = 3;
        [Tooltip("노릴 때 벌어지는 전체 각도")] public float spread = 30f;
        [Tooltip("빙글빙글일 때 한 번마다 돌아가는 각도")] public float spin = 13f;
        [Tooltip("이 거리 안에 내 세포가 있어야 쏜다")] public float range = 13f;

        [Header("탄")]
        public float speed = 5.5f;
        public float bulletRadius = 0.2f;
        [Tooltip("맞았을 때 잃는 크기. 내 세포가 커지면 같이 커진다")] public float damage = 5f;
        public float life = 4f;
        [Tooltip("초당 휘는 각도")] public float turn;
        public Color color = new Color(1f, 0.45f, 0.3f);

        const float Windup = 0.4f;

        public override void Begin(EnemyCell enemy, TraitMemory m)
        {
            m.timer = Rest(interval) * Random.Range(0.4f, 1f);
            m.angle = Random.value * 360f;
            m.step = 0;
        }

        public override void Tick(EnemyCell enemy, TraitMemory m, float dt)
        {
            var target = CellWorld.Instance.Player.Nearest(enemy.Position, out float distance);
            if (target == null || !enemy.OnScreen) return;
            float before = m.timer;
            m.timer -= dt;
            // 쏘기 직전에 몸을 부풀려서 알려 준다
            if (m.step == 0 && before > Windup && m.timer <= Windup)
            {
                if (distance - target.Radius - enemy.Radius > range) { m.timer = Windup + 0.3f; return; }
                enemy.Visual.Signal(color, Windup);
                enemy.Visual.Punch(0.3f);
            }
            if (m.timer > 0f) return;

            Vector2 to = target.Position - enemy.Position;
            float fast = speed * (1f + CellWorld.Instance.Level.bulletSpeed / 100f);
            float aim = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
            if (pattern == ShootPattern.Spiral) m.angle += spin;
            else if (pattern == ShootPattern.Ring && m.step == 0) m.angle = Random.value * 360f;
            for (int i = 0; i < count; i++)
            {
                float angle = pattern == ShootPattern.Aimed
                    ? aim + (count > 1 ? spread * ((float)i / (count - 1) - 0.5f) : 0f)
                    : m.angle + 360f * i / count + m.step * 9f;
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.right;
                CellWorld.Instance.Bullets.Fire(enemy.Position + dir * (enemy.Radius * 0.85f), dir * fast, bulletRadius, damage, life, color, turn);
            }
            enemy.Visual.Punch(-0.25f);
            Feel.Instance.Play(FeelEvent.EnemyShoot, enemy.Position, 0.6f, color);

            m.step++;
            if (m.step < volleys) m.timer = volleyGap;
            else { m.step = 0; m.timer = Mathf.Max(Windup + 0.1f, Rest(interval) * Random.Range(0.85f, 1.15f)); }
        }
    }
}
