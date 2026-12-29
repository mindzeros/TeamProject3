using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 연구. 게임이 끝나면 받는 연구 데이터로 노드를 하나씩 열어 가고, 오른쪽에서는 다음 판에 쓸 뽑기권을 산다.
    /// 노드는 내 세포에서 뻗은 핏줄로 이어진다. 자리와 이어짐은 전부 데이터 파일(MetaUpgradeData)에 적혀 있다.
    /// </summary>
    public class MetaView : UiScreen
    {
        [SerializeField] TissueGraphic tissue;
        [SerializeField] DotPicture currencySign;
        [SerializeField] Text currencyText;
        [SerializeField] Button closeButton;
        [Tooltip("한 번 누르면 되묻고, 이어서 한 번 더 누르면 연구를 전부 되돌린다")] [SerializeField] FleshButton resetButton;

        [Header("연구 노드")]
        [Tooltip("왼쪽 위가 기준점이다")] [SerializeField] RectTransform nodeRoot;
        [SerializeField] ResearchNode nodePrefab;
        [Tooltip("노드 사이의 핏줄. 화면 전체 크기다")] [SerializeField] DotPicture vessels;
        [Tooltip("모든 가지가 시작되는 내 세포")] [SerializeField] CellPortrait core;
        [Tooltip("칸 하나의 너비와 높이")] [SerializeField] Vector2 cell = new Vector2(84f, 62f);

        [Header("뽑기권")]
        [SerializeField] PreySlot ticketButton;
        [SerializeField] Text ticketCost;
        [Tooltip("사 둔 뽑기권")] [SerializeField] DotPicture ticketStock;

        class Link { public MetaUpgradeData from, to; public Vector2 a, b; public float grown = 1f; }

        readonly Dictionary<MetaUpgradeData, ResearchNode> _nodes = new Dictionary<MetaUpgradeData, ResearchNode>();
        readonly List<Link> _links = new List<Link>();
        float _askUntil;

        public event Action Closed;

        GameFlow Flow => GameFlow.Instance;

        protected override void Awake()
        {
            base.Awake();
            closeButton.onClick.AddListener(Close);
            ticketButton.OnClick(BuyTicket);
            resetButton.GetComponent<Button>().onClick.AddListener(ResetAll);
        }

        public void Close() => Closed?.Invoke();

        void Update()
        {
            if (_askUntil > 0f && Time.unscaledTime > _askUntil) Ask(false);
        }

        void Ask(bool on)
        {
            _askUntil = on ? Time.unscaledTime + 2.5f : 0f;
            resetButton.Label.text = on ? "정말?" : "초기화";
            resetButton.Chosen = on;
        }

        void ResetAll()
        {
            if (Flow.Save.upgrades.Count == 0) { Feel.Instance.Ui(FeelEvent.Denied); return; }
            if (_askUntil <= 0f) { Ask(true); return; }
            Ask(false);
            Flow.Save.ResetResearch(Flow.Database.metaUpgrades);
            Feel.Instance.Ui(FeelEvent.NodeBuy, 0.7f);
            Refresh();
        }

        protected override void OnShow()
        {
            tissue.Show(Flow.Stage != null ? Flow.Stage : Flow.Database.stages[0]);
            if (_nodes.Count == 0) Build();
            Ask(false);
            Refresh();
        }

        void Build()
        {
            core.Show(Flow.Database.sceneCast.me);
            core.Rim(Palette.Dots[23]);
            ticketButton.Picture.Show("Meta.Buy", null, Grade.C, 42f);
            var c = currencySign.Begin();
            FleshSigns.Research(c, 0f, 0f, 1.3f);
            currencySign.End();
            foreach (var data in Flow.Database.metaUpgrades)
            {
                if (data == null) continue;
                var node = Instantiate(nodePrefab, nodeRoot);
                Vector2 at = At(data);
                node.Rect.anchoredPosition = new Vector2(at.x, -at.y);
                _nodes.Add(data, node);
            }
            foreach (var data in _nodes.Keys)
            {
                if (data.requires.Count == 0) Connect(null, data);
                foreach (var from in data.requires) if (from != null && _nodes.ContainsKey(from)) Connect(from, data);
            }
        }

        /// <summary>노드 자리. 왼쪽 위가 0이고 아래가 +y다.</summary>
        Vector2 At(MetaUpgradeData data) => new Vector2(Mathf.Round(data.place.x * cell.x), Mathf.Round(data.place.y * cell.y));

        void Connect(MetaUpgradeData from, MetaUpgradeData to)
        {
            Vector2 mid = new Vector2(320f, 180f), root = new Vector2(nodeRoot.anchoredPosition.x, -nodeRoot.anchoredPosition.y), heart = core.rectTransform.anchoredPosition;
            _links.Add(new Link { from = from, to = to, a = (from != null ? At(from) + root : new Vector2(heart.x, -heart.y)) - mid, b = At(to) + root - mid });
        }

        void Refresh()
        {
            var save = Flow.Save;
            currencyText.text = save.currency.ToString();
            foreach (var pair in _nodes) pair.Value.Bind(pair.Key, save, Buy);
            DrawVessels();

            var config = Flow.Database.config;
            var c = ticketStock.Begin();
            int n = Mathf.Max(config.ticketStock, save.tickets);
            for (int i = 0; i < n; i++) FleshSigns.Ticket(c, (i - (n - 1) * 0.5f) * 25f, 0f, i >= save.tickets);
            ticketStock.End();
            bool full = save.tickets >= config.ticketStock, can = save.CanBuyTicket(config);
            ticketCost.text = full ? "" : config.TicketCostAt(save.tickets).ToString();
            ticketCost.color = Palette.Dots[can ? 28 : 4];
            ticketButton.Picture.SetDead(full);
        }

        // ───────────────────────── 핏줄 ─────────────────────────

        bool IsOpen(Link link) => link.from == null || Flow.Save.LevelOf(link.from) > 0;

        /// <summary>열린 핏줄은 막과 같은 보라, 막힌 핏줄은 핏기가 없다.</summary>
        void DrawVessels()
        {
            var c = vessels.Begin();
            for (int pass = 0; pass < 6; pass++)
                foreach (var link in _links)
                {
                    bool open = IsOpen(link);
                    if (open != pass >= 3) continue;
                    int layer = pass % 3;
                    int color = layer == 0 ? 0 : layer == 1 ? (open ? 36 : 2) : open ? 38 : 3;
                    float width = layer == 0 ? 7f : layer == 1 ? 5f : 1.4f;
                    const int steps = 22;
                    Vector2 last = Curve(link, 0f);
                    for (int i = 1; i <= Mathf.RoundToInt(steps * link.grown); i++)
                    {
                        Vector2 p = Curve(link, i / (float)steps);
                        c.Line(last.x, last.y - (layer == 2 ? 1f : 0f), p.x, p.y - (layer == 2 ? 1f : 0f), color, width);
                        last = p;
                    }
                }
            vessels.End();
        }

        /// <summary>양 끝에서 옆으로 나와 부드럽게 이어지고, 가운데가 살짝 출렁인다.</summary>
        static Vector2 Curve(Link link, float k)
        {
            float bow = Mathf.Sin(k * Mathf.PI) * ((link.a.y + link.b.y) % 7f - 3f);
            return new Vector2(Mathf.Lerp(link.a.x, link.b.x, k), Mathf.Lerp(link.a.y, link.b.y, DotCanvas.Smooth(k)) + bow);
        }

        // ───────────────────────── 사기 ─────────────────────────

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
            if (first) foreach (var link in _links) if (link.from == node.Data) Grow(link);
            Refresh();
            node.Pop();
        }

        /// <summary>처음 연구한 노드에서 다음 노드로 핏줄이 뻗어 나간다.</summary>
        void Grow(Link link)
        {
            link.grown = 0f;
            DOTween.To(() => link.grown, v => { link.grown = v; DrawVessels(); }, 1f, 0.36f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject)
                .OnComplete(() => Feel.Instance.Ui(FeelEvent.UiHover, 1.3f)).OnKill(() => link.grown = 1f);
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
            ticketStock.Hop(6f);
        }
    }
}
