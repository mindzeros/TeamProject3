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
        /// <summary>한 번 쓰러진 뒤 다시 일어나는 중인지. 이때는 아무도 공격하지 않는다.</summary>
        public bool Reviving { get; private set; }
        /// <summary>탄과 예고의 색. 다른 보스를 흉내 내는 동안은 그 보스의 색이 된다.</summary>
        public Color Ink { get; private set; }
        public float CurrentSpeed { get; private set; } = 0.5f;
        /// <summary>등장할 때 크기 합계. 체력바의 100%.</summary>
        public float StartSize { get; private set; }

        readonly Stack<BossCell> _pool = new Stack<BossCell>();
        readonly Stack<SpriteRenderer> _telegraphPool = new Stack<SpriteRenderer>();
        readonly List<SpriteRenderer> _telegraphs = new List<SpriteRenderer>();
        int _phase;
        float _fightTime;
        readonly List<BossScript> _scripts = new List<BossScript>();
        BossScript _cover;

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

        /// <summary>이 보스전을 시작할 때 내 크기.</summary>
        public float EntrySize { get; private set; }

        public void Begin(BossData data)
        {
            Clear();
            Wear(data);
            Active = true;
            EntrySize = World.Player.TotalSize;
            float total = SizeFor(data);
            // 플레이어에게서 떨어진 곳, 가운데에 가까운 쪽에 나온다
            Vector2 player = PlayerPosition;
            Vector2 dir = World.Endless ? Random.insideUnitCircle.normalized : player.sqrMagnitude > 4f ? -player.normalized : Vector2.up;
            Vector2 center = World.ClampToArena(player + dir * (Mathf.Max(13f, CameraRig.Instance.HalfHeight * 1.1f) + World.Config.RadiusOf(total / data.bodyCount) * 0.6f), 4f);

            for (int i = 0; i < data.bodyCount; i++)
            {
                float angle = i * 2.4f;
                Vector2 offset = i == 0 ? Vector2.zero : new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ((0.9f + World.Config.RadiusOf(total / data.bodyCount)) * Mathf.Sqrt(i));
                AddBody(center + offset, total / data.bodyCount);
            }
            StartSize = CurrentSize;
            Feel.Instance.BossAppear(center, data.glow);
            Run(PatternLoop());
        }

        /// <summary>패턴은 유니티 코루틴 대신 이 목록에서 돈다. 그래야 시간이 멈췄을 때 같이 멈춘다.</summary>
        BossScript Run(IEnumerator script)
        {
            var s = new BossScript(script);
            _scripts.Add(s);
            return s;
        }

        void StopScripts()
        {
            foreach (var s in _scripts) s.Stop();
            _scripts.Clear();
            _cover = null;
        }

        void Update()
        {
            if (!World.Running || World.Frozen) return;
            for (int i = 0; i < _scripts.Count; i++)
            {
                var s = _scripts[i];
                s.Step(Time.deltaTime);
                if (i < _scripts.Count && _scripts[i] == s && s.Done) _scripts.RemoveAt(i--);
            }
        }

        void Wear(BossData data)
        {
            Data = data;
            Ink = data.bulletColor;
            _phase = -1;
            _fightTime = 0f;
            _wall = 0f;
        }

        /// <summary>
        /// 너비가 내 세포의 몇 배인지로 정한다. 크기는 너비의 제곱이라 너비 4배면 크기는 16배다.
        /// 군체 보스는 몸 하나하나가 아니라 모두 합친 크기가 이만큼이다.
        /// </summary>
        float SizeFor(BossData data)
        {
            var player = World.Player;
            float mine = Mathf.Max(player.Biggest != null ? player.Biggest.Size : 0f, player.TotalSize * World.Config.bossSwarmShare);
            float width = World.Level.bossWidth * data.bulk;
            return Mathf.Max(data.size, World.Level.bossMinSize, mine * width * width);
        }

        /// <summary>다른 보스의 모습과 색을 잠깐 빌린다. null이면 제 모습으로 돌아온다.</summary>
        public void Mimic(BossData other)
        {
            var from = other != null ? other : Data;
            Ink = from.bulletColor;
            foreach (var b in Bodies)
            {
                if (!b.Alive) continue;
                b.Visual.SetLook(from.look, from.glow);
                b.Visual.Flash(Color.white, 0.35f);
                b.Visual.Punch(0.7f);
                Feel.Instance.Shockwave(b.Position, b.Radius * 2.2f, from.glow, 0.4f);
            }
        }

        // ───────────────────────── 부활 ─────────────────────────

        /// <summary>
        /// 쓰러진 자리가 조용해졌다가, 흩어진 살점과 부하를 빨아들이며 심장이 뛰기 시작하고, 새 모습으로 일어난다.
        /// </summary>
        IEnumerator Rise(Vector2 at)
        {
            Reviving = true;
            var next = Data.nextForm;
            var feel = Feel.Instance;
            float seconds = Mathf.Max(2f, Data.reviveSeconds), quiet = seconds * 0.36f, beat = 0f;
            World.Spawner.Stop();
            feel.Sound.Music(null);
            float reach = CameraRig.Instance.HalfDiagonal * 1.2f;
            // 쓰러진 틈에 살점을 빨아먹고 숨을 돌린다. 쪼그라든 채로 두 번째 싸움을 시작하면 이길 길이 없다
            var player = World.Player;
            float missing = EntrySize * Data.recoverPercent / 100f - player.TotalSize;
            World.Pellets.Burst(at, 36, 16f);
            for (float t = 0f; t < quiet; t += Time.deltaTime)
            {
                var eater = player.Biggest;
                if (missing > 0f && eater != null && t > quiet * 0.25f)
                {
                    World.Pellets.SuckInto(eater.Position, reach, Time.deltaTime);
                    eater.SetSize(eater.Size + missing * Time.deltaTime / (quiet * 0.75f));
                }
                yield return null;
            }

            CameraRig.Instance.Focus(() => at, seconds - quiet, 0.92f);
            for (float t = 0f; t < seconds - quiet; t += Time.deltaTime)
            {
                float k = t / (seconds - quiet), dt = Time.deltaTime;
                World.Pellets.SuckInto(at, reach, dt);
                foreach (var e in World.Enemies)
                {
                    if (!e.Alive || e.Held || e.Giant) continue;
                    Vector2 to = at - e.Position;
                    e.Knock = Vector2.Lerp(e.Knock, to.normalized * (reach * 0.8f), 1f - Mathf.Exp(-4f * dt));
                    if (to.sqrMagnitude > 1.2f) continue;
                    feel.Chunks(e.Position, e.Data.glow, 6, e.Radius);
                    e.RemoveQuietly();
                }
                // 심장이 점점 빨리 뛴다
                if ((beat -= dt) <= 0f)
                {
                    beat = Mathf.Lerp(0.62f, 0.2f, k);
                    feel.Play(FeelEvent.Heartbeat, at, 1f + k * 0.8f, next.glow, 0.8f + k * 0.5f);
                    feel.ShockwaveInward(at, Mathf.Lerp(9f, 5f, k) * World.ViewScale, next.glow, 0.45f);
                }
                WorldDraw.Instance.Ball(RiseKey, at + Random.insideUnitCircle * (0.25f * k), World.Config.RadiusOf(SizeFor(next)) * k * k * 0.55f, next.look, 300);
                yield return null;
            }

            Wear(next);
            float total = SizeFor(next);
            StartSize = total;
            var body = AddBody(at, total * 0.3f);
            body.Shield(1.6f);
            body.Scripted = true;
            body.ScriptedVelocity = Vector2.zero;
            GameFlow.Instance.OnBossRisen(next);
            feel.BossRisen(at, next.glow, body.Radius);
            foreach (var cell in World.Player.Cells)
            {
                Vector2 away = cell.Position - at;
                float near = Mathf.Clamp01(1.4f - away.magnitude / (14f * World.ViewScale));
                cell.Knock += away.normalized * (34f * near);
            }
            for (float t = 0f; t < 1.1f && body.Alive; t += Time.deltaTime)
            {
                body.SetSize(Mathf.Lerp(total * 0.3f, total, Mathf.SmoothStep(0f, 1f, t / 1.1f)));
                yield return null;
            }
            body.SetSize(total);
            Reviving = false;
            ReleaseBodies();
            Run(PatternLoop());
        }
        const long RiseKey = 1L << 61;

        // ───────────────────────── 전기 벽 ─────────────────────────

        float _wall, _wallSpin, _spark;
        Vector2 _wallCenter;

        /// <summary>벽은 보스를 천천히 따라오고, 단계가 넘어가면 좁아진다. 밖으로 나간 세포는 데이고 안으로 튕긴다.</summary>
        void TickWall(float dt)
        {
            float want = !Reviving && _phase >= 0 && _phase < Data.phases.Count ? Data.phases[_phase].wallRadius * World.ViewScale : 0f;
            var leader = Leader;
            if (want <= 0f || leader == null) { _wall = 0f; return; }
            if (_wall <= 0f) { _wall = want * 2.4f; _wallCenter = leader.Position; }
            _wall = Mathf.Lerp(_wall, want, 1f - Mathf.Exp(-1.1f * dt));
            _wallCenter = Vector2.MoveTowards(_wallCenter, leader.Position, 2.2f * World.ViewScale * dt);
            _wallSpin += dt * 16f;
            DrawWall();
            if ((_spark -= dt) <= 0f)
            {
                _spark = 0.07f;
                float a = Random.value * Mathf.PI * 2f, b = a + Random.Range(0.2f, 0.45f);
                WorldDraw.Instance.Zap(_wallCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * _wall, _wallCenter + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * _wall, 0.14f * World.ViewScale, Ink, 0.22f);
            }
            var cells = World.Player.Cells;
            for (int i = cells.Count - 1; i >= 0; i--)
            {
                if (i >= cells.Count) continue;
                Vector2 off = cells[i].Position - _wallCenter;
                if (off.magnitude < _wall) continue;
                cells[i].Knock -= off.normalized * (60f * dt);
                World.Scorch(cells[i], -off, World.Config.bossWallPercent, 0.6f);
            }
        }

        /// <summary>쉬지 않고 떨리는 번개 고리. 굵은 줄 하나와 바깥의 가는 줄 하나로 그려 어디부터 아픈지 바로 보인다.</summary>
        void DrawWall()
        {
            const int Steps = 72;
            float scale = World.ViewScale, reach = CameraRig.Instance.HalfDiagonal * 1.15f;
            Vector2 eye = Camera.main.transform.position;
            int tick = Mathf.FloorToInt(Time.time * 14f);
            Vector2 lastIn = default, lastOut = default;
            for (int i = 0; i <= Steps; i++)
            {
                float a = (i % Steps) / (float)Steps * Mathf.PI * 2f + _wallSpin * 0.01f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float shake = Mathf.PerlinNoise((i % Steps) * 3.7f, tick * 5.3f) - 0.5f;
                Vector2 inside = _wallCenter + dir * (_wall + shake * 1.3f * scale), outside = _wallCenter + dir * (_wall + (0.9f - shake * 1.6f) * scale);
                if (i > 0 && ((inside + lastIn) * 0.5f - eye).magnitude < reach)
                {
                    WorldDraw.Instance.Line(lastOut, outside, 0.1f * scale, Data.glow);
                    WorldDraw.Instance.Line(lastIn, inside, 0.3f * scale, Data.glow);
                    WorldDraw.Instance.Line(lastIn, inside, 0.13f * scale, Ink);
                }
                lastIn = inside;
                lastOut = outside;
            }
        }

        // ───────────────────────── 몸 ─────────────────────────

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
            StopScripts();
            foreach (var b in Bodies) { b.RemoveQuietly(); b.gameObject.SetActive(false); _pool.Push(b); }
            Bodies.Clear();
            HideTelegraphs();
            Active = Reviving = false;
        }

        public void Tick(float dt)
        {
            bool frozen = World.Frozen;
            for (int i = 0; i < Bodies.Count; i++)
                if (Bodies[i].Alive) { if (frozen) Bodies[i].Hold(); else Bodies[i].Tick(dt); }
            if (!frozen) Tire(dt);
            if (Active) TickWall(frozen ? 0f : dt);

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
            if (!Active || Reviving || !Tired) return;
            float share = StartSize / Mathf.Max(1, Data.bodyCount), left = 1f - config.bossTireFloor / 100f;
            float late = _fightTime - World.Level.bossTireAfter - left * 100f / Mathf.Max(0.1f, config.bossTirePercent);
            float floor = Mathf.Lerp(config.bossTireFloor, 2f, late / Mathf.Max(1f, config.bossTireFade));
            foreach (var b in Bodies) if (b.Alive) b.Shrink(share * config.bossTirePercent / 100f * dt, share * floor / 100f);
        }

        float _flesh;

        /// <summary>잃은 만큼 살점이 떨어진다. 주워 먹으면 이 보스전에서 잃은 몸을 되찾고 조금 더 커진다. 그렇게 보스보다 커지면 통째로 먹을 수 있다.</summary>
        public void Shed(BossCell body, float lost)
        {
            if (!Active || Reviving || StartSize <= 0f) return;
            _flesh += lost / StartSize * World.Config.fleshPieces;
            int count = Mathf.Min(12, Mathf.FloorToInt(_flesh));
            if (count <= 0) return;
            _flesh -= count;
            var near = World.Player.Nearest(body.Position, out _);
            Vector2 dir = near != null ? (near.Position - body.Position).normalized : Random.insideUnitCircle.normalized;
            World.Pellets.BurstFlesh(body.Position + dir * body.Radius, dir, count, EntrySize * World.Config.fleshPercent / 100f / Mathf.Max(1f, World.Config.fleshPieces), Data.glow);
        }

        float _spare, _spareAt;

        /// <summary>한꺼번에 몰린 피해를 버텨 낸다. 1초에 깎일 수 있는 양을 3초어치까지 모아 두었다가 쓰고, 넘친 만큼은 일부만 들어간다.</summary>
        public float Endure(float amount)
        {
            float perSecond = StartSize * World.Level.bossLossPerSecond / 100f;
            if (perSecond <= 0f) return amount;
            _spare = Mathf.Min(perSecond * 3f, _spare + (Time.time - _spareAt) * perSecond);
            _spareAt = Time.time;
            float free = Mathf.Min(amount, _spare);
            _spare -= free;
            return free + (amount - free) * World.Config.bossLossLeak / 100f;
        }

        public void OnBodyDied(BossCell body, Cell killer)
        {
            bool last = Leader == null;
            World.Pellets.Burst(body.Position, Mathf.Max(3, Data.pelletDrop / Mathf.Max(1, Data.bodyCount)), 9f);
            Feel.Instance.BossBodyDied(body, last);
            if (!last || !Active) return;
            StopScripts();
            HideTelegraphs();
            World.Bullets.TurnIntoPellets();
            if (Data.nextForm != null)
            {
                Run(Rise(body.Position));
                return;
            }
            Active = false;
            GameFlow.Instance.OnBossDead();
        }

        // ───────────────────────── 패턴 진행 ─────────────────────────

        IEnumerator PatternLoop()
        {
            yield return new Pause(1.2f);
            int index = 0;
            while (Active)
            {
                int phase = FindPhase();
                if (phase != _phase)
                {
                    if (_phase >= 0) Feel.Instance.BossPhase(Leader);
                    _phase = phase;
                    index = 0;
                    if (_cover != null) _cover.Stop();
                    _cover = phase >= 0 && Data.phases[phase].cover != null ? Run(CoverLoop(Data.phases[phase])) : null;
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
                yield return new Pause(Mathf.Max(0.05f, Quick(info.restTime)));
            }
        }

        /// <summary>다른 패턴과 겹쳐서 쏘는 탄막.</summary>
        IEnumerator CoverLoop(BossPhase info)
        {
            while (Active)
            {
                if (Leader != null && !Leader.Ghost && !Leader.LeftBehind) yield return info.cover.Run(this);
                yield return new Pause(Mathf.Max(0.2f, Quick(info.coverRest)));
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
                b.Ghost = b.Rolling = false;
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
        public float Warn(float seconds) => Mathf.Min(seconds, Mathf.Max(0.6f, seconds / (1f + World.Level.bossTempo / 300f)));

        /// <summary>사방으로 탄을 뿌리기 전에 몸을 움츠리며 힘을 모은다. 몸 둘레에 고리가 차오르면 곧 터진다.</summary>
        public IEnumerator Charge(List<BossCell> users, float seconds)
        {
            foreach (var body in users)
            {
                if (!body.Alive) continue;
                body.Visual.Punch(-0.5f);
                Feel.Instance.ShockwaveInward(body.Position, body.Radius * 2.4f, Ink, seconds);
            }
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                foreach (var body in users) if (body.Alive) WorldDraw.Instance.WarnCircle(body.Position, body.Radius + 0.9f * World.ViewScale, Ink, t / seconds);
                yield return null;
            }
        }
        /// <summary>난이도가 오를수록 많아지는 탄 수.</summary>
        public int More(int bullets) => Mathf.RoundToInt(bullets * (1f + World.Level.bossBullets / 100f));

        /// <summary>탄을 쏘고, 그 대가로 보스가 조금 작아진다.</summary>
        public void Fire(BossCell from, float angle, float speed, float radius, float damage, float life, float turn = 0f)
        {
            if (!from.Alive) return;
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            if (!World.Bullets.Fire(from.Position + dir * (from.Radius * 0.85f), dir * (speed * (1f + World.Level.bulletSpeed / 100f)), radius, damage, life, Ink, turn)) return;
            float share = StartSize / Mathf.Max(1, Data.bodyCount);
            from.Shrink(share * Data.sizeCostPerBullet * World.Level.bossShotCost / 100f, share * Data.minPercentFromBullets / 100f);
        }

        public void Muzzle(BossCell from, float power = 1f)
        {
            from.Visual.Punch(0.28f * power);
            Feel.Instance.Play(FeelEvent.BossShoot, from.Position, power, Ink);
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
            t.color = Ink.WithAlpha(0.35f);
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
            foreach (var t in _telegraphs) t.color = Ink.WithAlpha(a);
        }
    }
}
