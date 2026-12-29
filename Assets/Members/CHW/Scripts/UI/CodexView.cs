using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 도감. 메인 화면과 설정창에서 연다. "DNA"에는 모든 DNA가 등급 순으로,
    /// "성장"에는 시작 노드마다 갈림길이 왼쪽에서 오른쪽으로 놓인다. 노드에 마우스를 올리면 그다음에 고를 수 있는 노드가 밝아진다.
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
        readonly List<CodexTech> _techs = new List<CodexTech>();
        readonly List<CodexNode> _nodes = new List<CodexNode>();
        readonly List<Image> _lines = new List<Image>();
        int _used;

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
            if (_dnas.Count == 0) Build();
            OpenTab(true);
            // 판 도중에 열면 지금 고른 시작 노드부터 보여 준다
            var run = GameFlow.Instance.Run;
            Select(run != null && run.tech != null ? run.tech : _techs[0].Tech);
        }

        void OpenTab(bool dna)
        {
            dnaPage.SetActive(dna);
            growthPage.SetActive(!dna);
            dnaTab.image.color = dna ? Palette.Paper : Palette.PaperDark;
            growthTab.image.color = dna ? Palette.PaperDark : Palette.Paper;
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

        // ───────────────────────── 성장 ─────────────────────────

        void Select(TechTreeData tech)
        {
            foreach (var t in _techs) t.SetSelected(t.Tech == tech);
            _used = 0;
            int lines = 0;
            float y = 0f;
            Vector2 size = nodePrefab.Rect.sizeDelta;

            if (tech.first.Count == 0)
            {
                // 갈림길이 없는 공용 변이는 차례대로 늘어놓는다
                for (int i = 0; i < tech.nodes.Count; i++) Place(tech, tech.nodes[i], i % columns, i / columns * (size.y + nodeGap.y));
                y = Mathf.Ceil(tech.nodes.Count / (float)columns) * (size.y + nodeGap.y) - nodeGap.y;
            }
            for (int f = 0; f < tech.first.Count; f++)
            {
                if (f > 0)
                {
                    while (_lines.Count <= lines) _lines.Add(Instantiate(linePrefab, nodeScroll.content));
                    var r = _lines[lines++].rectTransform;
                    r.anchorMin = new Vector2(0f, 1f);
                    r.anchorMax = Vector2.one;
                    r.sizeDelta = new Vector2(0f, 1f);
                    r.anchoredPosition = new Vector2(0f, -Mathf.Round(y + branchGap * 0.5f));
                    y += branchGap;
                }
                var steps = Steps(tech, tech.first[f]);
                int tallest = 0;
                foreach (var step in steps) tallest = Mathf.Max(tallest, step.Count);
                float height = tallest * (size.y + nodeGap.y) - nodeGap.y;
                for (int x = 0; x < steps.Count; x++)
                {
                    float top = y + (height - (steps[x].Count * (size.y + nodeGap.y) - nodeGap.y)) * 0.5f;
                    for (int i = 0; i < steps[x].Count; i++) Place(tech, steps[x][i], x, top + i * (size.y + nodeGap.y));
                }
                y += height;
            }

            for (int i = _used; i < _nodes.Count; i++) _nodes[i].gameObject.SetActive(false);
            for (int i = 0; i < _lines.Count; i++) { _lines[i].gameObject.SetActive(i < lines); _lines[i].color = Palette.PaperDark; }
            nodeScroll.content.sizeDelta = new Vector2(nodeScroll.content.sizeDelta.x, y + 6f);
            nodeScroll.StopMovement();
            nodeScroll.verticalNormalizedPosition = 1f;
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

        void Place(TechTreeData tech, TechNode node, int column, float top)
        {
            if (_used == _nodes.Count) _nodes.Add(Instantiate(nodePrefab, nodeScroll.content));
            var card = _nodes[_used++];
            var only = node.only != TechType.None ? Db.Tech(node.only) : null;
            card.gameObject.SetActive(true);
            card.Bind(node, tech.type == TechType.None ? Palette.PaperShade : tech.color, only != null ? only.look : null, Follow);
            card.Rect.anchoredPosition = new Vector2(column * (card.Rect.sizeDelta.x + nodeGap.x), -Mathf.Round(top + 3f));
        }

        /// <summary>이 노드를 고르면 다음에 나오는 노드들을 밝힌다.</summary>
        void Follow(CodexNode from, bool on)
        {
            for (int i = 0; i < _used; i++) _nodes[i].Light(on && from.Node.next.Contains(_nodes[i].Node.id));
        }
    }
}
