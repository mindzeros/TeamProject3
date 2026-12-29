using UnityEngine;
using UnityEngine.InputSystem;

namespace CellGame
{
    /// <summary>
    /// 적혈구의 던지기. 오른쪽 버튼을 누르면 가까운 덩어리나 적을 붙잡고, 떼면 마우스 방향으로 던진다.
    /// 붙잡고 있는 동안 휘두르거나 막는 것은 SwingAbility, 날아간 뒤 튕기고 되돌아오는 것은 DebrisField가 맡는다.
    /// 던지기 피해 능력치가 있을 때만 작동한다.
    /// </summary>
    public class ThrowController : MonoBehaviour
    {
        [SerializeField] LineRenderer rope;
        [Tooltip("기본 잡기 거리")] [SerializeField] float grabRange = 6f;
        [Tooltip("여러 개를 던질 때 벌어지는 각도")] [SerializeField] float fanAngle = 11f;
        [Tooltip("힘을 끝까지 모으는 데 걸리는 시간. 힘 모아 던지기 능력치가 있을 때만")] [SerializeField] float chargeTime = 1f;
        [Tooltip("거대 적은 이 시간이 지나면 저절로 던져진다")] [SerializeField] float giantHoldTime = 2f;

        Debris _debris;
        EnemyCell _enemy;
        PlayerCell _hand;
        float _held;
        bool _full;

        PlayerController Player => CellWorld.Instance.Player;
        GameConfig Config => CellWorld.Instance.Config;
        public bool Unlocked => Player.SharedStats.Has(StatType.ThrowPower);
        public bool Holding => _debris != null || _enemy != null;
        /// <summary>붙잡고 있는 내 세포. 아무것도 안 잡았으면 null.</summary>
        public PlayerCell Hand => Holding ? _hand : null;
        public Vector2 HeldPosition => _debris != null ? _debris.Position : _enemy.Position;
        public float HeldRadius => _debris != null ? _debris.Radius : _enemy.Radius;

        public void Cancel()
        {
            if (_enemy != null) _enemy.Held = false;
            if (_debris != null) _debris.Held = false;
            Forget();
        }

        void Forget()
        {
            _enemy = null;
            _debris = null;
            _hand = null;
            rope.enabled = false;
            _held = 0f;
            _full = false;
        }

        public void Tick(float dt)
        {
            if (!Unlocked) { if (Holding) Cancel(); return; }

            var mouse = Mouse.current;
            if (!Holding && mouse != null && mouse.rightButton.wasPressedThisFrame && !PlayerController.PointerOverUI) Grab();
            if (!Holding) return;

            Carry(dt);
            if (Holding && mouse != null && mouse.rightButton.wasReleasedThisFrame) Throw();
        }

        /// <summary>마우스에 가장 가까운 것 중 내 세포의 손이 닿는 것을 잡는다.</summary>
        public bool Grab()
        {
            float range = Player.SharedStats.Get(StatType.ThrowRange, grabRange);
            float limit = Player.SharedStats.Get(StatType.ThrowSizeLimit, Config.throwSizeLimit) / 100f;
            bool giants = Player.SharedStats.Has(StatType.ThrowGiant);
            float best = float.MaxValue;
            Vector2 aim = Player.AimPoint;

            foreach (var d in CellWorld.Instance.Debris.Items)
            {
                if (d.Flying || !InReach(d.Position, d.Radius, range, out _)) continue;
                float score = (d.Position - aim).magnitude - d.Radius;
                if (score < best) { best = score; _debris = d; _enemy = null; }
            }
            foreach (var e in CellWorld.Instance.Enemies)
            {
                if (!e.Alive || !InReach(e.Position, e.Radius, range, out var hand)) continue;
                if (e.Giant ? !giants : e.Size > hand.Size * limit) continue;
                float score = (e.Position - aim).magnitude - e.Radius;
                if (score < best) { best = score; _enemy = e; _debris = null; }
            }
            if (!Holding) { Feel.Instance.Denied(Player.Biggest); return false; }

            InReach(HeldPosition, 0f, 999f, out _hand);
            if (_debris != null) _debris.Held = true;
            if (_enemy != null) { _enemy.Held = true; _enemy.Visual.Flash(Color.white, 0.12f); }
            rope.enabled = true;
            _hand.Visual.Pull(HeldPosition - _hand.Position, 0.35f);
            Feel.Instance.Play(FeelEvent.Grab, HeldPosition, _enemy != null && _enemy.Giant ? 1.8f : 1f, Player.CellColor);
            return true;
        }

