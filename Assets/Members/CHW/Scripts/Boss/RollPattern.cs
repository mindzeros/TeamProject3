using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>굴러 지나가기. 길을 보여 준 뒤 나를 지나 반대편까지 굴러간다. 구르는 몸 한가운데에 치이면 크게 다친다.</summary>
    [CreateAssetMenu(menuName = "세포게임/보스 패턴/굴러 지나가기", fileName = "Pattern_Roll")]
    public class RollPattern : BossPattern
    {
        [Tooltip("연달아 몇 번 구르나")] public int times = 1;
        [Tooltip("길을 보여 주는 시간. 이때 옆으로 비킨다")] public float warnTime = 1.2f;
        [Tooltip("다 구르는 데 걸리는 시간")] public float rollTime = 0.9f;
        [Tooltip("나를 지나서 더 굴러가는 거리: 보스 반지름의 배수")] public float beyond = 1.4f;
        [Tooltip("다치는 길의 폭: 보스 너비의 배수")] [Range(0.2f, 1.2f)] public float hitShare = 0.72f;
        [Tooltip("치이면 잃는 크기 (%)")] public float hurtPercent = 15f;
        [Tooltip("구르고 난 뒤 멍해 있는 시간. 뜯을 기회다")] public float dazed = 0.9f;

        [Header("지나간 자리에 남기는 탄 (간격 0이면 없음)")]
        public float trailInterval;
        public float trailSpeed = 1.6f;
        public float bulletRadius = 0.24f;
        [Tooltip("맞으면 줄어드는 크기")] public float damage = 6f;
        public float life = 2.2f;

        public override IEnumerator Run(BossController boss)
        {
            var world = CellWorld.Instance;
            for (int n = 0; n < times; n++)
            {
                var users = boss.Users(this);
                if (users.Count == 0) yield break;
                var dirs = new Vector2[users.Count];
                var far = new float[users.Count];
                for (int i = 0; i < users.Count; i++)
                {
                    var body = users[i];
                    Vector2 to = boss.PlayerPosition - body.Position;
                    // 여럿이 구를 때는 조금씩 어긋나게 굴러서 빠져나갈 틈이 생긴다
                    if (users.Count > 1) to += Random.insideUnitCircle * (to.magnitude * 0.35f);
                    dirs[i] = to.sqrMagnitude > 0.01f ? to.normalized : Vector2.right;
                    far[i] = to.magnitude + body.Radius * beyond + 3f * world.ViewScale;
                    body.Scripted = true;
                    body.ScriptedVelocity = Vector2.zero;
                    body.Visual.Pull(-dirs[i], 0.4f);
                }
                Feel.Instance.Play(FeelEvent.Warning, users[0].Position, 1f, boss.Ink);
                float warn = boss.Warn(warnTime);
                for (float t = 0f; t < warn; t += Time.deltaTime)
                {
                    for (int i = 0; i < users.Count; i++)
                    {
                        if (!users[i].Alive) continue;
                        Vector2 a = users[i].Position;
                        WorldDraw.Instance.WarnLine(a, a + dirs[i] * far[i], users[i].Radius * 2f * hitShare, boss.Ink, t / warn);
                    }
                    yield return null;
                }

                for (int i = 0; i < users.Count; i++)
                {
                    if (!users[i].Alive) continue;
                    users[i].Rolling = true;
                    users[i].ScriptedVelocity = users[i].Velocity = dirs[i] * (far[i] / rollTime);
                    users[i].Strike(rollTime);
                    Feel.Instance.Play(FeelEvent.BossDash, users[i].Position, 1.2f, boss.Ink);
                }
                float drop = 0f;
                for (float t = 0f; t < rollTime; t += Time.deltaTime)
                {
                    drop -= Time.deltaTime;
                    bool trail = trailInterval > 0f && drop <= 0f;
                    if (trail) drop = trailInterval;
                    for (int i = 0; i < users.Count; i++)
                    {
                        if (!users[i].Alive) continue;
                        world.RunOver(users[i], dirs[i], hitShare, hurtPercent, rollTime + 0.2f);
                        if (!trail) continue;
                        float side = Mathf.Atan2(dirs[i].y, dirs[i].x) * Mathf.Rad2Deg;
                        boss.Fire(users[i], side + 90f, trailSpeed, bulletRadius, damage, life);
                        boss.Fire(users[i], side - 90f, trailSpeed, bulletRadius, damage, life);
                    }
                    yield return null;
                }
                foreach (var body in users) { body.ScriptedVelocity = Vector2.zero; body.Rolling = false; }
                yield return new Pause(n < times - 1 ? boss.Quick(0.35f) : dazed);
            }
        }
    }
}
