using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 막으로 된 이름표. 누를 수 있는 것에만 쓴다. 마우스를 올리면 부풀며 테두리가 희게 켜지고, 누르면 쭈그러든다.
    /// </summary>
    [RequireComponent(typeof(DotPicture))]
    public class FleshButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [Tooltip("막의 크기 (도트). 그림 칸은 이보다 사방으로 조금 커야 한다")] [SerializeField] Vector2 body = new Vector2(128f, 34f);
        [SerializeField] Text label;
        [Tooltip("이름 곁에 그리는 것")] [SerializeField] Sign sign;
        [Tooltip("그림이 놓이는 자리. 막 가운데가 0")] [SerializeField] Vector2 signAt;

        [Tooltip("누를 수 있지만 먼저 볼 것은 아닐 때 켠다. 막과 글자가 어두워진다")] [SerializeField] bool quiet;

        public enum Sign { None, Ticket, Growth, Research }

        DotPicture _picture;
        Button _button;
        float _hot, _press, _phase;
        bool _inside, _down, _dirty = true, _chosen, _dead;

        public Vector2 Body { get => body; set { if (body == value) return; body = value; _dirty = true; } }
        public Text Label => label;
        /// <summary>막 위에 더 그릴 것이 있을 때.</summary>
        public Action<DotCanvas> Extra;
        public bool Inside => _inside;

        /// <summary>여러 개 중 지금 고른 것.</summary>
        public bool Chosen { get => _chosen; set { if (_chosen == value) return; _chosen = value; _dirty = true; } }

        /// <summary>눌러도 되지 않는 상태. 핏기가 빠진다.</summary>
        public bool Dead { get => _dead; set { if (_dead == value) return; _dead = value; _dirty = true; } }

        /// <summary>누를 수 있지만 지금 볼 것은 아닌 상태. 막과 글자가 어두워진다.</summary>
        public bool Quiet { get => quiet; set { if (quiet == value) return; quiet = value; _dirty = true; } }

        public Sign Mark { get => sign; set { if (sign == value) return; sign = value; _dirty = true; } }

        void Awake()
        {
            _picture = GetComponent<DotPicture>();
            _button = GetComponent<Button>();
            _phase = transform.GetSiblingIndex() * 1.7f + body.x * 0.1f;
        }

        void OnEnable() => _dirty = true;

        void OnDisable()
        {
            _inside = _down = false;
            _hot = _press = 0f;
        }

        public void Redraw() => _dirty = true;

        public void OnPointerEnter(PointerEventData e) => _inside = true;
        public void OnPointerExit(PointerEventData e) => _inside = _down = false;
        public void OnPointerDown(PointerEventData e) => _down = true;
        public void OnPointerUp(PointerEventData e) => _down = false;

        void Update()
        {
            float dt = Time.unscaledDeltaTime, k = 1f - Mathf.Exp(-18f * dt);
            bool can = !_dead && (_button == null || _button.interactable);
            float hot = _inside && can ? 1f : 0f, press = _down && can ? 1f : 0f;
            if (Mathf.Abs(hot - _hot) > 0.01f || Mathf.Abs(press - _press) > 0.01f)
            {
                _hot = Mathf.Lerp(_hot, hot, k);
                _press = Mathf.Lerp(_press, press, 1f - Mathf.Exp(-40f * dt));
                _dirty = true;
            }
            else if (_hot != hot || _press != press) { _hot = hot; _press = press; _dirty = true; }
            if (_dirty) Paint();
        }

        void Paint()
        {
            _dirty = false;
            if (_picture == null) return;
            var c = _picture.Begin();
            float g = _hot * 3f - _press * 3f, thick = body.y > 28f ? 3f : 2f;
            bool dim = quiet && !_dead && _hot < 0.5f;
            var skin = _dead ? Flesh.Dead(thick, body.y * 0.2f) : dim ? Flesh.Quiet(thick, body.y * 0.2f) : Flesh.Prey(thick, body.y * 0.2f, _hot > 0.5f);
            if (!_dead && !dim) { skin.fill = _chosen ? 36 : 35; skin.shade = _chosen ? 35 : 34; }
            Flesh.Pill(c, 0f, 0f, body.x + g * 2f, body.y + g, skin, body.y > 28f ? 1.1f : 0.7f, _phase + _hot * 1.5f);
            switch (sign)
            {
                case Sign.Ticket: FleshSigns.Ticket(c, signAt.x, signAt.y, _dead); break;
                case Sign.Growth: FleshSigns.Growth(c, signAt.x, signAt.y, 5f); break;
                case Sign.Research: FleshSigns.Research(c, signAt.x, signAt.y); break;
            }
            Extra?.Invoke(c);
            _picture.End();
            if (label != null) label.color = Palette.Dots[_dead ? 4 : dim ? 5 : 7];
        }
    }
}
