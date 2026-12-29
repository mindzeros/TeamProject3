using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>성장 도감의 노드 하나. 먹이 곁에 이름이, 아래에 효과가 적힌다.</summary>
    public class CodexNode : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] PreyPicture picture;
        [SerializeField] Text nameText;
        [SerializeField] Text effectText;
        [Tooltip("이 시작 노드를 골랐을 때만 나오는 공용 변이면 그 세포가 보인다")] [SerializeField] CellPortrait only;

        public RectTransform Rect => (RectTransform)transform;
        /// <summary>차지하는 높이. 효과가 길면 늘어난다.</summary>
        public float Height { get; private set; }
        /// <summary>데이터에 적힌 차례.</summary>
        public int Order { get; private set; }

        public void Bind(TechNode node, TechTreeData tech, CellLook onlyLook, int order)
        {
            Order = order;
            var pick = new NodePick(node);
            picture.Show(pick, tech, 12f);
            nameText.text = node.displayName;
            nameText.color = Palette.Dots[7];
            string effect = StatText.Describe(node.description, node.stats);
            if (node.maxPicks > 1) effect += "\n" + node.maxPicks + "번까지";
            int lines = effectText.Fit(effect, effectText.rectTransform.sizeDelta.x);
            Height = -effectText.rectTransform.anchoredPosition.y + lines * 15f + 6f;
            only.gameObject.SetActive(onlyLook != null);
            if (onlyLook != null) only.Show(onlyLook);
        }

        public void OnPointerEnter(PointerEventData e) => picture.Hot = true;
        public void OnPointerExit(PointerEventData e) => picture.Hot = false;
        void OnDisable() => picture.Hot = false;
    }
}
