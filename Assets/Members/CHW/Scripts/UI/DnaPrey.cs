using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>DNA 하나. 목록과 도감에서는 왼쪽의 작은 먹이 옆에, 뽑기 결과에서는 큰 먹이 아래에 이름과 효과가 적힌다.</summary>
    public class DnaPrey : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] PreyPicture picture;
        [SerializeField] Text gradeText;
        [SerializeField] Text nameText;
        [SerializeField] Text effectText;
        [Tooltip("잘 맞는 시작 노드의 세포 모습")] [SerializeField] CellPortrait match;
        [Tooltip("등급마다의 반지름 (도트). 뾰족한 것까지 넣은 크기가 칸에 들어가야 한다")] [SerializeField] float[] radius = { 17f, 16f, 14f, 14f };
        [SerializeField] float textWidth = 170f;
        [Tooltip("먹이 아래 가운데에 적을 때 켠다")] [SerializeField] bool centered;
        [Tooltip("가운데에 적을 때, 먹이 크기에 맞춰 오르내리는 글")] [SerializeField] RectTransform words;

        public DnaData Data { get; private set; }
        /// <summary>효과 글. 'DNA 합계'도 같은 글꼴로 적으려고 본으로 쓴다.</summary>
        public Text EffectText => effectText;
        public PreyPicture Picture => picture;
        /// <summary>목록에서 차지하는 높이. 효과가 길면 늘어난다.</summary>
        public float Height { get; private set; }
        RectTransform Rect => (RectTransform)transform;

        public void Bind(DnaData data) => Bind(data, radius[(int)data.grade]);

        public void Bind(DnaData data, float r)
        {
            Data = data;
            picture.Show(data, r);
            if (words != null) words.anchoredPosition = new Vector2(0f, -Mathf.Round(Flesh.ReachOf(data.grade, r) + 17f));
            var tech = data.recommended != TechType.None ? GameFlow.Instance.Database.Tech(data.recommended) : null;
            Write(data.grade, data.displayName, StatText.Describe(data.description, data.stats, data.abilities), tech != null ? tech.look : null);
        }

        void Write(Grade grade, string title, string effect, CellLook fits)
        {
            gradeText.text = grade.ToString();
            gradeText.color = Flesh.ColorOf(grade);
            nameText.text = title;
            int lines = effectText.Fit(effect, textWidth);
            Height = Mathf.Max(58f, -effectText.rectTransform.anchoredPosition.y + lines * 15f + 8f);
            float g = Mathf.Ceil(gradeText.preferredWidth) + 5f, n = Mathf.Ceil(nameText.preferredWidth);
            var gr = gradeText.rectTransform;
            var nr = nameText.rectTransform;
            float left = centered ? -Mathf.Round((g + n) * 0.5f) : gr.anchoredPosition.x;
            gr.anchoredPosition = new Vector2(left, gr.anchoredPosition.y);
            nr.anchoredPosition = new Vector2(left + g, nr.anchoredPosition.y);
            if (match == null) return;
            match.gameObject.SetActive(fits != null);
            if (fits == null) return;
            match.Show(fits);
            match.rectTransform.anchoredPosition = new Vector2(left + g + n + 12f, match.rectTransform.anchoredPosition.y);
        }

        /// <summary>여러 단으로 늘어놓는다. 한 줄의 높이는 그 줄에서 가장 긴 것을 따른다.</summary>
        /// <param name="centre">자리가 남으면 가운데로 모은다</param>
        /// <param name="top">맨 위에 비워 둘 높이</param>
        public static void LayOut(List<DnaPrey> rows, int count, ScrollRect scroll, int columns, bool centre, float top = 0f)
        {
            if (count == 0) { scroll.content.sizeDelta = new Vector2(scroll.content.sizeDelta.x, top); return; }
            Vector2 view = scroll.viewport.rect.size;
            float wide = rows[0].Rect.sizeDelta.x, step = columns > 1 ? Mathf.Floor(Mathf.Min(wide + 6f, (view.x - wide) / (columns - 1))) : 0f, total = 0f, y = top;
            for (int i = 0; i < count; i += columns) total += Tallest(rows, i, columns, count);
            float left = centre ? Mathf.Floor((view.x - wide - step * (columns - 1)) * 0.5f) : 0f;
            if (centre) y = Mathf.Max(0f, Mathf.Floor((view.y - total) * 0.5f));
            for (int i = 0; i < count; i++)
            {
                var r = rows[i].Rect;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
                r.anchoredPosition = new Vector2(left + i % columns * step, -y);
                if (i % columns == columns - 1 || i == count - 1) y += Tallest(rows, i / columns * columns, columns, count);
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
            gradeText.enabled = nameText.enabled = effectText.enabled = on;
            if (match != null) match.enabled = on;
        }

        public void OnPointerEnter(PointerEventData e) => picture.Hot = true;
        public void OnPointerExit(PointerEventData e) => picture.Hot = false;
        void OnDisable() => picture.Hot = false;
    }
}
