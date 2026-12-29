using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>내 세포를 노리고 부채꼴로 쏜다.</summary>
    [CreateAssetMenu(menuName = "세포게임/보스 패턴/조준 탄막", fileName = "Pattern_Aimed")]
    public class BulletAimedPattern : BossPattern
    {
        [Tooltip("몇 번 쏘나")] public int shots = 5;
        public float interval = 0.32f;
        [Tooltip("한 번에 나가는 탄 수")] public int perShot = 5;
        [Tooltip("부채꼴 전체 각도")] public float spread = 46f;
        [Tooltip("쏘기 전에 멈칫하는 시간")] public float windup = 0.45f;
        public float speed = 8f;
        public float bulletRadius = 0.26f;
        [Tooltip("맞으면 줄어드는 크기")] public float damage = 10f;
        public float life = 3.5f;

        public override IEnumerator Run(BossController boss)
        {
            var users = boss.Users(this);
            foreach (var body in users)
            {
                body.Scripted = true;
                body.ScriptedVelocity = Vector2.zero;
                body.Visual.Punch(-0.5f);
            }
            // 한 줄로 쏘는 탄은 늘려 봐야 겹치기만 하므로 그대로 둔다
            int fan = perShot > 1 ? boss.More(perShot) : perShot;
            float warn = boss.Warn(windup);
            for (float t = 0f; t < warn; t += Time.deltaTime)
            {
                foreach (var body in users)
                {
                    if (!body.Alive) continue;
                    float aim = boss.AngleToPlayer(body);
                    float scale = CellWorld.Instance.ViewScale;
                    for (int i = 0; i < fan; i++)
                    {
                        Vector2 dir = Quaternion.Euler(0f, 0f, ShotAngle(aim, i, fan)) * Vector2.right;
                        Vector2 from = body.Position + dir * (body.Radius * 0.85f);
                        WorldDraw.Instance.WarnLine(from, from + dir * (Mathf.Min(14f, speed * life) * scale),
                            bulletRadius * 1.4f * scale, boss.Ink, t / warn);
                    }
                }
                yield return null;
            }
            for (int s = 0; s < shots; s++)
            {
                foreach (var body in boss.Users(this))
                {
                    boss.Muzzle(body, 0.7f);
                    float aim = boss.AngleToPlayer(body);
                    for (int i = 0; i < fan; i++)
                        boss.Fire(body, ShotAngle(aim, i, fan), speed, bulletRadius, damage, life);
                }
                yield return new Pause(interval);
            }
        }

        float ShotAngle(float aim, int index, int count) =>
            count > 1 ? aim + spread * (index / (count - 1f) - 0.5f) : aim;
    }
}
