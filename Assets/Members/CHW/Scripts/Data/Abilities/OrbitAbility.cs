using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>덩어리들이 내 세포 둘레를 돌며 닿는 적을 때린다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/위성", fileName = "Ability_Orbit")]
    public class OrbitAbility : CellAbility
    {
        public int count = 3;
        [Tooltip("내 세포 가장자리에서 떨어진 거리")] public float distance = 1.6f;
        [Tooltip("덩어리 반지름: 내 반지름의 배수")] public float ballRadius = 0.45f;
        [Tooltip("1초에 도는 각도")] public float spin = 170f;
        [Tooltip("같은 적을 다시 때리기까지의 시간")] public float hitInterval = 0.4f;
        public float damage = 4f;
        [Tooltip("내 세포 크기의 %")] public float ownPercent = 9f;
        public float push = 6f;
        public CellLook look;

        [System.NonSerialized] Dictionary<long, float> _next;

        public override void Tick(PlayerCell cell, float dt)
        {
            _next ??= new Dictionary<long, float>();
            if (_next.Count > 400) _next.Clear();
            var world = CellWorld.Instance;
            float r = Mathf.Max(0.3f, cell.Radius * ballRadius), far = cell.Radius + distance + r;
            for (int i = 0; i < count; i++)
            {
                float angle = (Time.time * spin + 360f * i / count + distance * 40f) * Mathf.Deg2Rad;
                Vector2 p = cell.Position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * far;
                WorldDraw.Instance.Ball(((long)GetHashCode() << 32) ^ ((long)cell.Id << 8) ^ i, p, r, look);
                world.ForEnemiesNear(p, r, enemy =>
                {
                    long key = ((long)cell.Id << 32) | (uint)enemy.Id;
                    if (_next.TryGetValue(key, out float t) && Time.time < t) return;
                    _next[key] = Time.time + hitInterval;
                    world.Hit(cell, enemy, damage + cell.Size * ownPercent / 100f, (enemy.Position - cell.Position).normalized * push, Palette.Amber);
                    Feel.Instance.Play(FeelEvent.Clash, p, 0.7f, Palette.Amber);
                });
            }
        }
    }
}
