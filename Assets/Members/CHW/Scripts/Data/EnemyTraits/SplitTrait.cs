using UnityEngine;

namespace CellGame
{
    /// <summary>죽으면 여러 마리로 갈라진다.</summary>
    [CreateAssetMenu(menuName = "세포게임/적 특기/죽으면 갈라지기", fileName = "Trait_Split")]
    public class SplitTrait : EnemyTrait
    {
        [Tooltip("갈라져 나오는 적. 이 특기가 없는 적이어야 한다")] public EnemyData child;
        public int count = 3;
        [Tooltip("하나의 크기: 원래 크기의 %")] public float sizePercent = 35f;

        public override void OnDeath(EnemyCell enemy, Cell killer)
        {
            if (child == null || child.traits.Contains(this)) return;
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Quaternion.Euler(0f, 0f, 360f * i / count + Random.Range(-20f, 20f)) * Vector2.right;
                var baby = CellWorld.Instance.SpawnEnemy(child, enemy.Position + dir * (enemy.Radius * 0.5f), enemy.BornSize * sizePercent / 100f);
                baby.Knock = dir * 13f;
                baby.Visual.SnapRadius(baby.Radius * 0.6f);
            }
            Feel.Instance.Play(FeelEvent.Split, enemy.Position, 0.8f, enemy.Data.glow);
        }
    }
}
