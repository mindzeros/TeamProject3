using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>연구 화면의 노드 하나. 아래에 단계 점과 다음 단계 값이 있고, 마우스를 올리면 위에 이름과 효과가 나온다.</summary>
    public class ResearchNode : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] RectTransform body;
        [SerializeField] Image disc;
        [SerializeField] Image ring;
        [SerializeField] Image icon;
        [SerializeField] RectTransform pipRoot;
        [SerializeField] Image pipPrefab;
        [SerializeField] Text costText;
        [SerializeField] HoverArea hover;

        readonly List<Image> _pips = new List<Image>();
        Action<ResearchNode> _onClick;
        int _level;

        public MetaUpgradeData Data { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        void Awake()
        {
            button.onClick.AddListener(() => _onClick?.Invoke(this));
            hover.Entered = Explain;
            hover.Left = () => InfoTip.Instance.Hide(body);
        }

        void Explain() => InfoTip.Instance.Show(body, Data.displayName, StatText.DescribeLevel(Data.stats, _level, Data.maxLevel, InfoTip.Figure), true);

        public void Bind(MetaUpgradeData data, SaveData save, Action<ResearchNode> onClick)
        {
            Data = data;
            _onClick = onClick;
            _level = save.LevelOf(data);
            bool open = save.IsOpen(data), max = _level >= data.maxLevel;
            int cost = data.CostAt(_level);

            icon.sprite = data.icon;
            disc.color = _level > 0 ? data.color : open ? UiPalette.Paper : UiPalette.ActionMutedText;
            icon.color = open ? UiPalette.Ink : UiPalette.PaperShade;
            ring.color = max ? UiPalette.Gold : open ? UiPalette.Ink : UiPalette.Tissue;

            while (_pips.Count < data.maxLevel) _pips.Add(Instantiate(pipPrefab, pipRoot));
            for (int i = 0; i < _pips.Count; i++)
            {
                _pips[i].gameObject.SetActive(i < data.maxLevel);
                _pips[i].color = i < _level ? UiPalette.Ink : UiPalette.PaperDark;
            }
            costText.text = max || !open ? "" : cost.ToString();
            costText.color = save.currency >= cost ? UiPalette.Blood : UiPalette.PaperDark;
        }

        /// <summary>방금 연구한 노드. 쪽지의 값도 새로 적는다.</summary>
        public void Pop()
        {
            body.Hop(8f);
            if (hover.Inside) Explain();
        }

        public void Refuse() => body.Refuse();
    }
}
