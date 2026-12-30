using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 연구. 게임이 끝나면 받는 연구 데이터로 노드를 하나씩 열어 가고, 오른쪽에서는 다음 판에 쓸 뽑기권을 산다.
    /// 화면을 덮은 조직(CellTissue)의 세포 하나하나가 노드(ResearchNode)다. 한가운데의 세포에서 시작해 맞닿은 세포로 번져 나가고, 바깥으로 갈수록 값도 효과도 커진다.
    /// 자리와 이어짐은 전부 데이터 파일(MetaUpgradeData)에 적혀 있다. 올려 둔 노드의 이름, 값, 효과는 조직을 가리지 않게 화면 위의 정해진 자리에 적힌다.
    /// </summary>
    public class MetaView : UiScreen
    {
        [Tooltip("노드들이 자라는 조직. 화면 전체 크기다")] [SerializeField] CellTissue tissue;
        [SerializeField] DotPicture currencySign;
        [SerializeField] Text currencyText;
        [SerializeField] Button closeButton;
        [Tooltip("한 번 누르면 되묻고, 이어서 한 번 더 누르면 연구와 연구 데이터를 전부 비운다")] [SerializeField] FleshButton resetButton;

        [Header("연구 노드")]
        [Tooltip("뿌리 노드의 자리")] [SerializeField] RectTransform nodeRoot;
        [SerializeField] ResearchNode nodePrefab;

        [Header("보고 있는 노드")]
        [Tooltip("노드에 마우스를 올린 동안만 보인다")] [SerializeField] GameObject detail;
        [SerializeField] Text detailName;
        [Tooltip("값. 연구했거나 아직 잠겼으면 그 상태를 적는다")] [SerializeField] Text detailCost;
        [SerializeField] DotPicture detailCostSign;
        [SerializeField] Text detailEffect;

        [Header("완성도")]
        [SerializeField] Text progressPercent;
        [Tooltip("연구한 수 / 전체 수")] [SerializeField] Text progressCount;
        [SerializeField] DotPicture progressBar;

        [Header("뽑기권")]
        [SerializeField] PreySlot ticketButton;
        [SerializeField] Text ticketCost;
        [Tooltip("사 둔 뽑기권")] [SerializeField] DotPicture ticketStock;

        readonly List<ResearchNode> _nodes = new List<ResearchNode>();
        ResearchNode _shown;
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
            // 창 크기가 바뀌면 조직도 새로 자란다
            if (tissue.Stale) { Grow(); Refresh(); }
        }

        void Ask(bool on)
        {
            _askUntil = on ? Time.unscaledTime + 2.5f : 0f;
            resetButton.Label.text = on ? "정말?" : "초기화";
            resetButton.Chosen = on;
        }

        void ResetAll()
        {
            if (Flow.Save.research.Count == 0 && Flow.Save.currency == 0) { Feel.Instance.Ui(FeelEvent.Denied); return; }
            if (_askUntil <= 0f) { Ask(true); return; }
            Ask(false);
            Flow.Save.ResetResearch();
            Feel.Instance.Ui(FeelEvent.NodeBuy, 0.7f);
            Refresh();
        }

        protected override void OnShow()
        {
            if (_nodes.Count == 0) Build();
            if (tissue.Stale) Grow();
            Ask(false);
            Look(null);
            Refresh();
        }

        void Build()
        {
            ticketButton.Picture.Show("Meta.Ticket", null, Grade.C, 20f);
            var c = currencySign.Begin();
            FleshSigns.Research(c, 0f, 0f, 1.3f);
            currencySign.End();
            c = detailCostSign.Begin();
            FleshSigns.Research(c, 0f, 0f);
            detailCostSign.End();
            foreach (var data in Flow.Database.metaUpgrades)
            {
                if (data == null) continue;
                var node = Instantiate(nodePrefab, nodeRoot);
                node.Set(data, Buy, Look);
                _nodes.Add(node);
            }
        }

        /// <summary>노드의 자리마다 세포를 키우고, 노드들에게 제 세포의 모양을 나눠 준다.</summary>
        void Grow()
        {
            Vector2 half = ((RectTransform)nodeRoot.parent).rect.size * 0.5f, root = new Vector2(nodeRoot.anchoredPosition.x - half.x, -nodeRoot.anchoredPosition.y - half.y);
            tissue.Grow(_nodes.ConvertAll(node => node.SeedAt(root)));
            for (int i = 0; i < _nodes.Count; i++) _nodes[i].Take(tissue, i, root);
        }

        static int DepthOf(MetaUpgradeData data)
        {
            int depth = 0;
            // 서로를 앞 노드로 적는 실수를 해도 멈추지 않게 한도를 둔다
            while (depth < 20 && data.requires.Count > 0 && data.requires[0] != null) { data = data.requires[0]; depth++; }
            return depth;
        }

        void Refresh()
        {
            var save = Flow.Save;
            currencyText.text = save.currency.ToString();
            foreach (var node in _nodes) node.Refresh(save);
            ShowProgress();
            if (_shown != null) Look(_shown);

            var config = Flow.Database.config;
            var c = ticketStock.Begin();
            int n = Mathf.Max(config.ticketStock, save.tickets);
            for (int i = 0; i < n; i++) FleshSigns.Ticket(c, (i - (n - 1) * 0.5f) * 25f, 0f, i >= save.tickets);
            ticketStock.End();
            bool full = save.tickets >= config.ticketStock, can = save.CanBuyTicket(config);
            ticketCost.text = full ? "" : config.TicketCostAt(save.tickets).ToString();
            ticketCost.color = Palette.Dots[can ? 28 : 4];
            ticketButton.Picture.SetDead(full);
            ticketButton.Label.color = Palette.Dots[full ? 4 : 6];
        }

        // ───────────────────────── 보고 있는 노드 ─────────────────────────

        /// <summary>화면 위에 이 노드의 이름, 값, 효과를 한 덩어리로 가운데에 맞춰 적는다. 아직 알 수 없는 노드는 ???만 적는다.</summary>
        void Look(ResearchNode node)
        {
            _shown = node;
            detail.SetActive(node != null);
            if (node == null) return;
            if (node.Unknown)
            {
                detailName.text = "???";
                detailCost.text = detailEffect.text = "";
                detailCostSign.enabled = false;
                Slide(detailName, -Mathf.Round(detailName.preferredWidth * 0.5f));
                return;
            }
            var save = Flow.Save;
            var data = node.Data;
            bool bought = save.Has(data), open = save.IsOpen(data);
            detailName.text = data.displayName;
            detailCost.text = bought ? "연구 완료" : data.cost.ToString();
            detailCost.color = Palette.Dots[bought ? 17 : open && save.currency >= data.cost ? 28 : 4];
            detailCostSign.enabled = !bought;
            detailEffect.text = StatText.Describe(data.unlocks != TechType.None ? "새 시작 세포" : "", data.stats).Replace("\n", ", ") + (open ? "" : " <color=#" + ColorUtility.ToHtmlStringRGB(Palette.Dots[4]) + ">잠김</color>");

            float name = Mathf.Ceil(detailName.preferredWidth), sign = bought ? 14f : 32f, wide = name + sign + Mathf.Ceil(detailCost.preferredWidth);
            float left = -Mathf.Round(wide * 0.5f);
            Slide(detailName, left);
            Slide(detailCostSign, left + name + 20f);
            Slide(detailCost, left + name + sign);
        }

        static void Slide(Graphic target, float x) => target.rectTransform.anchoredPosition = new Vector2(x, target.rectTransform.anchoredPosition.y);

        // ───────────────────────── 완성도 ─────────────────────────

        void ShowProgress()
        {
            int done = 0;
            foreach (var node in _nodes) if (Flow.Save.Has(node.Data)) done++;
            float part = _nodes.Count > 0 ? done / (float)_nodes.Count : 0f;
            // 하나라도 남아 있으면 100%로 적지 않는다
            progressPercent.text = Mathf.FloorToInt(part * 100f) + "%";
            // 막대 위 한 줄에 100%와 나란히 들어가야 해서 띄어 쓰지 않는다
            progressCount.text = done + "/" + _nodes.Count;
            var c = progressBar.Begin();
            c.Rect(c.Left, c.Top, c.Width, c.Height, 2);
            c.Rect(c.Left, c.Top, Mathf.RoundToInt(c.Width * part), c.Height, 17);
            progressBar.End();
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
            Refresh();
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
