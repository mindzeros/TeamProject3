using System;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>성장 도감의 노드 한 장.</summary>
    public class CodexNode : MonoBehaviour
    {
        [SerializeField] Sprite ringSprite, discSprite;
        [SerializeField] Image paper;
        [SerializeField] Image disc;
        [SerializeField] Image icon;
        [SerializeField] Text nameText;
        [SerializeField] Text effectText;
        [Tooltip("이 시작 노드를 골랐을 때만 나오는 공용 변이면 그 세포가 보인다")] [SerializeField] CellPortrait only;
        [SerializeField] HoverArea hover;

        public TechNode Node { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        public void Bind(TechNode node, Color color, CellLook onlyLook, Action<CodexNode, bool> onHover)
        {
            Node = node;
            disc.color = color;
            icon.sprite = node.icon;
            nameText.text = node.displayName;
            effectText.text = StatText.Describe(node.description, node.stats, node.abilities);
            only.gameObject.SetActive(onlyLook != null);
            if (onlyLook != null) only.Show(onlyLook);
            hover.Entered = () => onHover?.Invoke(this, true);
            hover.Left = () => onHover?.Invoke(this, false);
            Light(false);
        }

        public void PrepareDetail()
        {
            nameText.rectTransform.sizeDelta = new Vector2(106f, 16f);
            effectText.rectTransform.sizeDelta = new Vector2(124f, 104f);
            effectText.fontSize = 11;
        }

        public void ShowDetail(TechNode node, Color color)
        {
            Node = node;
            icon.sprite = node.icon;
            disc.color = color;
            nameText.text = node.displayName;
            effectText.text = StatText.Describe(node.description, node.stats, node.abilities);
            only.gameObject.SetActive(false);
        }

        public void PrepareTree()
        {
            Rect.sizeDelta = new Vector2(96f, 50f);
            Rect.pivot = new Vector2(0.5f, 0.68f);
            effectText.gameObject.SetActive(false);
            only.gameObject.SetActive(false);
            paper.sprite = ringSprite;
            paper.type = Image.Type.Simple;
            var ring = paper.rectTransform;
            ring.anchorMin = ring.anchorMax = new Vector2(0.5f, 0.68f);
            ring.sizeDelta = Vector2.one * 32f;
            ring.anchoredPosition = Vector2.zero;
            disc.sprite = discSprite;
            disc.type = Image.Type.Simple;
            disc.rectTransform.sizeDelta = Vector2.one * 30f;
            disc.rectTransform.anchoredPosition = new Vector2(1f, -1f);

            var caption = new GameObject("이름표", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            caption.raycastTarget = false;
            caption.color = UiPalette.Paper;
            var label = caption.rectTransform;
            label.SetParent(Rect, false);
            label.anchorMin = label.anchorMax = new Vector2(0.5f, 0f);
            label.anchoredPosition = new Vector2(0f, 8f);
            var text = nameText.rectTransform;
            text.SetParent(label, false);
            text.anchorMin = Vector2.zero;
            text.anchorMax = Vector2.one;
            text.offsetMin = text.offsetMax = Vector2.zero;
            nameText.alignment = TextAnchor.MiddleCenter;
            nameText.fontSize = 11;
            nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        Color _baseColor;

        public void BindTree(TechNode node, Color color, Action<CodexNode, bool> follow)
        {
            Node = node;
            _baseColor = color;
            icon.sprite = node.icon;
            nameText.text = node.displayName;
            ((RectTransform)nameText.transform.parent).sizeDelta = new Vector2(Mathf.Ceil(nameText.preferredWidth) + 8f, 16f);
            hover.Entered = () => follow(this, true);
            hover.Left = () => follow(this, false);
            Highlight(false, false);
        }

        public void Highlight(bool current, bool next)
        {
            paper.color = current ? UiPalette.Blood : next ? UiPalette.Ink : UiPalette.InkSoft;
            disc.color = current ? UiPalette.Paper : next ? UiPalette.Gold : _baseColor;
            nameText.transform.parent.GetComponent<Image>().color = next ? UiPalette.Gold : UiPalette.Paper;
            nameText.color = current ? UiPalette.Blood : UiPalette.Ink;
        }

        public void Light(bool on) => paper.color = on ? UiPalette.Gold : UiPalette.Paper;
    }
}
