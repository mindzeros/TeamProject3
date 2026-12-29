using System;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>성장 도감 위쪽의 시작 노드 고르기 버튼.</summary>
    public class CodexTech : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image paper;
        [SerializeField] CellPortrait portrait;
        [Tooltip("세포 모습이 없는 공용 변이에 쓰는 그림")] [SerializeField] Image icon;
        [SerializeField] Text nameText;

        public TechTreeData Tech { get; private set; }

        public void Bind(TechTreeData tech, Action<TechTreeData> onClick)
        {
            Tech = tech;
            nameText.text = tech.displayName;
            portrait.gameObject.SetActive(tech.look != null);
            icon.gameObject.SetActive(tech.look == null);
            if (tech.look != null) portrait.Show(tech.look);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick(tech));
        }

        public void SetSelected(bool on)
        {
            paper.color = on ? UiPalette.Wine : UiPalette.Paper;
            nameText.color = icon.color = on ? UiPalette.Paper : UiPalette.Ink;
            if (_stripe != null) _stripe.color = on ? UiPalette.Gold : _stripeColor;
        }

        Image _stripe;
        Color _stripeColor;

        public void BindFilter(string label, CellLook look, Action select, DnaGrade? grade = null)
        {
            icon.gameObject.SetActive(false);
            portrait.gameObject.SetActive(look != null);
            if (look != null)
            {
                portrait.Show(look);
                portrait.rectTransform.sizeDelta = Vector2.one * 20f;
            }
            nameText.text = label;
            nameText.alignment = TextAnchor.MiddleCenter;
            float inset = look != null ? 24f : 0f;
            var rect = nameText.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, 1f);
            rect.offsetMax = new Vector2(0f, 1f);
            if (grade.HasValue)
            {
                var stripe = new GameObject("등급 색", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                stripe.raycastTarget = false;
                _stripe = stripe;
                stripe.color = _stripeColor = UiPalette.Grade(grade.Value);
                stripe.rectTransform.SetParent(paper.transform, false);
                stripe.rectTransform.anchorMin = stripe.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                stripe.rectTransform.sizeDelta = new Vector2(5f, 15f);
                stripe.rectTransform.anchoredPosition = new Vector2(8f, 1f);
            }
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => select());
        }

        public void BindBranch(TechNode root, Action select)
        {
            portrait.gameObject.SetActive(false);
            icon.gameObject.SetActive(true);
            icon.sprite = root.icon;
            nameText.text = root.displayName + " 트리";
            nameText.rectTransform.sizeDelta = new Vector2(100f, 16f);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => select());
        }
    }
}
