using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>연구 하나. 막 아래쪽에 박힌 알이 단계 수이고, 그 아래가 다음 단계 값이다. 마우스를 올리면 이름과 효과가 나온다.</summary>
    [RequireComponent(typeof(PreyPicture))]
    public class ResearchNode : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [Tooltip("막에 박힌 단계 알")] [SerializeField] DotPicture beads;
        [SerializeField] Text costText;
        [Tooltip("막의 반지름 (도트)")] [SerializeField] float radius = 18f;

        PreyPicture _picture;
        Action<ResearchNode> _onClick;
        int _level;
        bool _inside;

        public MetaUpgradeData Data { get; private set; }
        public RectTransform Rect => (RectTransform)transform;
        PreyPicture Picture => _picture != null ? _picture : _picture = GetComponent<PreyPicture>();

        public void Bind(MetaUpgradeData data, SaveData save, Action<ResearchNode> onClick)
        {
            if (Data != data) Picture.Show(data.name.Replace('_', '.'), data.icon, Grade.C, radius);
            Data = data;
            _onClick = onClick;
            _level = save.LevelOf(data);
            bool open = save.IsOpen(data), max = _level >= data.maxLevel;
            int cost = data.CostAt(_level);
            Picture.SetDead(!open);
            costText.text = max || !open ? "" : cost.ToString();
            costText.color = Palette.Dots[save.currency >= cost ? 28 : 4];

            var c = beads.Begin();
            for (int i = 0; i < data.maxLevel; i++)
            {
                float a = Mathf.PI * 0.5f - (i - (data.maxLevel - 1) * 0.5f) * 0.42f, x = Mathf.Cos(a) * (radius + 1f), y = Mathf.Sin(a) * (radius + 1f);
                c.Disc(x, y, 3.9f, 0);
                if (i < _level) { c.Disc(x, y, 2.9f, 17); c.Disc(x - 0.6f, y - 0.6f, 1.3f, 18); }
                else c.Disc(x, y, 2.7f, open ? 35 : 2);
            }
            beads.End();
        }

        void Explain() => InfoTip.Instance.Show(Rect, Data.displayName, StatText.DescribeLevel(Data.stats, _level, Data.maxLevel, InfoTip.Figure), true);

        /// <summary>방금 연구한 노드. 쪽지의 값도 새로 적는다.</summary>
        public void Pop()
        {
            this.Hop(6f);
            if (_inside) Explain();
        }

        public void OnPointerEnter(PointerEventData e)
        {
            _inside = Picture.Hot = true;
            Feel.Instance.Ui(FeelEvent.UiHover);
            Explain();
        }

        public void OnPointerExit(PointerEventData e) => Leave();
        void OnDisable() => Leave();
        public void OnPointerClick(PointerEventData e) => _onClick?.Invoke(this);

        void Leave()
        {
            _inside = Picture.Hot = false;
            if (InfoTip.Instance != null) InfoTip.Instance.Hide(Rect);
        }
    }
}
