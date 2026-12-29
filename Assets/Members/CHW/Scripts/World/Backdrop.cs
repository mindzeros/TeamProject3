using UnityEngine;

namespace CellGame
{
    /// <summary>현미경으로 본 인체 조직 배경. 맵마다 색이 바뀌고, 심장 박동에 맞춰 살짝 밝아진다.</summary>
    public class Backdrop : MonoBehaviour
    {
        static readonly int DarkId = Shader.PropertyToID("_Dark");
        static readonly int MidId = Shader.PropertyToID("_Mid");
        static readonly int LineId = Shader.PropertyToID("_Line");
        static readonly int RadiusId = Shader.PropertyToID("_ArenaRadius");
        static readonly int PulseId = Shader.PropertyToID("_Pulse");
        static readonly int ScaleId = Shader.PropertyToID("_Scale");
        static readonly int StretchId = Shader.PropertyToID("_Stretch");
        static readonly int LineWidthId = Shader.PropertyToID("_LineWidth");

        [SerializeField] MeshRenderer quad;
        [Tooltip("1분에 뛰는 횟수")] [SerializeField] float bpm = 58f;
        [SerializeField] float bossBpm = 112f;

        Material _material;
        Color _dark, _mid, _line;
        StageData _stage;
        float _beat;
        Camera _camera;

        void Awake()
        {
            _material = quad.material;
            _camera = Camera.main;
            _dark = _material.GetColor(DarkId);
            _mid = _material.GetColor(MidId);
            _line = _material.GetColor(LineId);
        }

        void OnDestroy() { if (_material != null) Destroy(_material); }

        /// <summary>색은 서서히 바뀌고, 무늬는 화면이 가려진 사이에 바로 바뀐다.</summary>
        public void Apply(StageData stage)
        {
            _stage = stage;
            _material.SetFloat(ScaleId, stage.tissueScale);
            _material.SetVector(StretchId, stage.tissueStretch);
            _material.SetFloat(LineWidthId, stage.tissueLineWidth);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (_stage != null)
            {
                float k = 1f - Mathf.Exp(-2.5f * dt);
                _dark = Color.Lerp(_dark, _stage.tissueDark, k);
                _mid = Color.Lerp(_mid, _stage.tissueMid, k);
                _line = Color.Lerp(_line, _stage.tissueLine, k);
            }
            bool boss = CellWorld.Instance != null && CellWorld.Instance.Boss.Active;
            _beat += dt * (boss ? bossBpm : bpm) / 60f;
            float t = Mathf.Repeat(_beat, 1f);
            float pulse = Mathf.Exp(-t * 7f) + 0.6f * Mathf.Exp(-Mathf.Abs(t - 0.22f) * 16f);

            _material.SetColor(DarkId, _dark);
            _material.SetColor(MidId, _mid);
            _material.SetColor(LineId, _line);
            _material.SetFloat(PulseId, pulse);
            _material.SetFloat(RadiusId, CellWorld.Instance.Endless ? 1e6f : CellWorld.Instance.ArenaRadius);

            // 화면을 항상 덮도록 카메라를 따라다닌다. 무늬는 월드 좌표로 그려서 같이 움직이지 않는다
            Vector3 c = _camera.transform.position;
            float h = _camera.orthographicSize * 2.4f;
            transform.position = new Vector3(c.x, c.y, 5f);
            transform.localScale = new Vector3(h * _camera.aspect, h, 1f);
        }
    }
}
