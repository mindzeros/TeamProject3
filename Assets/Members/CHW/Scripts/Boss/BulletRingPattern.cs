using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>사방으로 퍼지는 원형 탄막을 여러 번 쏜다.</summary>
    [CreateAssetMenu(menuName = "세포게임/보스 패턴/원형 탄막", fileName = "Pattern_Ring")]
    public class BulletRingPattern : BossPattern
    {
        [Tooltip("쏘기 전에 힘을 모으는 시간")] public float windup = 0.6f;
        [Tooltip("원 하나의 탄 수")] public int count = 18;
        [Tooltip("몇 번 쏘나")] public int rings = 3;
        public float interval = 0.55f;
        [Tooltip("다음 원이 돌아가는 각도. 탄 사이 틈으로 피하게 만든다")] public float angleStep = 10f;
        [Tooltip("비워 둘 방향 수. 0이면 빈틈 없는 원")] public int gaps;
        [Tooltip("빈틈 하나의 각도")] public float gapAngle = 40f;
        public float speed = 5.5f;
        [Tooltip("초당 휘는 각도")] public float turn;
        public float bulletRadius = 0.24f;
        [Tooltip("맞으면 줄어드는 크기")] public float damage = 9f;
        public float life = 5f;

        public override IEnumerator Run(BossController boss)
        {
            yield return boss.Charge(boss.Users(this), windup);
            float offset = Random.value * 360f;
            int count = boss.More(this.count);
            for (int r = 0; r < rings; r++)
            {
                float gapStart = Random.value * 360f;
                foreach (var body in boss.Users(this))
                {
                    if (!body.Alive) continue;
                    boss.Muzzle(body);
                    for (int i = 0; i < count; i++)
                    {
                        float angle = offset + 360f * i / count;
                        if (!InGap(angle, gapStart)) boss.Fire(body, angle, speed, bulletRadius, damage, life, turn);
                    }
                }
                offset += angleStep;
                yield return new Pause(interval);
            }
        }

        bool InGap(float angle, float start)
        {
            for (int g = 0; g < gaps; g++)
                if (Mathf.Abs(Mathf.DeltaAngle(angle, start + 360f * g / gaps)) < gapAngle * 0.5f) return true;
            return false;
        }
    }
}
