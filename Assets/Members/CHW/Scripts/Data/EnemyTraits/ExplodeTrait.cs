using UnityEngine;

namespace CellGame
{
    /// <summary>가까이 오면 부풀다가 터진다. 터지는 원 안에 있으면 다른 적도 같이 다친다. 터지기 전에 먹어 버리면 터지지 않는다.</summary>
    [CreateAssetMenu(menuName = "세포게임/적 특기/터지기", fileName = "Trait_Explode")]
    public class ExplodeTrait : EnemyTrait
    {
        [Tooltip("이 거리 안에 내 세포가 있으면 불이 붙는다")] public float range = 2.6f;
        [Tooltip("불이 붙고 터지기까지")] public float fuse = 1.1f;
        [Tooltip("터지는 반지름")] public float radius = 3.4f;
        [Tooltip("내 세포가 잃는 크기 (%)")] public float hurtPercent = 22f;
        [Tooltip("다른 적이 잃는 크기 (%)")] public float hurtEnemyPercent = 60f;
        public Color color = new Color(1f, 0.5f, 0.15f);

        public override void Tick(EnemyCell enemy, TraitMemory m, float dt)
        {
            if (m.step == 0)
            {
                var target = CellWorld.Instance.Player.Nearest(enemy.Position, out float d);
                if (target == null || d - target.Radius - enemy.Radius > range) return;
                m.step = 1;
                m.timer = fuse;
                Feel.Instance.Play(FeelEvent.Warning, enemy.Position, 0.6f, color);
            }
            m.timer -= dt;
            float t = 1f - Mathf.Clamp01(m.timer / fuse);
            WorldDraw.Instance.WarnCircle(enemy.Position, enemy.Radius + radius, color, t);
            // 점점 빠르게 깜빡인다
            if (Mathf.Repeat(t * t * 9f, 1f) < 0.5f) enemy.Visual.Flash(Color.white, 0.08f);
            enemy.Visual.Punch(0.02f + t * 0.03f);
            enemy.Brake(0.35f);
            if (m.timer > 0f) return;

            CellWorld.Instance.Blast(enemy.Position, enemy.Radius + radius, hurtPercent, hurtEnemyPercent, color, enemy);
            enemy.TakeDamage(enemy.Size * 2f, null);
        }
    }
}
