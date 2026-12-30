using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 바닥에 깔린 미세 세포(경험치)와 뽑기권.
    /// 먹으면 크기와 경험치가 오르고, 줄어든 만큼 맵 어딘가에 다시 생긴다.
    /// </summary>
    public class PelletField : MonoBehaviour
    {
        class Pellet
        {
            public Transform transform;
            public SpriteRenderer renderer;
            public Vector2 position, velocity;
            public float phase, scale, age;
            public bool ticket;
            /// <summary>보스에게서 떨어진 살점이면, 먹었을 때 되찾는 크기.</summary>
            public float flesh;
        }

        [SerializeField] SpriteRenderer pelletPrefab;
        [SerializeField] SpriteRenderer ticketPrefab;
        [Tooltip("1초에 다시 생기는 수")] [SerializeField] float respawnPerSecond = 22f;
        [Tooltip("먹이 색이 기준 색에서 얼마나 흩어지나")] [SerializeField] float hueSpread = 0.07f;

        readonly List<Pellet> _pellets = new List<Pellet>();
        readonly Stack<Pellet> _pool = new Stack<Pellet>();
        readonly Stack<Pellet> _ticketPool = new Stack<Pellet>();
        int _target;
        float _respawn, _vacuum;
        Color _color = Color.white;

        CellWorld World => CellWorld.Instance;

        public void Setup(StageData stage)
        {
            foreach (var p in _pellets) Return(p);
            _pellets.Clear();
            _vacuum = 0f;
            _target = stage.pelletCount;
            _color = stage.pelletColor;
            // 맵에 들어올 때는 카메라가 아직 옮겨 오기 전이라 시작 자리를 기준으로 깐다
            float radius = World.Endless ? World.Config.fieldRadius : World.ArenaRadius * 0.97f;
            for (int i = 0; i < _target; i++) AddPellet(Random.insideUnitCircle * radius, Vector2.zero);
            for (int i = 0; i < stage.ticketsOnMap; i++)
            {
                Vector2 p = Random.insideUnitCircle.normalized * (World.Config.fieldRadius * Random.Range(0.45f, 0.85f));
                AddTicket(p, Vector2.zero);
            }
        }

        Vector2 RandomPoint(float fraction) => World.FieldCenter + Random.insideUnitCircle * (World.FieldRadius * fraction);

        void AddPellet(Vector2 position, Vector2 velocity)
        {
            Pellet p;
            if (_pool.Count > 0) p = _pool.Pop();
            else
            {
                var r = Instantiate(pelletPrefab, transform);
                p = new Pellet { transform = r.transform, renderer = r };
            }
            Color.RGBToHSV(_color, out float h, out float s, out float v);
            p.renderer.color = Color.HSVToRGB(Mathf.Repeat(h + Random.Range(-hueSpread, hueSpread), 1f), s * Random.Range(0.7f, 1f), v);
            p.scale = Random.Range(0.3f, 0.5f);
            p.flesh = 0f;
            Place(p, position, velocity);
        }

        void AddTicket(Vector2 position, Vector2 velocity)
        {
            Pellet p;
            if (_ticketPool.Count > 0) p = _ticketPool.Pop();
            else
            {
                var r = Instantiate(ticketPrefab, transform);
                p = new Pellet { transform = r.transform, renderer = r, ticket = true };
            }
            p.scale = 0.9f;
            Place(p, position, velocity);
        }

        void Place(Pellet p, Vector2 position, Vector2 velocity)
        {
            p.position = position;
            p.velocity = velocity;
            p.phase = Random.value * 10f;
            p.age = 0f;
            p.transform.gameObject.SetActive(true);
            p.transform.position = position;
            p.transform.localScale = Vector3.zero;
            _pellets.Add(p);
        }

        void Return(Pellet p)
        {
            p.transform.gameObject.SetActive(false);
            (p.ticket ? _ticketPool : _pool).Push(p);
        }

        /// <summary>적이 죽거나 맞았을 때 사방으로 튀는 먹이.</summary>
        public void Burst(Vector2 center, int count, float force)
        {
            for (int i = 0; i < count; i++)
                AddPellet(center + Random.insideUnitCircle * 0.2f, Random.insideUnitCircle.normalized * Random.Range(force * 0.4f, force));
        }

        /// <summary>보스에게서 뜯겨 나온 살점. 나를 향해 튀고, 보통 먹이보다 크고 값지다.</summary>
        public void BurstFlesh(Vector2 from, Vector2 dir, int count, float value, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 way = Quaternion.Euler(0f, 0f, Random.Range(-75f, 75f)) * dir;
                AddPellet(from + Random.insideUnitCircle * 0.3f, way * (Random.Range(7f, 17f) * World.ViewScale));
                var p = _pellets[_pellets.Count - 1];
                p.flesh = value;
                p.scale = Random.Range(0.62f, 0.86f) * Mathf.Sqrt(World.ViewScale);
                p.renderer.color = Color.Lerp(color, Color.white, Random.Range(0f, 0.25f));
            }
        }

        /// <summary>center 쪽으로 먹이와 뽑기권을 끌어당긴다.</summary>
        public void Pull(Vector2 center, float range, float amount)
        {
            foreach (var p in _pellets)
            {
                Vector2 to = center - p.position;
                if (to.sqrMagnitude < range * range) p.velocity += to.normalized * amount;
            }
        }

        /// <summary>잠깐 동안 화면 안의 먹이가 전부 나에게 빨려 온다.</summary>
        public void Vacuum(float seconds) => _vacuum = seconds;

        /// <summary>이 자리에서 떨어진 먹이가 다시 빨려 들어간다. 되살아나는 보스가 쓴다.</summary>
        public void SuckInto(Vector2 at, float radius, float dt)
        {
            for (int i = _pellets.Count - 1; i >= 0; i--)
            {
                var p = _pellets[i];
                Vector2 to = at - p.position;
                if (p.ticket || to.sqrMagnitude > radius * radius) continue;
                if (to.sqrMagnitude < 0.5f) { Return(p); _pellets.RemoveAt(i); continue; }
                p.velocity = Vector2.Lerp(p.velocity, to.normalized * (radius * 1.1f), 1f - Mathf.Exp(-5f * dt));
            }
        }

        public void DropTicket(Vector2 position) => AddTicket(position, Random.insideUnitCircle * 3f);

        /// <summary>메인 화면처럼 전투가 멈춘 동안에도 살랑살랑 움직이게 한다.</summary>
        void LateUpdate()
        {
            bool blocked = World.Player.SharedStats.Has(StatType.PelletBlock);
            float now = Time.time;
            float dt = Time.deltaTime;
            for (int i = 0; i < _pellets.Count; i++)
            {
                var p = _pellets[i];
                p.age += dt;
                float grow = Mathf.Clamp01(p.age * 5f);
                float s = p.scale * grow * (1f + Mathf.Sin(now * 3f + p.phase) * 0.12f);
                p.transform.localScale = new Vector3(s, s, 1f);
                if (p.ticket) p.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 2f + p.phase) * 14f);
                else
                {
                    // 서큐버스는 먹을 수 없으므로 흐리게 보여 준다
                    var c = p.renderer.color;
                    c.a = blocked ? 0.28f : 1f;
                    p.renderer.color = c;
                }
            }
        }

        public void Tick(float dt)
        {
            var player = World.Player;
            var config = World.Config;
            int alive = 0;
            _vacuum -= dt;
            bool vacuum = _vacuum > 0f;
            float view = CameraRig.Instance.HalfDiagonal;

            for (int i = _pellets.Count - 1; i >= 0; i--)
            {
                var p = _pellets[i];
                if (!p.ticket) alive++;
                p.position += (p.velocity + World.Flow) * dt;
                p.velocity = Vector2.Lerp(p.velocity, Vector2.zero, 1f - Mathf.Exp(-4f * dt));

                if (p.age > 0.25f)
                {
                    var cell = player.Nearest(p.position, out float distance);
                    if (cell != null && (p.ticket || cell.CanEatPellets))
                    {
                        float gap = distance - cell.Radius;
                        float reach = config.pickupRange * cell.Stats.Multiplier(StatType.PickupRange);
                        if (vacuum && gap < view) p.velocity = Vector2.Lerp(p.velocity, (cell.Position - p.position).normalized * (view * 2.2f), 1f - Mathf.Exp(-9f * dt));
                        else if (gap < reach) p.velocity += (cell.Position - p.position).normalized * (55f * dt);
                        if (gap < (vacuum ? 0.3f : 0.02f)) { Eat(p, cell, i); continue; }
                    }
                }
                p.position = World.ClampToArena(p.position, 0.1f);
                // 넘치는 먹이는 멀어지면 치우고, 나머지는 반대편으로 넘겨서 늘 주변에 깔려 있게 한다
                if (World.Wrap(ref p.position) && !p.ticket && _pellets.Count > _target * 1.25f) { Return(p); _pellets.RemoveAt(i); continue; }
                p.transform.position = p.position;
            }

            if (alive >= _target) return;
            _respawn += respawnPerSecond * dt;
            while (_respawn >= 1f && alive < _target)
            {
                _respawn -= 1f;
                alive++;
                AddPellet(RandomPoint(0.97f), Vector2.zero);
            }
        }

        void Eat(Pellet p, PlayerCell cell, int index)
        {
            var config = World.Config;
            if (p.ticket)
            {
                GameFlow.Instance.Run.AddTickets(1);
                Feel.Instance.TicketPicked(p.position);
            }
            else
            {
                if (p.flesh > 0f) cell.Feast(p.flesh * cell.Stats.Multiplier(StatType.PelletGain));
                else cell.Grow(config.pelletSize * cell.Stats.Multiplier(StatType.PelletGain));
                World.Player.GainXp(config.pelletXp);
                Feel.Instance.PelletEaten(cell, p.position, p.renderer.color);
            }
            Return(p);
            _pellets.RemoveAt(index);
        }
    }
}
