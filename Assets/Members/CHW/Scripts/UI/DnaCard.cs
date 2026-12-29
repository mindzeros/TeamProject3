using System;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>DNA 라벨. 보관함, 장착 칸, 뽑기 결과, 도감에서 같이 쓴다.</summary>
    public class DnaCard : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image paper;
        [SerializeField] Image gradeStrip;
        [SerializeField] Text gradeText;
        [SerializeField] Image icon;
        [SerializeField] Text nameText;
        [SerializeField] Text effectText;
        [SerializeField] GameObject filled;
        [Tooltip("잘 맞는 시작 노드의 세포 모습")] [SerializeField] CellPortrait match;
        [Tooltip("아래 둘은 뽑기 결과 카드에만 있다")] [SerializeField] Text matchName;
        [SerializeField] GameObject matchRoot;

        Action<DnaCard> _onClick;
        bool _calling;

        public DnaData Data { get; private set; }
        public int Index { get; private set; }

        void Awake()
        {
            if (button != null) button.onClick.AddListener(() => _onClick?.Invoke(this));
        }

        /// <param name="calling">여기를 누르라고 깜빡일지</param>
        public void Bind(DnaData data, int index, bool selected, Action<DnaCard> onClick, bool calling = false)
        {
            Data = data;
            Index = index;
            _onClick = onClick;
            _calling = calling;
            if (button != null) button.interactable = onClick != null;
            filled.SetActive(data != null);
            paper.color = selected ? UiPalette.Gold : data != null ? UiPalette.Paper : UiPalette.PaperShade;
            if (data == null) return;

            Color c = UiPalette.Grade(data.grade);
            gradeStrip.color = c;
            gradeText.text = data.grade.ToString();
            gradeText.color = data.grade >= DnaGrade.A ? UiPalette.Paper : UiPalette.Ink;
            nameText.text = data.displayName;
            effectText.text = StatText.Describe(data.description, data.stats, data.abilities);
            icon.enabled = data.icon != null;
            icon.sprite = data.icon;

            var tech = data.recommended != TechType.None ? GameFlow.Instance.Database.Tech(data.recommended) : null;
            match.gameObject.SetActive(tech != null);
            if (tech != null) match.Show(tech.look);
            if (matchRoot != null) matchRoot.SetActive(tech != null);
            if (matchName != null) matchName.text = tech != null ? tech.displayName : "";
        }

        public void Pop() => filled.transform.Hop();

        void Update()
        {
            if (_calling) paper.color = Mathf.Repeat(Time.unscaledTime * 3f, 1f) < 0.5f ? UiPalette.Gold : UiPalette.Paper;
        }
    }
}
