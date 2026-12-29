using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>나뉜 내 세포끼리 잇는 줄. 줄에 닿은 적은 느려진다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/세포 잇는 줄", fileName = "Ability_Link")]
    public class LinkAbility : CellAbility
    {
        [Tooltip("줄이 이어지는 최대 거리")] public float maxLength = 9f;
        [Tooltip("세포 하나에서 나가는 줄의 최대 수")] public int maxLinks = 3;
        [Tooltip("줄에 닿은 적이 느려지는 정도 (%)")] [Range(0f, 100f)] public float slowPercent = 50f;
        [Tooltip("느려진 상태가 이어지는 시간")] public float slowSeconds = 2f;
        [Tooltip("줄에 닿은 적이 1초에 잃는 크기: 내 세포 크기의 %")] public float ownPercent;
        public float width = 0.14f;

        const float Step = 0.2f;
        static readonly List<PlayerCell> Near = new List<PlayerCell>();

        public override void Tick(PlayerCell cell, float dt)
        {
            var world = CellWorld.Instance;
            Near.Clear();
            foreach (var other in world.Player.Cells)
                if (other != cell && other.Alive && (other.Position - cell.Position).sqrMagnitude < maxLength * maxLength) Near.Add(other);
            Near.Sort((a, b) => (a.Position - cell.Position).sqrMagnitude.CompareTo((b.Position - cell.Position).sqrMagnitude));

            bool bite = ownPercent > 0f && cell.TryUse(this, Step);
            Color color = world.Player.CellColor;
            for (int i = 0; i < Near.Count && i < maxLinks; i++)
            {
                var other = Near[i];
                // 가운데가 출렁이는 줄
                Vector2 a = cell.Position, b = other.Position, dir = (b - a).normalized, side = new Vector2(-dir.y, dir.x);
                Vector2 mid = (a + b) * 0.5f + side * (Mathf.Sin(Time.time * 9f + cell.Id + i) * 0.22f);
                WorldDraw.Instance.Line(a, mid, width, color);
                WorldDraw.Instance.Line(mid, b, width, color);
                world.ForEnemiesOnLine(a, b, width, enemy =>
                {
                    enemy.Slow(slowPercent, slowSeconds);
                    if (bite) world.Hit(cell, enemy, cell.Size * ownPercent / 100f * Step, Vector2.zero, color, false);
                });
            }
        }
    }
}
