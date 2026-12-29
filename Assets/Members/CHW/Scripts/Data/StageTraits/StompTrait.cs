using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>발: 바깥세상의 발이 내려찍는다. 그림자가 드리운 자리에서 비키면 적만 밟힌다.</summary>
    [CreateAssetMenu(menuName = "세포게임/맵 특징/밟기", fileName = "Field_Stomp")]
    public class StompTrait : StageTrait
    {
        public Sprite foot;
        public float interval = 8f;
        [Tooltip("그림자가 보이고 내려찍기까지")] public float warning = 1.5f;
        [Tooltip("발 크기: 화면 세로 절반의 배수")] public float viewRadius = 0.42f;
        [Tooltip("내 세포가 잃는 크기 (%)")] public float hurtPercent = 24f;
        [Tooltip("적이 잃는 크기 (%)")] public float hurtEnemyPercent = 55f;
        [Tooltip("이 횟수마다 두 번 이어서 밟는다")] public int doubleEvery = 3;
        public Color color = new Color(1f, 0.6f, 0.35f);

        public override IEnumerator Run(CellWorld world)
        {
            int step = 0;
            bool left = false;
            for (float t = 0f; t < interval * 0.6f; t += world.Dt) yield return null;
            while (true)
            {
                step++;
                int hits = doubleEvery > 0 && step % doubleEvery == 0 ? 2 : 1;
                for (int h = 0; h < hits; h++)
                {
                    left = !left;
                    float radius = CameraRig.Instance.HalfHeight * viewRadius;
                    var target = world.Player.Biggest;
                    Vector2 at = world.Player.Center + (target != null ? target.Velocity * 0.5f : Vector2.zero) + Random.insideUnitCircle * radius * 0.4f;
                    float angle = Random.Range(-28f, 28f);
                    float wait = h == 0 ? warning : warning * 0.65f;
                    for (float t = 0f; t < wait; t += world.Dt)
                    {
                        float k = t / wait;
                        WorldDraw.Instance.WarnLanding(at, radius, color, k);
                        // 멀리 있는 발일수록 그림자가 크고 흐리다
                        WorldDraw.Instance.Image(foot, at, radius * Mathf.Lerp(4.2f, 2.3f, k * k), angle, left, Color.black.WithAlpha(0.15f + 0.45f * k), 700);
                        yield return null;
                    }
                    world.Blast(at, radius, hurtPercent, hurtEnemyPercent, color, null);
                    Feel.Instance.Play(FeelEvent.Stomp, at, 1f, color);
                    Feel.Instance.Shockwave(at, radius * 1.5f, color, 0.5f);
                    WorldDraw.Instance.Decal(foot, at, radius * 2.2f, angle, left, Color.black.WithAlpha(0.42f), 5f);
                }
                for (float t = 0f; t < interval * (world.Boss.Active ? 1.5f : 1f); t += world.Dt) yield return null;
            }
        }
    }
}
