using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>뇌: 신경을 타고 번개가 친다. 줄이 보이면 비킨다.</summary>
    [CreateAssetMenu(menuName = "세포게임/맵 특징/신경 번개", fileName = "Field_Nerve")]
    public class NerveTrait : StageTrait
    {
        public float interval = 5f;
        public float warning = 1.2f;
        [Tooltip("한 번에 치는 줄 수")] public Vector2Int lines = new Vector2Int(2, 4);
        public float width = 0.9f;
        [Tooltip("내 세포가 잃는 크기 (%)")] public float hurtPercent = 18f;
        [Tooltip("적이 잃는 크기 (%)")] public float hurtEnemyPercent = 40f;
        public Color color = new Color(0.65f, 0.8f, 1f);

        public override IEnumerator Run(CellWorld world)
        {
            var strikes = new List<(Vector2 a, Vector2 b)>();
            while (true)
            {
                for (float t = 0f; t < interval * (world.Boss.Active ? 1.4f : 1f); t += world.Dt) yield return null;
                strikes.Clear();
                float far = CameraRig.Instance.HalfDiagonal * 1.2f, wide = width * CameraRig.Instance.HalfHeight / 7.5f;
                int n = Random.Range(lines.x, lines.y + 1);
                float angle = Random.value * 180f;
                for (int i = 0; i < n; i++)
                {
                    Vector2 dir = Quaternion.Euler(0f, 0f, angle + i * 180f / n + Random.Range(-15f, 15f)) * Vector2.right;
                    Vector2 through = world.Player.Center + Random.insideUnitCircle * (CameraRig.Instance.HalfHeight * (i == 0 ? 0.15f : 0.8f));
                    strikes.Add((through - dir * far, through + dir * far));
                }
                for (float t = 0f; t < warning; t += world.Dt)
                {
                    foreach (var s in strikes) WorldDraw.Instance.WarnLine(s.a, s.b, wide, color, t / warning);
                    yield return null;
                }
                foreach (var s in strikes)
                {
                    world.StrikeLine(s.a, s.b, wide * 0.5f, hurtPercent, hurtEnemyPercent);
                    WorldDraw.Instance.Zap(s.a, s.b, wide * 0.45f, color, 0.28f);
                    WorldDraw.Instance.Zap(s.a, s.b, wide * 0.2f, Color.white, 0.2f);
                }
                Feel.Instance.Play(FeelEvent.Zap, world.Player.Center, 1.2f, color);
            }
        }
    }
}
