using UnityEngine;

namespace CellGame
{
    /// <summary>보스의 몸 하나. 군체 보스는 이 세포가 여러 개다. 패턴은 BossController가 돌린다.</summary>
    public class BossCell : EnemyCell
    {
        BossController _boss;

        /// <summary>패턴이 직접 움직이는 동안 켠다. 켜져 있으면 스스로 쫓아가지 않는다.</summary>
        public bool Scripted { get; set; }
        public Vector2 ScriptedVelocity { get; set; }
        /// <summary>순간이동 중이라 닿지 않는 상태.</summary>
        public bool Ghost { get; set; }
        /// <summary>굴러 지나가는 중. 이때는 물지 않고 깔아뭉갠다 (CellWorld.RunOver).</summary>
        public bool Rolling { get; set; }

        /// <summary>무한맵에서 내 세포가 화면 밖으로 달아난 상태.</summary>
        public bool LeftBehind => CellWorld.Instance.Endless && (Position - CameraRig.Instance.Position).magnitude - Radius > CameraRig.Instance.HalfHeight;

        /// <summary>공격하는 중인지. 이때 부딪히면 서큐버스도 빨아먹지 못하고 그대로 맞는다.</summary>
        public bool Attacking => Time.time < _attackUntil;
        float _attackUntil;
        /// <summary>패턴이 몸으로 덮치는 동안 부른다.</summary>
        public void Strike(float seconds) => _attackUntil = Time.time + seconds;

        protected override float TotalXp => _boss.Data.xp / Mathf.Max(1, _boss.Data.bodyCount);
        public override string DisplayName => _boss.Data.displayName;

        public void Spawn(BossController boss, Vector2 position, float size)
        {
            _boss = boss;
            Team = Team.Enemy;
            ResetState();
            Scripted = Ghost = Rolling = false;
            _attackUntil = 0f;
            Stats.Clear();
            Stats.Add(boss.Data.stats);
            visual.Setup(boss.Data.look, boss.Data.visualScale, boss.Data.glow, 300);
            Init(position, size);
        }

        protected override void TickTraits(float dt)
        {
            var target = CellWorld.Instance.Player.Nearest(Position, out float distance);
            if (target != null) visual.LookAt((target.Position - Position) / Mathf.Max(1f, distance) * Mathf.Clamp01(distance / (Radius * 2.5f)));
        }
        protected override float Harden(float amount) => _boss.Endure(amount);

        /// <summary>난이도 때문에 더 뜯어 간 만큼은 되찾지 못한다.</summary>
        protected override float GainFrom(float amount) => _boss.Tired ? 0f : amount / (1f + CellWorld.Instance.Level.bossDamage / 100f);
        protected override void OnLostSize(float amount, Cell from) => _boss.Shed(this, amount);
        protected override float FlowScale => 0f;
        protected override bool BlockedByPillars => false;

        protected override Vector2 Steer(float dt)
        {
            var target = CellWorld.Instance.Player.Nearest(Position, out _);
            // 벽이 없어도 도망만 다닐 수는 없게, 화면 밖으로 밀려난 보스는 빠르게 따라붙는다. 돌진하거나 사라진 동안은 그대로 둔다
            bool busy = Ghost || (Scripted && ScriptedVelocity != Vector2.zero);
            if (target != null && !busy && LeftBehind) return (target.Position - Position).normalized * (CameraRig.Instance.HalfHeight * 2f * Config.bossCatchUp);
            if (Scripted) return ScriptedVelocity;
            if (target == null) return Vector2.zero;
            Vector2 to = (target.Position - Position).normalized;
            Vector2 side = new Vector2(-to.y, to.x) * Mathf.Sin(Time.time * 0.7f + Id);
            return (to + side * 0.6f).normalized * (Config.baseMoveSpeed * _boss.CurrentSpeed * Stats.Multiplier(StatType.MoveSpeed));
        }

        protected override void Die(Cell killer)
        {
            Alive = false;
            _boss.OnBodyDied(this, killer);
        }
    }
}
