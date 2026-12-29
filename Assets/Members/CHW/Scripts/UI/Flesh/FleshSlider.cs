using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>소리 크기. 가는 줄 위의 알을 끌어서 바꾼다.</summary>
    [RequireComponent(typeof(DotPicture))]
    [RequireComponent(typeof(Slider))]
    public class FleshSlider : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("줄의 길이와 굵기 (도트)")] [SerializeField] Vector2 body = new Vector2(120f, 4f);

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
            int wide = Mathf.RoundToInt(body.x), high = Mathf.RoundToInt(body.y), left = -wide / 2, x = left + Mathf.RoundToInt(5f + (wide - 10f) * v);
            c.Rect(left - 1, -high / 2 - 1, wide + 2, high + 2, 0);
            c.Rect(left, -high / 2, wide, high, 2);
            c.Rect(left, -high / 2, x - left, high, 5);
            c.Disc(x, 0f, 6.2f, 0);
            c.Disc(x, 0f, 5.2f, _inside ? 7 : 6);
            _picture.End();
        }
    }
}
