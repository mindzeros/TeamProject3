using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>몸을 둘로 나눠 숫자를 불린다. 내 쪽으로 튀어나온다.</summary>
    [CreateAssetMenu(menuName = "세포게임/보스 패턴/군체 분열", fileName = "Pattern_Swarm")]
    public class SwarmSplitPattern : BossPattern
    {
        [Tooltip("몸이 이 수가 되면 더 나뉘지 않는다")] public int maxBodies = 24;
        [Tooltip("이 크기보다 작은 몸은 나뉘지 않는다")] public float minSize = 24f;
        [Tooltip("한 번에 나뉘는 최대 수")] public int splitsPerUse = 6;
        public float windup = 0.5f;
        public float launchForce = 13f;

        public override IEnumerator Run(BossController boss)
        {
            var users = boss.Users(this);
            foreach (var body in users) if (body.Size >= minSize * 2f) body.Visual.Punch(0.6f);
            yield return new WaitForSeconds(windup);

            int done = 0;
            foreach (var body in users)
            {
                if (done >= splitsPerUse || boss.Bodies.Count >= maxBodies) break;
                if (!body.Alive || body.Size < minSize * 2f) continue;
                float half = body.Size * 0.5f;
                body.SetSize(half);
                float angle = (boss.AngleToPlayer(body) + Random.Range(-50f, 50f)) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var child = boss.AddBody(body.Position + dir * body.Radius, half);
                child.Knock = dir * launchForce;
                child.Strike(0.5f);
                body.Knock -= dir * (launchForce * 0.4f);
                child.Visual.Pull(-dir, 0.4f);
                Feel.Instance.Play(FeelEvent.Split, body.Position, 1f, boss.Data.glow);
                done++;
                yield return new WaitForSeconds(0.08f);
            }
        }
    }
}
