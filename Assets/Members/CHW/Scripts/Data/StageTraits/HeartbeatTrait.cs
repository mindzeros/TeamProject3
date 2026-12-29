using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>심장: 쿵 하고 뛸 때마다 모두 밀려나고, 적은 그 순간 빨라진다.</summary>
    [CreateAssetMenu(menuName = "세포게임/맵 특징/박동", fileName = "Field_Heartbeat")]
    public class HeartbeatTrait : StageTrait
    {
        public float interval = 2.6f;
        [Tooltip("밀려나는 힘")] public float push = 8f;
        [Tooltip("이 횟수마다 한 번은 두 배로 세게 뛴다")] public int strongEvery = 4;
        [Tooltip("박동 뒤에 적이 빨라지는 정도 (%)")] public float enemySpeed = 90f;
        public float enemySpeedSeconds = 0.6f;
        public Color color = new Color(1f, 0.3f, 0.3f);

        public override IEnumerator Run(CellWorld world)
        {
            float around = Random.value * 360f;
            for (int beat = 1; ; beat++)
            {
                bool strong = strongEvery > 0 && beat % strongEvery == 0;
                for (float t = 0f; t < interval; t += world.Dt)
                {
                    // 센 박동은 미리 보여 준다
                    if (strong && t > interval - 0.8f) WorldDraw.Instance.Ring(Heart(), Mathf.Lerp(3.5f, 0.6f, (t - interval + 0.8f) / 0.8f), color.WithAlpha(0.8f));
                    yield return null;
                }
                around += 47f;
                Vector2 heart = Heart();
                float force = push * (strong ? 2f : 1f), reach = CameraRig.Instance.HalfDiagonal * 1.6f;
                Feel.Instance.Shockwave(heart, reach, color, strong ? 0.8f : 0.55f);
                Feel.Instance.Play(FeelEvent.Heartbeat, heart, strong ? 1.2f : 0.6f, color);
                foreach (var cell in world.Player.Cells) cell.Knock += (cell.Position - heart).normalized * force;
                world.ForEachEnemy(enemy =>
                {
                    if (!(enemy is BossCell)) enemy.Knock += (enemy.Position - heart).normalized * (force * 0.7f);
                    enemy.Rush(enemySpeed, enemySpeedSeconds);
                });
            }

            Vector2 Heart() => CameraRig.Instance.Position + (Vector2)(Quaternion.Euler(0f, 0f, around) * Vector2.right) * (CameraRig.Instance.HalfHeight * 0.7f);
        }
    }
}
