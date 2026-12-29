using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>사라졌다가 내 세포 근처에 다시 나타난다. 나타날 자리는 바닥에 미리 표시된다.</summary>
    [CreateAssetMenu(menuName = "세포게임/보스 패턴/순간이동", fileName = "Pattern_Teleport")]
    public class TeleportPattern : BossPattern
    {
        [Tooltip("연속으로 몇 번 이동하나")] public int times = 3;
        [Tooltip("사라지는 데 걸리는 시간")] public float vanishTime = 0.28f;
        [Tooltip("나타날 자리를 보여 주는 시간. 짧을수록 어렵다")] public float warnTime = 0.75f;
        [Tooltip("내 세포에서 얼마나 떨어져 나타나나")] public float distance = 3.5f;
        public float restBetween = 0.5f;

        [Header("나타날 때 터지는 탄막 (0이면 없음)")]
        public int burstCount = 14;
        [Tooltip("나타난 뒤 터질 때까지")] public float burstDelay = 0.4f;
        public float burstSpeed = 6f;
        public float bulletRadius = 0.24f;
        [Tooltip("맞으면 줄어드는 크기")] public float damage = 9f;
        public float life = 3f;

        public override IEnumerator Run(BossController boss)
        {
            for (int n = 0; n < times; n++)
            {
                var users = boss.Users(this);
                if (users.Count == 0) yield break;

                foreach (var body in users)
                {
                    body.Scripted = true;
                    body.ScriptedVelocity = Vector2.zero;
                    body.Ghost = true;
                    Feel.Instance.Play(FeelEvent.TeleportOut, body.Position, 1f, boss.Data.glow);
                }
                for (float t = 0f; t < vanishTime; t += Time.deltaTime)
                {
                    foreach (var body in users) body.Visual.SetAlpha(1f - t / vanishTime);
                    yield return null;
                }

                foreach (var body in users)
                {
                    body.Visual.SetAlpha(0f);
                    Vector2 offset = Random.insideUnitCircle.normalized * (distance * CellWorld.Instance.ViewScale + body.Radius);
                    body.Position = CellWorld.Instance.ClampToArena(boss.PlayerPosition + offset, body.Radius);
                }
                float warn = boss.Warn(warnTime);
                for (float t = 0f; t < warn; t += Time.deltaTime)
                {
                    foreach (var body in users)
                        if (body.Alive) WorldDraw.Instance.WarnLanding(body.Position, body.Radius, boss.Ink, t / warn);
                    yield return null;
                }

                foreach (var body in users)
                {
                    if (!body.Alive) continue;
                    body.Ghost = false;
                    body.Visual.SetAlpha(1f);
                    body.Visual.SnapRadius(body.Radius * 0.3f);
                    body.Visual.SetRadius(body.Radius);
                    Feel.Instance.Play(FeelEvent.TeleportIn, body.Position, 1f, boss.Data.glow);
                }
                if (burstCount > 0) yield return boss.Charge(users, burstDelay);
                foreach (var body in users)
                {
                    if (!body.Alive) continue;
                    float offset = Random.value * 360f;
                    int count = boss.More(burstCount);
                    for (int i = 0; i < count; i++) boss.Fire(body, offset + 360f * i / count, burstSpeed, bulletRadius, damage, life);
                }
                yield return new Pause(boss.Quick(restBetween));
            }
        }
    }
}
