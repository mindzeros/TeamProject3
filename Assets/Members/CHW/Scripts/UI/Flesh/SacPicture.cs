using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 글과 그림을 함께 품는 넓은 막. 고를 수 있는 것 하나가 막 하나다.
    /// 가만히 있을 때는 한 번 그린 그림을 그대로 두고, 마우스를 올린 막만 부풀어 출렁인다.
    /// </summary>
    [RequireComponent(typeof(DotPicture))]
    public class SacPicture : MonoBehaviour, ICanvasRaycastFilter
    {
        const float Reach = 28f;

        DotPicture _picture;
        Vector2 _half = new Vector2(93f, 112f);
        Grade _grade;
        float _hot, _time, _wait, _scale = 1f, _phase;
        bool _dead, _dirty;

        public bool Hot { get; set; }
        /// <summary>부푼 정도 0~1.</summary>
        public float Swell => _hot;
        /// <summary>돋은 것을 뺀 막의 반너비와 반높이 (도트).</summary>
        public Vector2 Half => _half;
        public RectTransform Rect => (RectTransform)transform;

        /// <summary>삼켜질 때의 크기. 늘리지 않고 새로 그려서 도트가 깨지지 않는다.</summary>
        public float Scale { set { if (Mathf.Approximately(_scale, value)) return; _scale = value; _dirty = true; _wait = 0f; } }

        /// <summary>아직 먹을 수 없으면 막에서 핏기가 빠진다.</summary>
        public bool Dead { set { if (_dead == value) return; _dead = value; _dirty = true; } }

        public void Show(Vector2 half, Grade grade, float phase)
        {
            // 뿔이 크게 돋는 만큼 몸을 줄여 옆 칸을 침범하지 않게 한다
            _half = grade == Grade.S ? half * 0.9f : half;
            _grade = grade;
            _phase = phase;
            _scale = 1f;
            _hot = 0f;
            _dirty = true;
            _wait = 0f;
            Rect.sizeDelta = new Vector2(Mathf.Ceil(half.x + Reach) * 2f, Mathf.Ceil(half.y + Reach) * 2f);
        }

        public bool IsRaycastLocationValid(Vector2 screen, Camera eye) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, screen, eye, out var at) && Flesh.InSac(at.x, at.y, _half.x + 4f, _half.y + 4f) < 1f;

        void Update()
        {
            float dt = Time.unscaledDeltaTime, to = Hot && !_dead ? 1f : 0f;
            if (!Mathf.Approximately(_hot, to)) { _hot = Mathf.MoveTowards(Mathf.Lerp(_hot, to, 1f - Mathf.Exp(-18f * dt)), to, dt); _dirty = true; }
            if (_hot > 0.4f) { _time += dt; _dirty = true; }
            _wait -= dt;
            if (!_dirty || _wait > 0f) return;
            _dirty = false;
            _wait = _scale < 1f || _hot > 0f && _hot < 1f ? 0f : 1f / 24f;
            Paint();
        }

        void Paint()
        {
            if (_picture == null) _picture = GetComponent<DotPicture>();
            var c = _picture.Begin();
            Vector2 half = (_half + Vector2.one * (_hot * 5f)) * _scale;
            if (half.x > 4f)
            {
                float thick = Mathf.Max(2f, 5f * Mathf.Min(1f, _scale + 0.2f));
                var skin = Flesh.Grown(_dead ? Flesh.Dead(thick, 7f) : Flesh.Prey(thick, 7f, _hot > 0.5f), _grade);
                if (_dead) skin.tipMiddle = 0;
                Flesh.Sac(c, 0f, 0f, half.x, half.y, _grade, skin, 3f * _scale, _phase + (_hot > 0.4f ? _time * 1.6f : 0f), (_grade == Grade.S ? 0.86f : 1f) * _scale, !_dead);
            }
            _picture.End();
        }
    }
}
