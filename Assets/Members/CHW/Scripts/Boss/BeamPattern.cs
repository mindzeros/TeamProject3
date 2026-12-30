using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>보스에게서 뻗은 광선 여러 줄이 시곗바늘처럼 돈다. 줄 사이를 따라 돌면서 피한다.</summary>
    [CreateAssetMenu(menuName = "세포게임/보스 패턴/도는 광선", fileName = "Pattern_Beam")]
    public class BeamPattern : BossPattern
    {
        [Tooltip("광선 수. 사방에 고르게 퍼진다")] public int beams = 3;
        [Tooltip("광선이 켜지기 전에 길을 보여 주는 시간")] public float warnTime = 1.3f;
        public float fireTime = 4.5f;
        [Tooltip("1초에 도는 각도")] public float spin = 34f;
        [Tooltip("중간에 도는 방향을 몇 번 뒤집나")] public int turns = 1;
        [Tooltip("광선 폭. 화면이 멀어지면 같이 굵어진다")] public float width = 0.7f;
        [Tooltip("닿으면 잃는 크기 (%)")] public float hurtPercent = 7f;

        public override IEnumerator Run(BossController boss)
        {
            var body = boss.Leader;
            if (body == null) yield break;
            var world = CellWorld.Instance;
            var draw = WorldDraw.Instance;
            body.Scripted = true;
            body.ScriptedVelocity = Vector2.zero;
            // 내 세포가 두 줄 한가운데에 놓이게 시작한다
            float angle = boss.AngleToPlayer(body) + 180f / beams;
            float way = Random.value < 0.5f ? 1f : -1f, speed = 0f;
            float warn = boss.Warn(warnTime);
            for (float t = 0f; t < warn && body.Alive; t += Time.deltaTime)
            {
                for (int i = 0; i < beams; i++)
                {
                    var (a, b) = Line(body, angle + 360f * i / beams);
                    draw.WarnLine(a, b, width * world.ViewScale, boss.Ink, t / warn);
                }
                yield return null;
            }
            boss.Muzzle(body, 1.6f);
            Feel.Instance.Play(FeelEvent.Zap, body.Position, 1.4f, boss.Ink, 0.8f);
            float leg = fireTime / (turns + 1), left = leg, zap = 0f;
            for (float t = 0f; t < fireTime && body.Alive; t += Time.deltaTime)
            {
                // 뒤집기 직전에 느려지므로 방향이 바뀌는 것을 보고 따라갈 수 있다
                if ((left -= Time.deltaTime) <= 0f) { left = leg; way = -way; }
                speed = Mathf.MoveTowards(speed, spin * way, spin * 3f * Time.deltaTime);
                angle += speed * Time.deltaTime;
                float w = width * world.ViewScale * (0.85f + 0.15f * Mathf.Sin(Time.time * 40f)) * Mathf.Clamp01((fireTime - t) * 5f);
                bool spark = (zap -= Time.deltaTime) <= 0f;
                if (spark) zap = 0.08f;
                for (int i = 0; i < beams; i++)
                {
                    var (a, b) = Line(body, angle + 360f * i / beams);
                    draw.Line(a, b, w, boss.Ink.WithAlpha(0.9f));
                    draw.Line(a, b, w * 0.4f, Color.white);
                    if (spark) draw.Zap(a, Vector2.Lerp(a, b, Random.Range(0.3f, 0.7f)), w * 0.25f, boss.Ink, 0.12f);
                    world.Burn(a, b, w * 0.5f, hurtPercent, 0.55f);
                }
                yield return null;
            }
        }

        static (Vector2, Vector2) Line(BossCell body, float angle)
        {
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            return (body.Position + dir * (body.Radius * 0.7f), body.Position + dir * (body.Radius + CameraRig.Instance.HalfDiagonal * 2f));
        }
    }
}
