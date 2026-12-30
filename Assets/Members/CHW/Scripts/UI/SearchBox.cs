using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>검색어를 적는 칸. 한글을 조합하는 중에도 바로바로 검색어가 바뀐다.</summary>
    [RequireComponent(typeof(DotPicture), typeof(InputField))]
    public class SearchBox : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("칸의 크기 (도트). 그림 칸은 이보다 사방으로 조금 커야 한다")] [SerializeField] Vector2 body = new Vector2(236f, 26f);
        [Tooltip("적은 것이 있을 때만 나오는 지우기 자리")] [SerializeField] Button clearButton;

        InputField _field;
        DotPicture _picture;
        bool _inside, _busy;
        int _painted = -1;

        /// <summary>지금 적혀 있는 검색어. 조합 중인 글자까지 들어 있다.</summary>
        public string Query { get; private set; } = "";
        public event Action Changed;

        void Awake()
        {
            _field = GetComponent<InputField>();
            _picture = GetComponent<DotPicture>();
            clearButton.onClick.AddListener(() => { Feel.Instance.Ui(FeelEvent.UiClick); Clear(); });
        }

        void OnEnable() => _painted = -1;
        void OnDisable() => _inside = _busy = false;
        public void OnPointerEnter(PointerEventData e) => _inside = true;
        public void OnPointerExit(PointerEventData e) => _inside = false;

        /// <summary>ESC. 적던 것이 있으면 지우고 true를 준다. 입력 칸이 ESC를 먼저 받아 갔을 수 있어서 바로 앞 프레임의 상태로 정한다.</summary>
        public bool Back()
        {
            if (!_busy) return false;
            Clear();
            return true;
        }

        public void Clear()
        {
            if (_field == null) return;
            var system = EventSystem.current;
            if (system != null && system.currentSelectedGameObject == gameObject) system.SetSelectedGameObject(null);
            _field.text = "";
            _busy = false;
            Read();
        }

        void Update()
        {
            Read();
            Paint();
        }

        void LateUpdate() => _busy = _field.isFocused || Query.Length > 0;

        void Read()
        {
            string now = _field.text;
            var system = EventSystem.current;
            if (_field.isFocused && system != null && system.currentInputModule != null) now += system.currentInputModule.input.compositionString;
            if (now == Query) return;
            Query = now;
            Changed?.Invoke();
        }

        void Paint()
        {
            bool any = Query.Length > 0;
            int state = (_field.isFocused ? 4 : 0) + (_inside ? 2 : 0) + (any ? 1 : 0);
            if (state == _painted) return;
            _painted = state;
            clearButton.gameObject.SetActive(any);
            var c = _picture.Begin();
            Flesh.Plate(c, body.x, body.y, _field.isFocused || _inside ? 1 : 0, _field.isFocused ? 7 : _inside ? 6 : 3);
            float x = -body.x * 0.5f + 14f;
            int glass = _field.isFocused || any ? 6 : 4;
            c.Ring(x, -1f, 4.5f, 1.5f, glass);
            c.Line(x + 3f, 2f, x + 6f, 5f, glass, 2f);
            if (any)
            {
                x = body.x * 0.5f - 14f;
                c.Line(x - 3f, -3f, x + 3f, 3f, 5, 1.5f);
                c.Line(x - 3f, 3f, x + 3f, -3f, 5, 1.5f);
            }
            _picture.End();
        }
    }
}
