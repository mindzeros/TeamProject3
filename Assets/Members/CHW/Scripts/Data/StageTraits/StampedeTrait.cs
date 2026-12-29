using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>고간: 길 하나가 표시되고, 그 길로 떼가 전속력으로 지나간다.</summary>
    [CreateAssetMenu(menuName = "세포게임/맵 특징/질주 떼", fileName = "Field_Stampede")]
    public class StampedeTrait : StageTrait
    {
        [Tooltip("지나가는 적. '한 방향으로 화면을 가로지른다'가 켜져 있어야 한다")] public EnemyData runner;
        public float interval = 9f;
        public float warning = 1.4f;
        public int count = 16;
        [Tooltip("길의 폭: 화면 세로 절반의 배수")] public float viewWidth = 0.55f;
        public Color color = new Color(1f, 0.95f, 0.75f);

        public override IEnumerator Run(CellWorld world)
        {
            for (float t = 0f; t < interval * 0.5f; t += world.Dt) yield return null;
            while (true)
            {
                Vector2 dir = Random.insideUnitCircle.normalized, side = new Vector2(-dir.y, dir.x);
                float view = CameraRig.Instance.HalfHeight, width = view * viewWidth;
                Vector2 middle = world.Player.Center;
                float far = CameraRig.Instance.HalfDiagonal * 1.25f;
                Feel.Instance.Play(FeelEvent.Warning, middle, 0.8f, color);
                for (float t = 0f; t < warning; t += world.Dt)
                {
                    WorldDraw.Instance.WarnRush(middle - dir * far, middle + dir * far, width * 0.5f, color, t / warning);
                    yield return null;
                }
                for (int i = 0; i < count; i++)
                {
                    Vector2 from = middle - dir * (far + 1f) + side * (width * Random.Range(-0.45f, 0.45f));
                    var enemy = world.SpawnEnemy(runner, from, world.Spawner.RollSize(runner));
                    enemy.Head(dir);
                    for (float t = 0f; t < 0.09f; t += world.Dt) yield return null;
                }
                for (float t = 0f; t < interval * (world.Boss.Active ? 1.6f : 1f); t += world.Dt) yield return null;
            }
        }
    }
}
