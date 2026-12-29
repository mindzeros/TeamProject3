using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>방향을 보여 준 뒤 빠르게 돌진한다. 지나간 자리에 탄을 흘릴 수 있다.</summary>
    [CreateAssetMenu(menuName = "세포게임/보스 패턴/돌진", fileName = "Pattern_Dash")]
    public class DashPattern : BossPattern
    {
        public int times = 3;
        [Tooltip("돌진 방향을 보여 주는 시간")] public float warnTime = 0.65f;
        public float dashSpeed = 19f;
        public float dashTime = 0.55f;
        public float restBetween = 0.4f;

        [Header("지나간 자리에 남기는 탄 (간격 0이면 없음)")]
        public float trailInterval = 0.07f;
        public float trailSpeed = 1.6f;
        public float bulletRadius = 0.24f;
        [Tooltip("맞으면 줄어드는 크기")] public float damage = 8f;
        public float life = 2.4f;

        public override IEnumerator Run(BossController boss)
        {
            // 화면이 멀어진 만큼 멀리, 빠르게 돌진해야 처음과 똑같이 느껴진다
            float dashSpeed = this.dashSpeed * CellWorld.Instance.ViewScale;
            for (int n = 0; n < times; n++)
            {
                var users = boss.Users(this);
                if (users.Count == 0) yield break;
                var dirs = new Vector2[users.Count];

                for (int i = 0; i < users.Count; i++)
                {
                    float angle = boss.AngleToPlayer(users[i]);
                    dirs[i] = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                    users[i].Scripted = true;
                    users[i].ScriptedVelocity = -dirs[i] * 1.2f;
                    users[i].Visual.Pull(-dirs[i], 0.35f);
                }
                float warn = boss.Warn(warnTime);
                for (float t = 0f; t < warn; t += Time.deltaTime)
                {
                    for (int i = 0; i < users.Count; i++)
                    {
                        var body = users[i];
                        if (!body.Alive) continue;
                        Vector2 end = body.Position + dirs[i] * (dashSpeed * dashTime);
                        WorldDraw.Instance.WarnRush(body.Position, end, body.Radius, boss.Ink, t / warn);
                    }
                    yield return null;
                }

                for (int i = 0; i < users.Count; i++)
                {
                    if (!users[i].Alive) continue;
                    users[i].ScriptedVelocity = dirs[i] * dashSpeed;
                    users[i].Velocity = dirs[i] * dashSpeed;
                    Feel.Instance.Play(FeelEvent.BossDash, users[i].Position, 1f, boss.Data.glow);
                }

                float drop = 0f;
                for (float t = 0f; t < dashTime; t += Time.deltaTime)
                {
                    drop -= Time.deltaTime;
                    if (trailInterval > 0f && drop <= 0f)
                    {
                        drop = trailInterval;
                        for (int i = 0; i < users.Count; i++)
                        {
                            float side = Mathf.Atan2(dirs[i].y, dirs[i].x) * Mathf.Rad2Deg;
                            boss.Fire(users[i], side + 90f, trailSpeed, bulletRadius, damage, life);
                            boss.Fire(users[i], side - 90f, trailSpeed, bulletRadius, damage, life);
                        }
                    }
                    yield return null;
                }
                foreach (var body in users) body.ScriptedVelocity = Vector2.zero;
                yield return new Pause(boss.Quick(restBetween));
            }
        }
    }
}
