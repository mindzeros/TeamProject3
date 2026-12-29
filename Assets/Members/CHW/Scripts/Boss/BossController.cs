using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>보스 한 판을 진행한다. 몸 목록, 단계 전환, 패턴 순서.</summary>
    public class BossController : MonoBehaviour
    {
        [SerializeField] BossCell bodyPrefab;
        [SerializeField] SpriteRenderer telegraphPrefab;
        [SerializeField] Sprite circleTelegraph;
        [SerializeField] Sprite lineTelegraph;

        public BossData Data { get; private set; }
        public readonly List<BossCell> Bodies = new List<BossCell>();
        public bool Active { get; private set; }
        public float CurrentSpeed { get; private set; } = 0.5f;
        /// <summary>등장할 때 크기 합계. 체력바의 100%.</summary>
        public float StartSize { get; private set; }

        readonly Stack<BossCell> _pool = new Stack<BossCell>();
        readonly Stack<SpriteRenderer> _telegraphPool = new Stack<SpriteRenderer>();
        readonly List<SpriteRenderer> _telegraphs = new List<SpriteRenderer>();
        int _phase;
        float _fightTime;
        Coroutine _cover;

        CellWorld World => CellWorld.Instance;
        public Vector2 PlayerPosition => World.Player.Center;

        public float CurrentSize
        {
            get
            {
                float sum = 0f;
                foreach (var b in Bodies) if (b.Alive) sum += b.Size;
                return sum;
            }
        }

        public float Percent => StartSize > 0f ? Mathf.Clamp01(CurrentSize / StartSize) * 100f : 0f;

        /// <summary>가장 큰 몸. 한 마리만 쓰는 패턴은 이 세포가 쓴다.</summary>
        public BossCell Leader
        {
            get
            {
                BossCell best = null;
                foreach (var b in Bodies) if (b.Alive && (best == null || b.Size > best.Size)) best = b;
                return best;
            }
        }

        public void Begin(BossData data)
        {
            Clear();
            Data = data;
            Active = true;
            _phase = -1;
            _fightTime = 0f;

            float total = Mathf.Max(data.size, World.Player.TotalSize * data.playerSizeRatio) * (1f + World.Level.bossSize / 100f);
            // 플레이어에게서 떨어진 곳, 가운데에 가까운 쪽에 나온다
            Vector2 player = PlayerPosition;
            Vector2 dir = World.Endless ? Random.insideUnitCircle.normalized : player.sqrMagnitude > 4f ? -player.normalized : Vector2.up;
            Vector2 center = World.ClampToArena(player + dir * Mathf.Max(13f, CameraRig.Instance.HalfHeight * 1.1f), 4f);

            for (int i = 0; i < data.bodyCount; i++)
            {
                float angle = i * 2.4f;
                Vector2 offset = i == 0 ? Vector2.zero : new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (1.4f * Mathf.Sqrt(i));
                AddBody(center + offset, total / data.bodyCount);
            }
            StartSize = CurrentSize;
            Feel.Instance.BossAppear(center, data.glow);
            StartCoroutine(PatternLoop());
        }

        public BossCell AddBody(Vector2 position, float size)
        {
            var body = _pool.Count > 0 ? _pool.Pop() : Instantiate(bodyPrefab, transform);
            body.gameObject.SetActive(true);
            body.Spawn(this, World.ClampToArena(position, World.Config.RadiusOf(size)), size);
            Bodies.Add(body);
            return body;
        }

        public void Clear()
        {
            StopAllCoroutines();
            foreach (var b in Bodies) { b.RemoveQuietly(); b.gameObject.SetActive(false); _pool.Push(b); }
            Bodies.Clear();
            HideTelegraphs();
            Active = false;
        }

        public void Tick(float dt)
        {
            for (int i = 0; i < Bodies.Count; i++) if (Bodies[i].Alive) Bodies[i].Tick(dt);
            Tire(dt);

            // 죽은 몸은 여기서 한꺼번에 치운다. 접촉 판정 도중에 목록이 바뀌지 않게 하기 위해서다
            for (int i = Bodies.Count - 1; i >= 0; i--)
            {
                if (Bodies[i].Alive) continue;
                Bodies[i].gameObject.SetActive(false);
                _pool.Push(Bodies[i]);
                Bodies.RemoveAt(i);
            }
        }

        /// <summary>지친 보스는 나를 뜯어도 다시 커지지 못한다. 그래야 보스전이 끝없이 이어지지 않는다.</summary>
        public bool Tired => _fightTime >= World.Level.bossTireAfter;

        /// <summary>오래 끌면 보스가 지쳐서 작아진다. 내가 너무 작아져도 언젠가는 먹을 수 있게 된다.</summary>
        void Tire(float dt)
        {
            var config = World.Config;
            _fightTime += dt;
            if (!Active || !Tired) return;
            float share = StartSize / Mathf.Max(1, Data.bodyCount);
            foreach (var b in Bodies) if (b.Alive) b.Shrink(share * config.bossTirePercent / 100f * dt, share * config.bossTireFloor / 100f);
        }

        public void OnBodyDied(BossCell body, Cell killer)
        {
            bool last = Leader == null;
            World.Pellets.Burst(body.Position, Mathf.Max(3, Data.pelletDrop / Mathf.Max(1, Data.bodyCount)), 9f);
            Feel.Instance.BossBodyDied(body, last);
            if (!last || !Active) return;

            Active = false;
            StopAllCoroutines();
            HideTelegraphs();
            World.Bullets.TurnIntoPellets();
            GameFlow.Instance.OnBossDead();
        }

        // ───────────────────────── 패턴 진행 ─────────────────────────

        IEnumerator PatternLoop()
        {
            yield return new WaitForSeconds(1.2f);
            int index = 0;
            while (Active)
            {
                int phase = FindPhase();
                if (phase != _phase)
                {
                    if (_phase >= 0) Feel.Instance.BossPhase(Leader);
                    _phase = phase;
                    index = 0;
                    if (_cover != null) StopCoroutine(_cover);
                    _cover = phase >= 0 && Data.phases[phase].cover != null ? StartCoroutine(CoverLoop(Data.phases[phase])) : null;
                }
                if (_phase < 0) yield break;

                // 무한맵에서 멀리 달아나면, 다 따라붙은 다음에 공격을 시작한다
                while (Leader != null && Leader.LeftBehind) yield return null;

                var info = Data.phases[_phase];
                CurrentSpeed = info.speed;
                if (info.patterns.Count > 0)
                {
                    var pattern = info.patterns[index % info.patterns.Count];
                    index++;
                    if (pattern != null && Leader != null) yield return pattern.Run(this);
                    ReleaseBodies();
                }
                yield return new WaitForSeconds(Mathf.Max(0.05f, Quick(info.restTime)));
            }
        }

        /// <summary>다른 패턴과 겹쳐서 쏘는 탄막.</summary>
        IEnumerator CoverLoop(BossPhase info)
        {
            while (Active)
            {
                if (Leader != null && !Leader.Ghost && !Leader.LeftBehind) yield return info.cover.Run(this);
                yield return new WaitForSeconds(Mathf.Max(0.2f, Quick(info.coverRest)));
            }
        }

        int FindPhase()
        {
            int found = Data.phases.Count > 0 ? 0 : -1;
            for (int i = 0; i < Data.phases.Count; i++)
                if (Percent <= Data.phases[i].startsAtPercent) found = i;
            return found;
        }

        void ReleaseBodies()
        {
            foreach (var b in Bodies)
            {
                b.Scripted = false;
                b.Ghost = false;
                b.Visual.SetAlpha(1f);
            }
            HideTelegraphs();
        }

        /// <summary>패턴을 쓸 몸들을 복사해서 돌려준다. 도는 도중 몸이 죽어도 안전하다.</summary>
        public List<BossCell> Users(BossPattern pattern)
        {
            var list = new List<BossCell>();
            if (pattern.allBodies) { foreach (var b in Bodies) if (b.Alive) list.Add(b); }
            else if (Leader != null) list.Add(Leader);
            return list;
        }

        // ───────────────────────── 패턴이 쓰는 도구 ─────────────────────────

        /// <summary>난이도가 오를수록 짧아지는 쉬는 시간.</summary>
        public float Quick(float seconds) => seconds / (1f + World.Level.bossTempo / 100f);
        /// <summary>난이도가 오를수록 짧아지는 예고 시간. 보고 피할 틈은 남긴다.</summary>
        public float Warn(float seconds) => Mathf.Min(seconds, Mathf.Max(0.45f, seconds / (1f + World.Level.bossTempo / 200f)));
        /// <summary>난이도가 오를수록 많아지는 탄 수.</summary>
        public int More(int bullets) => Mathf.RoundToInt(bullets * (1f + World.Level.bossBullets / 100f));

        /// <summary>탄을 쏘고, 그 대가로 보스가 조금 작아진다.</summary>
        public void Fire(BossCell from, float angle, float speed, float radius, float damage, float life, float turn = 0f)
        {
            if (!from.Alive) return;
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            if (!World.Bullets.Fire(from.Position + dir * (from.Radius * 0.85f), dir * (speed * (1f + World.Level.bulletSpeed / 100f)), radius, damage, life, Data.bulletColor, turn)) return;
            float share = StartSize / Mathf.Max(1, Data.bodyCount);
            from.Shrink(share * Data.sizeCostPerBullet * World.Level.bossShotCost / 100f, share * Data.minPercentFromBullets / 100f);
        }

        public void Muzzle(BossCell from, float power = 1f)
        {
            from.Visual.Punch(0.28f * power);
            Feel.Instance.Play(FeelEvent.BossShoot, from.Position, power, Data.bulletColor);
        }

        public float AngleToPlayer(BossCell from)
        {
            var target = World.Player.Nearest(from.Position, out _);
            Vector2 to = (target != null ? target.Position : PlayerPosition) - from.Position;
            return Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
        }

        /// <summary>곧 위험해질 원을 바닥에 표시한다.</summary>
        public SpriteRenderer ShowCircle(Vector2 position, float radius)
        {
            var t = GetTelegraph(circleTelegraph);
            t.transform.position = position;
            t.transform.rotation = Quaternion.identity;
            t.transform.localScale = Vector3.one * (radius * 2f / circleTelegraph.bounds.size.x);
            return t;
        }

        /// <summary>곧 위험해질 직선을 바닥에 표시한다.</summary>
        public SpriteRenderer ShowLine(Vector2 from, float angle, float length, float width)
        {
            var t = GetTelegraph(lineTelegraph);
            t.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            t.transform.position = from + (Vector2)(t.transform.right * (length * 0.5f));
            t.transform.localScale = new Vector3(length / lineTelegraph.bounds.size.x, width / lineTelegraph.bounds.size.y, 1f);
            return t;
        }

        SpriteRenderer GetTelegraph(Sprite sprite)
        {
            var t = _telegraphPool.Count > 0 ? _telegraphPool.Pop() : Instantiate(telegraphPrefab, transform);
            t.gameObject.SetActive(true);
            t.sprite = sprite;
            t.color = Data.bulletColor.WithAlpha(0.35f);
            _telegraphs.Add(t);
            return t;
        }

        public void HideTelegraphs()
        {
            foreach (var t in _telegraphs) { t.gameObject.SetActive(false); _telegraphPool.Push(t); }
            _telegraphs.Clear();
        }

        void LateUpdate()
        {
            if (_telegraphs.Count == 0) return;
            float a = 0.28f + Mathf.PingPong(Time.time * 2.6f, 0.3f);
            foreach (var t in _telegraphs) t.color = Data.bulletColor.WithAlpha(a);
        }
    }
}
