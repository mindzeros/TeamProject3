using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 덮치기. 뛰어올라 사라진 뒤 그림자가 나를 따라오다가 멈추고, 그 자리에 내리꽂힌다.
    /// 다치는 곳은 그림자 안쪽의 원뿐이고, 내리꽂힌 뒤에는 잠깐 멍해서 살점을 뜯을 틈이 생긴다.
    /// </summary>
    [CreateAssetMenu(menuName = "세포게임/보스 패턴/덮치기", fileName = "Pattern_Pounce")]
    public class PouncePattern : BossPattern
    {
        [Tooltip("연달아 몇 번 덮치나")] public int times = 1;
        [Tooltip("웅크렸다가 뛰어오르기까지")] public float crouchTime = 0.45f;
        [Tooltip("그림자가 나를 따라다니는 시간")] public float trackTime = 0.9f;
        [Tooltip("그림자가 따라오는 빠르기: 내 이동 속도의 배수. 1보다 작으면 뛰어서 벗어날 수 있다")] public float trackSpeed = 0.75f;
        [Tooltip("그림자가 멈춘 뒤 떨어지기까지. 이때 비킨다")] public float lockTime = 0.7f;
        [Tooltip("다치는 원의 넓이: 보스 반지름의 배수")] [Range(0.2f, 1.2f)] public float hitShare = 0.62f;
        [Tooltip("깔리면 잃는 크기 (%)")] public float hurtPercent = 16f;
        [Tooltip("내리꽂힌 뒤 멍해 있는 시간. 뜯을 기회다")] public float dazed = 1.1f;

        [Header("떨어질 때 튀는 탄 (0이면 없음)")]
        public int burstCount;
        public float burstSpeed = 5f;
        public float bulletRadius = 0.24f;
        [Tooltip("맞으면 줄어드는 크기")] public float damage = 6f;
        public float life = 2.6f;

        public override IEnumerator Run(BossController boss)
        {
            var world = CellWorld.Instance;
            for (int n = 0; n < times; n++)
            {
                var users = boss.Users(this);
                if (users.Count == 0) yield break;
                foreach (var body in users)
                {
                    body.Scripted = true;
                    body.ScriptedVelocity = Vector2.zero;
                    body.Visual.Punch(-0.8f);
                }
                yield return new Pause(boss.Quick(crouchTime));

                // 뛰어올라 화면 위로 사라진다
                foreach (var body in users)
                {
                    if (!body.Alive) continue;
                    body.Ghost = true;
                    body.Visual.Punch(1.2f);
                    Feel.Instance.Play(FeelEvent.Lunge, body.Position, 1.4f, boss.Ink);
                }
                const float rise = 0.22f;
                for (float t = 0f; t < rise; t += Time.deltaTime)
                {
                    foreach (var body in users) body.Visual.SetAlpha(1f - t / rise);
                    yield return null;
                }

                var at = new Vector2[users.Count];
                var shadow = new SpriteRenderer[users.Count];
                for (int i = 0; i < users.Count; i++)
                {
                    users[i].Visual.SetAlpha(0f);
                    at[i] = users.Count == 1 ? Vector2.Lerp(users[i].Position, boss.PlayerPosition, 0.7f) : users[i].Position;
                    shadow[i] = boss.ShowCircle(at[i], users[i].Radius);
                }
                float track = boss.Quick(trackTime), wait = boss.Warn(lockTime), all = track + wait;
                for (float t = 0f; t < all; t += Time.deltaTime)
                {
                    float speed = world.Player.Biggest != null ? world.Player.Biggest.MoveSpeed * trackSpeed : 4f;
                    for (int i = 0; i < users.Count; i++)
                    {
                        if (t < track) at[i] = Vector2.MoveTowards(at[i], boss.PlayerPosition, speed * (users.Count == 1 ? 1f : 0.8f) * Time.deltaTime);
                        at[i] = world.ClampToArena(at[i], users[i].Radius);
                        shadow[i].transform.position = at[i];
                        WorldDraw.Instance.WarnCircle(at[i], users[i].Radius * hitShare, boss.Ink, t / all);
                    }
                    yield return null;
                }
                boss.HideTelegraphs();

                for (int i = 0; i < users.Count; i++)
                {
                    var body = users[i];
                    if (!body.Alive) continue;
                    body.Position = world.ClampToArena(at[i], body.Radius);
                    body.Velocity = body.Knock = Vector2.zero;
                    body.Ghost = false;
                    body.Visual.SetAlpha(1f);
                    body.Visual.SnapRadius(body.Radius * 1.2f);
                    body.Visual.SetRadius(body.Radius);
                    body.Visual.Punch(-0.9f);
                    world.Crush(body, body.Radius * hitShare, hurtPercent);
                    Feel.Instance.Shockwave(body.Position, body.Radius * 1.5f, boss.Ink, 0.45f);
                    Feel.Instance.Play(FeelEvent.Stomp, body.Position, users.Count == 1 ? 1.3f : 0.7f, boss.Ink);
                    int count = burstCount > 0 ? boss.More(burstCount) : 0;
                    float offset = Random.value * 360f;
                    for (int b = 0; b < count; b++) boss.Fire(body, offset + 360f * b / count, burstSpeed, bulletRadius, damage, life);
                }
                yield return new Pause(n < times - 1 ? 0.25f : dazed);
            }
        }
    }
}
