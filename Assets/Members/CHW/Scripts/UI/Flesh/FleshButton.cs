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
        bool _inside, _lit, _dirty = true, _chosen, _dead, _call, _ring, _alert;

        /// <summary>알리는 동안 한 번 뛰는 데 걸리는 시간(초)과 그것을 나눠 그리는 장면 수.</summary>
        const float BeatSeconds = 1.1f;
        const int Beats = 20;
        /// <summary>지금 그리는 장면. 알리지 않을 때는 -1이다.</summary>
        int _beat = -1;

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

        /// <summary>지금 이것부터 누르라고 부르는 상태. 호박색으로 차고 바깥에 고리가 깜빡인다.</summary>
        public bool Call { get => _call; set { if (_call == value) return; _call = value; _dirty = true; } }

        /// <summary>쓸 것이 남아 있다고 알리는 상태. 왼쪽 끝에 빨간 점이 뛰고, 둘레로 호박색 고리가 퍼지고, 곁의 그림이 들썩인다.</summary>
        public bool Alert { get => _alert; set { if (_alert == value) return; _alert = value; _dirty = true; } }

        /// <summary>글자의 색. Palette.Dots의 번호고, 0이면 늘 쓰는 흰색이다.</summary>
        public int Tint { get; set; }

        public Sign Mark { get => sign; set { if (sign == value) return; sign = value; _dirty = true; } }

        Grade _ticket;
        /// <summary>뽑기권 그림이 보장하는 등급.</summary>
        public Grade Ticket { get => _ticket; set { if (_ticket == value) return; _ticket = value; _dirty = true; } }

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
            int beat = _alert && !_dead ? Mathf.FloorToInt(Mathf.Repeat(Time.unscaledTime / BeatSeconds, 1f) * Beats) : -1;
            if (beat != _beat) { _beat = beat; _dirty = true; }
            bool ring = _call && beat < 0 && !_dead && Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f;
            if (ring != _ring) { _ring = ring; _dirty = true; }
            if (_dirty) Paint();
        }

        void Paint()
        {
            _dirty = false;
            if (_picture == null) return;
            var c = _picture.Begin();
            // 그림이 들어가는 버튼은 고르면 채우지 않고 선만 밝힌다. 하얀 세포가 크림색에 묻히기 때문이다
            bool full = !_dead && (_chosen || !quiet) && Extra == null;
            bool alert = _beat >= 0;
            float beat = _beat / (float)Beats;
            if (_ring) Flesh.Plate(c, body.x + 8f, body.y + 8f, -1, 18);
            if (alert && beat < 0.6f)
            {
                // 고리는 그림 칸의 여백(6도트)을 넘지 않게 다섯 도트까지만 퍼진다
                float wide = 2f * (1 + Mathf.FloorToInt(beat / 0.6f * 5f));
                Flesh.Plate(c, body.x + wide, body.y + wide, -1, beat < 0.25f ? 18 : beat < 0.45f ? 17 : 16);
            }
            if (_dead) Flesh.Plate(c, body.x, body.y, 0, 2);
            else if (_call && full) Flesh.Plate(c, body.x, body.y, _lit ? 7 : 18, _lit ? 7 : 18);
            else if (full) Flesh.Plate(c, body.x, body.y, _lit ? 7 : 6, _lit ? 7 : 6);
            else if (_chosen) Flesh.Plate(c, body.x, body.y, 2, 7);
            else Flesh.Plate(c, body.x, body.y, _lit ? 1 : 0, alert ? 18 : _lit ? 6 : 3);
            float up = alert ? Mathf.Round(Mathf.Sin(Mathf.Clamp01(beat / 0.3f) * Mathf.PI) * 2f) : 0f;
            switch (sign)
            {
                case Sign.Ticket: FleshSigns.Ticket(c, signAt.x, signAt.y - up, _dead, _ticket); break;
                case Sign.Growth: FleshSigns.Growth(c, signAt.x, signAt.y, 5f); break;
                case Sign.Research: FleshSigns.Research(c, signAt.x, signAt.y); break;
            }
            Extra?.Invoke(c);
            if (alert) Dot(c, -body.x * 0.5f, beat);
            _picture.End();
            if (label != null) label.color = Palette.Dots[_dead ? 3 : full ? 0 : Tint > 0 ? Tint : _lit || alert ? 7 : 5];
        }

        /// <summary>왼쪽 테두리에 걸친 빨간 점. 뛰는 순간 한 도트 커지며 밝아진다.</summary>
        static void Dot(DotCanvas c, float x, float beat)
        {
            bool jump = beat < 0.2f;
            float r = jump ? 4.6f : 3.6f;
            c.Disc(x, 0f, r + 1.2f, 0);
            c.Disc(x, 0f, r, jump ? 11 : 10);
            c.Disc(x, 0f, r - 1f, jump ? 12 : 11);
            c.Px(x - 1f, -2f, 7);
        }
    }
}
