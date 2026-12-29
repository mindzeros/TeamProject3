using UnityEngine;

namespace CellGame
{
    /// <summary>쫓기면 다른 자리로 순간이동한다.</summary>
    [CreateAssetMenu(menuName = "세포게임/적 특기/순간이동", fileName = "Trait_Blink")]
    public class BlinkTrait : EnemyTrait
    {
        [Tooltip("이 거리 안에 내 세포가 있으면 사라진다")] public float range = 1.8f;
        public float distance = 7f;
        public float cooldown = 3.5f;
        [Tooltip("켜면 내 세포 등 뒤로 나타난다")] public bool behind;

        public override void Tick(EnemyCell enemy, TraitMemory m, float dt)
        {
            m.timer -= dt;
            var target = CellWorld.Instance.Player.Nearest(enemy.Position, out float d);
            if (m.timer > 0f || target == null || d - target.Radius - enemy.Radius > range) return;
            m.timer = Rest(cooldown);
            Vector2 away = (enemy.Position - target.Position).normalized;
            Vector2 from = enemy.Position;
            Vector2 to = behind
                ? target.Position - away * (target.Radius + enemy.Radius + 2f)
                : from + (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-70f, 70f)) * away) * distance;
            Feel.Instance.ShockwaveInward(from, enemy.Radius * 2f, enemy.Data.glow, 0.25f);
            WorldDraw.Instance.Zap(from, to, 0.06f, enemy.Data.glow, 0.14f);
            enemy.Position = to;
            enemy.Velocity = enemy.Knock = Vector2.zero;
            enemy.Visual.SnapRadius(0.05f);
            enemy.Visual.SetRadius(enemy.Radius);
            Feel.Instance.Play(FeelEvent.TeleportIn, to, 0.45f, enemy.Data.glow);
        }
    }
}
