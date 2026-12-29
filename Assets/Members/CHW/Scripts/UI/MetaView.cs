using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 연구. 게임이 끝나면 받는 연구 데이터로 노드를 하나씩 열어 가고, 오른쪽에서는 다음 판에 쓸 뽑기권을 산다.
    /// 한가운데의 노드 하나에서 핏줄이 사방으로 갈라지고, 바깥으로 갈수록 값도 효과도 커진다. 자리와 이어짐은 전부 데이터 파일(MetaUpgradeData)에 적혀 있다.
    /// </summary>
    public class MetaView : UiScreen
    {
        [SerializeField] TissueGraphic tissue;
        [SerializeField] DotPicture currencySign;
        [SerializeField] Text currencyText;
        [SerializeField] Button closeButton;
        [Tooltip("한 번 누르면 되묻고, 이어서 한 번 더 누르면 연구를 전부 되돌린다")] [SerializeField] FleshButton resetButton;

        [Header("연구 노드")]
        [Tooltip("나무의 한가운데. 뿌리 노드가 여기에 놓인다")] [SerializeField] RectTransform nodeRoot;
        [SerializeField] ResearchNode nodePrefab;
        [Tooltip("노드 사이의 핏줄. 화면 전체 크기다")] [SerializeField] DotPicture vessels;

        [Header("뽑기권")]
        [SerializeField] PreySlot ticketButton;
        [SerializeField] Text ticketCost;
        [Tooltip("사 둔 뽑기권")] [SerializeField] DotPicture ticketStock;

        /// <summary>depth는 뿌리에서 몇 번째 마디인지. 바깥으로 갈수록 핏줄이 가늘다.</summary>
        class Link
        {
            public MetaUpgradeData from;
            public Vector2 a, b;
            public int depth;
            public float bow, start, duration, grown;
        }

        readonly Dictionary<MetaUpgradeData, ResearchNode> _nodes = new Dictionary<MetaUpgradeData, ResearchNode>();
        readonly List<Link> _links = new List<Link>();
        const float BranchTime = 0.2f;
        float _askUntil, _elapsed, _nextFrame, _arrival;
        bool _growing;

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

            _elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.08f);
            if (_elapsed < _nextFrame) return;
            _nextFrame = _elapsed + 1f / 30f;
            foreach (var node in _nodes.Values) node.Pulse(_elapsed);
            if (_growing) AdvanceVessels();
        }

        void Ask(bool on)
        {
            _askUntil = on ? Time.unscaledTime + 2.5f : 0f;
            resetButton.Label.text = on ? "정말?" : "초기화";
            resetButton.Chosen = on;
        }

        void ResetAll()
        {
            if (Flow.Save.research.Count == 0) { Feel.Instance.Ui(FeelEvent.Denied); return; }
            if (_askUntil <= 0f) { Ask(true); return; }
            Ask(false);
            Flow.Save.ResetResearch(Flow.Database.metaUpgrades);
            Feel.Instance.Ui(FeelEvent.NodeBuy, 0.7f);
            BeginSpread();
        }

        protected override void OnShow()
        {
            tissue.Show(Flow.Stage != null ? Flow.Stage : Flow.Database.stages[0]);
            if (_nodes.Count == 0) Build();
            Ask(false);
            BeginSpread();
        }

        void Build()
        {
            ticketButton.Picture.Show("Meta.Buy", null, Grade.C, 42f);
            var c = currencySign.Begin();
            FleshSigns.Research(c, 0f, 0f, 1.3f);
            currencySign.End();
            foreach (var data in Flow.Database.metaUpgrades)
            {
                if (data == null) continue;
                var node = Instantiate(nodePrefab, nodeRoot);
                node.Rect.anchoredPosition = new Vector2(data.place.x, -data.place.y);
                node.CostSpot = CostSpot(data, node.RadiusOf(data));
                node.BudTime = DepthOf(data) * BranchTime;
                _nodes.Add(data, node);
            }
            foreach (var data in _nodes.Keys)
                foreach (var from in data.requires) if (from != null && _nodes.ContainsKey(from)) Connect(from, data);
        }

        /// <summary>다른 가격까지 고려해 여덟 방향 중 가장 여유 있는 자리를 고른다.</summary>
        Vector2 CostSpot(MetaUpgradeData data, float radius)
        {
            float dx = radius + 8f, dy = radius + 5f;
            var spots = new[]
            {
                new Vector2(0f, radius + 13f), new Vector2(radius + 16f, 0f), new Vector2(-radius - 16f, 0f), new Vector2(0f, -radius - 12f),
                new Vector2(dx, dy), new Vector2(dx, -dy), new Vector2(-dx, dy), new Vector2(-dx, -dy)
            };
            Vector2 best = spots[0];
            float most = float.MinValue;
            foreach (var spot in spots)
            {
                Vector2 at = data.place + spot;
                float Gap(Vector2 p) => new Vector2(Mathf.Max(0f, Mathf.Abs(p.x - at.x) - 11f), Mathf.Max(0f, Mathf.Abs(p.y - at.y) - 6f)).magnitude;
                float room = float.MaxValue;
                foreach (var other in Flow.Database.metaUpgrades)
                {
                    if (other == null) continue;
                    // 값이 보이는 동안 다음 노드는 아직 작은 알이다
                    if (other != data) room = Mathf.Min(room, Gap(other.place) - (other.requires.Contains(data) ? 7f : 14f));
                    foreach (var from in other.requires)
                        for (int k = 0; from != null && k <= 10; k++) room = Mathf.Min(room, Gap(Vector2.Lerp(other.place, from.place, k / 10f)) - 3f);
                }
                foreach (var node in _nodes.Values)
                {
                    Vector2 price = node.Rect.anchoredPosition + node.CostSpot;
                    if (Mathf.Abs(price.x - at.x) < 26f && Mathf.Abs(price.y + at.y) < 16f) { room -= 50f; break; }
                }
                float x = nodeRoot.anchoredPosition.x + at.x, y = -nodeRoot.anchoredPosition.y + at.y;
                if (x < 15f || x > 520f || y < 50f || y > 352f) room -= 50f;
                if (room <= most + 1f) continue;
                most = room;
                best = spot;
            }
            return new Vector2(best.x, -best.y);
        }

        static int DepthOf(MetaUpgradeData data)
        {
            int depth = 0;
            // 서로를 앞 노드로 적는 실수를 해도 멈추지 않게 한도를 둔다
            while (depth < 20 && data.requires.Count > 0 && data.requires[0] != null) { data = data.requires[0]; depth++; }
            return depth;
        }

        void Connect(MetaUpgradeData from, MetaUpgradeData to)
        {
            Vector2 root = new Vector2(nodeRoot.anchoredPosition.x - 320f, -nodeRoot.anchoredPosition.y - 180f);
            _links.Add(new Link { from = from, a = from.place + root, b = to.place + root, depth = DepthOf(to), bow = (DotCanvas.Hash(_links.Count, 5f) - 0.5f) * 14f });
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

        bool IsOpen(Link link) => Flow.Save.Has(link.from);

        /// <summary>안쪽 마디가 자라면 그 끝에서 다음 핏줄이 갈라진다.</summary>
        void BeginSpread()
        {
            _elapsed = _nextFrame = _arrival = 0f;
            foreach (var link in _links) Grow(link, (link.depth - 1) * BranchTime, BranchTime);
            Refresh();
            foreach (var node in _nodes.Values) node.Pulse(0f);
        }

        void Grow(Link link, float start, float duration)
        {
            link.start = start;
            link.duration = duration;
            link.grown = 0f;
            _growing = true;
        }

        // 여러 갈래가 동시에 자라도 화면 크기의 그림판은 한 번만 갱신한다.
        void AdvanceVessels()
        {
            _growing = false;
            foreach (var link in _links)
            {
                if (link.grown >= 1f) continue;
                float t = Mathf.Clamp01((_elapsed - link.start) / link.duration);
                link.grown = t * (2f - t);
                if (t < 1f) _growing = true;
            }
            DrawVessels();
            if (_arrival > 0f && _elapsed >= _arrival)
            {
                _arrival = 0f;
                Feel.Instance.Ui(FeelEvent.UiHover, 1.3f);
            }
        }

        /// <summary>열린 핏줄은 막과 같은 크림색, 막힌 핏줄은 핏기가 없다.</summary>
        void DrawVessels()
        {
            var c = vessels.Begin();
            for (int pass = 0; pass < 6; pass++)
                foreach (var link in _links)
                {
                    if (link.grown <= 0f) continue;
                    bool open = IsOpen(link);
                    if (open != pass >= 3) continue;
                    int layer = pass % 3;
                    int color = layer == 0 ? 0 : layer == 1 ? (open ? 4 : 2) : open ? 6 : 3;
                    float thick = Mathf.Max(3f, 6.5f - link.depth), width = layer == 0 ? thick + 2f : layer == 1 ? thick : 1.2f;
                    const int steps = 12;
                    Vector2 last = Curve(link, 0f);
                    for (int i = 1; i <= Mathf.CeilToInt(steps * link.grown); i++)
                    {
                        Vector2 p = Curve(link, Mathf.Min(link.grown, i / (float)steps));
                        c.Line(last.x, last.y - (layer == 2 ? 1f : 0f), p.x, p.y - (layer == 2 ? 1f : 0f), color, width);
                        last = p;
                    }
                    if (layer == 2 && link.grown < 1f)
                    {
                        c.Disc(last.x, last.y, thick * 0.55f, open ? 5 : 3);
                        c.Disc(last.x, last.y - 0.5f, 1.2f, open ? 7 : 5);
                    }
                }
            vessels.End();
        }

        /// <summary>가운데가 옆으로 살짝 휜다.</summary>
        static Vector2 Curve(Link link, float k)
        {
            Vector2 d = (link.b - link.a).normalized;
            return Vector2.Lerp(link.a, link.b, k) + new Vector2(-d.y, d.x) * (Mathf.Sin(k * Mathf.PI) * link.bow);
        }

        // ───────────────────────── 사기 ─────────────────────────

        void Buy(ResearchNode node)
        {
            if (!Flow.Save.TryBuy(node.Data))
            {
                Feel.Instance.Ui(FeelEvent.Denied);
                node.Refuse();
                if (Flow.Save.IsOpen(node.Data) && !Flow.Save.Has(node.Data)) currencyText.Refuse();
                return;
            }
            Feel.Instance.Ui(FeelEvent.NodeBuy, 1f + DepthOf(node.Data) * 0.06f);
            foreach (var link in _links)
            {
                if (link.from != node.Data) continue;
                Grow(link, _elapsed, 0.36f);
                _arrival = link.start + link.duration;
            }
            Refresh();
            node.Pop();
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
