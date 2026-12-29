using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>응시. 가느다란 시선이 나를 따라다니다가 굳으면, 그 길로 굵은 광선이 쏟아진다.</summary>
    [CreateAssetMenu(menuName = "세포게임/보스 패턴/응시 광선", fileName = "Pattern_Gaze")]
    public class GazePattern : BossPattern
    {
        public int times = 3;
        [Tooltip("시선이 따라다니는 시간")] public float trackTime = 1f;
        [Tooltip("시선이 따라오는 빠르기 (1초에 도는 각도)")] public float trackSpeed = 110f;
        [Tooltip("굳은 뒤 쏘기까지. 이때 비킨다")] public float lockTime = 0.45f;
        public float fireTime = 0.45f;
        [Tooltip("광선 폭. 화면이 멀어지면 같이 굵어진다")] public float width = 2.2f;
        [Tooltip("닿으면 잃는 크기 (%)")] public float hurtPercent = 11f;
        [Tooltip("한 번에 쏘는 줄 수. 2 이상이면 부채꼴로 벌어진다")] public int lines = 1;
        public float spread = 40f;
        public float restBetween = 0.35f;

        public override IEnumerator Run(BossController boss)
        {
            var world = CellWorld.Instance;
            var draw = WorldDraw.Instance;
            for (int n = 0; n < times; n++)
            {
                var body = boss.Leader;
                if (body == null) yield break;
                body.Scripted = true;
                body.ScriptedVelocity = Vector2.zero;
                float angle = boss.AngleToPlayer(body), track = boss.Quick(trackTime), w = width * world.ViewScale;
                for (float t = 0f; t < track && body.Alive; t += Time.deltaTime)
                {
                    angle = Mathf.MoveTowardsAngle(angle, boss.AngleToPlayer(body), trackSpeed * Time.deltaTime);
                    for (int i = 0; i < lines; i++)
                    {
                        var (a, b) = Ray(body, angle + Fan(i));
                        draw.Line(a, b, 0.08f * world.ViewScale, boss.Ink.WithAlpha(0.75f), true);
                    }
                    yield return null;
                }
                Feel.Instance.Play(FeelEvent.Warning, body.Position, 1f, boss.Ink);
                body.Visual.Punch(-0.6f);
                for (float t = 0f; t < lockTime && body.Alive; t += Time.deltaTime)
                {
                    for (int i = 0; i < lines; i++)
                    {
                        var (a, b) = Ray(body, angle + Fan(i));
                        draw.WarnLine(a, b, w, boss.Ink, t / lockTime);
                    }
                    yield return null;
                }
                boss.Muzzle(body, 1.8f);
                Feel.Instance.Play(FeelEvent.Zap, body.Position, 1.6f, boss.Ink, 0.7f);
                for (float t = 0f; t < fireTime && body.Alive; t += Time.deltaTime)
                {
                    float thin = Mathf.Clamp01((fireTime - t) / fireTime * 2f);
                    for (int i = 0; i < lines; i++)
                    {
                        var (a, b) = Ray(body, angle + Fan(i));
                        draw.Line(a, b, w * thin, boss.Ink);
                        draw.Line(a, b, w * 0.55f * thin, Color.white);
                        world.Burn(a, b, w * 0.45f, hurtPercent, fireTime + 0.1f);
                    }
                    yield return null;
                }
                yield return new Pause(boss.Quick(restBetween));
            }
        }

        float Fan(int i) => lines > 1 ? Mathf.Lerp(-spread, spread, i / (lines - 1f)) : 0f;

        static (Vector2, Vector2) Ray(BossCell body, float angle)
        {
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            return (body.Position + dir * (body.Radius * 0.6f), body.Position + dir * (body.Radius + CameraRig.Instance.HalfDiagonal * 2f));
        }
    }
}
