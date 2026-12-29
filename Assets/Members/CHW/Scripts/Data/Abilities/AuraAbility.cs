using UnityEngine;

namespace CellGame
{
    /// <summary>내 세포 주변에 계속 영향을 준다. 느리게 하기, 갉아먹기, 끌어당기기를 섞어 쓴다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/주변 영향", fileName = "Ability_Aura")]
    public class AuraAbility : CellAbility
    {
        [Tooltip("내 세포 가장자리에서부터의 거리")] public float range = 3f;
        [Tooltip("범위 안의 적이 느려지는 정도 (%)")] [Range(0f, 100f)] public float slowPercent;
        [Tooltip("범위 안의 적이 1초에 잃는 크기: 그 적 크기의 %")] public float drainPercent;
        [Tooltip("갉아먹은 양 중 내 크기가 되는 비율 (%)")] public float healPercent;
        [Tooltip("적을 끌어당기는 세기")] public float pullEnemies;
        [Tooltip("먹이와 뽑기권을 끌어당기는 세기")] public float pullPellets;
        [Tooltip("덩어리를 끌어당기는 세기")] public float pullDebris;
        [Tooltip("범위를 보여 주는 점선 색. 투명하면 안 보인다")] public Color color = new Color(1f, 0.31f, 0.63f, 0.5f);

        const float Step = 0.25f;

        public override void Tick(PlayerCell cell, float dt)
        {
            var world = CellWorld.Instance;
            float reach = cell.Radius + range;
            bool bite = drainPercent > 0f && cell.TryUse(this, Step);

            world.ForEnemiesNear(cell.Position, reach, enemy =>
            {
                if (slowPercent > 0f) enemy.SlowBy(this, slowPercent, 0.2f);
                if (pullEnemies > 0f && !(enemy is BossCell) && !enemy.Giant)
                    enemy.Knock += (cell.Position - enemy.Position).normalized * (pullEnemies * dt * 5f);
                if (!bite) return;
                float lost = world.Hit(cell, enemy, enemy.Size * drainPercent / 100f * Step * enemy.HazardScale, Vector2.zero, color, false);
                if (healPercent > 0f) cell.Grow(lost * healPercent / 100f);
            });
            if (pullPellets > 0f) world.Pellets.Pull(cell.Position, reach, pullPellets * dt);
            if (pullDebris > 0f) world.Debris.Pull(cell.Position, reach, cell.Radius, pullDebris * dt);

            if (color.a <= 0f) return;
            float breath = 1f + Mathf.Sin(Time.time * 3f + cell.Id) * 0.03f;
            float spin = Time.time * (GetHashCode() % 2 == 0 ? 0.35f : -0.35f);
            WorldDraw.Instance.Dashes(cell.Position, reach * breath, color.WithAlpha(1f), spin);
            // 끌어당기는 힘이 있으면 안쪽으로 빨려 드는 고리를 하나 더 그린다
            if (pullEnemies + pullPellets <= 0f) return;
            float t = 1f - Mathf.Repeat(Time.time * 0.8f + cell.Id * 0.3f, 1f);
            WorldDraw.Instance.Dashes(cell.Position, Mathf.Lerp(cell.Radius, reach, t), color.WithAlpha(color.a * t), -spin * 3f);
        }
    }
}
