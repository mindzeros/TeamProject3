using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>길과 탄을 막는 기둥들. 대쉬나 거대 적, 보스에게 부딪히면 부서진다.</summary>
    public class ObstacleField
    {
        public class Pillar { public Vector2 position; public float radius, angle, hit, age; public bool flip; }

        public readonly List<Pillar> Items = new List<Pillar>();
        PillarTrait _data;
        float _respawn;

        CellWorld World => CellWorld.Instance;

        public void Clear()
        {
            Items.Clear();
            _data = null;
        }

        public void Setup(PillarTrait data)
        {
            Items.Clear();
            _data = data;
            float reach = World.Config.fieldRadius;
            for (int i = 0; i < data.count; i++) Add(Random.insideUnitCircle.normalized * Mathf.Lerp(6f, reach, Mathf.Sqrt((i + 0.5f) / data.count)));
        }

        void Add(Vector2 at)
        {
            float scale = Mathf.Max(1f, CameraRig.Instance.HalfHeight / 8f);
            Items.Add(new Pillar { position = at, radius = Random.Range(_data.radius.x, _data.radius.y) * scale, angle = Random.Range(-25f, 25f), flip = Random.value < 0.5f });
        }

        public void Tick(float dt)
        {
            if (_data == null) return;
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                var p = Items[i];
                p.age += dt;
                p.hit = Mathf.MoveTowards(p.hit, 0f, dt * 5f);
                World.Wrap(ref p.position);
                float grow = Mathf.Min(1f, p.age * 4f), wobble = 1f + Mathf.Sin(p.hit * 20f) * p.hit * 0.12f;
                WorldDraw.Instance.Image(_data.sprite, p.position + new Vector2(0.12f, -0.16f) * p.radius, p.radius * 2.3f * grow, p.angle, p.flip, Color.black.WithAlpha(0.4f), 20);
                WorldDraw.Instance.Image(_data.sprite, p.position, p.radius * 2.3f * grow * wobble, p.angle, p.flip, Color.Lerp(Color.white, _data.color, 1f - p.hit), 70);
                if (Smashed(p)) Break(i);
            }
            if (Items.Count >= _data.count || (_respawn += dt) < 5f) return;
            _respawn = 0f;
            Add(World.FieldCenter + Random.insideUnitCircle.normalized * (World.FieldRadius * 0.95f));
        }

        bool Smashed(Pillar p)
        {
            foreach (var cell in World.Player.Cells)
                if (cell.Dashing && Near(p, cell, 0.25f)) return true;
            foreach (var e in World.Enemies) if (e.Alive && e.Giant && Near(p, e, 0.1f)) return true;
            foreach (var b in World.Boss.Bodies) if (b.Alive && !b.Ghost && Near(p, b, 0.1f)) return true;
            return false;
        }

        static bool Near(Pillar p, Cell cell, float extra)
        {
            float reach = p.radius + cell.Radius + extra;
            return (p.position - cell.Position).sqrMagnitude < reach * reach;
        }

        void Break(int index)
        {
            var p = Items[index];
            Items.RemoveAt(index);
            World.Pellets.Burst(p.position, _data.pellets, 8f);
            for (int i = 0; i < _data.debris; i++) World.Debris.Drop(p.position, Random.Range(20f, 40f) * Mathf.Max(1f, p.radius), null);
            Feel.Instance.Play(FeelEvent.Explode, p.position, 0.8f, _data.color);
        }

        /// <summary>기둥에 파묻힌 위치를 밖으로 밀어낸다.</summary>
        public Vector2 PushOut(Vector2 at, float radius)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                var p = Items[i];
                Vector2 d = at - p.position;
                float reach = p.radius + radius;
                if (d.sqrMagnitude >= reach * reach) continue;
                at = p.position + (d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.up) * reach;
            }
            return at;
        }

        /// <summary>탄이 기둥에 박혔는지.</summary>
        public bool Blocks(Vector2 at)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                var p = Items[i];
                if ((at - p.position).sqrMagnitude > p.radius * p.radius) continue;
                p.hit = 1f;
                return true;
            }
            return false;
        }
    }
}
