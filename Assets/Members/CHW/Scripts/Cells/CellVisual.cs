using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 세포 겉모습. 움직이는 방향으로 진짜 공처럼 구르고, 세포핵은 몸보다 조금 늦게 따라온다.
    /// 크기 변화는 스프링으로 따라가서 젤리처럼 출렁인다. 판정은 전혀 건드리지 않는다.
    /// </summary>
    public class CellVisual : MonoBehaviour
    {
        /// <summary>그림 칸에서 실제 세포가 차지하는 비율. CellBall 셰이더의 FILL과 같은 값.</summary>
        public const float SpriteFill = 0.78f;

        static readonly int CoreId = Shader.PropertyToID("_CoreTex");
        static readonly int GazeId = Shader.PropertyToID("_Gaze");
        static readonly int InnerId = Shader.PropertyToID("_Inner");
        static readonly int OuterId = Shader.PropertyToID("_Outer");
        static readonly int SpikeId = Shader.PropertyToID("_Spike");
        static readonly int SpikeShapeId = Shader.PropertyToID("_SpikeShape");
        static readonly int Rot0Id = Shader.PropertyToID("_Rot0");
        static readonly int Rot1Id = Shader.PropertyToID("_Rot1");
        static readonly int Rot2Id = Shader.PropertyToID("_Rot2");
        static readonly int LagId = Shader.PropertyToID("_Lag");
        static readonly int BulgeId = Shader.PropertyToID("_Bulge");
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        static readonly int WobbleId = Shader.PropertyToID("_Wobble");
        static readonly int PhaseId = Shader.PropertyToID("_Phase");
        static readonly int RimId = Shader.PropertyToID("_RimColor");
        static readonly int InfectId = Shader.PropertyToID("_Infect");
        static readonly int BoostId = Shader.PropertyToID("_Boost");

        [SerializeField] SpriteRenderer body;
        [SerializeField] SpriteRenderer glow;
        [Tooltip("구르는 빠르기. 1이면 바닥에 붙어 구르는 것과 같다")] [SerializeField] float rollAmount = 0.75f;

        MaterialPropertyBlock _block;
        Quaternion _roll = Quaternion.identity;
        Vector3 _idleAxis;
        bool _gazes;
        Vector2 _gaze;
        float _targetRadius = 1f, _radius, _radiusVel;
        float _visualScale = 1f;
        float _wobble, _phase;
        Vector2 _bulge, _bulgeVel, _stretch, _velocity, _lag, _lagVel;
        Color _flash, _rim, _glowColor;
        float _flashFade = 8f;
        float _infect, _infectTarget;
        float _alpha = 1f;
        float _boost = 1f;

        public float Radius => _radius;

        public void Setup(CellLook look, float visualScale, Color glowColor, int order)
        {
            _block ??= new MaterialPropertyBlock();
            _visualScale = visualScale;
            _phase = Random.value * 50f;
            _roll = Random.rotationUniform;
            _idleAxis = Random.onUnitSphere;
            _radius = _radiusVel = 0f;
            _bulge = _bulgeVel = _stretch = _velocity = _lag = _lagVel = Vector2.zero;
            _flash = _rim = Color.clear;
            _infect = _infectTarget = 0f;
            _wobble = 0.03f;
            _alpha = 1f;
            _boost = 1f;
            body.sortingOrder = order;
            glow.sortingOrder = order - 1000;
            SetLook(look, glowColor);
        }

        public void SetLook(CellLook look, Color glowColor)
        {
            _glowColor = glowColor;
            if (look == null) return;
            _gazes = look.gazes;
            _block.SetFloat(GazeId, look.gazes ? 1f : 0f);
            if (look.core != null) _block.SetTexture(CoreId, look.core);
            _block.SetColor(InnerId, look.inner);
            _block.SetColor(OuterId, look.outer);
            _block.SetColor(SpikeId, look.spike);
            _block.SetVector(SpikeShapeId, new Vector4(look.spikeCount, look.spikeLength, look.spikeWidth, look.spikeTip));
        }

        public void SetRadius(float r) => _targetRadius = r;
        public void SnapRadius(float r) { _targetRadius = _radius = r; _radiusVel = 0f; }
        public void SetVelocity(Vector2 v)
        {
            _velocity = v;
            _stretch = Vector2.Lerp(_stretch, Vector2.ClampMagnitude(v * 0.01f, 0.13f), 0.2f);
        }
        public void SetRim(Color c) => _rim = c;
        public void SetInfected(bool on) => _infectTarget = on ? 1f : 0f;
        public void SetAlpha(float a) => _alpha = a;
        /// <summary>눈이 바라볼 쪽. 길이가 1이면 한껏 돌아본다. 눈 모양이 아니면 아무 일도 없다.</summary>
        public void LookAt(Vector2 dir) => _gaze = Vector2.ClampMagnitude(dir, 1f);
        public void SetBoost(float b) => _boost = b;

        /// <summary>크기가 톡 튀는 느낌. 양수면 부풀고 음수면 움츠러든다.</summary>
        public void Punch(float amount)
        {
            // 여러 번 겹쳐도 몸이 끝없이 부풀지 않게 막는다
            float limit = 5f * Mathf.Max(0.3f, _targetRadius);
            _radiusVel = Mathf.Clamp(_radiusVel + amount * 26f * Mathf.Max(0.3f, _targetRadius), -limit, limit);
            _wobble = Mathf.Min(0.16f, _wobble + Mathf.Abs(amount) * 0.35f);
        }

        /// <summary>dir 쪽으로 몸이 쭉 늘어난다.</summary>
        public void Pull(Vector2 dir, float amount)
        {
            _bulge = dir.normalized * Mathf.Min(0.42f, amount);
            _bulgeVel = Vector2.zero;
        }

        /// <summary>맞았을 때처럼 손맛으로만 번쩍인다. 설정에서 반짝임을 끄면 나오지 않는다.</summary>
        public void Flash(Color color, float seconds)
        {
            if (GameFlow.Instance.Save.flash) Signal(color, seconds);
        }

        /// <summary>공격 예고나 얼어붙은 상태처럼 꼭 보여야 하는 빛. 반짝임을 꺼도 나온다.</summary>
        public void Signal(Color color, float seconds)
        {
            _flash = color;
            _flashFade = 1f / Mathf.Max(0.02f, seconds);
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.033f);

            // 반지름 스프링: 목표를 살짝 지나쳤다가 돌아온다
            float accel = (_targetRadius - _radius) * 210f - _radiusVel * 15f;
            _radiusVel += accel * dt;
            if (_radius > _targetRadius * 1.25f && _radiusVel > 0f) _radiusVel = 0f;
            // 수십 마리에게 한꺼번에 뜯겨도 안 보일 만큼 쪼그라들지는 않는다. 갓 태어나 커지는 중일 때는 막지 않는다
            float floor = Mathf.Min(_radius, _targetRadius * 0.74f);
            _radius += _radiusVel * dt;
            if (_radius < floor) { _radius = floor; _radiusVel = Mathf.Max(0f, _radiusVel); }
            _radius = Mathf.Max(0.02f, _radius);

            _bulgeVel += (-_bulge * 260f - _bulgeVel * 13f) * dt;
            _bulge += _bulgeVel * dt;
            _wobble = Mathf.Lerp(_wobble, 0.026f, dt * 3.5f);
            _flash.a = Mathf.MoveTowards(_flash.a, 0f, dt * _flashFade);
            _infect = Mathf.MoveTowards(_infect, _infectTarget, dt * 4f);

            Roll(dt);

            // 세포핵은 관성 때문에 뒤로 쏠렸다가 돌아온다
            Vector2 lagGoal = Vector2.ClampMagnitude(-_velocity * 0.02f, 0.16f);
            _lagVel += ((lagGoal - _lag) * 120f - _lagVel * 11f) * dt;
            _lag += _lagVel * dt;

            // 움직이는 방향으로 늘어나고 옆은 줄어든다. 그림 자체는 돌리지 않아서 빛 방향이 항상 같다
            float stretch = _stretch.magnitude;
            float moveAngle = Mathf.Atan2(_stretch.y, _stretch.x) * Mathf.Rad2Deg;
            transform.localRotation = Quaternion.Euler(0f, 0f, moveAngle);
            transform.localScale = new Vector3(1f + stretch, 1f - stretch * 0.7f, 1f);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, -moveAngle);

            float scale = _radius * _visualScale * 2f / SpriteFill;
            body.transform.localScale = new Vector3(scale, scale, 1f);
            float glowScale = _radius * 3.1f;
            glow.transform.localScale = new Vector3(glowScale, glowScale, 1f);
            glow.color = _glowColor.WithAlpha(_glowColor.a * _alpha * (0.2f + _flash.a * 0.3f));

            var m = Matrix4x4.Rotate(_roll);
            _block.SetVector(Rot0Id, m.GetRow(0));
            _block.SetVector(Rot1Id, m.GetRow(1));
            _block.SetVector(Rot2Id, m.GetRow(2));
            _block.SetVector(LagId, _lag);
            _block.SetVector(BulgeId, _bulge);
            _block.SetColor(FlashId, _flash);
            _block.SetFloat(WobbleId, _wobble);
            _block.SetFloat(PhaseId, _phase);
            _block.SetColor(RimId, _rim);
            _block.SetFloat(InfectId, _infect);
            _block.SetFloat(BoostId, _boost);
            body.SetPropertyBlock(_block);
            body.color = new Color(1f, 1f, 1f, _alpha);
        }

        /// <summary>
        /// 위에서 내려다본 공이 굴러가는 회전. z는 화면을 보는 사람 쪽이라서
        /// 진행 방향과 z축에 모두 수직인 축을 중심으로 돈다.
        /// </summary>
        void Roll(float dt)
        {
            if (_gazes)
            {
                // 눈동자가 공 앞면에서 미끄러지듯 돌아간다
                float tilt = _gaze.magnitude * 46f * Mathf.Deg2Rad;
                Vector3 to = new Vector3(_gaze.normalized.x * Mathf.Sin(tilt), _gaze.normalized.y * Mathf.Sin(tilt), Mathf.Cos(tilt));
                _roll = Quaternion.Slerp(_roll, Quaternion.FromToRotation(Vector3.forward, to), 1f - Mathf.Exp(-9f * dt));
                return;
            }
            float speed = _velocity.magnitude;
            if (speed > 0.01f)
            {
                var axis = new Vector3(-_velocity.y, _velocity.x, 0f) / speed;
                float degrees = speed * dt / Mathf.Max(0.25f, _radius) * Mathf.Rad2Deg * rollAmount;
                _roll = Quaternion.AngleAxis(degrees, axis) * _roll;
            }
            _roll = Quaternion.AngleAxis(14f * dt, _idleAxis) * _roll;
            _roll.Normalize();
        }
    }
}
