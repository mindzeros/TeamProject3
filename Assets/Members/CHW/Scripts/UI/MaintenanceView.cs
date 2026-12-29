using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>정비 시간. 왼쪽에 내 세포들, 오른쪽에 "성장"(노드)과 "DNA" 두 쪽이 있다.</summary>
    public class MaintenanceView : UiScreen
    {
        [Header("내 세포")]
        [SerializeField] RectTransform cellRoot;
        [SerializeField] CellCard cellPrefab;
        [SerializeField] Text cellCountText;

        [Header("쪽 넘기기")]
        [SerializeField] Button growthTab;
        [SerializeField] Button dnaTab;
        [SerializeField] TechPage techPage;
        [SerializeField] DnaPage dnaPage;
        [Tooltip("할 일이 남은 쪽에 켜지는 점")] [SerializeField] Image growthBadge, dnaBadge;

        [Header("위쪽 숫자")]
        [SerializeField] Text pointText;
        [SerializeField] Text ticketText;

        [SerializeField] Button fightButton;
        [SerializeField] Text fightText;

        readonly List<CellCard> _cards = new List<CellCard>();

        public PlayerCell Selected { get; private set; }
        PlayerController Player => CellWorld.Instance.Player;

        protected override void Awake()
        {
            base.Awake();
            growthTab.onClick.AddListener(() => OpenTab(true));
            dnaTab.onClick.AddListener(() => OpenTab(false));
            fightButton.onClick.AddListener(BackToFight);
        }

        protected override void OnShow()
        {
            Selected = Player.Biggest;
            RefreshCells();
            RefreshHeader();
            // 막 뽑은 DNA를 보고 시작 노드를 고르게, 할 일이 있는 쪽을 먼저 연다
            OpenTab(GameFlow.Instance.Run.nodePoints > 0 || !HasDnaWork);
        }

        /// <summary>보관함에 DNA가 있고 붙일 빈칸도 있는지.</summary>
        bool HasDnaWork
        {
            get
            {
                var run = GameFlow.Instance.Run;
                if (run.tickets > 0) return true;
                if (run.storage.Count == 0) return false;
                foreach (var cell in Player.Cells) if (cell.Dna.Count < cell.DnaCapacity) return true;
                return false;
            }
        }

        void Update()
        {
            bool blink = Mathf.Repeat(Time.unscaledTime * 1.6f, 1f) < 0.7f;
            growthBadge.enabled = blink && GameFlow.Instance.Run != null && GameFlow.Instance.Run.nodePoints > 0;
            dnaBadge.enabled = blink && GameFlow.Instance.Run != null && HasDnaWork;
        }

        public void RefusePoints() => pointText.Refuse();

        /// <summary>뽑기를 하고 돌아왔을 때.</summary>
        public void Reopen()
        {
            RefreshHeader();
            OpenTab(GameFlow.Instance.Run.tech == null || techPage.gameObject.activeSelf);
        }

        void BackToFight()
        {
            if (GameFlow.Instance.Run.tech != null) { GameFlow.Instance.EndMaintenance(); return; }
            // 시작 노드 없이 나갈 수는 없다
            Feel.Instance.Ui(FeelEvent.Denied);
            OpenTab(true);
            techPage.CallCards();
        }

        void OpenTab(bool growth)
        {
            techPage.gameObject.SetActive(growth);
            dnaPage.gameObject.SetActive(!growth);
            growthTab.image.color = growth ? Palette.Paper : Palette.PaperDark;
            dnaTab.image.color = growth ? Palette.PaperDark : Palette.Paper;
            if (growth) techPage.Open(this);
            else dnaPage.Open(this);
        }

        public void RefreshAll(bool popEveryCell)
        {
            RefreshCells();
            RefreshHeader();
            if (techPage.gameObject.activeSelf) techPage.Refresh();
            if (dnaPage.gameObject.activeSelf) dnaPage.Refresh();
            if (popEveryCell) foreach (var c in _cards) if (c.gameObject.activeSelf) c.Pop();
        }

        public void RefreshHeader()
        {
            var run = GameFlow.Instance.Run;
            SetNumber(pointText, run.nodePoints);
            SetNumber(ticketText, run.tickets);
            bool ready = run.tech != null;
            fightText.text = GameFlow.Instance.State == GameState.Preparing ? "맵 고르기" : "전투";
            fightText.color = ready ? Palette.Paper : Palette.PaperDark;
            fightButton.image.color = ready ? Palette.Teal : Palette.PaperShade;
        }

        static void SetNumber(Text text, int value)
        {
            string s = value.ToString();
            if (text.text == s) return;
            text.text = s;
            text.Hop();
        }

        void RefreshCells()
        {
            var cells = new List<PlayerCell>(Player.Cells);
            cells.Sort((a, b) => b.Size.CompareTo(a.Size));
            float biggest = cells.Count > 0 ? cells[0].Size : 1f;
            cellCountText.text = Player.UnlimitedCells ? "x" + cells.Count : cells.Count + "/" + Player.MaxCells;

            while (_cards.Count < cells.Count) _cards.Add(Instantiate(cellPrefab, cellRoot));
            for (int i = 0; i < _cards.Count; i++)
            {
                _cards[i].gameObject.SetActive(i < cells.Count);
                if (i < cells.Count) _cards[i].Bind(cells[i], Player.Look, biggest, cells[i] == Selected, SelectCell);
            }
        }

        /// <summary>세포를 누르면 그 세포가 골라진다. DNA 쪽에서는 그 세포의 칸이 보인다.</summary>
        void SelectCell(PlayerCell cell)
        {
            Selected = cell;
            RefreshAll(false);
            PopSelected();
        }

        public void PopSelected()
        {
            foreach (var c in _cards) if (c.gameObject.activeSelf && c.Cell == Selected) c.Pop();
        }
    }
}
