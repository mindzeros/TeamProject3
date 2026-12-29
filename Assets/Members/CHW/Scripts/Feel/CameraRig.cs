using UnityEngine;

namespace CellGame
{
    /// <summary>내 세포들을 따라가고, 전체가 화면에 들어오도록 거리를 조절하고, 흔든다.</summary>
    [RequireComponent(typeof(Camera))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig Instance { get; private set; }

        [SerializeField] float followSpeed = 6f;
        [SerializeField] float zoomSpeed = 2.4f;
        [Tooltip("마우스 방향으로 미리 보여 주는 정도")] [SerializeField] float lookAhead = 0.1f;

        Camera _camera;
        PixelScreen _pixels;
        Vector2 _position;
        float _size = 7f, _punch, _trauma, _seed;
        Vector2 _kick;
        System.Func<Vector2> _focus;
        float _focusTime, _focusZoom = 1f;

        public Vector2 Position => _position;
        /// <summary>화면 도트 한 칸이 맵에서 차지하는 크기.</summary>
        public float DotSize => _pixels.WorldDot;
        public float HalfHeight => _camera.orthographicSize;
        public float HalfDiagonal => _camera.orthographicSize * Mathf.Sqrt(1f + _camera.aspect * _camera.aspect);

        void Awake()
        {
            Instance = this;
            _camera = GetComponent<Camera>();
            _pixels = GetComponent<PixelScreen>();
            _size = _camera.orthographicSize;
            _seed = Random.value * 100f;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // 셋 다 겹쳐 쌓지 않고 더 센 것만 남긴다. 후반에 수십 마리가 한꺼번에 부딪혀도 한 번 맞은 만큼만 흔들린다
        public void Shake(float amount) => _trauma = Mathf.Max(_trauma, Mathf.Clamp01(amount));
        /// <summary>한쪽으로 툭 밀린다. 단위는 화면 도트.</summary>
        public void Kick(Vector2 dir, float dots) { if (dots > _kick.magnitude) _kick = dir.normalized * dots; }
        public void Punch(float amount) { if (Mathf.Abs(amount) > Mathf.Abs(_punch)) _punch = Mathf.Clamp(amount, -0.15f, 0.15f); }

        /// <summary>잠깐 다른 곳을 비춘다. 보스가 등장할 때 쓴다. zoom이 1보다 작으면 가까이 다가간다.</summary>
        public void Focus(System.Func<Vector2> target, float seconds, float zoom)
        {
            _focus = target;
            _focusTime = seconds;
            _focusZoom = zoom;
        }

        /// <summary>플레이어 없이 원하는 자리로 바로 옮긴다. 메인 화면으로 돌아갈 때 쓴다.</summary>
        public void SnapTo(Vector2 position)
        {
            _position = position;
            _trauma = _punch = 0f;
            _kick = Vector2.zero;
        }

        public void Snap()
        {
            var player = CellWorld.Instance.Player;
            _position = player.Center;
            _size = WantedSize(player);
            _focusTime = 0f;
        }

        float WantedSize(PlayerController player)
        {
            var config = CellWorld.Instance.Config;
            float reach = 0f;
            foreach (var cell in player.Cells) reach = Mathf.Max(reach, (cell.Position - player.Center).magnitude + cell.Radius);
            // 큰 보스와 싸울 때는 비킬 자리가 보이게 더 물러난다
            var boss = CellWorld.Instance.Boss.Active ? CellWorld.Instance.Boss.Leader : null;
            float far = config.cameraBaseSize + reach * config.cameraPerRadius + (boss != null ? boss.Radius * config.cameraPerBossRadius : 0f);
            return Mathf.Min(config.cameraMaxSize, far);
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (Time.timeScale == 0f) return;

            var world = CellWorld.Instance;
            if (world != null && world.Player.Cells.Count > 0)
            {
                var player = world.Player;
                Vector2 look = Vector2.ClampMagnitude(player.AimPoint - player.Center, _size) * lookAhead;
                Vector2 goal = player.Center + (world.Running ? look : Vector2.zero);
                float want = WantedSize(player);
                _focusTime -= dt;
                if (_focusTime > 0f && _focus != null) { goal = _focus(); want *= _focusZoom; }
                _position = Vector2.Lerp(_position, goal, 1f - Mathf.Exp(-followSpeed * dt));
                _size = Mathf.Lerp(_size, want, 1f - Mathf.Exp(-zoomSpeed * (_focusTime > 0f ? 2f : 1f) * dt));
            }
            else if (GameFlow.Instance != null && GameFlow.Instance.State == GameState.Title)
            {
                // 메인 화면에서는 맵을 천천히 훑는다
                float t = Time.time * 0.05f;
                Vector2 goal = new Vector2(Mathf.Cos(t), Mathf.Sin(t * 1.3f)) * 9f;
                _position = Vector2.Lerp(_position, goal, 1f - Mathf.Exp(-0.8f * dt));
                _size = Mathf.Lerp(_size, 6.5f, dt);
            }

            _trauma = Mathf.MoveTowards(_trauma, 0f, dt * 1.7f);
            _punch = Mathf.Lerp(_punch, 0f, 1f - Mathf.Exp(-9f * dt));
            _kick = Vector2.Lerp(_kick, Vector2.zero, 1f - Mathf.Exp(-13f * dt));

            // 설정에서 흔들림을 끄면 흔들리지도, 밀리지도, 훅 다가오지도 않는다
            if (GameFlow.Instance != null && !GameFlow.Instance.Save.shake)
            {
                _trauma = _punch = 0f;
                _kick = Vector2.zero;
            }

            float shake = _trauma * _trauma;
            float time = Time.unscaledTime * 27f;
            Vector2 noise = new Vector2(Mathf.PerlinNoise(_seed, time) - 0.5f, Mathf.PerlinNoise(_seed + 9f, time) - 0.5f) * 2f;
            float zoomed = _size * (1f - _punch);
            var feel = Feel.Instance.Settings;
            Vector2 offset = noise * (shake * feel.shakeMaxDots) + _kick * feel.shakeScale;

            _camera.orthographicSize = zoomed;
            // 카메라가 도트 한 칸씩만 움직여야 배경 도트가 자글거리지 않는다. 같은 이유로 화면을 기울이지 않는다
            float dot = _pixels.WorldDot;
            transform.position = new Vector3(Mathf.Round(_position.x / dot + offset.x) * dot, Mathf.Round(_position.y / dot + offset.y) * dot, -10f);
        }
    }
}
