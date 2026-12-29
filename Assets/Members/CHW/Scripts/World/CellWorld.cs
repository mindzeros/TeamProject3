using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CellGame
{
    /// <summary>
    /// 전투 공간. 모든 세포를 움직이고, 서로 닿았을 때 무슨 일이 일어나는지 정한다.
    /// 유니티 물리를 쓰지 않고 원끼리 거리만 비교하므로 세포가 많아도 가볍다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class CellWorld : MonoBehaviour
    {
        public static CellWorld Instance { get; private set; }

        [SerializeField] PlayerController player;
        [SerializeField] PelletField pellets;
        [SerializeField] BulletField bullets;
        [SerializeField] DebrisField debris;
        [SerializeField] EnemySpawner spawner;
        [SerializeField] BossController boss;
        [SerializeField] EnemyCell enemyPrefab;
        [SerializeField] Transform cellRoot;

        public GameConfig Config { get; private set; }
        public PlayerController Player => player;
        public PelletField Pellets => pellets;
        public BulletField Bullets => bullets;
        public DebrisField Debris => debris;
        public BossController Boss => boss;
        public EnemySpawner Spawner => spawner;
        public readonly ZoneField Zones = new ZoneField();
        public readonly ObstacleField Obstacles = new ObstacleField();
        /// <summary>모두를 떠미는 물결. 맵 특징이 매 프레임 정한다.</summary>
        public Vector2 Flow { get; set; }
        /// <summary>전투가 흘러간 시간. 정비 시간에는 멈춘다.</summary>
        public float Clock => _clock;
        /// <summary>이번 프레임에 흐른 전투 시간.</summary>
        public float Dt { get; private set; }
        /// <summary>처음보다 화면이 얼마나 멀어졌는지.</summary>
        public float ViewScale => Mathf.Max(1f, CameraRig.Instance.HalfHeight / 7.5f);
        /// <summary>적의 탄 피해 배수. 내 세포가 커진 만큼 커진다.</summary>
        public float HostileScale => Mathf.Pow(Mathf.Max(1f, player.TotalSize / Config.startSize), Config.bulletGrowth);
        /// <summary>지금 맵의 난이도.</summary>
        public StageLevel Level => Config.LevelAt(Depth);
        /// <summary>지금까지 깬 맵 수.</summary>
        public int Depth => GameFlow.Instance.Run != null ? GameFlow.Instance.Run.cleared.Count : 0;
        /// <summary>벽까지의 거리. 0이면 벽이 없는 무한맵이다.</summary>
        public float ArenaRadius { get; private set; }
        public bool Endless => ArenaRadius <= 0f;
        /// <summary>먹이와 덩어리가 깔리는 범위. 무한맵에서는 카메라를 따라다닌다.</summary>
        public float FieldRadius => Endless ? Mathf.Max(Config.fieldRadius, CameraRig.Instance.HalfDiagonal * 1.25f) : ArenaRadius;
        public Vector2 FieldCenter => Endless ? CameraRig.Instance.Position : Vector2.zero;

        /// <summary>꺼져 있으면 전투가 완전히 멈춘다 (정비 시간, 지도, 메인 화면).</summary>
        public bool Running
        {
            get => _running;
            set
            {
                _running = value;
                if (!value) player.CancelActions();
            }
        }
        bool _running;

        public readonly List<EnemyCell> Enemies = new List<EnemyCell>();
        readonly Stack<EnemyCell> _pool = new Stack<EnemyCell>();
        readonly Dictionary<long, float> _nextBite = new Dictionary<long, float>();
        float _clock, _cleanTimer, _numberTimer, _freeze;
        /// <summary>적의 시간이 멈춰 있는지. 적의 움직임, 특기, 탄, 보스 패턴이 모두 멈춘다.</summary>
        public bool Frozen => _freeze > 0f;
        /// <summary>적의 시간을 멈춘다. 내 세포와 내 탄은 그대로 움직인다.</summary>
        public void Freeze(float seconds) => _freeze = Mathf.Max(_freeze, seconds);
        IEnumerator _trait;

        void Awake()
        {
            Instance = this;
            Config = GameFlow.LoadDatabase().config;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Setup(StageData stage)
        {
            ArenaRadius = stage.arenaRadius;
            ClearAll();
            pellets.Setup(stage);
            debris.Setup(stage);
            // 메인 화면 배경에서는 맵 특징을 끈다
            if (stage.trait == null || GameFlow.Instance.State == GameState.Title) return;
            stage.trait.Begin(this);
            _trait = stage.trait.Run(this);
        }

        public void ClearAll()
        {
            for (int i = Enemies.Count - 1; i >= 0; i--) Recycle(Enemies[i]);
            Enemies.Clear();
            _nextBite.Clear();
            bullets.Clear();
            boss.Clear();
            Zones.Clear();
            Obstacles.Clear();
            WorldDraw.Instance.Clear();
            _trait = null;
            _freeze = 0f;
            Flow = Vector2.zero;
        }

        /// <summary>맵 특징은 라운드 시간이 흐르는 동안과 보스가 살아 있는 동안에만 움직인다.</summary>
        bool TraitActive
        {
            get
            {
                if (_trait == null) return false;
                var flow = GameFlow.Instance;
                return (flow.State == GameState.Fighting && flow.RoundTimeLeft > 0f) || (flow.State == GameState.Boss && boss.Active && !boss.Reviving);
            }
        }

        void Update()
        {
            if (!Running) return;
            float dt = Dt = Mathf.Min(Time.deltaTime, 0.05f);
            _clock += dt;
            _numberTimer -= dt;
            bool frozen = Frozen;
            if (frozen) _freeze -= dt;
            if (!TraitActive) Flow = Vector2.zero;
            else if (!frozen) _trait.MoveNext();

            player.Tick(dt);
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (!Enemies[i].Alive) continue;
                // 내가 던진 적은 시간이 멈춰도 날아간다
                if (frozen && Enemies[i].ThrownTimer <= 0f) Enemies[i].Hold(); else Enemies[i].Tick(dt);
            }
            if (Endless) BringBackEnemies();
            boss.Tick(dt);
            if (!frozen) spawner.Tick(dt);

            ResolveContacts(dt);
            pellets.Tick(dt);
            bullets.Tick(dt);
            debris.Tick(dt);
            Zones.Tick(this, dt);
            Obstacles.Tick(dt);

            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                if (Enemies[i].Alive) continue;
                Recycle(Enemies[i]);
                Enemies.RemoveAt(i);
            }

            _cleanTimer -= dt;
            if (_cleanTimer <= 0f) { _cleanTimer = 20f; _nextBite.Clear(); }
            UpdateDangerRims();
        }

        // ───────────────────────── 접촉 판정 ─────────────────────────

        void ResolveContacts(float dt)
        {
            var mine = player.Cells;

            // 뒤에서부터 도는 이유: 처리 도중 세포가 죽어서 목록에서 빠질 수 있다
            for (int i = mine.Count - 1; i >= 0; i--)
            {
                if (i >= mine.Count) continue;
                var cell = mine[i];
                for (int e = 0; e < Enemies.Count && cell.Alive; e++)
                    if (Enemies[e].Alive && !Enemies[e].Held) TryContact(cell, Enemies[e], dt);
                for (int b = 0; b < boss.Bodies.Count && cell.Alive; b++)
                    if (boss.Bodies[b].Alive && !boss.Bodies[b].Ghost) TryContact(cell, boss.Bodies[b], dt);
            }

            for (int i = 0; i < Enemies.Count; i++)
            {
                var a = Enemies[i];
                if (!a.Alive || a.Held) continue;
                for (int j = i + 1; j < Enemies.Count; j++)
                {
                    var b = Enemies[j];
                    if (!b.Alive || b.Held || !Touching(a, b, out Vector2 dir, out float overlap)) continue;
                    if (a.ThrownTimer > 0f || b.ThrownTimer > 0f) ThrownHit(a, b, dir);
                    else Separate(a, b, dir, overlap, 9f * dt);
                }
                if (a.ThrownTimer <= 0f || !a.Alive) continue;
                foreach (var body in boss.Bodies)
                    if (body.Alive && !body.Ghost && a.Alive && Touching(a, body, out Vector2 d, out _)) ThrownHit(a, body, d);
            }

            var bodies = boss.Bodies;
            for (int i = 0; i < bodies.Count; i++)
                for (int j = i + 1; j < bodies.Count; j++)
                    if (bodies[i].Alive && bodies[j].Alive && !bodies[i].Ghost && !bodies[j].Ghost && Touching(bodies[i], bodies[j], out Vector2 dir, out float overlap))
                        Separate(bodies[i], bodies[j], dir, overlap, 9f * dt);
        }

        static bool Touching(Cell a, Cell b, out Vector2 dir, out float overlap)
        {
            Vector2 diff = b.Position - a.Position;
            float reach = a.Radius + b.Radius;
            float sqr = diff.sqrMagnitude;
            if (sqr >= reach * reach) { dir = Vector2.zero; overlap = 0f; return false; }
            float d = Mathf.Sqrt(sqr);
            dir = d > 0.001f ? diff / d : Vector2.right;
            overlap = reach - d;
            return true;
        }

        /// <summary>겹친 만큼 서로 밀어낸다. 작은 쪽이 더 많이 밀린다.</summary>
        public static void Separate(Cell a, Cell b, Vector2 dirAtoB, float overlap, float strength)
        {
            float total = a.Size + b.Size + 0.001f;
            float push = overlap * Mathf.Clamp01(strength);
            a.Position -= dirAtoB * (push * b.Size / total);
            b.Position += dirAtoB * (push * a.Size / total);
        }

        void TryContact(PlayerCell mine, EnemyCell enemy, float dt)
        {
            if (!Touching(mine, enemy, out Vector2 dir, out float overlap)) return;

            // 살짝 파고든 채로 버티게 해서 "붙어서 뜯는" 느낌을 만든다
            float allowed = Mathf.Min(mine.Radius, enemy.Radius) * 0.35f;
            if (overlap > allowed) Separate(mine, enemy, dir, overlap - allowed, 14f * dt);

            long key = ((long)mine.Id << 32) | (uint)enemy.Id;
            if (player.Dash.TryHit(mine, enemy))
            {
                // 들이받은 직후에는 잠깐 물리지 않아서 치고 빠질 수 있다
                _nextBite[key] = _clock + Config.biteInterval * 2f;
                DashHit(mine, enemy, dir, mine.Position + dir * mine.Radius);
                return;
            }
            if (enemy is BossCell { Rolling: true }) return;
            if (_nextBite.TryGetValue(key, out float next) && _clock < next) return;
            _nextBite[key] = _clock + Config.biteInterval;

            float ratio = mine.JudgeSize / Mathf.Max(0.01f, enemy.JudgeSize);
            Vector2 point = mine.Position + dir * (mine.Radius - overlap * 0.5f);

            if (ratio >= Config.evenRatio) { Bite(mine, enemy, dir, point, ratio, 1f); return; }
            // 광란하는 세포는 먹을 수 없는 적에게도 한 입 물어뜯고 나서 당한다
            if (mine.Fury > 0f)
            {
                Gnaw(mine, enemy, dir, point);
                if (!mine.Alive || !enemy.Alive) return;
            }
            if (CanDrain(mine, enemy, ratio))
            {
                // 서큐버스: 큰 상대에게 닿아도 먹히지 않고 오히려 빨아들인다. 보스는 빨리는 동안 같이 뜯는다
                Drain(mine, enemy, dir, point, 1f, Config.biteBossMaxPercent);
                if (enemy is BossCell && enemy.Alive && Config.drainBossCounter > 0f) Bite(enemy, mine, -dir, point, 1f / ratio, Config.drainBossCounter / 100f);
            }
            else if (enemy.Sick || Frozen) return;
            else if (1f / Mathf.Max(0.01f, ratio) >= Config.evenRatio) Bite(enemy, mine, -dir, point, 1f / ratio, 1f);
            else Clash(mine, enemy, dir, point);
        }

        /// <summary>서큐버스가 자기보다 큰 상대를 빨아먹을 수 있는지. 너무 크거나, 보스가 덮쳐 오는 중이면 안 된다.</summary>
        bool CanDrain(PlayerCell mine, EnemyCell enemy, float ratio) =>
            ratio * (enemy is BossCell ? Config.drainBossRatio : Config.drainMaxRatio) * mine.Stats.Multiplier(StatType.DrainReach) >= 1f && mine.Stats.Has(StatType.DrainBigger) && !(enemy is BossCell { Attacking: true });

        /// <summary>큰 상대에게서 내 크기에 비례한 만큼만 빨아들인다.</summary>
        void Drain(PlayerCell mine, EnemyCell enemy, Vector2 dir, Vector2 point, float power, float bossPercent)
        {
            float plain = (Config.drainFlat + mine.Size * Config.drainOwnPercent / 100f) * power * (enemy is BossCell ? Config.drainBossMultiplier : 1f);
            float amount = plain * mine.Stats.Get(StatType.DrainBigger) * mine.Stats.Multiplier(StatType.AbsorbPower) * mine.PowerAgainst(enemy);
            // 흡수 배율은 상대를 더 깎기만 한다. 되찾는 크기는 배율을 뺀 양으로 정하고, 흡수 회복량 능력치로만 늘린다
            Absorb(mine, enemy, dir, point, ToBoss(Mathf.Min(amount, enemy.Size * Config.biteMaxPercent / 100f), mine, enemy, bossPercent), plain);
        }

        /// <summary>광란하는 세포가 크기와 상관없이 물어뜯는다. 뜯는 양은 내 크기를 따른다.</summary>
        void Gnaw(PlayerCell mine, EnemyCell enemy, Vector2 dir, Vector2 point)
        {
            float amount = (Config.biteFlat + mine.Size * Config.furyBitePercent / 100f) * mine.Stats.Multiplier(StatType.AbsorbPower) * mine.PowerAgainst(enemy);
            Absorb(mine, enemy, dir, point, ToBoss(Mathf.Min(amount, enemy.Size * Config.biteMaxPercent / 100f), mine, enemy, Config.biteBossMaxPercent));
        }

        /// <summary>상한 살을 먹은 적은 커지지 못하고, 먹은 것보다 더 많이 잃는다.</summary>
        void Poison(PlayerCell flesh, EnemyCell eater, Vector2 point, float taken, float venom)
        {
            eater.Sicken(Config.venomSickSeconds);
            float damage = taken * venom / 100f;
            if (eater is BossCell) damage = Mathf.Min(damage, boss.StartSize * Config.venomBossMaxPercent / 100f);
            else if (eater.Giant) damage = Mathf.Min(damage, eater.BornSize * Config.venomBossMaxPercent / 100f);
            float lost = eater.TakeDamage(damage, flesh);
            if (lost <= 0f) return;
            player.GainXp(eater.XpFor(lost));
            eater.Visual.Flash(VenomColor, 0.2f);
            eater.Visual.Punch(-0.35f);
            pellets.Burst(point, Mathf.Clamp(Mathf.RoundToInt(lost / Config.pelletSize * 0.2f), 1, 8), 6f);
            Feel.Instance.Splash(point, VenomColor, 6, 5f, 0.22f);
            Feel.Instance.Number(eater.Position, "-" + Mathf.CeilToInt(lost), VenomColor, 1f);
        }
        static readonly Color VenomColor = new Color(0.62f, 0.95f, 0.25f);

        /// <summary>
        /// 대쉬로 부딪혔을 때. 먹을 수 있는 상대는 훨씬 세게 뜯고 그대로 뚫고 지나간다.
        /// 너무 큰 상대는 살점만 떼어 내고 튕겨 나온다. 떨어진 살점은 먹이가 된다.
        /// </summary>
        void DashHit(PlayerCell mine, EnemyCell enemy, Vector2 dir, Vector2 point)
        {
            float charge = player.Dash.Power;
            float power = charge * mine.Stats.Multiplier(StatType.DashPower);
            mine.Raise(AbilityTrigger.DashHit, enemy, point, mine.Size);
            if (!enemy.Alive || !mine.Alive) return;
            float ratio = mine.JudgeSize * (1f + Config.dashJudgeBonus / 100f) / Mathf.Max(0.01f, enemy.JudgeSize);
            enemy.Knock += dir * (Config.dashKnock * charge * (enemy.Giant ? 0.3f : 1f));
            Feel.Instance.Play(FeelEvent.DashHit, point, Mathf.Clamp(0.5f + charge * 0.25f, 0.6f, 1.5f), Palette.Paper);

            if (ratio >= Config.evenRatio) { Bite(mine, enemy, dir, point, ratio, power, power); return; }
            if (CanDrain(mine, enemy, ratio)) { Drain(mine, enemy, dir, point, power, Config.dashBossMaxPercent); return; }

            float boost = power * mine.Stats.Multiplier(StatType.AbsorbPower) * mine.PowerAgainst(enemy) * mine.ImpactAt(mine.Velocity.magnitude);
            float damage = mine.Size * Config.dashRamPercent / 100f * boost;
            // 거대 적은 내 크기로는 간지럽지도 않으므로, 처음 크기의 비율로 깎는다. 나뉘어 있으면 나눠서 깎는다
            if (enemy.Giant) damage = Mathf.Max(damage, enemy.BornSize * enemy.Data.ramPercent / 100f * boost / Config.dashAttackMax * Mathf.Min(1f, mine.Size / player.TotalSize * 1.3f));
            else if (enemy is BossCell) damage = Mathf.Max(damage, boss.StartSize * Config.dashBossMinPercent / 100f * BossEase * boost / Config.dashAttackMax * Mathf.Min(1f, mine.Size / player.TotalSize * 1.3f));
            float lost = enemy.TakeDamage(ToBoss(damage, mine, enemy, Config.dashBossMaxPercent), mine);
            enemy.Visual.Punch(-0.4f);
            enemy.Visual.Flash(Color.white, 0.14f);
            if (lost > 0f)
            {
                player.GainXp(enemy.XpFor(lost));
                pellets.Burst(point, Mathf.Clamp(Mathf.RoundToInt(lost / Config.pelletSize * 0.35f), 2, enemy.Giant ? 22 : 14), enemy.Giant ? 11f : 7f);
                Feel.Instance.Number(point, "-" + Mathf.CeilToInt(lost), Palette.Amber, enemy.Giant ? 1.4f : 1.1f);
            }
            mine.Dashing = false;
            mine.Velocity = Vector2.zero;
            mine.Knock = -dir * Config.dashRebound;
            mine.Visual.Punch(-0.35f);
        }

        /// <summary>초반 보스일수록 한 방에 더 많이 깎인다. 몸이 여러 개면 한꺼번에 맞으므로 몸마다 덜 깎인다.</summary>
        public float BossEase => Level.bossEase / Mathf.Sqrt(Mathf.Max(1, boss.Data.bodyCount));

        /// <summary>
        /// 보스가 한 방에 실제로 잃는 양. 처음 크기의 percent%까지는 그대로 들어가고, 넘친 만큼은 덜 들어간다.
        /// 딱 잘라 막지 않으므로 급소나 피해 증가가 보스에게도 언제나 통한다. 보스가 아니면 그대로다.
        /// </summary>
        float ToBoss(float damage, PlayerCell from, EnemyCell victim, float percent) =>
            victim is BossCell ? Soften(damage, boss.StartSize * BossEase, from, percent) : damage;

        float Soften(float damage, float start, PlayerCell from, float percent)
        {
            float line = start * percent / 100f * (from != null ? from.Stats.Multiplier(StatType.BossPower) : 1f);
            return damage <= line || line <= 0f ? damage : line * Mathf.Pow(damage / line, Config.bossSoftness);
        }

        /// <summary>비슷한 크기끼리는 튕겨 나가기만 한다.</summary>
        void Clash(Cell a, Cell b, Vector2 dir, Vector2 point)
        {
            a.Knock -= dir * Config.bumpVictim * 0.7f;
            b.Knock += dir * Config.bumpVictim * 0.7f;
            a.Visual.Punch(-0.2f);
            b.Visual.Punch(-0.2f);
            Feel.Instance.Play(FeelEvent.Clash, point, 1f, Palette.Paper);
        }

        /// <summary>한 번 뜯기. 큰 쪽이 작은 쪽을 조금 흡수하고, 둘 다 살짝 튕긴다.</summary>
        void Bite(Cell attacker, Cell victim, Vector2 dirToVictim, Vector2 point, float ratio, float multiplier, float limitScale = 1f)
        {
            float cap = float.MaxValue;
            float amount = Config.biteFlat
                         + victim.Size * Config.biteVictimPercent / 100f
                         + attacker.Size * Config.biteAttackerPercent / 100f;
            amount *= attacker.Stats.Multiplier(StatType.AbsorbPower) * multiplier;
            if (attacker is PlayerCell mine)
            {
                amount *= mine.PowerAgainst((EnemyCell)victim) * mine.ImpactAt((mine.Velocity + mine.Knock - victim.Velocity).magnitude);
                amount = ToBoss(amount, mine, (EnemyCell)victim, Config.biteBossMaxPercent * limitScale);
            }
            // 거대 적은 내 몸에 비해 너무 커서, 뜯는 양을 내 크기로 막아 두지 않으면 두 입에 죽는다
            else if (attacker is EnemyCell { Giant: true }) cap = Mathf.Min(cap, victim.Size * Config.giantBitePercent / 100f);
            else if (attacker is BossCell) cap = Mathf.Min(cap, victim.Size * Config.bossBitePercent / 100f);

            // 비슷한 크기면 여러 번 뜯어야 하고, 차이가 크면 거의 한입에 먹는다
            float swallow = Mathf.InverseLerp(1f, Mathf.Max(1.1f, 1f + (Config.swallowRatio - 1f) * attacker.Stats.Multiplier(StatType.Swallow)), ratio);
            float limit = Mathf.Min(1f, Mathf.Lerp(Config.biteMaxPercent / 100f, 1f, swallow * swallow) * limitScale);
            Absorb(attacker, victim, dirToVictim, point, Mathf.Min(amount, victim.Size * limit, cap));
        }

        /// <summary>정해진 양을 뜯어 와서 커지고, 튕기고, 감염되고, 연출까지 한다.</summary>
        /// <param name="feed">뜯은 양이 이보다 많아도, 몸이 되는 것은 여기까지다</param>
        void Absorb(Cell attacker, Cell victim, Vector2 dirToVictim, Vector2 point, float amount, float feed = float.MaxValue)
        {
            bool playerAttacks = attacker.Team == Team.Player;
            float infect = victim.Stats.Get(StatType.InfectPower);
            float infectTime = victim.Stats.Get(StatType.InfectDuration);
            float venom = playerAttacks ? 0f : victim.Stats.Get(StatType.Venom);

            float taken = victim.TakeDamage(amount, attacker);
            if (taken <= 0f) return;
            float before = attacker.Size;
            if (venom <= 0f) attacker.Grow(Mathf.Min(taken, feed) * Config.absorbEfficiency * (victim is EnemyCell { Giant: true } ? Config.giantGrowth : 1f));

            float bump = attacker.Stats.Multiplier(StatType.BumpForce);
            victim.Knock += dirToVictim * (Config.bumpVictim * bump * Mathf.Clamp(attacker.Size / Mathf.Max(1f, victim.Size), 0.25f, 1.2f) * (attacker is EnemyCell { Giant: true } ? 3f : 1f));
            attacker.Knock -= dirToVictim * Config.bumpAttacker;
            // 내 세포는 둔해지지 않는다. 물린 채로 빠져나올 수 있어야 하기 때문이다
            if (playerAttacks && !(victim is BossCell)) victim.Stagger = Config.biteStagger;

            if (playerAttacks)
            {
                var enemy = (EnemyCell)victim;
                player.GainXp(enemy.XpFor(taken));
                Feel.Instance.Bite(attacker, victim, point, dirToVictim, taken, true, attacker.Size - before);
                ((PlayerCell)attacker).Freshen();
                ((PlayerCell)attacker).Raise(AbilityTrigger.Bite, enemy, point, taken);
                return;
            }

            // 좀비 세포를 먹으면 먹은 쪽이 감염된다
            if (infect > 0f) ((EnemyCell)attacker).InfectFrom(infect, infectTime);
            if (venom > 0f) Poison((PlayerCell)victim, (EnemyCell)attacker, point, taken, venom);
            Feel.Instance.Bite(attacker, victim, point, dirToVictim, taken, false);
            ((PlayerCell)victim).Raise(AbilityTrigger.Bitten, attacker, point, taken);
        }

        void ThrownHit(EnemyCell a, EnemyCell b, Vector2 dir)
        {
            var thrown = a.ThrownTimer > 0f ? a : b;
            var other = thrown == a ? b : a;
            Vector2 push = thrown == a ? dir : -dir;
            float damage = thrown.ThrownDamage, speed = thrown.Knock.magnitude;
            thrown.ThrownTimer = 0f;
            thrown.Knock *= 0.2f;
            HitByThrow(other, damage, push, thrown.Position, thrown.ThrownBy, speed);
            thrown.TakeDamage(damage * Config.thrownEnemySelfDamage, thrown.ThrownBy);
            if (thrown.Giant) Slam(thrown);
        }

        /// <summary>던져진 적이 아무에게도 안 맞고 바닥에 떨어졌을 때. 던져진 쪽만 다친다.</summary>
        public void LandThrown(EnemyCell thrown)
        {
            Vector2 dir = thrown.Knock.normalized;
            thrown.Knock *= 0.2f;
            HitByThrow(thrown, thrown.ThrownDamage * Config.thrownEnemySelfDamage, dir * 0.3f, thrown.Position, thrown.ThrownBy, 0f);
            if (thrown.Giant) Slam(thrown);
        }

        /// <summary>거대 적이 내리꽂히면 땅이 울려 주변까지 다친다.</summary>
        void Slam(EnemyCell giant)
        {
            float r = giant.Radius + 3.5f;
            Burst(giant.ThrownBy, giant.Position, r, giant.ThrownDamage * 0.5f, 14f, 40f, 1.2f, Palette.Amber, false);
            Feel.Instance.Shockwave(giant.Position, r, Palette.Amber, 0.5f);
            Feel.Instance.Play(FeelEvent.Explode, giant.Position, 1.4f, Palette.Amber);
        }

        /// <summary>던진 물체나 적에 맞았을 때. 깎인 만큼 먹이로 튀어나온다.</summary>
        public void HitByThrow(EnemyCell victim, float damage, Vector2 dir, Vector2 point, PlayerCell by, float speed)
        {
            if (by != null) damage *= by.PowerAgainst(victim) * by.ImpactAt(speed);
            damage = ToBoss(damage, by, victim, Config.throwBossMaxPercent);
            float lost = victim.TakeDamage(damage, by);
            victim.Knock += dir * (victim.Giant || victim is BossCell ? 3f : 11f);
            victim.Visual.Punch(-0.45f);
            victim.Visual.Flash(Color.white, 0.14f);
            player.GainXp(victim.XpFor(lost));
            pellets.Burst(point, Mathf.Clamp(Mathf.RoundToInt(lost / Config.pelletSize * 0.35f), 2, 14), 7f);
            Feel.Instance.ThrowHit(point, lost);
            Feel.Instance.Number(victim.Position, "-" + Mathf.CeilToInt(lost), Palette.Amber, 1.1f);
            if (by != null && by.Alive) by.Raise(AbilityTrigger.ThrowHit, victim, point, lost);
        }

        // ───────────────────────── 특수 능력과 맵 특징이 쓰는 도구 ─────────────────────────

        /// <summary>특수 능력으로 적을 깎는다. 경험치와 숫자 표시까지 하고, 실제로 깎인 양을 돌려준다.</summary>
        public float Hit(PlayerCell from, EnemyCell victim, float damage, Vector2 push, Color color, bool showNumber = true)
        {
            if (!victim.Alive || victim is BossCell { Ghost: true }) return 0f;
            if (from != null) damage *= from.PowerAgainst(victim) * from.Stats.Multiplier(StatType.AbilityPower);
            bool heavy = victim is BossCell || victim.Giant;
            if (heavy)
            {
                float start = victim is BossCell ? boss.StartSize * BossEase : victim.BornSize;
                damage = Soften(damage * Config.abilityBossMultiplier, start, from, Config.abilityBossMaxPercent);
            }
            victim.Knock += push * (heavy ? 0.15f : 1f);
            float lost = victim.TakeDamage(damage, from);
            if (lost <= 0f) return 0f;
            player.GainXp(victim.XpFor(lost));
            if (!showNumber) return lost;
            victim.Visual.Flash(Color.white, 0.1f);
            victim.Visual.Punch(-0.2f);
            // 수십 마리가 한꺼번에 맞을 때 숫자가 화면을 덮지 않게 간격을 둔다
            if (_numberTimer > 0f && !heavy) return lost;
            _numberTimer = 0.03f;
            Feel.Instance.Number(victim.Position, "-" + Mathf.CeilToInt(lost), Color.Lerp(color, Palette.Paper, 0.4f), 0.8f);
            return lost;
        }

        /// <summary>원 안의 적을 전부 깎고 밀어낸다.</summary>
        public void Burst(PlayerCell from, Vector2 center, float radius, float damage, float push, float slowPercent, float slowSeconds, Color color, bool infect)
        {
            ForEnemiesNear(center, radius, enemy =>
            {
                Vector2 away = (enemy.Position - center).normalized;
                if (slowPercent > 0f) enemy.Slow(slowPercent, slowSeconds);
                if (infect && from != null) enemy.InfectFrom(Mathf.Max(4f, from.Stats.Get(StatType.InfectPower)), Mathf.Max(3f, from.Stats.Get(StatType.InfectDuration)));
                Hit(from, enemy, damage, away * push, color);
            });
        }

        /// <summary>맵 함정이나 폭탄. 내 세포와 적을 가리지 않고 크기 비율로 깎는다.</summary>
        public void Blast(Vector2 center, float radius, float hurtPercent, float hurtEnemyPercent, Color color, EnemyCell except)
        {
            Feel.Instance.Shockwave(center, radius, color, 0.4f);
            Feel.Instance.Play(FeelEvent.Explode, center, 0.9f, color);
            for (int i = player.Cells.Count - 1; i >= 0; i--)
            {
                if (i >= player.Cells.Count) continue;
                var cell = player.Cells[i];
                float reach = radius + cell.Radius * 0.6f;
                if ((cell.Position - center).sqrMagnitude < reach * reach) HurtByField(cell, cell.Position - center, hurtPercent);
            }
            ForEnemiesNear(center, radius, enemy =>
            {
                if (enemy == except) return;
                enemy.Knock += (enemy.Position - center).normalized * (enemy.Giant || enemy is BossCell ? 1f : 9f);
                enemy.Visual.Flash(Color.white, 0.14f);
                enemy.TakeDamage(enemy.Size * hurtEnemyPercent / 100f * enemy.HazardScale, null);
            });
        }

        /// <summary>직선에 닿은 것을 전부 깎는다. 번개에 쓴다.</summary>
        public void StrikeLine(Vector2 a, Vector2 b, float halfWidth, float hurtPercent, float hurtEnemyPercent)
        {
            for (int i = player.Cells.Count - 1; i >= 0; i--)
            {
                if (i >= player.Cells.Count) continue;
                var cell = player.Cells[i];
                Vector2 away = cell.Position - ClosestOnLine(a, b, cell.Position);
                if (away.magnitude < halfWidth + cell.Radius * 0.7f) HurtByField(cell, away, hurtPercent);
            }
            ForEnemiesOnLine(a, b, halfWidth, enemy =>
            {
                enemy.Visual.Flash(Color.white, 0.2f);
                enemy.TakeDamage(enemy.Size * hurtEnemyPercent / 100f * enemy.HazardScale, null);
            });
        }

        /// <summary>계속 켜져 있는 광선. 세포마다 every초에 한 번만 데인다.</summary>
        public void Burn(Vector2 a, Vector2 b, float halfWidth, float hurtPercent, float every)
        {
            for (int i = player.Cells.Count - 1; i >= 0; i--)
            {
                if (i >= player.Cells.Count) continue;
                var cell = player.Cells[i];
                Vector2 away = cell.Position - ClosestOnLine(a, b, cell.Position);
                if (away.magnitude < halfWidth + cell.Radius * 0.75f) Scorch(cell, away, hurtPercent, every);
            }
        }

        /// <summary>여러 번 닿아도 every초에 한 번만 다친다.</summary>
        public void Scorch(PlayerCell cell, Vector2 away, float hurtPercent, float every)
        {
            long key = (long)cell.Id << 32;
            if (_nextBite.TryGetValue(key, out float next) && _clock < next) return;
            _nextBite[key] = _clock + every;
            HurtByField(cell, away, hurtPercent);
        }

        void HurtByField(PlayerCell cell, Vector2 away, float percent)
        {
            float lost = cell.TakeDamage(cell.Size * percent / 100f, null);
            if (lost <= 0f) return;
            cell.Knock += away.normalized * 10f;
            Feel.Instance.PlayerHit(cell, cell.Position, away.normalized, lost);
        }

        // ───────────────────────── 보스의 몸 공격과 마지막 폭발 ─────────────────────────

        /// <summary>보스가 내리꽂혔을 때. radius 안쪽은 크게 다치고, 몸에 겹친 나머지는 밀려나기만 한다.</summary>
        public void Crush(BossCell body, float radius, float hurtPercent)
        {
            for (int i = player.Cells.Count - 1; i >= 0; i--)
            {
                if (i >= player.Cells.Count) continue;
                var cell = player.Cells[i];
                Vector2 away = cell.Position - body.Position;
                float gap = away.magnitude;
                if (gap > body.Radius + cell.Radius) continue;
                // 떨어지는 데 깔린 것과 물린 것이 한꺼번에 들어오지 않게 한다
                _nextBite[((long)cell.Id << 32) | (uint)body.Id] = _clock + 0.6f;
                Vector2 dir = gap > 0.01f ? away / gap : Random.insideUnitCircle.normalized;
                if (gap < radius + cell.Radius * 0.5f) HurtByField(cell, dir, hurtPercent);
                if (cell.Alive) cell.Knock += dir * (10f * ViewScale);
            }
        }

        /// <summary>구르는 보스에게 치였는지 본다. 한 번 구를 때 세포마다 한 번만 다친다.</summary>
        public void RunOver(BossCell body, Vector2 dir, float share, float hurtPercent, float every)
        {
            for (int i = player.Cells.Count - 1; i >= 0; i--)
            {
                if (i >= player.Cells.Count) continue;
                var cell = player.Cells[i];
                Vector2 away = cell.Position - body.Position;
                if (away.magnitude > body.Radius * share + cell.Radius * 0.5f) continue;
                Vector2 side = away - dir * Vector2.Dot(away, dir);
                if (side.sqrMagnitude < 0.01f) side = new Vector2(-dir.y, dir.x);
                Scorch(cell, side, hurtPercent, every);
            }
        }

        /// <summary>더 좀비의 세포가 죽으면서 터진다. 크게 자란 몸일수록 크게 터지고, 보스에게는 이 보스전을 시작할 때의 몸에 비해 얼마나 큰 세포였는지로 잰다.</summary>
        public void LastBurst(PlayerCell cell)
        {
            float power = cell.Stats.Get(StatType.LastBurst) / 100f, size = cell.PeakSize;
            float radius = cell.Radius + Config.lastBurstRadius * ViewScale;
            Vector2 at = cell.Position;
            ForEnemiesNear(at, radius, enemy =>
            {
                float damage = size * power;
                if (enemy is BossCell) damage = Mathf.Max(damage, boss.StartSize * Config.lastBurstBossPercent / 100f * power * Mathf.Min(1f, size / Mathf.Max(1f, boss.EntrySize)));
                float lost = enemy.TakeDamage(damage, cell);
                enemy.Knock += (enemy.Position - at).normalized * (enemy is BossCell || enemy.Giant ? 2f : 9f);
                if (lost <= 0f) return;
                player.GainXp(enemy.XpFor(lost));
                enemy.Visual.Flash(Color.white, 0.16f);
                enemy.Visual.Punch(-0.4f);
                Feel.Instance.Number(enemy.Position, "-" + Mathf.CeilToInt(lost), VenomColor, 1.2f);
            });
            Feel.Instance.Shockwave(at, radius, VenomColor, 0.35f);
            Feel.Instance.Play(FeelEvent.Explode, at, 0.8f, VenomColor);
        }

        /// <summary>delay초 뒤 그 자리에 무언가 떨어져 터진다.</summary>
        public void Drop(PlayerCell from, Vector2 at, float radius, float delay, float damage, CellLook look, Color color, int leaveDebris) =>
            StartCoroutine(DropRoutine(from, at, radius * ViewScale, delay, damage, look, color, leaveDebris));

        IEnumerator DropRoutine(PlayerCell from, Vector2 at, float radius, float delay, float damage, CellLook look, Color color, int leaveDebris)
        {
            long key = ++_dropId | (1L << 62);
            Vector2 sky = new Vector2(Random.Range(-0.5f, 0.5f), 1f) * (CameraRig.Instance.HalfHeight * 1.5f);
            for (float t = 0f; t < delay; t += Running ? Time.deltaTime : 0f)
            {
                float k = t / delay;
                WorldDraw.Instance.WarnCircle(at, radius, color, k);
                WorldDraw.Instance.Ball(key, at + sky * (1f - k * k), radius * Mathf.Lerp(0.9f, 0.6f, k), look, 710);
                yield return null;
            }
            if (!Running) yield break;
            Burst(from != null && from.Alive ? from : player.Biggest, at, radius, damage, 9f, 0f, 0f, color, false);
            Feel.Instance.Shockwave(at, radius * 1.3f, color, 0.35f);
            Feel.Instance.Play(FeelEvent.Explode, at, 1.1f, color);
            for (int i = 0; i < leaveDebris; i++) debris.Drop(at, Random.Range(18f, 34f) * ViewScale, look);
        }
        long _dropId;

        static Vector2 ClosestOnLine(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 d = b - a;
            return a + d * Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(0.0001f, d.sqrMagnitude));
        }

        public void ForEachEnemy(Action<EnemyCell> action)
        {
            for (int i = 0; i < Enemies.Count; i++) if (Enemies[i].Alive && !Enemies[i].Held) action(Enemies[i]);
            for (int i = 0; i < boss.Bodies.Count; i++) if (boss.Bodies[i].Alive && !boss.Bodies[i].Ghost) action(boss.Bodies[i]);
        }

        /// <summary>몸이 원에 닿은 모든 적 (보스 포함).</summary>
        public void ForEnemiesNear(Vector2 center, float radius, Action<EnemyCell> action) =>
            ForEachEnemy(enemy => { if ((enemy.Position - center).sqrMagnitude < (radius + enemy.Radius) * (radius + enemy.Radius)) action(enemy); });

        public void ForEnemiesOnLine(Vector2 a, Vector2 b, float halfWidth, Action<EnemyCell> action) =>
            ForEachEnemy(enemy => { if ((ClosestOnLine(a, b, enemy.Position) - enemy.Position).magnitude < halfWidth + enemy.Radius) action(enemy); });

        public EnemyCell NearestEnemy(Vector2 from, float range, Cell except)
        {
            EnemyCell best = null;
            float bestGap = range;
            ForEachEnemy(enemy =>
            {
                if (enemy == except) return;
                float gap = (enemy.Position - from).magnitude - enemy.Radius;
                if (gap < bestGap) { bestGap = gap; best = enemy; }
            });
            return best;
        }

        public EnemyCell RandomEnemyOnScreen()
        {
            EnemyCell found = null;
            int seen = 0;
            ForEachEnemy(enemy => { if (enemy.OnScreen && Random.Range(0, ++seen) == 0) found = enemy; });
            return found;
        }

        /// <summary>주변에 있는 다른 세포 수. 적도 내 다른 세포도 센다.</summary>
        public int CountNear(PlayerCell cell, float range, int max)
        {
            int n = 0;
            for (int i = 0; i < player.Cells.Count && n < max; i++) if (player.Cells[i] != cell && Close(player.Cells[i])) n++;
            for (int i = 0; i < Enemies.Count && n < max; i++) if (Enemies[i].Alive && Close(Enemies[i])) n++;
            for (int i = 0; i < boss.Bodies.Count && n < max; i++) if (boss.Bodies[i].Alive && Close(boss.Bodies[i])) n++;
            return n;

            bool Close(Cell other)
            {
                float reach = cell.Radius + other.Radius + range;
                return (other.Position - cell.Position).sqrMagnitude < reach * reach;
            }
        }

        // ───────────────────────── 적 관리 ─────────────────────────

        public EnemyCell SpawnEnemy(EnemyData data, Vector2 position, float size)
        {
            var enemy = _pool.Count > 0 ? _pool.Pop() : Instantiate(enemyPrefab, cellRoot);
            enemy.gameObject.SetActive(true);
            enemy.Spawn(data, ClampToArena(position, Config.RadiusOf(size)), size);
            Enemies.Add(enemy);
            return enemy;
        }

        public int CountGiants()
        {
            int n = 0;
            for (int i = 0; i < Enemies.Count; i++) if (Enemies[i].Alive && Enemies[i].Giant) n++;
            return n;
        }

        /// <summary>
        /// 무한맵에서 멀리 떨어진 적을 내가 가는 쪽 앞으로 옮긴다. 뒤에 남겨 두면 갈수록 적이 줄어든다.
        /// 한 방향으로 지나가는 적은 옮기지 않고 그대로 보낸다.
        /// </summary>
        void BringBackEnemies()
        {
            float far = CameraRig.Instance.HalfDiagonal + Config.spawnMargin + Config.leaveMargin;
            Vector2 center = FieldCenter;
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (!e.Alive || e.Held || e.ThrownTimer > 0f) continue;
                float limit = far + e.Radius;
                if ((e.Position - center).sqrMagnitude <= limit * limit) continue;
                if (e.Heading != Vector2.zero) { e.RemoveQuietly(); continue; }
                e.Position = spawner.OutsideScreen(e.Radius);
                e.Velocity = e.Knock = Vector2.zero;
            }
        }

        /// <summary>무한맵에서 범위를 벗어난 물체를 반대편으로 넘긴다. 화면 밖에서만 일어나서 보이지 않는다.</summary>
        public bool Wrap(ref Vector2 position)
        {
            if (!Endless) return false;
            Vector2 from = position - FieldCenter;
            float radius = FieldRadius;
            if (from.sqrMagnitude <= radius * radius) return false;
            position = FieldCenter - (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-35f, 35f)) * from.normalized) * (radius * Random.Range(0.93f, 0.99f));
            return true;
        }

        void Recycle(EnemyCell enemy)
        {
            enemy.RemoveQuietly();
            enemy.gameObject.SetActive(false);
            _pool.Push(enemy);
        }

        public void OnEnemyDied(EnemyCell enemy, Cell killer)
        {
            var run = GameFlow.Instance.Run;
            if (run != null) run.kills++;
            pellets.Burst(enemy.Position, enemy.Data.pelletDrop, enemy.Giant ? 14f : 5f);
            if (Random.value * 100f < enemy.Data.ticketChance) pellets.DropTicket(enemy.Position);
            Feel.Instance.Devour(enemy, killer);
            if (enemy.Giant) { if (run != null) run.giants++; Feel.Instance.GiantDied(enemy); }

            if (killer is PlayerCell mine && mine.Alive)
            {
                mine.HealFromKill();
                mine.Raise(AbilityTrigger.Kill, enemy, enemy.Position, enemy.BornSize);
            }
            else if (killer == null && enemy.Infected) player.GainXp(enemy.XpFor(enemy.BornSize * 0.2f));
            if (enemy.Infected && player.Biggest != null && player.Biggest.Alive) player.Biggest.Raise(AbilityTrigger.InfectedDeath, enemy, enemy.Position, enemy.BornSize);
        }

        /// <summary>남은 적과 탄, 장판을 아무 연출 없이 치운다. 라운드가 끝날 때 쓴다.</summary>
        public void RemoveEnemies()
        {
            foreach (var e in Enemies) Recycle(e);
            Enemies.Clear();
            bullets.Clear();
            Zones.Clear();
        }

        /// <summary>보스를 잡으면 남은 적이 나에게서 가까운 순서대로 터져 먹이가 된다.</summary>
        public IEnumerator PopAllEnemies(float seconds)
        {
            bullets.Clear();
            Zones.Clear();
            var left = new List<EnemyCell>();
            foreach (var e in Enemies) if (e.Alive) left.Add(e);
            Vector2 center = player.Center;
            left.Sort((a, b) => (a.Position - center).sqrMagnitude.CompareTo((b.Position - center).sqrMagnitude));
            for (int i = 0; i < left.Count; i++)
            {
                var enemy = left[i];
                if (enemy.Alive)
                {
                    pellets.Burst(enemy.Position, enemy.Data.pelletDrop, 6f);
                    Feel.Instance.Pop(enemy, (float)i / left.Count);
                    enemy.RemoveQuietly();
                }
                if (seconds > 0f) yield return new WaitForSeconds(seconds / left.Count);
            }
        }

        public int CountAlive(EnemyData data)
        {
            int n = 0;
            for (int i = 0; i < Enemies.Count; i++) if (Enemies[i].Alive && Enemies[i].Data == data) n++;
            return n;
        }

        // ───────────────────────── 그 밖 ─────────────────────────

        public Vector2 ClampToArena(Vector2 p, float radius)
        {
            if (Endless) return p;
            float limit = Mathf.Max(0.5f, ArenaRadius - radius);
            return p.sqrMagnitude > limit * limit ? p.normalized * limit : p;
        }

        /// <summary>나보다 큰 적은 테두리로 알려 준다.</summary>
        void UpdateDangerRims()
        {
            var biggest = player.Biggest;
            if (biggest == null) return;
            float judge = biggest.JudgeSize;
            float pulse = 0.55f + Mathf.Sin(Time.time * 6f) * 0.25f;
            Color danger = new Color(1f, 0.16f, 0.12f, pulse), drainable = new Color(1f, 0.25f, 0.65f, pulse);
            for (int i = 0; i < Enemies.Count; i++) Enemies[i].Visual.SetRim(RimOf(Enemies[i], Color.clear));
            foreach (var body in boss.Bodies) body.Visual.SetRim(RimOf(body, Palette.Amber.WithAlpha(0.8f)));

            // 붉은색 = 먹힌다, 분홍색 = 서큐버스가 빨아먹을 수 있다
            Color RimOf(EnemyCell enemy, Color edible) =>
                enemy.JudgeSize <= judge * Config.evenRatio ? edible : CanDrain(biggest, enemy, judge / enemy.JudgeSize) ? drainable : danger;
        }
    }
}
