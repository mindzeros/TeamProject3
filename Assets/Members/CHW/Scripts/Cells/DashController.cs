using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CellGame
{
    /// <summary>
    /// 차징 대쉬. 왼쪽 버튼을 누르고 있으면 힘이 모이고, 떼면 내 세포 전체가 마우스 쪽으로 튀어 나간다.
    /// 대쉬 중에 적과 부딪히면 세게 뜯고(CellWorld.DashHit), 도망칠 때도 쓸 수 있다.
    /// 숫자는 전부 GameConfig의 "차징 대쉬" 칸에 있다.
    /// </summary>
    public class DashController : MonoBehaviour
    {
        [Tooltip("날아갈 거리를 보여 주는 점")] [SerializeField] SpriteRenderer dotPrefab;
        [SerializeField] int dotCount = 8;

        readonly HashSet<long> _hits = new HashSet<long>();
        SpriteRenderer[] _dots;
        bool _pressed, _started, _full;
        float _held, _cooldown, _cooldownTotal = 1f, _time, _speed, _streak;
        int _stock = 1;
        Vector2 _dir;

        PlayerController Player => CellWorld.Instance.Player;
        GameConfig Config => CellWorld.Instance.Config;

        /// <summary>힘을 모으는 중인지. 아주 짧게 누른 것은 치지 않는다.</summary>
        public bool Charging => _pressed && _stock > 0 && _held >= Config.dashMinHold;
        /// <summary>모은 힘 0~1.</summary>
        public float Charge => Mathf.Clamp01(_held / Mathf.Max(0.05f, Config.dashChargeTime));
        public bool Active => _time > 0f;
        /// <summary>다시 쓸 수 있을 때까지 얼마나 찼는지 0~1.</summary>
        public float Ready => _stock > 0 ? 1f : 1f - Mathf.Clamp01(_cooldown / _cooldownTotal);
        /// <summary>지금 이어서 쓸 수 있는 횟수.</summary>
        public int Stock => _stock;
        public int MaxStock => 1 + Mathf.Max(0, Mathf.RoundToInt(Stats.Get(StatType.DashCharges)));
        /// <summary>대쉬는 다 같이 하므로, 가장 큰 세포의 능력치(노드와 그 세포의 DNA)를 따른다.</summary>
        StatSheet Stats => Player.Biggest != null ? Player.Biggest.Stats : Player.SharedStats;
        /// <summary>이번 대쉬의 공격 배율. 오래 모을수록 크다. 세포마다의 대쉬 공격력 능력치는 따로 곱한다.</summary>
        public float Power { get; private set; } = 1f;

        public void Cancel()
        {
            ResetCharge();
            _time = 0f;
            _stock = MaxStock;
            foreach (var cell in Player.Cells) cell.Dashing = false;
        }

        void ResetCharge()
        {
            _pressed = _started = _full = false;
            _held = 0f;
            ShowDots(0f);
            foreach (var cell in Player.Cells) cell.Visual.SetRim(PlayerCell.Rim);
        }

        public void Tick(float dt)
        {
            if (GameFlow.Instance.Paused) { if (_pressed) ResetCharge(); return; }

            _stock = Mathf.Min(_stock, MaxStock);
            if (_stock < MaxStock && (_cooldown -= dt) <= 0f) { _stock++; _cooldown = CooldownNow; }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame && !PlayerController.PointerOverUI) Press();
                if (mouse.leftButton.wasReleasedThisFrame) Release();
            }
            if (_pressed && _stock > 0) TickCharge(dt);
            if (Active) TickDash(dt);
        }

        /// <summary>누르기 시작. 대기시간 중에 눌러도 풀리는 순간부터 모인다.</summary>
        public void Press()
        {
            _pressed = true;
            _held = 0f;
        }

        public void Release()
        {
            if (!_pressed) return;
            bool ready = Charging;
            float charge = Charge;
            ResetCharge();
            if (ready && Player.Cells.Count > 0) Launch(charge);
        }

        void TickCharge(float dt)
        {
            _held += dt * Stats.Multiplier(StatType.DashChargeSpeed);
            if (!Charging) return;

            Vector2 dir = Direction();
            float charge = Charge;
            if (!_started)
            {
                _started = true;
                Feel.Instance.Play(FeelEvent.DashCharge, Player.Center, 1f, Player.CellColor);
            }
            if (!_full && charge >= 1f)
            {
                _full = true;
                Feel.Instance.Play(FeelEvent.DashReady, Player.Center, 1f, Palette.Amber);
                foreach (var cell in Player.Cells) cell.Visual.Punch(0.25f);
            }

            // 새총처럼 몸이 뒤로 당겨진다. 다 모이면 테두리가 깜빡인다
            bool blink = Mathf.Repeat(Time.time * 8f, 1f) < 0.5f;
            Color rim = _full ? (blink ? Palette.Amber : Color.white) : Color.Lerp(PlayerCell.Rim, Palette.Amber, charge);
            foreach (var cell in Player.Cells)
            {
                cell.Visual.Pull(-dir, 0.08f + 0.26f * charge);
                cell.Visual.SetRim(rim);
            }
            ShowDots(DistanceFor(charge));
        }

        Vector2 Direction()
        {
            Vector2 to = Player.AimPoint - Player.Center;
            return to.sqrMagnitude > 0.0001f ? to.normalized : Vector2.right;
        }

        float DistanceFor(float charge)
        {
            float radius = Player.Biggest != null ? Player.Biggest.Radius : 0f;
            return (Mathf.Lerp(Config.dashDistanceMin, Config.dashDistanceMax, charge) + radius * Config.dashDistancePerRadius)
                 * Stats.Multiplier(StatType.DashDistance);
        }

        /// <summary>대쉬 한 번이 다시 차는 데 걸리는 시간 (초).</summary>
        public float CooldownNow => Mathf.Max(Config.dashCooldownMin, Config.dashCooldown * Stats.Multiplier(StatType.DashCooldown));

        void Launch(float charge)
        {
            _dir = Direction();
            _time = Config.dashDuration;
            _speed = DistanceFor(charge) / Mathf.Max(0.05f, Config.dashDuration);
            Power = Mathf.Lerp(Config.dashAttackMin, Config.dashAttackMax, charge);
            if (_stock == MaxStock) _cooldown = CooldownNow;
            _cooldownTotal = CooldownNow;
            _stock--;
            _hits.Clear();
            foreach (var cell in Player.Cells)
            {
                cell.Dashing = true;
                cell.Visual.Pull(_dir, 0.42f);
            }
            GameFlow.Instance.Run.hasDashed = true;
            Feel.Instance.Play(FeelEvent.Dash, Player.Center, 0.7f + charge * 0.6f, Player.CellColor);
            CameraRig.Instance.Kick(_dir, 2f + 2f * charge);
            for (int i = Player.Cells.Count - 1; i >= 0; i--) Player.Cells[i].Raise(AbilityTrigger.DashStart, null, Player.Cells[i].Position, Player.Cells[i].Size);
        }

        void TickDash(float dt)
        {
            _time -= dt;
            _streak -= dt;
            if (_streak <= 0f)
            {
                _streak = 0.016f;
                foreach (var cell in Player.Cells)
                    if (cell.Dashing) Feel.Instance.Streak(cell.Position - _dir * (cell.Radius * 0.6f), _dir, cell.Radius, Player.CellColor);
            }
            if (Active) return;
            foreach (var cell in Player.Cells) cell.Dashing = false;
        }

        /// <summary>대쉬 중인 세포의 속도. 처음이 가장 빠르고 끝으로 갈수록 느려진다.</summary>
        public Vector2 VelocityNow => _dir * (_speed * Mathf.Lerp(0.3f, 1.7f, Mathf.Clamp01(_time / Mathf.Max(0.05f, Config.dashDuration))));

        /// <summary>한 번의 대쉬로 같은 적을 한 번만 세게 때린다.</summary>
        public bool TryHit(PlayerCell mine, EnemyCell enemy)
        {
            return Active && mine.Dashing && _hits.Add(((long)mine.Id << 32) | (uint)enemy.Id);
        }

        void ShowDots(float distance)
        {
            if (_dots == null)
            {
                if (distance <= 0f) return;
                _dots = new SpriteRenderer[dotCount];
                for (int i = 0; i < dotCount; i++) _dots[i] = Instantiate(dotPrefab, transform);
            }
            var cell = Player.Biggest;
            bool show = distance > 0f && cell != null;
            float dot = CameraRig.Instance != null ? CameraRig.Instance.DotSize : 0.05f;
            for (int i = 0; i < _dots.Length; i++)
            {
                _dots[i].gameObject.SetActive(show);
                if (!show) continue;
                bool last = i == _dots.Length - 1;
                _dots[i].transform.position = cell.Position + Direction() * (cell.Radius + distance * (i + 1f) / _dots.Length);
                _dots[i].transform.localScale = Vector3.one * (dot * (last ? 9f : 5f));
                _dots[i].color = _full ? Palette.Amber : Palette.Paper;
            }
        }
    }
}
