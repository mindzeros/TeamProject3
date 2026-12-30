using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>맵에 떠다니는 덩어리. 평소에는 밀리기만 하고, 적혈구가 던지면 무기가 된다.</summary>
    public class Debris : MonoBehaviour
    {
        [SerializeField] CellVisual visual;
        [SerializeField] TrailRenderer trail;

        public Vector2 Position { get; set; }
        public Vector2 Velocity { get; set; }
        public float Size { get; private set; }
        public float Radius { get; private set; }
        public bool Held { get; set; }
        public bool Flying => _flyTime > 0f;
        public float Damage { get; private set; }
        /// <summary>던진 내 세포.</summary>
        public PlayerCell Owner { get; private set; }
        /// <summary>앞으로 꿰뚫을 수 있는 적 수.</summary>
        public int Pierce { get; set; }
        /// <summary>앞으로 다른 적에게 튕길 수 있는 횟수.</summary>
        public int Bounce { get; set; }
        /// <summary>던진 세포에게 되돌아오는 중. 이때는 모든 것을 꿰뚫는다.</summary>
        public bool Returning { get; private set; }
        /// <summary>날아간 뒤 되돌아올 수 있는지.</summary>
        public bool CanReturn { get; private set; }
        /// <summary>날아가는 것이 끝나면 사라진다. 던질 때 새로 만들어진 덩어리다.</summary>
        public bool Temporary { get; private set; }
        public readonly HashSet<int> Hit = new HashSet<int>();

        float _flyTime, _full;
        int _returns;
        /// <summary>너무 닳아서 멈추는 순간 부서진다.</summary>
        public bool Worn { get; private set; }

        public void Spawn(Vector2 position, float size, float radius, CellLook look)
        {
            Position = position;
            Size = _full = size;
            Radius = radius;
            Worn = false;
            _returns = 0;
            Held = Temporary = Returning = CanReturn = false;
            Owner = null;
            _flyTime = 0f;
            Velocity = Random.insideUnitCircle * 0.4f;
            visual.Setup(look, 1f, Color.clear, 60);
            visual.SetRadius(radius);
            transform.position = position;
            trail.Clear();
            trail.emitting = false;
            trail.widthMultiplier = radius * 1.5f;
        }

        public void Launch(Vector2 velocity, float damage, PlayerCell owner, int pierce, float seconds, bool temporary = false)
        {
            Velocity = velocity;
            Damage = damage;
            Owner = owner;
            Pierce = pierce;
            Temporary = temporary;
            Returning = false;
            Bounce = owner != null ? Mathf.RoundToInt(owner.Stats.Get(StatType.ThrowBounce)) : 0;
            CanReturn = owner != null && owner.Stats.Has(StatType.ThrowReturn);
            Hit.Clear();
            _flyTime = 0.95f * seconds;
            visual.Punch(0.4f);
            trail.Clear();
            trail.emitting = true;
        }

        /// <summary>닳아서 작아진다. 처음의 3분의 1보다 작아지면 true.</summary>
        public bool Wear(float amount)
        {
            Size = Mathf.Max(1f, Size - amount);
            Radius = CellWorld.Instance.Config.RadiusOf(Size);
            visual.SetRadius(Radius);
            visual.Punch(-0.25f);
            return Size < _full * 0.34f;
        }

        /// <summary>다른 쪽으로 튕긴다.</summary>
        public void Redirect(Vector2 dir)
        {
            Velocity = dir * Velocity.magnitude;
            _flyTime = Mathf.Max(_flyTime, 0.5f);
            visual.Punch(0.4f);
        }

        /// <summary>던진 세포에게 되돌아가기 시작한다. just는 방금 때린 적의 번호로, 돌아서자마자 다시 때리지 않게 한다.</summary>
        public void TurnBack(int just = 0)
        {
            Returning = true;
            CanReturn = false;
            // 되돌아올 때마다 닳는다. 정해진 횟수를 넘기면 손에 돌아온 순간 부서진다
            var config = CellWorld.Instance.Config;
            Wear(_full * config.returnWear / 100f);
            if (++_returns >= config.returnTimes) Worn = true;
            _flyTime = 1.6f;
            Hit.Clear();
            Hit.Add(just);
            visual.Punch(0.3f);
        }

        /// <summary>주인을 향해 휘어 돌아온다. 손에 닿으면 멈춘다.</summary>
        void ComeBack(float dt)
        {
            var home = Owner != null && Owner.Alive ? Owner : CellWorld.Instance.Player.Biggest;
            if (home == null) { _flyTime = 0f; return; }
            Vector2 to = home.Position - Position;
            if (to.magnitude < home.Radius + Radius + 0.4f) { _flyTime = 0f; Velocity *= 0.1f; return; }
            float speed = CellWorld.Instance.Config.debrisThrowSpeed;
            Velocity = Vector2.MoveTowards(Velocity, to.normalized * speed, speed * 7f * dt);
        }

        public void StopFlying()
        {
            Returning = false;
            _flyTime = 0f;
            trail.emitting = false;
        }

        public void Tick(float dt)
        {
            Vector2 before = transform.position;
            if (!Held)
            {
                if (_flyTime > 0f)
                {
                    _flyTime -= dt;
                    if (Returning) ComeBack(dt);
                    else if (_flyTime <= 0f && CanReturn) TurnBack();
                    if (_flyTime <= 0f) StopFlying();
                }
                else Velocity = Vector2.Lerp(Velocity, Vector2.zero, 1f - Mathf.Exp(-1.6f * dt));
                Position = CellWorld.Instance.ClampToArena(Position + (Velocity + (Flying ? Vector2.zero : CellWorld.Instance.Flow)) * dt, Radius);
            }
            transform.position = Position;
            // 붙잡혀 끌려올 때도 굴러 보이도록 실제로 움직인 만큼을 넘긴다
            if (dt > 0f) visual.SetVelocity((Position - before) / dt);
        }
    }
}
