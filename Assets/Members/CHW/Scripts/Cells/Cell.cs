using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 내 세포, 적, 보스의 공통 부분. 크기가 곧 체력이다.
    /// 접촉 판정은 CellWorld가 한꺼번에 처리하고, 여기서는 크기와 움직임만 다룬다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public abstract class Cell : MonoBehaviour
    {
        [SerializeField] protected CellVisual visual;

        static int _nextId;

        public int Id { get; private set; }
        public Team Team { get; protected set; }
        public float Size { get; private set; }
        public float Radius { get; private set; }
        /// <summary>나타날 때의 크기.</summary>
        public float BornSize { get; private set; }
        public bool Alive { get; protected set; }
        public Vector2 Position { get; set; }
        public Vector2 Velocity { get; set; }
        /// <summary>부딪히거나 던져져서 생긴 속도. 저절로 줄어든다.</summary>
        public Vector2 Knock { get; set; }
        /// <summary>뜯긴 직후 잠깐 둔해지는 시간.</summary>
        public float Stagger { get; set; }
        public readonly StatSheet Stats = new StatSheet();
        public CellVisual Visual => visual;

        protected GameConfig Config => CellWorld.Instance.Config;

        float _infectPercent, _infectTimer, _infectTick, _slowPercent, _slowTimer, _shield;
        public bool Infected => _infectTimer > 0f;
        public bool Slowed => _slowTimer > 0f || _auras.Count > 0;

        struct SlowAura { public object from; public float percent, left; }
        readonly System.Collections.Generic.List<SlowAura> _auras = new System.Collections.Generic.List<SlowAura>();
        public bool Shielded => _shield > 0f;

        /// <summary>누가 더 큰지 비교할 때 쓰는 크기.</summary>
        public float JudgeSize => Size * Stats.Multiplier(StatType.JudgeSize);

        protected void Init(Vector2 position, float size)
        {
            Id = ++_nextId;
            Alive = true;
            Position = position;
            Velocity = Knock = Vector2.zero;
            Stagger = 0f;
            _infectPercent = _infectTimer = _slowPercent = _slowTimer = _shield = 0f;
            _auras.Clear();
            transform.position = position;
            BornSize = Mathf.Max(1f, size);
            SetSize(size);
        }

        public void SetSize(float size)
        {
            Size = Mathf.Max(0f, size);
            Radius = Config.RadiusOf(Size);
            visual.SetRadius(Radius);
        }

        /// <summary>먹어서 커진다. 성장량 능력치가 적용된다.</summary>
        public void Grow(float amount)
        {
            if (Alive && amount > 0f) SetSize(Size + GainFrom(amount * Stats.Multiplier(StatType.GrowthGain)));
        }

        /// <summary>먹은 양 중에서 실제로 크기가 되는 양.</summary>
        protected virtual float GainFrom(float amount) => amount;

        /// <summary>크기를 잃는다. 피해 감소가 적용되고, 실제로 잃은 양을 돌려준다.</summary>
        public float TakeDamage(float amount, Cell from)
        {
            if (!Alive || amount <= 0f || Shielded || Dodges()) return 0f;
            float resist = Mathf.Clamp(Stats.Get(StatType.DamageResist), -200f, Config.maxDamageResist);
            float lost = Mathf.Min(Size, Harden(amount) * (1f - resist / 100f));
            SetSize(Size - lost);
            OnLostSize(lost, from);
            if (Alive && Size < Config.deathSize && !Survive()) Die(from);
            return lost;
        }

        /// <summary>이번 피해를 통째로 피했으면 true.</summary>
        protected virtual bool Dodges() => false;

        /// <summary>난이도에 따라 커진 피해.</summary>
        protected virtual float Harden(float amount) => amount;

        /// <summary>죽을 만큼 작아졌을 때 되살아나면 true.</summary>
        protected virtual bool Survive() => false;

        /// <summary>피해 감소를 무시하고 줄어든다. 보스가 탄을 쏠 때의 대가에 쓴다.</summary>
        public void Shrink(float amount, float floor)
        {
            if (Size <= floor) return;
            SetSize(Mathf.Max(floor, Size - amount));
        }

        /// <summary>좀비 감염. 이미 걸려 있으면 더 센 값으로 바뀌고 시간이 다시 찬다.</summary>
        public void Infect(float percentPerSecond, float seconds)
        {
            if (!Alive || Shielded) return;
            if (!Infected) _infectTick = 0.4f;
            _infectPercent = Mathf.Max(Infected ? _infectPercent : 0f, percentPerSecond);
            _infectTimer = Mathf.Max(_infectTimer, seconds);
            visual.SetInfected(true);
            Feel.Instance.Play(FeelEvent.Infect, Position, 1f, new Color(0.55f, 1f, 0.25f));
        }

        /// <summary>느려진다. 여러 개가 겹치면 가장 센 것만 남는다.</summary>
        public virtual void Slow(float percent, float seconds)
        {
            if (!Alive || percent <= 0f) return;
            if (_slowTimer > 0f && percent < _slowPercent) return;
            _slowTimer = percent > _slowPercent || _slowTimer <= 0f ? seconds : Mathf.Max(_slowTimer, seconds);
            _slowPercent = percent;
        }

        /// <summary>둘레에 퍼진 기운 때문에 느려진다. 서로 다른 기운은 겹친다: 20%와 25%가 겹치면 40%.</summary>
        public void SlowBy(object from, float percent, float seconds)
        {
            if (!Alive || percent <= 0f) return;
            var aura = new SlowAura { from = from, percent = percent * SlowShare, left = seconds };
            for (int i = 0; i < _auras.Count; i++) if (_auras[i].from == from) { _auras[i] = aura; return; }
            _auras.Add(aura);
        }

        /// <summary>느려지는 효과가 통하는 정도.</summary>
        protected virtual float SlowShare => 1f;

        /// <summary>잠깐 아무 피해도 입지 않는다.</summary>
        public void Shield(float seconds) => _shield = Mathf.Max(_shield, seconds);

        public virtual void Tick(float dt)
        {
            TickInfection(dt);
            if (!Alive) return;

            Stagger -= dt;
            _shield -= dt;
            _slowTimer -= dt;
            float slow = _slowTimer > 0f ? 1f - Mathf.Min(95f, _slowPercent) / 100f : 1f;
            for (int i = _auras.Count - 1; i >= 0; i--)
            {
                var aura = _auras[i];
                slow *= 1f - Mathf.Min(95f, aura.percent) / 100f;
                if ((aura.left -= dt) <= 0f) _auras.RemoveAt(i); else _auras[i] = aura;
            }
            slow = Mathf.Max(0.15f, slow);
            var world = CellWorld.Instance;
            Position += (Velocity * ((Stagger > 0f ? 0.35f : 1f) * slow) + Knock + world.Flow * FlowScale) * dt;
            Knock = Vector2.Lerp(Knock, Vector2.zero, 1f - Mathf.Exp(-5f * dt));
            Position = world.ClampToArena(Position, Radius);
            if (BlockedByPillars) Position = world.Obstacles.PushOut(Position, Radius * 0.9f);
            transform.position = Position;
            visual.SetVelocity(Velocity * slow + Knock);
        }

        /// <summary>물결에 떠밀리는 정도.</summary>
        protected virtual float FlowScale => 1f;
        protected virtual bool BlockedByPillars => true;

        void TickInfection(float dt)
        {
            if (_infectTimer <= 0f) return;
            _infectTimer -= dt;
            _infectTick -= dt;
            if (_infectTick <= 0f)
            {
                const float step = 0.5f;
                _infectTick += step;
                float lost = TakeDamage(Size * _infectPercent / 100f * step, null);
                if (lost > 0f) OnInfectTick(lost);
            }
            if (_infectTimer <= 0f) visual.SetInfected(false);
        }

        protected virtual void OnInfectTick(float lost) => Feel.Instance.InfectTick(this, lost);

        protected virtual void OnLostSize(float amount, Cell from) { }

        protected abstract void Die(Cell killer);
    }
}
