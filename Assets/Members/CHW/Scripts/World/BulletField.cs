using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>탄막. 적의 탄은 내 세포를, 내 편 탄은 적을 깎고 사라진다.</summary>
    public class BulletField : MonoBehaviour
    {
        class Bullet
        {
            public Transform transform;
            public SpriteRenderer core, halo;
            public Vector2 position, velocity;
            public float radius, damage, life, turn, age;
            /// <summary>쏜 내 세포. 적의 탄이면 null.</summary>
            public PlayerCell owner;
            public bool friendly, fromBoss;
        }

        [SerializeField] GameObject prefab;
        [Tooltip("화면에 있을 수 있는 최대 탄 수")] [SerializeField] int maxBullets = 500;

        readonly List<Bullet> _bullets = new List<Bullet>();
        readonly Stack<Bullet> _pool = new Stack<Bullet>();

        CellWorld World => CellWorld.Instance;
        public int Count => _bullets.Count;

        /// <summary>내 편 탄.</summary>
        public void FireFriendly(PlayerCell owner, Vector2 position, Vector2 velocity, float radius, float damage, float life)
        {
            if (_bullets.Count >= maxBullets - 80) return;
            Fire(position, velocity, radius, damage, life, World.Player.CellColor);
            var b = _bullets[_bullets.Count - 1];
            b.owner = owner;
            b.friendly = true;
        }

        /// <summary>적의 탄. 피해는 처음 크기의 내 세포가 맞았을 때를 기준으로 적고, 내가 커지면 같이 커진다.</summary>
        /// <param name="turn">초당 휘는 각도</param>
        public bool Fire(Vector2 position, Vector2 velocity, float radius, float damage, float life, Color color, float turn = 0f, bool fromBoss = false)
        {
            if (_bullets.Count >= maxBullets) return false;
            Bullet b;
            if (_pool.Count > 0) b = _pool.Pop();
            else
            {
                var go = Instantiate(prefab, transform);
                b = new Bullet
                {
                    transform = go.transform,
                    core = go.transform.GetChild(0).GetComponent<SpriteRenderer>(),
                    halo = go.GetComponent<SpriteRenderer>(),
                };
            }
            // 화면이 멀어진 만큼 탄도 커지고 빨라져야 처음과 똑같이 보인다
            float view = World.ViewScale;
            b.position = position;
            b.velocity = velocity * view;
            b.radius = radius * view;
            b.damage = damage;
            b.life = life;
            b.turn = turn;
            b.age = 0f;
            b.owner = null;
            b.friendly = false;
            b.fromBoss = fromBoss;
            b.halo.color = color;
            b.transform.gameObject.SetActive(true);
            b.transform.position = position;
            b.transform.localScale = Vector3.zero;
            _bullets.Add(b);
            return true;
        }

        public void Clear()
        {
            foreach (var b in _bullets) Return(b);
            _bullets.Clear();
        }

        /// <summary>원 안에 들어온 적의 탄을 지우고, 지운 수를 돌려준다.</summary>
        public int Erase(Vector2 center, float radius, Color color)
        {
            int erased = 0;
            for (int i = _bullets.Count - 1; i >= 0; i--)
            {
                var b = _bullets[i];
                float reach = radius + b.radius;
                if (b.friendly || (b.position - center).sqrMagnitude > reach * reach) continue;
                Feel.Instance.Splash(b.position, color, 3, 5f, 0.16f);
                Return(b);
                _bullets.RemoveAt(i);
                erased++;
            }
            return erased;
        }

        /// <summary>보스가 죽으면 남은 탄을 전부 먹이로 바꾼다.</summary>
        public void TurnIntoPellets()
        {
            foreach (var b in _bullets) if (!b.friendly) World.Pellets.Burst(b.position, 1, 2f);
            Clear();
        }

        void Return(Bullet b)
        {
            b.transform.gameObject.SetActive(false);
            _pool.Push(b);
        }

        public void Tick(float dt)
        {
            var cells = World.Player.Cells;
            // 무한맵에서는 화면에서 한참 벗어난 탄만 치운다
            Vector2 center = World.FieldCenter;
            float limit = World.Endless ? CameraRig.Instance.HalfDiagonal * 2f : World.ArenaRadius + 1f;
            float scale = World.HostileScale;

            for (int i = _bullets.Count - 1; i >= 0; i--)
            {
                if (i >= _bullets.Count) continue;
                var b = _bullets[i];
                // 시간이 멈추면 적의 탄은 허공에 굳고, 닿아도 다치지 않는다
                if (World.Frozen && !b.friendly) continue;
                b.age += dt;
                b.life -= dt;
                if (b.turn != 0f) b.velocity = Quaternion.Euler(0f, 0f, b.turn * dt) * b.velocity;
                b.position += b.velocity * dt;

                float appear = Mathf.Min(1f, b.age * 9f);
                float vanish = Mathf.Clamp01(b.life * 5f);
                float s = b.radius * 2f * appear * vanish;
                b.transform.position = b.position;
                b.transform.localScale = new Vector3(s, s, 1f);
                b.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.velocity.y, b.velocity.x) * Mathf.Rad2Deg);

                bool gone = b.life <= 0f || (b.position - center).sqrMagnitude > limit * limit || World.Obstacles.Blocks(b.position);
                if (b.friendly) { if (!gone) gone = HitEnemy(b); }
                else for (int c = cells.Count - 1; c >= 0 && !gone; c--)
                {
                    if (c >= cells.Count) continue;
                    var cell = cells[c];
                    float reach = cell.Radius + b.radius * 0.7f;
                    if ((cell.Position - b.position).sqrMagnitude > reach * reach) continue;
                    float cap = b.fromBoss ? World.Config.bossBulletMaxPercent : World.Config.bulletMaxPercent;
                    float hurt = Mathf.Min(b.damage * scale, cell.Size * cap / 100f) * (1f - Mathf.Clamp(cell.Stats.Get(StatType.BulletResist), 0f, 90f) / 100f);
                    float lost = cell.TakeDamage(hurt, null);
                    cell.Raise(AbilityTrigger.BulletHit, null, b.position, lost);
                    cell.Knock += b.velocity.normalized * 2.4f;
                    Feel.Instance.PlayerHit(cell, b.position, b.velocity.normalized, lost);
                    gone = true;
                }
                // 맞은 순간 보스가 죽으면 탄 목록이 통째로 비워지기도 한다
                if (!gone || i >= _bullets.Count || _bullets[i] != b) continue;
                Return(b);
                _bullets.RemoveAt(i);
            }
        }

        bool HitEnemy(Bullet b)
        {
            for (int i = 0; i < World.Enemies.Count; i++) if (Hits(b, World.Enemies[i])) return true;
            for (int i = 0; i < World.Boss.Bodies.Count; i++) if (!World.Boss.Bodies[i].Ghost && Hits(b, World.Boss.Bodies[i])) return true;
            return false;
        }

        bool Hits(Bullet b, EnemyCell enemy)
        {
            float reach = enemy.Radius + b.radius * 0.8f;
            if (!enemy.Alive || enemy.Held || (enemy.Position - b.position).sqrMagnitude > reach * reach) return false;
            World.Hit(b.owner, enemy, b.damage, b.velocity.normalized * 2.5f, World.Player.CellColor);
            Feel.Instance.Splash(b.position, World.Player.CellColor, 4, 5f, 0.18f);
            return true;
        }
    }
}
