using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 연구. 게임이 끝나면 받는 연구 데이터로 노드를 하나씩 열어 가고, 오른쪽에서는 다음 판에 쓸 뽑기권을 산다.
    /// 노드의 자리와 이어짐은 전부 데이터 파일(MetaUpgradeData)에 적혀 있다.
    /// </summary>
    public class MetaView : UiScreen
    {
        [SerializeField] Text currencyText;
        [SerializeField] Button closeButton;

        [Header("연구 노드")]
        [Tooltip("아래 중앙에서 위로 성장한다")] [SerializeField] RectTransform nodeRoot;
        [SerializeField] RectTransform lineRoot;
        [SerializeField] ResearchNode nodePrefab;
        [SerializeField] Image linePrefab;
        [Tooltip("모든 가지가 시작되는 세포")] [SerializeField] RectTransform core;
        [Tooltip("칸 하나의 너비와 높이")] [SerializeField] Vector2 cell = new Vector2(80f, 54f);
        [Tooltip("노드 원판의 반지름")] [SerializeField] float discRadius = 16f;

        [Header("뽑기권")]
        [SerializeField] Button ticketButton;
        [SerializeField] Text ticketCost;
        [SerializeField] RectTransform ticketRoot;
        [Tooltip("사 둔 뽑기권 한 장")] [SerializeField] Image ticketPrefab;
        [SerializeField] RectTransform ticketIcon;

        class Link { public MetaUpgradeData from, to; public Image line; public Vector2 delta; }

        readonly Dictionary<MetaUpgradeData, ResearchNode> _nodes = new Dictionary<MetaUpgradeData, ResearchNode>();
        readonly List<Link> _links = new List<Link>();
        readonly List<Image> _tickets = new List<Image>();

        ScrollRect _scroll;
        float _middle;
        float _step;
        float RowHeight => Mathf.Max(74f, cell.y);

        public event Action Closed;

        GameFlow Flow => GameFlow.Instance;

        protected override void Awake()
        {
            base.Awake();
            closeButton.onClick.AddListener(Close);
            ticketButton.onClick.AddListener(BuyTicket);
        }

        public void Close() => Closed?.Invoke();

        protected override void OnShow()
        {
            if (_scroll == null) Build();
            _scroll.StopMovement();
            _scroll.content.anchoredPosition = Vector2.zero;
            Refresh();
        }

        void Build()
        {
            BuildViewport();
            foreach (var data in Flow.Database.metaUpgrades)
            {
                if (data == null) continue;
                var node = Instantiate(nodePrefab, nodeRoot);
                node.Rect.anchoredPosition = At(data);
                _nodes.Add(data, node);
            }
            foreach (var data in _nodes.Keys)
            {
                if (data.requires.Count == 0) Connect(null, data);
                foreach (var from in data.requires) if (from != null && _nodes.ContainsKey(from)) Connect(from, data);
            }
        }

        void BuildViewport()
        {
            float left = 0, right = 0, depth = 0;
            foreach (var data in Flow.Database.metaUpgrades)
            {
                if (data == null) continue;
                left = Mathf.Min(left, data.place.y);
                right = Mathf.Max(right, data.place.y);
                depth = Mathf.Max(depth, data.place.x);
            }

            var view = new GameObject("연구 영역", typeof(RectTransform), typeof(Image), typeof(RectMask2D))
                .GetComponent<RectTransform>();
            view.SetParent(nodeRoot.parent, false);
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.one;
            view.offsetMin = new Vector2(12, 14);
            view.offsetMax = new Vector2(-148, -36);
            view.GetComponent<Image>().color = Color.clear;

            _middle = (left + right) * 0.5f;
            _step = Mathf.Min(cell.x, (view.rect.width - 60f) / Mathf.Max(1, right - left));
            var content = new GameObject("연구 계통도", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(view, false);
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.right;
            content.pivot = new Vector2(0.5f, 0);
            content.sizeDelta = new Vector2(0, 64 + depth * RowHeight);
            foreach (var root in new[] { lineRoot, nodeRoot })
            {
                root.SetParent(content, false);
                root.anchorMin = root.anchorMax = new Vector2(0.5f, 0);
                root.anchoredPosition = new Vector2(0, 30);
            }
            core.anchoredPosition = Vector2.zero;
            _scroll = view.gameObject.AddComponent<ScrollRect>();
            _scroll.content = content;
            _scroll.viewport = view;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 28;
        }

        // 데이터의 열은 연구 단계, 행은 좌우 가지로 쓴다.
        Vector2 At(MetaUpgradeData data) => new Vector2(
            Mathf.Round((data.place.y - _middle) * _step), Mathf.Round(data.place.x * RowHeight));

        void Connect(MetaUpgradeData from, MetaUpgradeData to)
        {
            Vector2 a = from != null ? At(from) : core.anchoredPosition;
            Vector2 diff = At(to) - a;
            var line = Instantiate(linePrefab, lineRoot);
            line.raycastTarget = false;
            var r = line.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(0, 0.5f);
            r.anchoredPosition = a + diff.normalized * discRadius;
            r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);
            _links.Add(new Link { from = from, to = to, line = line, delta = diff });
        }

        void Refresh()
        {
            var save = Flow.Save;
            currencyText.text = save.currency.ToString();
            foreach (var pair in _nodes) pair.Value.Bind(pair.Key, save, Buy);

            // 열린 줄이 닫힌 줄 위에 그려지게 한다
            foreach (var link in _links)
            {
                bool open = IsOpen(link);
                // 가격이 없는 노드는 단계 점 바로 아래까지 선을 잇는다.
                bool price = save.IsOpen(link.to) && save.LevelOf(link.to) < link.to.maxLevel;
                Vector2 dir = link.delta.normalized;
                float inset = Mathf.Min((price ? 38f : 26f) / Mathf.Max(0.01f, dir.y),
                    18f / Mathf.Max(0.01f, Mathf.Abs(dir.x)));
                link.line.rectTransform.sizeDelta = new Vector2(Mathf.Max(0, link.delta.magnitude - discRadius - inset), 2);
                link.line.color = open ? UiPalette.Blood : UiPalette.PaperDark;
                if (open) link.line.transform.SetAsLastSibling();
            }

            var config = Flow.Database.config;
            while (_tickets.Count < config.ticketStock) _tickets.Add(Instantiate(ticketPrefab, ticketRoot));
            for (int i = 0; i < _tickets.Count; i++)
            {
                _tickets[i].gameObject.SetActive(i < config.ticketStock || i < save.tickets);
                _tickets[i].color = i < save.tickets ? UiPalette.Gold : UiPalette.Tissue;
            }
            bool full = save.tickets >= config.ticketStock, can = save.CanBuyTicket(config);
            ticketCost.text = full ? "가득" : config.TicketCostAt(save.tickets).ToString();
            ticketCost.color = can ? UiPalette.Ink : UiPalette.ActionMutedText;
            ticketButton.image.color = can ? UiPalette.ActionReady : UiPalette.PaperShade;
        }

        bool IsOpen(Link link) => link.from == null || Flow.Save.LevelOf(link.from) > 0;

        void Buy(ResearchNode node)
        {
            bool first = Flow.Save.LevelOf(node.Data) == 0;
            if (!Flow.Save.TryBuy(node.Data))
            {
                Feel.Instance.Ui(FeelEvent.Denied);
                node.Refuse();
                if (Flow.Save.IsOpen(node.Data)) currencyText.Refuse();
                return;
            }
            Feel.Instance.Ui(FeelEvent.NodeBuy, 1f + Flow.Save.LevelOf(node.Data) * 0.06f);
            Refresh();
            node.Pop();
            if (first) foreach (var link in _links) if (link.from == node.Data) Grow(link);
        }

        /// <summary>처음 연구한 노드에서 다음 노드로 줄이 뻗어 나간다.</summary>
        void Grow(Link link)
        {
            var t = link.line.rectTransform;
            t.DOKill();
            t.localScale = new Vector3(0f, 1f, 1f);
            t.DOScaleX(1f, 0.36f).SetEase(Ease.Linear).SetUpdate(true);
            DOVirtual.DelayedCall(0.36f, () => Feel.Instance.Ui(FeelEvent.UiHover, 1.3f)).SetLink(gameObject);
        }

        void BuyTicket()
        {
            if (!Flow.Save.TryBuyTicket(Flow.Database.config))
            {
                Feel.Instance.Ui(FeelEvent.Denied);
                ticketButton.Refuse();
                return;
            }
            Feel.Instance.Ui(FeelEvent.Ticket);
            Refresh();
            ticketIcon.Hop(8f);
            _tickets[Flow.Save.tickets - 1].transform.Hop(5f);
        }
    }
}
