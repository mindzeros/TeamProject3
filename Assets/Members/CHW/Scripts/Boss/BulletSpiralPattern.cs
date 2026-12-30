using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>돌면서 계속 쏘는 나선 탄막.</summary>
    [CreateAssetMenu(menuName = "세포게임/보스 패턴/나선 탄막", fileName = "Pattern_Spiral")]
    public class BulletSpiralPattern : BossPattern
    {
        [Tooltip("쏘기 전에 힘을 모으는 시간")] public float windup = 0.7f;
        [Tooltip("나선 갈래 수")] public int arms = 4;
        public float duration = 4f;
        public float fireInterval = 0.12f;
        [Tooltip("초당 도는 각도")] public float spin = 95f;
        [Tooltip("절반쯤에서 반대로 돈다")] public bool reverseHalfway = true;
        public float speed = 5f;
        public float bulletRadius = 0.22f;
        [Tooltip("맞으면 줄어드는 크기")] public float damage = 7f;
        public float life = 5f;

        public override IEnumerator Run(BossController boss)
        {
            yield return boss.Charge(boss.Users(this), windup);
            float angle = Random.value * 360f;
            int arms = boss.More(this.arms);
            float time = 0f;
            while (time < duration)
            {
                foreach (var body in boss.Users(this))
                    for (int a = 0; a < arms; a++) boss.Fire(body, angle + 360f * a / arms, speed, bulletRadius, damage, life);
                if (boss.Leader != null) boss.Muzzle(boss.Leader, 0.3f);
                float dir = reverseHalfway && time > duration * 0.5f ? -1f : 1f;
                angle += spin * fireInterval * dir;
                time += fireInterval;
                yield return new Pause(fireInterval);
            }
        }
    }
}
