using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>DNA 하나. 목록과 도감에서는 왼쪽의 작은 먹이 옆에, 뽑기 결과에서는 큰 먹이 아래에 이름과 효과가 적힌다.</summary>
    public class DnaPrey : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] PreyPicture picture;
        [Tooltip("등급끼리 모아 놓은 도감에서는 비워 둔다")] [SerializeField] Text gradeText;
        [SerializeField] Text nameText;
        [SerializeField] Text effectText;
        [Tooltip("잘 맞는 시작 노드의 세포 모습")] [SerializeField] CellPortrait match;
        [Tooltip("등급마다의 반지름 (도트). 뾰족한 것까지 넣은 크기가 칸에 들어가야 한다")] [SerializeField] float[] radius = { 17f, 16f, 14f, 14f };
        [SerializeField] float textWidth = 170f;
        [Tooltip("효과가 짧아도 차지하는 높이")] [SerializeField] float least = 52f;
        [Tooltip("먹이 아래 가운데에 적을 때 켠다")] [SerializeField] bool centered;
        [Tooltip("가운데에 적을 때, 먹이 크기에 맞춰 오르내리는 글")] [SerializeField] RectTransform words;

        public DnaData Data { get; private set; }
        public PreyPicture Picture => picture;
        /// <summary>목록에서 차지하는 높이. 효과가 길면 늘어난다.</summary>
        public float Height { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        /// <summary>이름과 등급 글자의 색. 가장 흔한 C는 색이 없다.</summary>
        public static int TintOf(Grade grade) => grade == Grade.S ? 17 : grade == Grade.A ? 42 : grade == Grade.B ? 32 : 6;

        public void Bind(DnaData data) => Bind(data, radius[(int)data.grade]);

        bool _dim;
        string _bright;
        Color _effectColor;

        /// <summary>지금은 고를 수 없어서 핏기가 빠진 상태. 합성에서 등급이 다른 것에 쓴다.</summary>
        public bool Dim
        {
            set
            {
                if (_dim == value) return;
                _dim = value;
                picture.SetDead(value);
                if (value)
                {
                    _bright = effectText.text;
                    _effectColor = effectText.color;
                }
                Color dull = Palette.Dots[3];
                effectText.text = value ? DotText.Plain(_bright) : _bright;
                effectText.color = value ? dull : _effectColor;
                nameText.color = value ? dull : (Color)Palette.Dots[centered ? 7 : TintOf(Data.grade)];
                if (gradeText != null) gradeText.color = value ? dull : (Color)Palette.Dots[TintOf(Data.grade)];
            }
        }

        public void Bind(DnaData data, float r)
        {
            Dim = false;
            Data = data;
            picture.Show(data, r);
            if (words != null) words.anchoredPosition = new Vector2(0f, -Mathf.Round(Flesh.ReachOf(data.grade, r) + 17f));
            var tech = data.recommended != TechType.None ? GameFlow.Instance.Database.Tech(data.recommended) : null;
            Write(data.grade, data.displayName, StatText.Describe(data.description, data.stats, data.abilities), tech != null ? tech.look : null);
        }

        void Write(Grade grade, string title, string effect, CellLook fits)
        {
            if (gradeText != null)
            {
                gradeText.text = grade.ToString();
                gradeText.color = Palette.Dots[TintOf(grade)];
            }
            nameText.text = title;
            nameText.color = Palette.Dots[centered ? 7 : TintOf(grade)];
            int lines = effectText.Fit(effect, textWidth);
            Height = Mathf.Max(least, -effectText.rectTransform.anchoredPosition.y + lines * 15f + 4f);
            float g = gradeText != null ? Mathf.Ceil(gradeText.preferredWidth) + 5f : 0f, n = Mathf.Ceil(nameText.preferredWidth);
            var nr = nameText.rectTransform;
            float left = centered ? -Mathf.Round((g + n) * 0.5f) : gradeText != null ? gradeText.rectTransform.anchoredPosition.x : nr.anchoredPosition.x;
            if (gradeText != null) gradeText.rectTransform.anchoredPosition = new Vector2(left, gradeText.rectTransform.anchoredPosition.y);
            nr.anchoredPosition = new Vector2(left + g, nr.anchoredPosition.y);
            if (match == null) return;
            match.gameObject.SetActive(fits != null);
            if (fits == null) return;
            match.Show(fits);
            match.rectTransform.anchoredPosition = new Vector2(left + g + n + 12f, match.rectTransform.anchoredPosition.y);
        }

        /// <summary>여러 단으로 늘어놓는다. 한 줄의 높이는 그 줄에서 가장 긴 것을 따른다.</summary>
        /// <param name="centre">자리가 남으면 가운데로 모은다</param>
        /// <param name="gap">줄과 줄 사이에 비워 둘 높이</param>
        public static void LayOut(List<DnaPrey> rows, int count, ScrollRect scroll, int columns, bool centre, float gap = 0f)
        {
            if (count == 0) { scroll.content.sizeDelta = new Vector2(scroll.content.sizeDelta.x, 0f); return; }
            Vector2 view = scroll.viewport.rect.size;
            float wide = rows[0].Rect.sizeDelta.x, step = columns > 1 ? Mathf.Floor(Mathf.Min(wide + 6f, (view.x - wide) / (columns - 1))) : 0f, total = 0f, y = 0f;
            for (int i = 0; i < count; i += columns) total += Tallest(rows, i, columns, count) + (i > 0 ? gap : 0f);
            float left = centre ? Mathf.Floor((view.x - wide - step * (columns - 1)) * 0.5f) : 0f;
            if (centre) y = Mathf.Max(0f, Mathf.Floor((view.y - total) * 0.5f));
            for (int i = 0; i < count; i++)
            {
                var r = rows[i].Rect;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
                r.anchoredPosition = new Vector2(left + i % columns * step, -y);
                bool last = i == count - 1;
                if (i % columns == columns - 1 || last) y += Tallest(rows, i / columns * columns, columns, count) + (last ? 0f : gap);
            }
            scroll.content.sizeDelta = new Vector2(scroll.content.sizeDelta.x, y);
        }

        static float Tallest(List<DnaPrey> rows, int from, int columns, int count)
        {
            float h = 0f;
            for (int i = from; i < from + columns && i < count; i++) h = Mathf.Max(h, rows[i].Height);
            return h;
        }

        // ───────────────────────── 맺히기 ─────────────────────────

        /// <summary>자리만 비워 둔다.</summary>
        public void Empty() => Begin(0f);

        /// <summary>작은 막이 부풀어 제 크기가 된다.</summary>
        public void Hatch(float from, float seconds)
        {
            Begin(from);
            DOTween.To(() => picture.Scale, v => picture.Scale = v, 1f, seconds).SetEase(Ease.OutBack, 1.2f).SetUpdate(true).SetTarget(picture).SetLink(gameObject);
            ShowWords(true);
        }

        void Begin(float scale)
        {
            picture.DOKill();
            picture.Scale = scale;
            ShowWords(false);
        }

        void ShowWords(bool on)
        {
            if (gradeText != null) gradeText.enabled = on;
            nameText.enabled = effectText.enabled = on;
            if (match != null) match.enabled = on;
        }

        /// <summary>눌렀을 때. 비어 있으면 보기만 하는 DNA다. 합성할 것을 고를 때 쓴다.</summary>
        public Action<DnaPrey> Clicked;
        public void OnPointerClick(PointerEventData e) => Clicked?.Invoke(this);
        public void OnPointerEnter(PointerEventData e) => picture.Hot = true;
        public void OnPointerExit(PointerEventData e) => picture.Hot = false;
        void OnDisable() => picture.Hot = false;
    }
}
