using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>간: 독 웅덩이가 곳곳에 올라온다. 적을 끌고 들어가면 적이 녹는다.</summary>
    [CreateAssetMenu(menuName = "세포게임/맵 특징/독 웅덩이", fileName = "Field_Puddle")]
    public class PuddleTrait : StageTrait
    {
        public float interval = 1.7f;
        public Vector2 radius = new Vector2(1.5f, 3.4f);
        public float life = 10f;
        [Tooltip("밟고 있으면 1초에 잃는 크기 (%)")] public float hurtPercent = 6f;
        [Tooltip("적이 1초에 잃는 크기 (%)")] public float hurtEnemyPercent = 14f;
        public Color color = new Color(0.72f, 0.85f, 0.15f);

        // 잠깐씩 여러 번 닳으므로 한 방 상한에 걸리지 않는다
        protected override float HurtAt(StageLevel level, float percent) => percent * (1f + level.damage / 100f);

        public override IEnumerator Run(CellWorld world)
        {
            while (true)
            {
                // 화면이 멀어진 만큼 웅덩이도 커져야 후반에도 의미가 있다
                float scale = CameraRig.Instance.HalfHeight / 7.5f;
                Vector2 at = CameraRig.Instance.Position + Random.insideUnitCircle * (CameraRig.Instance.HalfDiagonal * 1.05f);
                world.Zones.Add(at, Random.Range(radius.x, radius.y) * scale, life, hurtPercent, hurtEnemyPercent, color);
                for (float t = 0f; t < interval; t += world.Dt) yield return null;
            }
        }
    }
}
