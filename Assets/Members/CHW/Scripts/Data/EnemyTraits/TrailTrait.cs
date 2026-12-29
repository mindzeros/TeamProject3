using UnityEngine;

namespace CellGame
{
    /// <summary>지나간 자리에 독 웅덩이를 남긴다.</summary>
    [CreateAssetMenu(menuName = "세포게임/적 특기/독 흘리기", fileName = "Trait_Trail")]
    public class TrailTrait : EnemyTrait
    {
        public float interval = 0.7f;
        [Tooltip("웅덩이 반지름: 적 반지름의 배수")] public float radius = 0.9f;
        public float life = 4f;
        [Tooltip("밟고 있으면 1초에 잃는 크기 (%)")] public float hurtPercent = 7f;
        public Color color = new Color(0.6f, 0.9f, 0.2f);

        public override void Tick(EnemyCell enemy, TraitMemory m, float dt)
        {
            m.timer -= dt;
            if (m.timer > 0f || !enemy.OnScreen) return;
            m.timer = Rest(interval);
            CellWorld.Instance.Zones.Add(enemy.Position, Mathf.Max(0.6f, enemy.Radius * radius), life, hurtPercent, 0f, color);
        }
    }
}