        bool InReach(Vector2 p, float radius, float range, out PlayerCell hand)
        {
            hand = Player.Nearest(p, out float distance);
            return hand != null && distance - hand.Radius - radius <= range;
        }

        void Carry(float dt)
        {
            if (_hand == null || !_hand.Alive) _hand = Player.Biggest;
            if (_hand == null || (_enemy != null && !_enemy.Alive)) { Cancel(); return; }

            Vector2 dir = (Player.AimPoint - _hand.Position).normalized;
            Vector2 goal = _hand.Position + dir * (_hand.Radius + HeldRadius + 0.25f);
            Vector2 next = Vector2.Lerp(HeldPosition, goal, 1f - Mathf.Exp((_enemy != null && _enemy.Giant ? -7f : -14f) * dt));
            if (_debris != null) _debris.Position = next; else _enemy.Position = next;

            rope.SetPosition(0, _hand.Position);
            rope.SetPosition(1, next);
            rope.startColor = Player.CellColor.WithAlpha(0.9f);
            rope.endColor = Player.CellColor.WithAlpha(0.4f);

            _held += dt;
            Wind(dir);
            if (_enemy != null && _enemy.Giant && _held >= giantHoldTime) Throw();
        }

        /// <summary>탄을 막은 만큼 붙잡은 것이 깎인다. 큰 덩어리일수록 오래 버틴다.</summary>
        public void Wear(int bullets)
        {
            if (bullets <= 0 || !Holding) return;
            float amount = bullets * Config.guardWear * Mathf.Max(1f, Mathf.Sqrt(Player.TotalSize / 90f));
            if (_enemy != null)
            {
                _enemy.TakeDamage(amount, null);
                if (!_enemy.Alive) Cancel();
                return;
            }
            if (!_debris.Wear(amount)) return;
            var broken = _debris;
            Cancel();
            CellWorld.Instance.Debris.Shatter(broken);
        }

        /// <summary>붙잡고 있을수록 몸이 뒤로 당겨지고, 다 모이면 줄이 깜빡인다.</summary>
        void Wind(Vector2 dir)
        {
            if (!_hand.Stats.Has(StatType.ThrowCharge)) return;
            _hand.Visual.Pull(-dir, 0.08f + 0.26f * Charge);
            if (Charge < 1f) return;
            if (!_full)
            {
                _full = true;
                Feel.Instance.Play(FeelEvent.DashReady, HeldPosition, 1f, Palette.Amber);
            }
            rope.startColor = rope.endColor = Mathf.Repeat(Time.time * 8f, 1f) < 0.5f ? Palette.Amber : Color.white;
        }

        /// <summary>힘을 모은 정도 0~1.</summary>
        float Charge => Mathf.Clamp01(_held / chargeTime);

        /// <summary>던진 것의 피해. 던진 물체와 던지는 세포가 클수록 아프고, 능력치가 거기에 더해지고 곱해진다.</summary>
        float DamageOf(PlayerCell hand, float size) =>
            hand.Stats.Get(StatType.ThrowPower, size * Config.debrisSizeDamage + hand.Size * Config.throwOwnPercent / 100f);

        int Pierce(PlayerCell hand) => Mathf.RoundToInt(hand.Stats.Get(StatType.ThrowPierce));

