using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>소리 크기. 막으로 된 관 속을 채운 만큼 커지고, 끝에 달린 알을 끌어서 바꾼다.</summary>
    [RequireComponent(typeof(DotPicture))]
    [RequireComponent(typeof(Slider))]
    public class FleshSlider : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("관의 길이와 굵기 (도트)")] [SerializeField] Vector2 body = new Vector2(120f, 10f);

        DotPicture _picture;
        Slider _slider;
        float _shown = -1f;
        bool _inside, _wasInside;

        void Awake()
        {
            _picture = GetComponent<DotPicture>();
            _slider = GetComponent<Slider>();
        }

        void OnEnable() { _shown = -1f; _inside = false; }

        public void OnPointerEnter(PointerEventData e) => _inside = true;
        public void OnPointerExit(PointerEventData e) => _inside = false;

        void Update()
        {
            float v = _slider.normalizedValue;
            if (Mathf.Approximately(v, _shown) && _inside == _wasInside) return;
            _shown = v;
            _wasInside = _inside;
            var c = _picture.Begin();
            var skin = Flesh.Prey(2f, 2f, _inside);
            Flesh.Pill(c, 0f, 0f, body.x, body.y, skin);
            float left = -body.x * 0.5f + 5f, x = left + (body.x - 10f) * v;
            if (x > left + 1f) c.Line(left, 0f, x, 0f, 37, body.y - 6f);
            Flesh.Round(c, x, 0f, 7f, skin);
            c.Disc(x, 0f, 3.4f, 38);
            _picture.End();
        }
    }
}
