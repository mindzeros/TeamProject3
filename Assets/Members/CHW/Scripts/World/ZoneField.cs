using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>바닥에 남는 독 웅덩이들. 올라오는 동안은 아프지 않다.</summary>
    public class ZoneField
    {
        class Zone { public Vector2 at; public float radius, life, age, hurt, hurtEnemy, angle; public Color color; }

        const float Rise = 0.9f, Step = 0.5f;
        readonly List<Zone> _zones = new List<Zone>();
        float _tick;

        public void Clear() => _zones.Clear();

        /// <param name="hurtPercent">내 세포가 1초에 잃는 크기 (%)</param>
        /// <param name="hurtEnemyPercent">적이 1초에 잃는 크기 (%)</param>
        public void Add(Vector2 at, float radius, float life, float hurtPercent, float hurtEnemyPercent, Color color)
        {
            if (_zones.Count >= 60) _zones.RemoveAt(0);
            _zones.Add(new Zone { at = at, radius = radius, life = life, hurt = hurtPercent, hurtEnemy = hurtEnemyPercent, angle = Random.value * 360f, color = color });
        }

        public void Tick(CellWorld world, float dt)
        {
            _tick -= dt;
            bool bite = _tick <= 0f;
            if (bite) _tick += Step;
            for (int i = _zones.Count - 1; i >= 0; i--)
            {
                var z = _zones[i];
                z.age += dt;
                if (z.age >= z.life) { _zones.RemoveAt(i); continue; }
                float up = Mathf.Clamp01(z.age / Rise), down = Mathf.Clamp01((z.life - z.age) / 0.8f);
                float r = z.radius * Mathf.Min(up, down) * (1f + 0.04f * Mathf.Sin(Time.time * 3f + z.angle));
                bool ready = up >= 1f;
                WorldDraw.Instance.Puddle(z.at, r, z.angle, z.color.WithAlpha(ready ? 0.62f : 0.32f));
                if (!bite || !ready) continue;

                var cells = world.Player.Cells;
                for (int c = cells.Count - 1; c >= 0; c--)
                {
                    if (c >= cells.Count || z.hurt <= 0f) continue;
                    var cell = cells[c];
                    if ((cell.Position - z.at).sqrMagnitude > r * r) continue;
                    float lost = cell.TakeDamage(cell.Size * z.hurt / 100f * Step, null);
                    if (lost > 0f) Feel.Instance.ZoneTick(cell, lost, z.color);
                }
                if (z.hurtEnemy <= 0f) continue;
                world.ForEachEnemy(enemy =>
                {
                    if ((enemy.Position - z.at).sqrMagnitude > r * r) return;
                    float lost = enemy.TakeDamage(enemy.Size * z.hurtEnemy / 100f * Step * enemy.HazardScale, null);
                    if (lost > 0f && enemy.Alive) enemy.Visual.Punch(-0.12f);
                });
            }
        }
    }
}
