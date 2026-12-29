using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 도감. 메인 화면과 설정창에서 연다. "DNA"에는 모든 DNA가 등급 순으로,
    /// "성장"에는 시작 노드마다 갈림길이 아래에서 위로 이어진다. 노드에 마우스를 올리면 그다음에 고를 수 있는 노드가 밝아진다.
    /// </summary>
    public class CodexView : UiScreen
    {
        [Header("쪽 넘기기")]
        [SerializeField] Button dnaTab;
        [SerializeField] Button growthTab;
        [SerializeField] Button closeButton;
        [SerializeField] GameObject dnaPage;
        [SerializeField] GameObject growthPage;

        [Header("DNA")]
        [SerializeField] ScrollRect dnaScroll;
        [SerializeField] DnaCard dnaPrefab;

        [Header("성장")]
        [SerializeField] RectTransform techRoot;
        [SerializeField] CodexTech techPrefab;
        [SerializeField] ScrollRect nodeScroll;
        [SerializeField] CodexNode nodePrefab;
        [SerializeField] Image linePrefab;
        [Tooltip("노드 사이 간격")] [SerializeField] Vector2 nodeGap = new Vector2(5f, 4f);
        [Tooltip("큰 갈래 사이 간격")] [SerializeField] float branchGap = 13f;
        [SerializeField] int columns = 5;

        readonly List<DnaCard> _dnas = new List<DnaCard>();
        readonly Dictionary<CodexTech, TechType?> _cellFilters = new Dictionary<CodexTech, TechType?>();
        readonly Dictionary<CodexTech, DnaGrade?> _gradeFilters = new Dictionary<CodexTech, DnaGrade?>();
        readonly HashSet<TechType> _cells = new HashSet<TechType>();
        readonly HashSet<DnaGrade> _grades = new HashSet<DnaGrade>();
        Text _count, _empty;
        readonly List<CodexTech> _techs = new List<CodexTech>();
        readonly List<CodexNode> _nodes = new List<CodexNode>();
        readonly List<Image> _lines = new List<Image>();
        readonly List<CodexNode> _common = new List<CodexNode>();
        readonly List<CodexTech> _branches = new List<CodexTech>();
        readonly List<(CodexNode from, CodexNode to)> _edges = new List<(CodexNode, CodexNode)>();
        readonly Dictionary<string, CodexNode> _visible = new Dictionary<string, CodexNode>();
        CodexNode _detail;
        TechTreeData _tech;
        Vector2 _origin, _area;
        const float SideWidth = 136f;
        const float LevelStep = 66f;

        GameDatabase Db => GameFlow.Instance.Database;

        protected override void Awake()
        {
            base.Awake();
            dnaTab.onClick.AddListener(() => OpenTab(true));
            growthTab.onClick.AddListener(() => OpenTab(false));
            closeButton.onClick.AddListener(Hide);
        }

        protected override void OnShow()
        {
            if (_count == null) Build();
            OpenTab(true);
            _cells.Clear();
            _grades.Clear();
            FilterDna();
            // 판 도중에 열면 지금 고른 시작 노드부터 보여 준다
            var run = GameFlow.Instance.Run;
            Select(run != null && run.tech != null ? run.tech : _techs[0].Tech);
        }

        void OpenTab(bool dna)
        {
            dnaPage.SetActive(dna);
            growthPage.SetActive(!dna);
            dnaTab.image.color = dna ? UiPalette.Paper : UiPalette.Gold;
            growthTab.image.color = dna ? UiPalette.Gold : UiPalette.Paper;
        }

        void Build()
        {
            var list = Db.dnas.FindAll(d => d != null && d.inGacha);
            list.Sort((a, b) => a.grade != b.grade ? b.grade.CompareTo(a.grade) : string.CompareOrdinal(a.name, b.name));
            foreach (var dna in list)
            {
                var card = Instantiate(dnaPrefab, dnaScroll.content);
                card.Bind(dna, 0, false, null);
                _dnas.Add(card);
            }

            BuildFilters();
            _origin = nodeScroll.viewport.anchoredPosition;
            _area = nodeScroll.viewport.sizeDelta;
            nodeScroll.movementType = ScrollRect.MovementType.Clamped;
            _detail = Instantiate(nodePrefab, growthPage.transform);
            _detail.PrepareDetail();
            var techs = Db.StartNodes();
            var common = Db.Tech(TechType.None);
            if (common != null) techs.Add(common);
            foreach (var tech in techs)
            {
                var tab = Instantiate(techPrefab, techRoot);
                tab.Bind(tech, Select);
                _techs.Add(tab);
            }
        }

        Text Label(string title, float x, float y, float width, TextAnchor alignment)
        {
            var text = new GameObject(title, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.font = dnaTab.GetComponentInChildren<Text>(true).font;
            text.fontSize = 12;
            text.color = UiPalette.InkSoft;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.text = title;
            var rect = text.rectTransform;
            rect.SetParent(dnaPage.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.sizeDelta = new Vector2(width, 26f);
            rect.anchoredPosition = new Vector2(x, -y);
            return text;
        }

        CodexTech FilterButton(string title, float x, float y, float width, System.Action clicked,
            CellLook look = null, DnaGrade? grade = null)
        {
            var tab = Instantiate(techPrefab, dnaPage.transform);
            tab.name = title;
            var rect = (RectTransform)tab.transform;
            rect.sizeDelta = new Vector2(width, 26f);
            rect.anchoredPosition = new Vector2(x, -y);
            tab.BindFilter(title, look, clicked, grade);
            return tab;
        }

        void BuildFilters()
        {
            // 필터는 스크롤 밖에 두고 목록과 스크롤바를 같은 높이만큼 줄인다.
            foreach (var rect in new[] { dnaScroll.viewport, (RectTransform)dnaScroll.verticalScrollbar.transform })
            {
                rect.anchoredPosition += Vector2.down * 64f;
                rect.sizeDelta -= Vector2.up * 64f;
            }
            Label("세포", 12, 8, 40, TextAnchor.MiddleLeft);
            Label("등급", 12, 39, 40, TextAnchor.MiddleLeft);
            _count = Label("결과", 382, 39, 199, TextAnchor.MiddleRight);
            _empty = Label("조건에 맞는 DNA가 없습니다", 12, 175, 570, TextAnchor.MiddleCenter);

            _cellFilters.Add(FilterButton("전체", 52, 8, 60, () => ToggleFilter(_cells, null)), null);
            float x = 117;
            var types = Db.StartNodes();
            float width = Mathf.Floor((400f - types.Count * 5f) / Mathf.Max(1, types.Count));
            foreach (var tech in types)
            {
                var tab = FilterButton(tech.displayName, x, 8, width,
                    () => ToggleFilter(_cells, tech.type), tech.look);
                _cellFilters.Add(tab, tech.type);
                x += width + 5f;
            }
            _cellFilters.Add(FilterButton("공용", x, 8, 64, () => ToggleFilter(_cells, TechType.None)), TechType.None);
            _gradeFilters.Add(FilterButton("전체", 52, 39, 60, () => ToggleFilter(_grades, null)), null);
            x = 117;
            foreach (var grade in new[] { DnaGrade.S, DnaGrade.A, DnaGrade.B, DnaGrade.C })
            {
                var tab = FilterButton(grade.ToString(), x, 39, 60,
                    () => ToggleFilter(_grades, grade), grade: grade);
                _gradeFilters.Add(tab, grade);
                x += 65f;
            }
        }

        void ToggleFilter<T>(HashSet<T> selected, T? value) where T : struct
        {
            if (!value.HasValue) selected.Clear();
            else if (!selected.Add(value.Value)) selected.Remove(value.Value);
            FilterDna();
        }

        static void UpdateButtons<T>(Dictionary<CodexTech, T?> buttons, HashSet<T> selected) where T : struct
        {
            foreach (var pair in buttons)
                pair.Key.SetSelected(pair.Value.HasValue ? selected.Contains(pair.Value.Value) : selected.Count == 0);
        }

        void FilterDna()
        {
            // 각 줄에서 '전체'를 제외한 항목을 모두 고르면 그 줄만 초기화한다.
            if (_cells.Count == _cellFilters.Count - 1) _cells.Clear();
            if (_grades.Count == _gradeFilters.Count - 1) _grades.Clear();
            UpdateButtons(_cellFilters, _cells);
            UpdateButtons(_gradeFilters, _grades);
            int count = 0;
            foreach (var card in _dnas)
            {
                bool show = (_cells.Count == 0 || _cells.Contains(card.Data.recommended))
                         && (_grades.Count == 0 || _grades.Contains(card.Data.grade));
                card.gameObject.SetActive(show);
                if (show) count++;
            }
            _empty.gameObject.SetActive(count == 0);
            _count.text = $"DNA  {count} / {_dnas.Count}";
            dnaScroll.StopMovement();
            LayoutRebuilder.ForceRebuildLayoutImmediate(dnaScroll.content);
            dnaScroll.content.anchoredPosition = Vector2.zero;
        }

        // ───────────────────────── 성장 ─────────────────────────

        void Select(TechTreeData tech)
        {
            _tech = tech;
            foreach (var t in _techs) t.SetSelected(t.Tech == tech);
            foreach (var tab in _branches) tab.gameObject.SetActive(false);
            foreach (var card in _common) card.gameObject.SetActive(false);
            ClearTree();
            bool tree = tech.first.Count > 0;
            _detail.gameObject.SetActive(tree);
            float inset = tree ? SideWidth + branchGap : 0f;
            nodeScroll.viewport.anchoredPosition = _origin + Vector2.right * inset;
            nodeScroll.viewport.sizeDelta = _area - Vector2.right * inset;
            if (!tree)
            {
                ShowCommon();
                return;
            }

            int count = 0;
            string first = null;
            for (int i = 0; i < tech.first.Count; i++)
            {
                var root = tech.Find(tech.first[i]);
                if (root == null) continue;
                first ??= root.id;
                int index = count++;
                if (index == _branches.Count) _branches.Add(Instantiate(techPrefab, growthPage.transform));
                var tab = _branches[index];
                tab.gameObject.SetActive(true);
                var rect = (RectTransform)tab.transform;
                rect.anchoredPosition = _origin + Vector2.down * (index * 34f + 2f);
                rect.sizeDelta = new Vector2(SideWidth, 29f);
                tab.BindBranch(root, () => ShowTree(root.id, index));
            }
            float top = count * 34f + 12f;
            _detail.Rect.anchoredPosition = _origin + Vector2.down * top;
            _detail.Rect.sizeDelta = new Vector2(SideWidth, _area.y - top - 3f);
            if (first != null) ShowTree(first, 0);
        }

        void ClearTree()
        {
            _visible.Clear();
            _edges.Clear();
            foreach (var line in _lines) line.gameObject.SetActive(false);
            foreach (var card in _nodes) card.gameObject.SetActive(false);
        }

        void SetContent(float height, bool bottom)
        {
            nodeScroll.StopMovement();
            height = Mathf.Max(_area.y, height);
            nodeScroll.content.sizeDelta = new Vector2(nodeScroll.viewport.rect.width, height);
            nodeScroll.content.anchoredPosition = new Vector2(0f, bottom ? height - _area.y : 0f);
        }

        void ShowCommon()
        {
            var step = nodePrefab.Rect.sizeDelta + nodeGap;
            for (int i = 0; i < _tech.nodes.Count; i++)
            {
                var node = _tech.nodes[i];
                if (i == _common.Count) _common.Add(Instantiate(nodePrefab, nodeScroll.content));
                var card = _common[i];
                var only = node.only != TechType.None ? Db.Tech(node.only) : null;
                card.gameObject.SetActive(true);
                card.Bind(node, UiPalette.PaperShade, only != null ? only.look : null, null);
                card.Rect.anchoredPosition = new Vector2(i % columns * step.x, -3f - i / columns * step.y);
            }
            SetContent(Mathf.Ceil(_tech.nodes.Count / (float)columns) * step.y - nodeGap.y + 6f, false);
        }

        void ShowTree(string first, int index)
        {
            ClearTree();
            for (int i = 0; i < _branches.Count; i++) _branches[i].SetSelected(i == index);
            var steps = Steps(_tech, first);
            SetContent((steps.Count - 1) * LevelStep + 72f, true);
            var area = nodeScroll.content.rect;
            for (int level = 0; level < steps.Count; level++)
            {
                var row = steps[level];
                float spacing = Mathf.Min(110f, area.width / row.Count);
                for (int i = 0; i < row.Count; i++)
                {
                    int n = _visible.Count;
                    if (n == _nodes.Count)
                    {
                        var view = Instantiate(nodePrefab, nodeScroll.content);
                        view.PrepareTree();
                        _nodes.Add(view);
                    }
                    var card = _nodes[n];
                    card.gameObject.SetActive(true);
                    card.BindTree(row[i], _tech.color, Follow);
                    float x = area.width * 0.5f + (i - (row.Count - 1) * 0.5f) * spacing;
                    card.Rect.anchoredPosition = new Vector2(Mathf.Round(x), 42f + level * LevelStep - area.height);
                    _visible.Add(row[i].id, card);
                }
            }
            foreach (var from in _visible.Values)
                foreach (var id in from.Node.next)
                    if (_visible.TryGetValue(id, out var to)) Connect(from, to);
            _detail.ShowDetail(_tech.Find(first), _tech.color);
        }

        void Connect(CodexNode from, CodexNode to)
        {
            int i = _edges.Count;
            if (i == _lines.Count) _lines.Add(Instantiate(linePrefab, nodeScroll.content));
            var line = _lines[i];
            _edges.Add((from, to));
            line.gameObject.SetActive(true);
            line.raycastTarget = false;
            line.color = UiPalette.PaperDark.WithAlpha(0.38f);
            var rect = line.rectTransform;
            rect.localScale = Vector3.one;
            rect.SetAsFirstSibling();
            rect.anchorMin = rect.anchorMax = Vector2.up;
            rect.pivot = new Vector2(0f, 0.5f);
            Vector2 delta = to.Rect.anchoredPosition - from.Rect.anchoredPosition;
            rect.anchoredPosition = from.Rect.anchoredPosition + delta.normalized * 15f;
            rect.sizeDelta = new Vector2(delta.magnitude - 30f, 1.5f);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        void Follow(CodexNode from, bool on)
        {
            if (!_visible.ContainsKey(from.Node.id)) return;
            if (on) _detail.ShowDetail(from.Node, _tech.color);
            foreach (var card in _visible.Values)
                card.Highlight(on && card == from, on && from.Node.next.Contains(card.Node.id));
            for (int i = 0; i < _edges.Count; i++)
            {
                bool next = on && _edges[i].from == from;
                bool previous = on && _edges[i].to == from;
                var line = _lines[i];
                line.color = next ? UiPalette.Ochre : previous ? UiPalette.Wine :
                    UiPalette.PaperDark.WithAlpha(on ? 0.09f : 0.38f);
                line.rectTransform.localScale = new Vector3(1f, next || previous ? 2f : 1f, 1f);
            }
        }

        /// <summary>첫 노드에서 몇 번째에 고르게 되는지에 따라 나눈다.</summary>
        static List<List<TechNode>> Steps(TechTreeData tech, string first)
        {
            var steps = new List<List<TechNode>>();
            var seen = new HashSet<string> { first };
            var now = new List<string> { first };
            while (now.Count > 0)
            {
                var step = new List<TechNode>();
                var next = new List<string>();
                foreach (string id in now)
                {
                    var node = tech.Find(id);
                    if (node == null) continue;
                    step.Add(node);
                    foreach (string n in node.next) if (seen.Add(n)) next.Add(n);
                }
                if (step.Count > 0) steps.Add(step);
                now = next;
            }
            return steps;
        }

    }
}
