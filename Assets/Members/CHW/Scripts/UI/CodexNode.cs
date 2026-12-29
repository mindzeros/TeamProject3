using System;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>성장 도감의 노드 한 장.</summary>
    public class CodexNode : MonoBehaviour
    {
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
            hover.Entered = () => onHover(this, true);
            hover.Left = () => onHover(this, false);
            Light(false);
        }

        public void Light(bool on) => paper.color = on ? Palette.Amber : Palette.Paper;
    }
}
