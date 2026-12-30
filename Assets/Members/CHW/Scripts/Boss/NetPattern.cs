using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>내 둘레에 신경 마디를 심고 서로 잇는다. 이어진 줄로 번개가 흐르기 전에 줄 사이로 빠져나간다.</summary>
    [CreateAssetMenu(menuName = "세포게임/보스 패턴/신경 그물", fileName = "Pattern_Net")]
    public class NetPattern : BossPattern
    {
        [Tooltip("연달아 몇 번 치나")] public int waves = 3;
        [Tooltip("마디 수")] public int nodes = 7;
        [Tooltip("마디가 놓이는 거리. 화면이 멀어지면 같이 멀어진다")] public Vector2 distance = new Vector2(4f, 9f);
        public float warnTime = 1.15f;
        [Tooltip("줄 폭")] public float width = 0.8f;
        [Tooltip("닿으면 잃는 크기 (%)")] public float hurtPercent = 9f;
        public float restBetween = 0.25f;

        public override IEnumerator Run(BossController boss)
        {
            var world = CellWorld.Instance;
            var draw = WorldDraw.Instance;
            var points = new List<Vector2>();
            for (int n = 0; n < waves; n++)
            {
                var body = boss.Leader;
                if (body == null) yield break;
                points.Clear();
                float view = world.ViewScale, turn = Random.value * 360f, w = width * view;
                Vector2 center = boss.PlayerPosition;
                for (int i = 0; i < nodes; i++)
                {
                    float a = (turn + 360f * i / nodes + Random.Range(-14f, 14f)) * Mathf.Deg2Rad;
                    points.Add(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (Random.Range(distance.x, distance.y) * view));
                }
                boss.Muzzle(body, 0.8f);
                float warn = boss.Warn(warnTime);
                for (float t = 0f; t < warn && body.Alive; t += Time.deltaTime)
                {
                    float k = t / warn;
                    for (int i = 0; i < nodes; i++)
                    {
                        draw.Disc(points[i], (0.22f + 0.2f * k) * view, boss.Ink);
                        draw.WarnLine(points[i], Next(points, i), w, boss.Ink, k);
                    }
                    yield return null;
                }
                if (!body.Alive) yield break;
                for (int i = 0; i < nodes; i++)
                {
                    Vector2 a = points[i], b = Next(points, i);
                    world.StrikeLine(a, b, w * 0.5f, hurtPercent, 0f);
                    draw.Zap(a, b, w * 0.5f, boss.Ink, 0.3f);
                    draw.Zap(a, b, w * 0.2f, Color.white, 0.22f);
                    Feel.Instance.Shockwave(a, 0.9f * view, boss.Ink, 0.25f);
                }
                Feel.Instance.Play(FeelEvent.Zap, center, 1.2f, boss.Ink);
                yield return new Pause(boss.Quick(restBetween));
            }
        }

        /// <summary>두 칸 건너 있는 마디와 이어서 별 모양이 된다.</summary>
        static Vector2 Next(List<Vector2> points, int i) => points[(i + 2) % points.Count];
    }
}
