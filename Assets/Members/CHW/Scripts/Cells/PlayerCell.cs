using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>내 세포 하나. 능력치와 특수 능력은 모든 세포가 똑같이 쓴다.</summary>
    public class PlayerCell : Cell
    {
        class SpeedBuff { public object key; public float percent, timer; }

        public float SplitTimer { get; set; }
        /// <summary>지금 대쉬로 날아가는 중인지. 큰 적을 들이받으면 이 세포만 멈춘다.</summary>
        public bool Dashing { get; set; }
        /// <summary>나뉘거나 되살아난 뒤로 가장 컸던 크기.</summary>
        public float PeakSize { get; private set; }
        /// <summary>혼자일 때 크기 보너스. 지금 크기에 이미 곱해져 있는 배수.</summary>
        public float Solo { get; private set; } = 1f;

        public static readonly Color Rim = Palette.Paper.WithAlpha(0.9f);
        static readonly Color FuryRim = new Color(1f, 0.45f, 0.1f, 1f);

        readonly List<CellAbility> _abilities = new List<CellAbility>();
        readonly Dictionary<CellAbility, float> _timers = new Dictionary<CellAbility, float>();
        readonly Dictionary<CellAbility, float> _ready = new Dictionary<CellAbility, float>();
        readonly List<SpeedBuff> _buffs = new List<SpeedBuff>();
        PlayerController _owner;
        float _lost;

        /// <summary>광란이 끝날 때까지 남은 시간.</summary>
        public float Fury { get; private set; }
        /// <summary>방금 준 피해가 급소에 맞았는지.</summary>
        public bool Crit { get; private set; }
        public bool CanSplit => SplitTimer <= 0f && Size >= Stats.Get(StatType.SplitSize, Config.splitMinSize);
        /// <summary>서큐버스는 바닥 먹이를 못 먹고, 부딪혀서만 회복한다.</summary>
        public bool CanEatPellets => !Stats.Has(StatType.PelletBlock);

        /// <summary>능력치와 특수 능력을 전부 더한 이동 속도.</summary>
        public float MoveSpeed
        {
            get
            {
                float extra = Fury > 0f ? Config.furySpeed : 0f;
                for (int i = 0; i < _buffs.Count; i++) extra += _buffs[i].percent;
                for (int i = 0; i < _abilities.Count; i++) if (Usable(_abilities[i])) extra += _abilities[i].SpeedPercent(this);
                return Config.SpeedOf(Size, Stats.Multiplier(StatType.SizeSlow)) * (Stats.Multiplier(StatType.MoveSpeed) + extra / 100f);
            }
        }

        public void Spawn(PlayerController owner, Vector2 position, float size)
        {
            _owner = owner;
            Team = Team.Player;
            _timers.Clear();
            _ready.Clear();
            _buffs.Clear();
            _lost = 0f;
            Solo = 1f;
            SplitTimer = Fury = 0f;
            _fresh = _rotBeat = 0f;
            Dashing = Crit = false;
            visual.Setup(owner.Look, 1f, owner.CellColor, 500);
            Init(position, size);
            PeakSize = size;
            visual.SetRim(Rim);
            Rebuild();
        }

        /// <summary>공유 능력치와 특수 능력을 다시 받아 온다. 노드나 DNA를 얻으면 부른다.</summary>
        public void Rebuild()
        {
            Stats.Clear();
            Stats.Add(_owner.SharedStats);
            _abilities.Clear();
            _abilities.AddRange(_owner.SharedAbilities);
            visual.SetLook(_owner.Look, _owner.CellColor);
        }

        public override void Tick(float dt)
        {
            SplitTimer -= dt;
            if (Fury > 0f && (Fury -= dt) <= 0f) visual.SetRim(Rim);
            _fresh -= dt;
            RefreshSolo(_owner.Cells.Count == 1);

            float regen = Stats.Get(StatType.SizeRegen) * dt / _owner.Cells.Count;
            float recover = Mathf.Min(_lost, PeakSize * Stats.Get(StatType.Recover) / 100f * dt);
            _lost -= recover;
            if (regen + recover > 0f) SetSize(Size + Mathf.Min(regen + recover, _owner.RoomToGrow));
            PeakSize = Mathf.Max(PeakSize, Size);

            for (int i = _buffs.Count - 1; i >= 0; i--)
                if ((_buffs[i].timer -= dt) <= 0f) _buffs.RemoveAt(i);

            for (int i = 0; i < _abilities.Count && Alive; i++)
            {
                var ability = _abilities[i];
                if (!Usable(ability)) continue;
                ability.Tick(this, dt);
                if (ability.interval <= 0f) continue;
                _timers.TryGetValue(ability, out float t);
                t += dt;
                if (t >= ability.interval)
                {
                    t = 0f;
                    ability.On(new AbilityEvent { trigger = AbilityTrigger.Interval, cell = this, at = Position });
                }
                _timers[ability] = t;
            }

            base.Tick(dt);
        }

        /// <summary>세포가 하나뿐일 때만 커지는 능력. 나뉘기 직전에 false로 부르면 원래 크기로 돌아간다.</summary>
        public void RefreshSolo(bool alone)
        {
            float want = alone ? 1f + Mathf.Max(0f, Stats.Get(StatType.SoloSize)) / 100f : 1f;
            if (Mathf.Approximately(want, Solo)) return;
            SetSize(Size * want / Solo);
            PeakSize *= want / Solo;
            if (want > Solo) visual.Punch(0.4f);
            Solo = want;
        }

        /// <summary>나뉘거나 합쳐진 뒤에 지금 크기를 새 기준으로 삼는다.</summary>
        public void ResetPeak()
        {
            PeakSize = Size;
            _lost = 0f;
        }

        bool Usable(CellAbility ability) => ability != null && (!ability.onlyBiggest || _owner.Biggest == null || _owner.Biggest == this);

        /// <summary>무슨 일이 일어났는지 내 특수 능력들에게 알린다.</summary>
        public void Raise(AbilityTrigger trigger, Cell other, Vector2 at, float amount)
        {
            var e = new AbilityEvent { trigger = trigger, cell = this, other = other, at = at, amount = amount };
            for (int i = 0; i < _abilities.Count; i++) if (Usable(_abilities[i])) _abilities[i].On(e);
        }

        /// <summary>쉬는 시간이 끝났으면 true를 돌려주고 다시 쉬기 시작한다.</summary>
        public bool TryUse(CellAbility ability, float cooldown)
        {
            float now = CellWorld.Instance.Clock;
            if (_ready.TryGetValue(ability, out float at) && now < at) return false;
            _ready[ability] = now + cooldown;
            return true;
        }

        /// <summary>잠깐 빨라진다. 같은 능력은 겹치지 않고 시간만 다시 찬다.</summary>
        public void Boost(object key, float percent, float seconds)
        {
            foreach (var b in _buffs) if (b.key == key) { b.percent = percent; b.timer = seconds; return; }
            _buffs.Add(new SpeedBuff { key = key, percent = percent, timer = seconds });
        }

        /// <summary>갓 나뉘거나 태어난 세포가 잠깐 미쳐 날뛴다. 더 빠르고 세지고, 자기보다 큰 적도 물어뜯는다.</summary>
        public void Enrage()
        {
            float seconds = Stats.Get(StatType.FuryTime);
            if (seconds <= 0f || !Stats.Has(StatType.FuryPower)) return;
            Fury = Mathf.Max(Fury, seconds);
            visual.SetRim(FuryRim);
        }

        /// <summary>보스의 살점을 먹는다. 이 보스전에 들어올 때보다 정해진 만큼까지만 커진다.</summary>
        public void Feast(float amount)
        {
            float growth = Stats.Multiplier(StatType.GrowthGain);
            float room = CellWorld.Instance.Boss.EntrySize * (1f + CellWorld.Instance.Config.fleshOvergrow / 100f * growth) - _owner.TotalSize;
            amount = Mathf.Min(amount * growth, room, _owner.RoomToGrow);
            if (amount > 0f) SetSize(Size + amount);
        }

        float _fresh, _rotBeat;
        static readonly Color RotColor = new Color(0.55f, 0.72f, 0.28f);

        /// <summary>방금 뜯어 먹었다. 잠깐 썩지 않는다.</summary>
        public void Freshen() => _fresh = Config.rotFresh;

        /// <summary>나뉘어 있는 더 좀비의 세포가 썩어 줄어든다. 합쳐도 썩은 만큼은 돌아오지 않는다.</summary>
        public void Decay(float percentPerSecond, float dt)
        {
            if (!Alive || Shielded || _fresh > 0f) return;
            SetSize(Size - PeakSize * percentPerSecond / 100f * dt);
            if ((_rotBeat -= dt) <= 0f)
            {
                _rotBeat = 0.45f;
                Feel.Instance.Splash(Position + Random.insideUnitCircle * (Radius * 0.7f), RotColor, 2, 2.2f, 0.18f);
            }
            if (Size < Config.deathSize && !Survive()) Die(null);
        }

        /// <summary>적을 끝장냈을 때 잃은 크기를 되찾는다.</summary>
        public void HealFromKill()
        {
            float heal = Mathf.Min(_lost, PeakSize * Stats.Get(StatType.KillHeal) / 100f, _owner.RoomToGrow);
            if (heal <= 0f) return;
            _lost -= heal;
            SetSize(Size + heal);
        }

        /// <summary>이 상대에게 주는 피해 배율. 조건부 능력, 광란, 급소, 보스 피해 능력치를 합친다.</summary>
        public float PowerAgainst(EnemyCell victim)
        {
            float extra = Fury > 0f ? Stats.Get(StatType.FuryPower) : 0f;
            float critChance = Stats.Get(StatType.CritChance);
            Crit = critChance > 0f && Random.value * 100f < critChance;
            for (int i = 0; i < _abilities.Count; i++) if (Usable(_abilities[i])) extra += _abilities[i].PowerPercent(this, victim);
            return Mathf.Max(0.1f, 1f + extra / 100f) * (Crit ? Config.critPower * Stats.Multiplier(StatType.CritPower) : 1f) * (victim is BossCell || victim.Giant ? Stats.Multiplier(StatType.BossPower) : 1f);
        }

        /// <summary>부딪힌 빠르기에 따른 피해 배율.</summary>
        public float ImpactAt(float speed)
        {
            float m = 1f;
            for (int i = 0; i < _abilities.Count; i++) if (Usable(_abilities[i])) m *= _abilities[i].ImpactMultiplier(speed);
            return m;
        }

        /// <summary>보통은 클수록 덜 커진다. 잘게 나눠서 먹고 다시 합치는 꼼수를 막으려고 전체 크기로 잰다. 최대 크기가 정해진 서큐버스는 잃은 만큼만 되찾는다.</summary>
        protected override float GainFrom(float amount)
        {
            amount *= CellWorld.Instance.Level.growth / 100f;
            return _owner.SizeLimit > 0f
                ? Mathf.Min(amount * Config.drainHealPercent / 100f * Stats.Multiplier(StatType.DrainHeal), _owner.RoomToGrow)
                : amount * Config.GrowthAt(_owner.TotalSize);
        }

        /// <summary>맵을 깰수록 무엇에 맞든 더 아프다. 다만 난이도 때문에 한 방에 죽지는 않는다.</summary>
        protected override float Harden(float amount) =>
            Mathf.Max(amount, Mathf.Min(amount * (1f + (CellWorld.Instance.Boss.Active ? CellWorld.Instance.Level.bossDamage : CellWorld.Instance.Level.damage) / 100f), Size * CellWorld.Instance.Level.hitMaxPercent / 100f));

        /// <summary>굶어서 줄어든다. 맞은 게 아니므로 피해 감소도, 맞았을 때 터지는 능력도 통하지 않는다.</summary>
        public void Starve(float amount)
        {
            if (!Alive || Shielded || amount <= 0f) return;
            amount = Mathf.Min(amount, Size);
            SetSize(Size - amount);
            Feel.Instance.ZoneTick(this, amount, _owner.CellColor);
            if (Size < Config.deathSize && !Survive()) Die(null);
        }

        protected override bool Dodges()
        {
            float chance = Mathf.Min(Config.maxDodge, Stats.Get(StatType.Dodge));
            if (chance <= 0f || Random.value * 100f >= chance) return false;
            Feel.Instance.Dodged(this);
            return true;
        }

        protected override void OnLostSize(float amount, Cell from)
        {
            _lost = Mathf.Min(PeakSize, _lost + amount);
            Raise(AbilityTrigger.Damaged, from, Position, amount);
        }

        protected override bool Survive()
        {
            for (int i = 0; i < _abilities.Count; i++)
                if (Usable(_abilities[i]) && _abilities[i].PreventDeath(this)) return true;
            return false;
        }

        protected override void Die(Cell killer)
        {
            Alive = false;
            Raise(AbilityTrigger.Death, killer, Position, PeakSize);
            if (Stats.Has(StatType.LastBurst)) CellWorld.Instance.LastBurst(this);
            _owner.OnCellDied(this, killer);
        }

        /// <summary>합쳐질 때 부르는 제거. 죽음 효과는 없다.</summary>
        public void RemoveQuietly() => Alive = false;
    }
}
