using UnityEngine;

namespace CellGame
{
    /// <summary>주변의 내 세포를 끌어당긴다.</summary>
    [CreateAssetMenu(menuName = "세포게임/적 특기/빨아들이기", fileName = "Trait_Pull")]
    public class PullTrait : EnemyTrait
    {
        [Tooltip("적 가장자리에서부터의 거리")] public float range = 6f;
        [Tooltip("끌어당기는 속도")] public float force = 2.6f;
        public Color color = new Color(0.7f, 0.5f, 1f);

        public override void Tick(EnemyCell enemy, TraitMemory m, float dt)
        {
            if (!enemy.OnScreen) return;
            float reach = enemy.Radius + range;
            foreach (var cell in CellWorld.Instance.Player.Cells)
            {
                Vector2 to = enemy.Position - cell.Position;
                float d = to.magnitude;
                if (d < reach + cell.Radius && d > 0.1f && !cell.Dashing) cell.Position += to / d * (force * dt * Mathf.Clamp01(1.3f - d / (reach + cell.Radius)));
            }
            for (int i = 0; i < 3; i++)
            {
                float t = 1f - Mathf.Repeat(Time.time * 0.7f + i / 3f + enemy.Id * 0.13f, 1f);
                WorldDraw.Instance.Ring(enemy.Position, Mathf.Lerp(enemy.Radius, reach, t), color.WithAlpha(0.5f * (1f - t)));
            }
        }
    }
}