        public void Throw()
        {
            if (!Holding || _hand == null) { Cancel(); return; }
            Vector2 dir = (Player.AimPoint - _hand.Position).normalized;
            if (dir == Vector2.zero) dir = Vector2.right;
            Vector2 from = HeldPosition;
            float size = Mathf.Min(_debris != null ? _debris.Size : _enemy.Size, _hand.Size * 4f);
            float power = 1f + _hand.Stats.Get(StatType.ThrowCharge) / 100f * Charge;
            Cell thrown = _enemy;

            if (_debris != null)
            {
                _debris.Held = false;
                _debris.Launch(dir * Config.debrisThrowSpeed, DamageOf(_hand, size) * power, _hand, Pierce(_hand), 1f);
            }
            else
            {
                _enemy.Held = false;
                _enemy.ThrownTimer = 0.9f;
                _enemy.ThrownDamage = DamageOf(_hand, size) * power;
                _enemy.ThrownBy = _hand;
                _enemy.Velocity = Vector2.zero;
                _enemy.Knock = dir * (Config.debrisThrowSpeed * 1.5f);
            }
            Fan(_hand, from, dir, Mathf.Min(size, _hand.Size * 0.5f), power, false);

            _hand.Knock -= dir * 4f;
            _hand.Visual.Pull(dir, 0.4f);
            GameFlow.Instance.Run.hasThrown = true;
            Feel.Instance.Play(FeelEvent.Throw, from, _full ? 1.6f : 1f, Player.CellColor);
            var hand = _hand;
            Forget();
            hand.Raise(AbilityTrigger.Throw, thrown, from, size);
        }

        /// <summary>붙잡은 것 없이 덩어리를 만들어 던진다. 자동 던지기에 쓴다.</summary>
        /// <param name="count">0보다 크면 던지는 수를 늘리는 능력치와 상관없이 이만큼만 던진다</param>
        public void ThrowFree(PlayerCell hand, Vector2 dir, float power, int count = 0)
        {
            if (dir == Vector2.zero) dir = Vector2.right;
            Fan(hand, hand.Position + dir * hand.Radius, dir, Mathf.Max(12f, hand.Size * 0.12f), power, true, count);
            hand.Visual.Pull(dir, 0.2f);
            Feel.Instance.Play(FeelEvent.Throw, hand.Position, 0.5f, Player.CellColor);
        }

        /// <summary>덩어리를 만들어 사방으로 던진다.</summary>
        public void ThrowRing(PlayerCell hand, int count, float power)
        {
            float start = Random.value * 360f, size = Mathf.Max(12f, hand.Size * 0.12f);
            for (int i = 0; i < count; i++)
            {
                Vector2 d = Quaternion.Euler(0f, 0f, start + 360f * i / count) * Vector2.right;
                CellWorld.Instance.Debris.Throw(hand, hand.Position + d * hand.Radius, d * Config.debrisThrowSpeed, size, DamageOf(hand, size) * power, Pierce(hand));
            }
            hand.Visual.Punch(0.35f);
            Feel.Instance.Shockwave(hand.Position, hand.Radius + 3f, Player.CellColor, 0.35f);
            Feel.Instance.Play(FeelEvent.Throw, hand.Position, 1f, Player.CellColor);
        }

        /// <summary>한 번에 더 던지는 수만큼 부채꼴로 덧붙인다. 덧붙은 것은 맞든 빗나가든 사라진다.</summary>
        void Fan(PlayerCell hand, Vector2 from, Vector2 dir, float size, float power, bool middle, int count = 0)
        {
            int extra = count > 0 ? count - 1 : Mathf.RoundToInt(hand.Stats.Get(StatType.ThrowCount));
            for (int i = middle ? 0 : 1; i <= extra; i++)
            {
                float angle = (i + 1) / 2 * fanAngle * (i % 2 == 0 ? -1f : 1f);
                Vector2 d = Quaternion.Euler(0f, 0f, angle) * dir;
                CellWorld.Instance.Debris.Throw(hand, from, d * Config.debrisThrowSpeed, size, DamageOf(hand, size) * power, Pierce(hand));
            }
        }
    }
}
