using System.Collections.Generic;
using DG.Tweening;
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
        ScrollRect _scroll;
        GridLayoutGroup _grid;
        RectTransform _panel, _book, _divider;
        float _wideWidth, _wideX, _bookX, _listWidth, _dividerWidth;
        int _wideColumns;
        RectTransform _tabs;
        ContentSizeFitter _fitter;
        CanvasGroup _cellInput;
        Tween _tabTween;
        float _expansion;

        bool _growth;

        public PlayerCell Selected { get; private set; }
        PlayerController Player => CellWorld.Instance.Player;

        protected override void Awake()
        {
            base.Awake();
            _scroll = cellRoot.GetComponentInParent<ScrollRect>(true);
            _grid = cellRoot.GetComponent<GridLayoutGroup>();
            _panel = (RectTransform)_scroll.transform.parent;
            _book = (RectTransform)growthTab.transform.parent;
            _divider = (RectTransform)_panel.Find("줄");
            _wideWidth = _panel.rect.width;
            _wideX = _panel.anchoredPosition.x;
            _bookX = _book.anchoredPosition.x;
            _listWidth = cellRoot.rect.width;
            _dividerWidth = _divider.rect.width;
            _wideColumns = _grid.constraintCount;
            _fitter = cellRoot.GetComponent<ContentSizeFitter>();
            _cellInput = cellRoot.gameObject.AddComponent<CanvasGroup>();
            _grid.childAlignment = TextAnchor.UpperLeft;
            _grid.startAxis = GridLayoutGroup.Axis.Vertical;
            _grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
            // 공책이 움직여도 성장 버튼의 중심은 화면 중앙에 둔다.
            _tabs = new GameObject("정비 탭", typeof(RectTransform)).GetComponent<RectTransform>();
            _tabs.SetParent(_book, false);
            _tabs.SetAsFirstSibling();
            _tabs.anchorMin = _tabs.anchorMax = new Vector2(0.5f, 1f);
            _tabs.pivot = new Vector2(0f, 1f);
            _tabs.sizeDelta = Vector2.zero;
            growthTab.transform.SetParent(_tabs, false);
            dnaTab.transform.SetParent(_tabs, false);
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
            OpenTab(GameFlow.Instance.Run.nodePoints > 0 || !HasDnaWork, false);
        }

        void OnDisable() => _tabTween?.Kill();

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
            OpenTab(GameFlow.Instance.Run.tech == null || _growth);
        }

        void BackToFight()
        {
            if (GameFlow.Instance.Run.tech != null) { GameFlow.Instance.EndMaintenance(); return; }
            // 시작 노드 없이 나갈 수는 없다
            Feel.Instance.Ui(FeelEvent.Denied);
            OpenTab(true);
            techPage.CallCards();
        }

        void OpenTab(bool growth, bool animate = true)
        {
            if (animate && _tabTween != null && growth == _growth) return;
            growthTab.image.color = growth ? UiPalette.Paper : UiPalette.Gold;
            dnaTab.image.color = growth ? UiPalette.Gold : UiPalette.Paper;
            if (!animate || growth != _growth) MovePanels(growth, animate);
            // 성장 카드는 공책이 중앙에 도착한 뒤에만 펼친다.
            if (!growth || _tabTween == null) ShowPage(growth);
        }

        void ShowPage(bool growth)
        {
            techPage.gameObject.SetActive(growth);
            dnaPage.gameObject.SetActive(!growth);
            if (growth) techPage.Open(this);
            else dnaPage.Open(this);
        }

        void MovePanels(bool growth, bool animate)
        {
            _growth = growth;
            _tabTween?.Kill();
            _scroll.StopMovement();
            float target = growth ? 0f : 1f;
            float distance = Mathf.Abs(target - _expansion);
            if (!animate || distance < 0.001f)
            {
                ApplyExpansion(target);
                FinishLayout(growth);
                return;
            }

            // 넓은 배치를 가려진 상태에서 준비하고, 양방향 모두 마스크만 늘이거나 줄인다.
            if (_grid.enabled && !growth)
            {
                cellRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _listWidth);
                FinishLayout(false);
            }
            _scroll.enabled = _grid.enabled = _fitter.enabled = false;
            _cellInput.blocksRaycasts = false;
            _tabTween = DOVirtual.Float(_expansion, target, 0.38f * Mathf.Sqrt(distance), ApplyExpansion)
                .SetEase(Ease.InOutSine).SetUpdate(true)
                .OnComplete(() =>
                {
                    FinishLayout(growth);
                    if (growth) ShowPage(true);
                })
                .OnKill(() => _tabTween = null);
        }

        void ApplyExpansion(float t)
        {
            _expansion = t;
            const float gap = 10f;
            float narrow = _grid.cellSize.x + (_wideWidth - _listWidth);
            float width = Mathf.Lerp(narrow, _wideWidth, t);
            float listWidth = Mathf.Lerp(_grid.cellSize.x, _listWidth, t);
            // 성장 화면에서는 세포 목록과 공책을 합한 폭의 중심을 맞춘다.
            float x = Mathf.Lerp(-(_book.rect.width + gap) * 0.5f, _wideX, t);
            _panel.anchoredPosition = new Vector2(x, _panel.anchoredPosition.y);
            _book.anchoredPosition = new Vector2(Mathf.Lerp((narrow + gap) * 0.5f, _bookX, t), _book.anchoredPosition.y);
            var tab = (RectTransform)growthTab.transform;
            _tabs.anchoredPosition = new Vector2(-_book.anchoredPosition.x - tab.anchoredPosition.x - tab.rect.width * 0.5f, 0f);
            _panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            _divider.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Lerp(narrow - 16f, _dividerWidth, t));
            _scroll.viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, listWidth);
            cellRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, listWidth);
        }

        int RowsPerColumn(bool growth)
        {
            int count = Mathf.Max(1, Player.Cells.Count);
            if (growth) return count;
            float available = _scroll.viewport.rect.height - _grid.padding.vertical + _grid.spacing.y;
            int visible = Mathf.FloorToInt(available / (_grid.cellSize.y + _grid.spacing.y));
            int minimum = Mathf.CeilToInt(count / (float)_wideColumns);
            return Mathf.Clamp(visible, minimum, count);
        }

        float SelectedOffset(int rows)
        {
            float step = _grid.cellSize.y + _grid.spacing.y;
            float height = _grid.padding.vertical + rows * step - _grid.spacing.y;
            int index = _cards.FindIndex(c => c.gameObject.activeSelf && c.Cell == Selected);
            // 이미 보이는 카드는 그대로 두고 선택한 카드가 잘리는 경우에만 스크롤한다.
            float bottom = (Mathf.Max(0, index) % rows + 1) * step - _grid.spacing.y + _grid.padding.vertical;
            return Mathf.Max(0f, Mathf.Min(bottom, height) - _scroll.viewport.rect.height);
        }

        void FinishLayout(bool growth)
        {

            _grid.constraintCount = RowsPerColumn(growth);
            _grid.enabled = _fitter.enabled = _scroll.enabled = true;
            _cellInput.blocksRaycasts = true;
            LayoutRebuilder.ForceRebuildLayoutImmediate(cellRoot);
            cellRoot.anchoredPosition = new Vector2(0f, SelectedOffset(_grid.constraintCount));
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
            fightText.color = ready ? UiPalette.Ink : UiPalette.ActionMutedText;
            fightButton.image.color = ready ? UiPalette.ActionReady : UiPalette.ActionMuted;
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
            if (_grid.enabled) _grid.constraintCount = RowsPerColumn(_growth);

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
