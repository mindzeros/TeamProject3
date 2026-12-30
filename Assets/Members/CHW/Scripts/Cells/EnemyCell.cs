using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>일반 적. 큰 세포는 피하고 작은 세포는 쫓는다. 종류마다 다른 행동은 EnemyTrait가 맡는다.</summary>
    public class EnemyCell : Cell
    {
        public EnemyData Data { get; private set; }
        /// <summary>적혈구에게 잡혀 있는 동안 true.</summary>
        public bool Held { get; set; }
        /// <summary>던져져서 날아가는 남은 시간.</summary>
        public float ThrownTimer { get; set; }
        public float ThrownDamage { get; set; }
        /// <summary>이 적을 던진 내 세포.</summary>
        public PlayerCell ThrownBy { get; set; }

        /// <summary>상한 살을 먹고 속이 뒤집힌 상태. 그동안은 아무것도 물지 못한다.</summary>
        public bool Sick => _sick > 0f;
        float _sick;
        public void Sicken(float seconds) => _sick = Mathf.Max(_sick, seconds);

        /// <summary>내 세포보다 훨씬 큰 적. 던지거나 끌어당길 수 없다.</summary>
        public bool Giant => Data != null && Data.giant;
        /// <summary>감염과 맵 함정처럼 크기 비율로 깎는 피해가 통하는 정도.</summary>
        public float HazardScale => this is BossCell ? 0.12f : Giant ? 0.3f : 1f;
        public bool OnScreen => (Position - CameraRig.Instance.Position).magnitude - Radius < CameraRig.Instance.HalfDiagonal;
        /// <summary>화면을 가로질러 지나가기만 하는 적의 방향. 없으면 0.</summary>
        public Vector2 Heading { get; private set; }

        readonly List<TraitMemory> _memory = new List<TraitMemory>();
        Vector2 _wander;
        float _wanderTimer, _brake, _rush, _rushTimer;
        float _wither, _witherTimer, _witherReturn;

        /// <summary>통째로 먹었을 때의 경험치.</summary>
        protected virtual float TotalXp => Data.xp;
        /// <summary>lost만큼 뜯었을 때 얻는 경험치. 크기와 상관없이 비율로 계산해서, 뒤로 가도 경험치가 폭발하지 않는다.</summary>
        public float XpFor(float lost) => TotalXp * Mathf.Clamp01(lost / BornSize);

        public virtual string DisplayName => Data != null ? Data.displayName : "";

        public void Spawn(EnemyData data, Vector2 position, float size)
        {
            Data = data;
            Team = Team.Enemy;
            ResetState();
            Stats.Clear();
            Stats.Add(data.stats);
            visual.Setup(data.look, data.visualScale, data.glow, data.giant ? 80 : 100);
            Init(position, size);

            _memory.Clear();
            foreach (var trait in data.traits)
            {
                var m = new TraitMemory();
                _memory.Add(m);
                if (trait != null) trait.Begin(this, m);
            }
            if (data.drift) Head(CameraRig.Instance.Position + Random.insideUnitCircle * (CameraRig.Instance.HalfHeight * 0.5f) - position);
        }

        protected void ResetState()
        {
            Held = false;
            _sick = 0f;
            ThrownTimer = 0f;
            ThrownBy = null;
            Heading = Vector2.zero;
            _brake = _rush = _rushTimer = _wander.x = _wander.y = _wanderTimer = 0f;
            _wither = _witherTimer = _witherReturn = 0f;
        }

        /// <summary>이 방향으로 곧장 지나간다.</summary>
        public void Head(Vector2 dir) => Heading = dir.normalized;
        /// <summary>잠깐 제자리에 멈춘다.</summary>
        public void Brake(float seconds) => _brake = Mathf.Max(_brake, seconds);
        /// <summary>잠깐 빨라진다.</summary>
        public void Rush(float percent, float seconds) { _rush = percent; _rushTimer = seconds; }

        /// <summary>감염시킨다. 보스와 거대 적에게는 덜 통한다.</summary>
        public void InfectFrom(float percent, float seconds)
        {
            if (this is BossCell || Giant) percent *= Config.infectBossMultiplier;
            if (this is BossCell) percent *= CellWorld.Instance.BossEase;
            Infect(percent, seconds);
        }

        /// <summary>보스와 거대 적은 절반만 느려진다.</summary>
        public override void Slow(float percent, float seconds) => base.Slow(percent * SlowShare, seconds);
        protected override float SlowShare => this is BossCell || Giant ? 0.5f : 1f;

        /// <summary>잠시 쪼그라들었다가 returnSeconds에 걸쳐 되돌아온다. 이미 쪼그라든 상태면 아무 일도 없다.</summary>
        public void Wither(float percent, float seconds, float returnSeconds)
        {
            if (_wither > 0f || !Alive) return;
            _wither = Size * percent / 100f;
            _witherTimer = seconds;
            _witherReturn = _wither / Mathf.Max(0.1f, returnSeconds);
            SetSize(Size - _wither);
            visual.Punch(-0.6f);
            visual.Flash(new Color(0.7f, 0.45f, 1f), 0.4f);
            if (Size < Config.deathSize) Die(null);
        }

        void TickWither(float dt)
        {
            if (_wither <= 0f || (_witherTimer -= dt) > 0f) return;
            float back = Mathf.Min(_wither, _witherReturn * dt);
            _wither -= back;
            SetSize(Size + back);
        }

        /// <summary>시간이 멈춘 동안. 제자리에 굳어 있고 아무것도 하지 않는다.</summary>
        public void Hold()
        {
            transform.position = Position;
            visual.SetVelocity(Vector2.zero);
        }

        public override void Tick(float dt)
        {
            _sick -= dt;
            if (Held)
            {
                transform.position = Position;
                return;
            }
            _brake -= dt;
            _rushTimer -= dt;
            TickWither(dt);
            if (ThrownTimer > 0f)
            {
                ThrownTimer -= dt;
                if (ThrownTimer <= 0f) CellWorld.Instance.LandThrown(this);
            }
            else
            {
                Vector2 want = _brake > 0f ? Vector2.zero : Steer(dt) * (_rushTimer > 0f ? 1f + _rush / 100f : 1f);
                Velocity = Vector2.Lerp(Velocity, want, 1f - Mathf.Exp((_brake > 0f ? -9f : -4f) * dt));
                TickTraits(dt);
            }
            if (Alive) base.Tick(dt);
        }

        protected virtual void TickTraits(float dt)
        {
            // 메인 화면에서는 떠다니기만 한다
            if (GameFlow.Instance.State == GameState.Title) return;
            for (int i = 0; i < _memory.Count && Alive; i++)
                if (Data.traits[i] != null) Data.traits[i].Tick(this, _memory[i], dt);
        }

        protected virtual Vector2 Steer(float dt)
        {
            float speed = (Data.ignoreSizeSlow ? Config.baseMoveSpeed : Config.SpeedOf(Size)) * Data.speed * Stats.Multiplier(StatType.MoveSpeed) * (1f + CellWorld.Instance.Level.enemySpeed / 100f);
            if (Heading != Vector2.zero) return Heading * speed;
            var target = CellWorld.Instance.Player.Nearest(Position, out float distance);

            if (target != null && distance - target.Radius - Radius < Data.sight)
            {
                Vector2 to = (target.Position - Position).normalized;
                if (Data.keepDistance > 0f)
                {
                    // 거리를 유지하면서 옆으로 돈다
                    float gap = distance - target.Radius - Radius - Data.keepDistance;
                    Vector2 side = new Vector2(-to.y, to.x) * (Id % 2 == 0 ? 1f : -1f);
                    return (to * Mathf.Clamp(gap * 0.6f, -1.2f, 1f) + side * 0.7f).normalized * speed;
                }
                if (JudgeSize > target.JudgeSize * Config.evenRatio && Data.chase) return to * speed;
                if (target.JudgeSize > JudgeSize * Config.evenRatio && Data.flee) return (-to + _wander * 0.5f).normalized * speed;
            }

            _wanderTimer -= dt;
            if (_wanderTimer <= 0f)
            {
                _wanderTimer = Random.Range(1f, 2.6f);
                Vector2 home = target != null ? (target.Position - Position).normalized * 0.6f : Vector2.zero;
                _wander = (Random.insideUnitCircle.normalized + home).normalized;
            }
            return _wander * speed * 0.55f;
        }

        protected override float FlowScale => Giant ? 0.3f : 1f;
        protected override bool BlockedByPillars => !Giant && Heading == Vector2.zero;

        protected override void OnInfectTick(float lost)
        {
            base.OnInfectTick(lost);
            CellWorld.Instance.Player.GainXp(XpFor(lost));
        }

        protected override void Die(Cell killer)
        {
            Alive = false;
            for (int i = 0; i < _memory.Count; i++) if (Data.traits[i] != null) Data.traits[i].OnDeath(this, killer);
            CellWorld.Instance.OnEnemyDied(this, killer);
        }

        /// <summary>연출 없이 치워질 때.</summary>
        public void RemoveQuietly() => Alive = false;
    }
}
