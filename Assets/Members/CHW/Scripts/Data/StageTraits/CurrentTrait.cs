using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>장: 물결이 모두를 한쪽으로 떠민다. 방향이 주기적으로 바뀐다.</summary>
    [CreateAssetMenu(menuName = "세포게임/맵 특징/물결", fileName = "Field_Current")]
    public class CurrentTrait : StageTrait
    {
        [Tooltip("떠미는 속도")] public float speed = 2.3f;
        [Tooltip("방향이 바뀌기까지")] public float turnEvery = 7f;
        [Tooltip("출렁이는 주기")] public float wave = 2.4f;
        public int streaks = 22;
        public Color color = new Color(1f, 0.85f, 0.7f, 0.35f);

        public override IEnumerator Run(CellWorld world)
        {
            float angle = Random.value * 360f, goal = angle, turn = turnEvery, clock = 0f;
            while (true)
            {
                float dt = world.Dt;
                clock += dt;
                turn -= dt;
                if (turn <= 0f)
                {
                    turn = turnEvery;
                    goal = angle + Random.Range(80f, 180f) * (Random.value < 0.5f ? -1f : 1f);
                    Feel.Instance.Play(FeelEvent.Lunge, world.Player.Center, 0.5f, color);
                }
                angle = Mathf.LerpAngle(angle, goal, 1f - Mathf.Exp(-1.6f * dt));
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.right, side = new Vector2(-dir.y, dir.x);
                float push = 0.55f + 0.45f * Mathf.Sin(clock / wave * Mathf.PI * 2f);
                world.Flow = dir * (speed * push);

                // 물결 줄기. 화면 안을 흘러가다 반대편에서 다시 나온다
                float view = CameraRig.Instance.HalfDiagonal;
                Vector2 center = CameraRig.Instance.Position;
                for (int i = 0; i < streaks; i++)
                {
                    float lane = Mathf.Repeat(i * 0.618f, 1f) * 2f - 1f;
                    float along = Mathf.Repeat(i * 0.377f + clock * (0.16f + 0.1f * Mathf.Repeat(i * 0.73f, 1f)), 1f) * 2f - 1f;
                    float fade = 1f - Mathf.Abs(along);
                    Vector2 p = center + side * (lane * view) + dir * (along * view);
                    WorldDraw.Instance.Line(p, p + dir * (view * 0.16f * (0.4f + push)), 0.07f, color.WithAlpha(color.a * fade * (0.3f + 0.7f * push)), true);
                }
                yield return null;
            }
        }
    }
}
