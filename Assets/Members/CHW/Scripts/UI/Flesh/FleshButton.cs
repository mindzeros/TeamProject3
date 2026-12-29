using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 버튼. 무늬 없이 한 색으로 채운 알약 모양이고, 좁고 높으면 동그라미가 된다.
    /// 먼저 볼 버튼은 크림색으로 차 있고 글자가 어둡다. 나머지는 어두운 바탕에 한 도트짜리 선만 두른다. 마우스를 올리면 선이 밝아진다.
    /// </summary>
    [RequireComponent(typeof(DotPicture))]
    public class FleshButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("버튼의 크기 (도트). 그림 칸은 이보다 사방으로 조금 커야 한다")] [SerializeField] Vector2 body = new Vector2(128f, 34f);
        [SerializeField] Text label;
        [Tooltip("이름 곁에 그리는 것")] [SerializeField] Sign sign;
        [Tooltip("그림이 놓이는 자리. 버튼 가운데가 0")] [SerializeField] Vector2 signAt;

        [Tooltip("누를 수 있지만 먼저 볼 것은 아닐 때 켠다. 선만 남는다")] [SerializeField] bool quiet;

        public enum Sign { None, Ticket, Growth, Research }

        DotPicture _picture;
        Button _button;
        bool _inside, _lit, _dirty = true, _chosen, _dead;

        public Text Label => label;
        /// <summary>버튼 위에 더 그릴 것이 있을 때.</summary>
        public Action<DotCanvas> Extra;
        public bool Inside => _inside;

        /// <summary>여러 개 중 지금 고른 것.</summary>
        public bool Chosen { get => _chosen; set { if (_chosen == value) return; _chosen = value; _dirty = true; } }

        /// <summary>눌러도 되지 않는 상태. 핏기가 빠진다.</summary>
        public bool Dead { get => _dead; set { if (_dead == value) return; _dead = value; _dirty = true; } }

        /// <summary>누를 수 있지만 지금 볼 것은 아닌 상태.</summary>
        public bool Quiet { get => quiet; set { if (quiet == value) return; quiet = value; _dirty = true; } }

        /// <summary>글자의 색. Palette.Dots의 번호고, 0이면 늘 쓰는 흰색이다.</summary>
        public int Tint { get; set; }

        public Sign Mark { get => sign; set { if (sign == value) return; sign = value; _dirty = true; } }

        void Awake()
        {
            _picture = GetComponent<DotPicture>();
            _button = GetComponent<Button>();
        }

        void OnEnable() => _dirty = true;
        void OnDisable() => _inside = false;

        public void OnPointerEnter(PointerEventData e) => _inside = true;
        public void OnPointerExit(PointerEventData e) => _inside = false;

        void Update()
        {
            bool lit = _inside && !_dead && (_button == null || _button.interactable);
            if (lit != _lit) { _lit = lit; _dirty = true; }
            if (_dirty) Paint();
        }

        void Paint()
        {
            _dirty = false;
            if (_picture == null) return;
            var c = _picture.Begin();
            // 그림이 들어가는 버튼은 고르면 채우지 않고 선만 밝힌다. 하얀 세포가 크림색에 묻히기 때문이다
            bool full = !_dead && (_chosen || !quiet) && Extra == null;
            if (_dead) Flesh.Plate(c, body.x, body.y, 0, 2);
            else if (full) Flesh.Plate(c, body.x, body.y, _lit ? 7 : 6, _lit ? 7 : 6);
            else if (_chosen) Flesh.Plate(c, body.x, body.y, 2, 7);
            else Flesh.Plate(c, body.x, body.y, _lit ? 1 : 0, _lit ? 6 : 3);
            switch (sign)
            {
                case Sign.Ticket: FleshSigns.Ticket(c, signAt.x, signAt.y, _dead); break;
                case Sign.Growth: FleshSigns.Growth(c, signAt.x, signAt.y, 5f); break;
                case Sign.Research: FleshSigns.Research(c, signAt.x, signAt.y); break;
            }
            Extra?.Invoke(c);
            _picture.End();
            if (label != null) label.color = Palette.Dots[_dead ? 3 : full ? 0 : Tint > 0 ? Tint : _lit ? 7 : 5];
        }
    }
}
