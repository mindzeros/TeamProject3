using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>덩어리들을 뿌리고, 날아가는 덩어리가 적에 맞았는지 확인한다.</summary>
    public class DebrisField : MonoBehaviour
    {
        [SerializeField] Debris prefab;
        [SerializeField] CellLook[] looks;
        [SerializeField] Vector2 sizeRange = new Vector2(18f, 45f);
        [Tooltip("깨진 덩어리가 다시 생기기까지 걸리는 시간")] [SerializeField] float respawnTime = 4f;
        [Tooltip("덩어리가 튕겨서 닿을 수 있는 거리")] [SerializeField] float bounceRange = 10f;

        public readonly List<Debris> Items = new List<Debris>();
        readonly Stack<Debris> _pool = new Stack<Debris>();
        int _target;
        float _respawn;

        CellWorld World => CellWorld.Instance;

        public void Setup(StageData stage)
        {
            foreach (var d in Items) { d.gameObject.SetActive(false); _pool.Push(d); }
            Items.Clear();
            _target = stage.debrisCount;
            float radius = World.Endless ? World.Config.fieldRadius : World.ArenaRadius * 0.92f;
            for (int i = 0; i < _target; i++) AddRandom(Random.insideUnitCircle.normalized * Mathf.Lerp(5f, radius, Mathf.Sqrt(Random.value)));
        }

        void AddRandom(Vector2 p) => Create(p, Random.Range(sizeRange.x, sizeRange.y) * Mathf.Max(1f, Mathf.Sqrt(World.Player.TotalSize / 90f)), null);

        Debris Create(Vector2 p, float size, CellLook look)
        {
            var d = _pool.Count > 0 ? _pool.Pop() : Instantiate(prefab, transform);
            d.gameObject.SetActive(true);
            d.Spawn(p, size, World.Config.RadiusOf(size), look != null ? look : looks[Random.Range(0, looks.Length)]);
            Items.Add(d);
            return d;
        }

        /// <summary>덩어리를 하나 떨어뜨린다. look을 비우면 아무 모양이나 고른다.</summary>
        public void Drop(Vector2 p, float size, CellLook look)
        {
            if (Items.Count < 70) Create(p, size, look).Velocity = Random.insideUnitCircle * 5f;
        }

        /// <summary>새 덩어리를 만들어 바로 날린다.</summary>
        public void Throw(PlayerCell owner, Vector2 from, Vector2 velocity, float size, float damage, int pierce)
        {
            if (Items.Count < 110) Create(from, size, null).Launch(velocity, damage, owner, pierce, 0.8f, true);
        }

        public void Tick(float dt)
        {
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                var d = Items[i];
                bool wasFlying = d.Flying;
                d.Tick(dt);
                if (d.Held) continue;
                var at = d.Position;
                if (!d.Flying && World.Wrap(ref at)) d.Position = at;
                if (d.Flying) { if (HitSomething(d)) Break(i); }
                else if (wasFlying && (d.Temporary || d.Worn)) Break(i);
                else PushedByCells(d, dt);
            }

            if (Items.Count >= _target) return;
            _respawn += dt;
            if (_respawn < respawnTime) return;
            _respawn = 0f;
            AddRandom(World.FieldCenter + Random.insideUnitCircle.normalized * (World.FieldRadius * (World.Endless ? 0.95f : 0.9f * Mathf.Sqrt(Random.value))));
        }

        /// <summary>깨질 만큼 맞았는지. 꿰뚫기, 튕기기, 되돌아오기가 남아 있으면 계속 날아간다.</summary>
        bool HitSomething(Debris d)
        {
            Vector2 dir = d.Velocity.normalized;
            if (!d.Returning && World.Obstacles.Blocks(d.Position)) return true;
            for (int i = 0; i < World.Enemies.Count; i++)
                if (World.Enemies[i].Alive && !World.Enemies[i].Held && TryHit(d, World.Enemies[i], dir)) return true;
            for (int i = 0; i < World.Boss.Bodies.Count; i++)
                if (World.Boss.Bodies[i].Alive && !World.Boss.Bodies[i].Ghost && TryHit(d, World.Boss.Bodies[i], dir)) return true;
            return false;
        }

        bool TryHit(Debris d, EnemyCell enemy, Vector2 dir)
        {
            if (!Overlaps(d, enemy) || !d.Hit.Add(enemy.Id)) return false;
            World.HitByThrow(enemy, d.Damage, dir, d.Position, d.Owner, d.Velocity.magnitude);
            if (d.Returning || d.Pierce-- > 0) return false;
            if (d.Bounce > 0 && BounceFrom(d)) return false;
            if (!d.CanReturn) return true;
            d.TurnBack(enemy.Id);
            return false;
        }

        /// <summary>아직 안 맞은 가까운 적에게 튕긴다. 갈 곳이 없으면 false.</summary>
        bool BounceFrom(Debris d)
        {
            EnemyCell next = null;
            float best = bounceRange;
            World.ForEachEnemy(e =>
            {
                float gap = (e.Position - d.Position).magnitude - e.Radius;
                if (gap >= best || d.Hit.Contains(e.Id)) return;
                best = gap;
                next = e;
            });
            if (next == null) return false;
            d.Bounce--;
            d.Redirect((next.Position - d.Position).normalized);
            Feel.Instance.Splash(d.Position, Palette.Amber, 6, 7f, 0.2f);
            return true;
        }

        static bool Overlaps(Debris d, Cell c)
        {
            float reach = d.Radius + c.Radius;
            return (d.Position - c.Position).sqrMagnitude < reach * reach;
        }

        void PushedByCells(Debris d, float dt)
        {
            var cell = World.Player.Nearest(d.Position, out _);
            if (cell == null || !Overlaps(d, cell)) return;
            Vector2 dir = (d.Position - cell.Position).normalized;
            if (cell.Dashing)
            {
                // 대쉬로 치면 당구공처럼 날아가 무기가 된다. 누구나 할 수 있다
                Vector2 forward = (cell.Velocity.normalized + dir * 0.6f).normalized;
                float damage = d.Size * World.Config.debrisSizeDamage + cell.Size * World.Config.throwOwnPercent / 100f;
                d.Launch(forward * World.Config.debrisThrowSpeed, damage, cell, 0, 0.8f);
                Feel.Instance.Play(FeelEvent.Clash, d.Position, 1.2f, Palette.Paper);
                return;
            }
            d.Velocity += dir * (22f * dt);
            d.Position += dir * (3f * dt);
        }

        /// <summary>center 쪽으로 덩어리를 끌어당긴다. 가까워지면 빙글빙글 돈다.</summary>
        public void Pull(Vector2 center, float range, float stop, float amount)
        {
            foreach (var d in Items)
            {
                if (d.Held || d.Flying) continue;
                Vector2 to = center - d.Position;
                float distance = to.magnitude;
                if (distance > range || distance < stop + d.Radius + 0.3f) continue;
                to /= distance;
                d.Velocity += (to + new Vector2(-to.y, to.x) * 0.7f) * amount;
            }
        }

        /// <summary>붙잡고 있던 것이 부서졌을 때.</summary>
        public void Shatter(Debris d)
        {
            int i = Items.IndexOf(d);
            if (i < 0) return;
            Feel.Instance.Play(FeelEvent.Pop, d.Position, 0.8f, Palette.PaperShade);
            Break(i);
        }

        void Break(int index)
        {
            var d = Items[index];
            Feel.Instance.Splash(d.Position, Palette.PaperShade, 5, 5f, 0.2f);
            d.StopFlying();
            d.gameObject.SetActive(false);
            _pool.Push(d);
            Items.RemoveAt(index);
        }
    }
}
