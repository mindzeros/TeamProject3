using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>들숨과 날숨처럼 내 세포를 끌어당겼다가 밀어낸다.</summary>
    [CreateAssetMenu(menuName = "세포게임/보스 패턴/끌어당기기와 밀어내기", fileName = "Pattern_PullPush")]
    public class PullPushPattern : BossPattern
    {
        [Tooltip("몇 번 반복하나")] public int times = 2;
        public float pullTime = 1.6f;
        [Tooltip("끌어당기는 세기")] public float pullForce = 26f;
        [Tooltip("다 끌어당긴 뒤 밀어내기까지. 이때 물러난다")] public float windup = 0.5f;
        [Tooltip("밀어낼 때 한 번에 주는 힘")] public float pushForce = 15f;
        [Tooltip("영향을 주는 거리")] public float range = 14f;

        [Header("밀어낼 때 나오는 탄 (0이면 없음)")]
        public int burstCount = 20;
        public float burstSpeed = 7f;
        public float bulletRadius = 0.24f;
        [Tooltip("맞으면 줄어드는 크기")] public float damage = 8f;
        public float life = 3f;

        public override IEnumerator Run(BossController boss)
        {
            for (int n = 0; n < times; n++)
            {
                var users = boss.Users(this);
                if (users.Count == 0) yield break;
                foreach (var body in users) { body.Scripted = true; body.ScriptedVelocity = Vector2.zero; body.Strike(pullTime); }

                float ring = 0f;
                for (float t = 0f; t < pullTime; t += Time.deltaTime)
                {
                    ring -= Time.deltaTime;
                    foreach (var body in users)
                    {
                        if (!body.Alive) continue;
                        if (ring <= 0f) { Feel.Instance.ShockwaveInward(body.Position, body.Radius + range * 0.5f, boss.Data.glow, 0.5f); body.Visual.Punch(-0.25f); }
                        foreach (var cell in CellWorld.Instance.Player.Cells)
                        {
                            Vector2 to = body.Position - cell.Position;
                            float near = 1f - Mathf.Clamp01((to.magnitude - body.Radius) / (range * CellWorld.Instance.ViewScale));
                            cell.Knock += to.normalized * (pullForce * near * Time.deltaTime);
                        }
                    }
                    if (ring <= 0f) ring = 0.4f;
                    yield return null;
                }

                yield return boss.Charge(users, windup);
                foreach (var body in users)
                {
                    if (!body.Alive) continue;
                    boss.Muzzle(body, 1.6f);
                    Feel.Instance.Shockwave(body.Position, body.Radius + range * 0.6f, boss.Data.glow, 0.45f);
                    foreach (var cell in CellWorld.Instance.Player.Cells)
                    {
                        Vector2 away = cell.Position - body.Position;
                        if (away.magnitude - body.Radius < range * CellWorld.Instance.ViewScale) cell.Knock += away.normalized * pushForce;
                    }
                    float offset = Random.value * 360f;
                    int count = boss.More(burstCount);
                    for (int i = 0; i < count; i++) boss.Fire(body, offset + 360f * i / count, burstSpeed, bulletRadius, damage, life);
                }
                yield return new Pause(0.7f);
            }
        }
    }
}
