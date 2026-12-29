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
        [Tooltip("왼쪽 위가 기준점이다")] [SerializeField] RectTransform nodeRoot;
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

        class Link { public MetaUpgradeData from, to; public Image[] parts; public Vector2[] points; }

        readonly Dictionary<MetaUpgradeData, ResearchNode> _nodes = new Dictionary<MetaUpgradeData, ResearchNode>();
        readonly List<Link> _links = new List<Link>();
        readonly List<Image> _tickets = new List<Image>();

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
            if (_nodes.Count == 0) Build();
            Refresh();
        }

        void Build()
        {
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

        Vector2 At(MetaUpgradeData data) => new Vector2(Mathf.Round(data.place.x * cell.x), -Mathf.Round(data.place.y * cell.y));

        /// <summary>앞 노드에서 뒤 노드로 가로, 세로, 가로로 꺾이는 줄.</summary>
        void Connect(MetaUpgradeData from, MetaUpgradeData to)
        {
            Vector2 a = from != null ? At(from) : core.anchoredPosition, b = At(to);
            float middle = Mathf.Round(b.x - cell.x * 0.5f);
            var link = new Link
            {
                from = from, to = to, parts = new Image[3],
                points = new[] { a + new Vector2(discRadius, 0f), new Vector2(middle, a.y), new Vector2(middle, b.y), b - new Vector2(discRadius, 0f) },
            };
            for (int i = 0; i < 3; i++)
            {
                link.parts[i] = Instantiate(linePrefab, lineRoot);
                var r = link.parts[i].rectTransform;
                Vector2 p = link.points[i], q = link.points[i + 1], diff = q - p;
                r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
                r.pivot = new Vector2(0f, 0.5f);
                r.anchoredPosition = p;
                r.sizeDelta = new Vector2(diff.magnitude + (i == 1 ? 0f : 1f), 2f);
                r.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);
            }
            _links.Add(link);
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
                foreach (var part in link.parts)
                {
                    part.color = open ? Palette.Blood : Palette.PaperDark;
                    if (open) part.transform.SetAsLastSibling();
                }
            }

            var config = Flow.Database.config;
            while (_tickets.Count < config.ticketStock) _tickets.Add(Instantiate(ticketPrefab, ticketRoot));
            for (int i = 0; i < _tickets.Count; i++)
            {
                _tickets[i].gameObject.SetActive(i < config.ticketStock || i < save.tickets);
                _tickets[i].color = i < save.tickets ? Palette.Amber : Palette.Tissue;
            }
            bool full = save.tickets >= config.ticketStock, can = save.CanBuyTicket(config);
            ticketCost.text = full ? "가득" : config.TicketCostAt(save.tickets).ToString();
            ticketCost.color = can ? Palette.Paper : Palette.PaperDark;
            ticketButton.image.color = can ? Palette.Blood : Palette.PaperShade;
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
            for (int i = 0; i < link.parts.Length; i++)
            {
                var t = link.parts[i].rectTransform;
                t.DOKill();
                t.localScale = new Vector3(0f, 1f, 1f);
                t.DOScaleX(1f, 0.12f).SetEase(Ease.Linear).SetDelay(i * 0.12f).SetUpdate(true);
            }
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
