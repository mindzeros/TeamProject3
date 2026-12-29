using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 도감. 메인 화면과 설정창에서 연다. "DNA"에는 모든 DNA가 등급끼리 모여 있고, 이름이나 능력으로 찾거나 등급과 세포로 거를 수 있다.
    /// "성장"에는 시작 노드마다 고를 수 있는 수치 강화가 비슷한 능력끼리 묶여 놓인다.
    /// </summary>
    public class CodexView : UiScreen
    {
        [SerializeField] TissueGraphic tissue;

        [Header("쪽 넘기기")]
        [SerializeField] FleshButton dnaTab;
        [SerializeField] FleshButton growthTab;
        [SerializeField] Button closeButton;
        [SerializeField] GameObject dnaPage;
        [SerializeField] GameObject growthPage;

        [Header("DNA")]
        [SerializeField] ScrollRect dnaScroll;
        [SerializeField] DnaPrey dnaPrefab;
        [Tooltip("등급마다 왼쪽에 서는 큰 글자. S, A, B, C 순서")] [SerializeField] Text[] gradeSigns;
        [Tooltip("DNA가 시작하는 가로 자리 (도트). 그 왼쪽에 등급 글자가 선다")] [SerializeField] float gutter = 42f;
        [Tooltip("등급과 등급 사이, DNA 줄과 줄 사이 (도트)")] [SerializeField] Vector2 dnaGap = new Vector2(56f, 32f);
        [SerializeField] int dnaColumns = 2;

        [Header("DNA 거르기")]
        [SerializeField] SearchBox search;
        [Tooltip("검색어와 고른 것을 모두 푼다")] [SerializeField] FleshButton allButton;
        [Tooltip("맞는 DNA가 하나도 없을 때 나오는 글")] [SerializeField] GameObject nothing;
        [Tooltip("S, A, B, C 순서")] [SerializeField] FleshButton[] gradeFilters;
        [Tooltip("시작 노드 순서. 마지막은 어느 세포에나 맞는 것이다")] [SerializeField] FleshButton[] cellFilters;

        [Header("성장")]
        [Tooltip("시작 노드 다섯 자리. 마지막은 공용 변이다")] [SerializeField] PreySlot[] techSlots;
        [SerializeField] ScrollRect nodeScroll;
        [SerializeField] CodexNode nodePrefab;
        [Tooltip("묶음의 이름. 묶음마다 하나씩 베껴 쓴다. 첫 자식은 묶음을 잇는 세로줄이다")] [SerializeField] Text groupSign;
        [Tooltip("노드가 시작하는 가로 자리 (도트). 그 왼쪽에 묶음의 이름이 선다")] [SerializeField] float nodeGutter = 100f;
        [Tooltip("노드 사이 간격")] [SerializeField] Vector2 nodeGap = new Vector2(18f, 14f);
        [Tooltip("묶음과 묶음 사이")] [SerializeField] float groupGap = 30f;
        [SerializeField] int columns = 3;

        readonly List<DnaPrey> _dnas = new List<DnaPrey>();
        readonly List<TechTreeData> _techs = new List<TechTreeData>();
        readonly List<CodexNode> _nodes = new List<CodexNode>();
        readonly List<Text> _groups = new List<Text>();
        readonly List<string> _words = new List<string>();
        readonly HashSet<DnaPrey> _found = new HashSet<DnaPrey>();
        readonly HashSet<Grade> _grades = new HashSet<Grade>();
        readonly HashSet<TechType> _cells = new HashSet<TechType>();
        readonly Vector2[] _spans = new Vector2[4];
        TechType[] _cellOrder;

        GameDatabase Db => GameFlow.Instance.Database;
        static Grade GradeAt(int i) => (Grade)(3 - i);

        protected override void Awake()
        {
            base.Awake();
            dnaTab.GetComponent<Button>().onClick.AddListener(() => OpenTab(true));
            growthTab.GetComponent<Button>().onClick.AddListener(() => OpenTab(false));
            closeButton.onClick.AddListener(Hide);
            allButton.GetComponent<Button>().onClick.AddListener(ShowAll);
            search.Changed += Find;
        }

        /// <summary>ESC. 검색하던 것이 있으면 그것부터 지운다.</summary>
        public void Back()
        {
            if (!search.Back()) Hide();
        }

        protected override void OnShow()
        {
            tissue.Show(GameFlow.Instance.Stage != null ? GameFlow.Instance.Stage : Db.stages[0]);
            if (_dnas.Count == 0) Build();
            Reach(dnaScroll);
            Reach(nodeScroll);
            OpenTab(true);
            ShowAll();
            // 판 도중에 열면 지금 고른 시작 노드부터 보여 준다
            var run = GameFlow.Instance.Run;
            Select(run != null && run.tech != null ? run.tech : _techs[0]);
        }

        /// <summary>세로로 긴 모니터에서는 목록이 화면 맨 아래까지 이어지게 한다.</summary>
        void Reach(ScrollRect list)
        {
            var r = (RectTransform)list.transform;
            var frame = (RectTransform)r.parent;
            float below = Mathf.Floor((((RectTransform)transform).rect.height - frame.rect.height) * 0.5f);
            r.sizeDelta = new Vector2(r.sizeDelta.x, frame.rect.height + r.anchoredPosition.y + below);
        }

        void OpenTab(bool dna)
        {
            dnaPage.SetActive(dna);
            growthPage.SetActive(!dna);
            dnaTab.Chosen = growthTab.Quiet = dna;
            growthTab.Chosen = dnaTab.Quiet = !dna;
        }

        void Build()
        {
            foreach (var dna in Db.dnas)
            {
                if (dna == null || !dna.inGacha) continue;
                var row = Instantiate(dnaPrefab, dnaScroll.content);
                row.Bind(dna);
                _dnas.Add(row);
            }
            // 같은 등급 안에서는 키가 비슷한 것끼리 놓아야 빈자리가 남지 않는다
            _dnas.Sort((a, b) => a.Data.grade != b.Data.grade ? b.Data.grade.CompareTo(a.Data.grade) : a.Height != b.Height ? a.Height.CompareTo(b.Height) : string.CompareOrdinal(a.Data.name, b.Data.name));
            foreach (var row in _dnas)
            {
                var fits = row.Data.recommended != TechType.None ? Db.Tech(row.Data.recommended) : null;
                _words.Add(HangulSearch.Ready(row.Data.displayName + "\n" + StatText.Describe(row.Data.description, row.Data.stats, row.Data.abilities) + "\n" + (fits != null ? fits.displayName : "공용") + "\n" + row.Data.grade + "급"));
            }

            _techs.AddRange(Db.StartNodes());
            _cellOrder = new TechType[cellFilters.Length];
            for (int i = 0; i < cellFilters.Length; i++)
            {
                var type = _cellOrder[i] = i < _techs.Count ? _techs[i].type : TechType.None;
                var look = i < _techs.Count ? _techs[i].look : null;
                if (look != null) cellFilters[i].Extra = c => CellSprite.Draw(c, look, 0f, 0f, 7f, new CellSprite.Pose { time = 0.6f });
                cellFilters[i].GetComponent<Button>().onClick.AddListener(() => Toggle(_cells, type, _grades.Clear));
            }
            for (int i = 0; i < gradeFilters.Length; i++)
            {
                var grade = GradeAt(i);
                gradeFilters[i].Tint = DnaPrey.TintOf(grade);
                gradeFilters[i].GetComponent<Button>().onClick.AddListener(() => Toggle(_grades, grade, _cells.Clear));
                gradeSigns[i].color = Palette.Dots[DnaPrey.TintOf(grade)];
            }

            var common = Db.Tech(TechType.None);
            if (common != null) _techs.Add(common);
            for (int i = 0; i < techSlots.Length; i++)
            {
                techSlots[i].gameObject.SetActive(i < _techs.Count);
                if (i >= _techs.Count) continue;
                var tech = _techs[i];
                if (tech.look != null) techSlots[i].Picture.Show(tech.look, 14f);
                else techSlots[i].Picture.Show("Meta.Point", null, Grade.C, 14f);
                techSlots[i].Label.text = tech.displayName;
                techSlots[i].OnClick(() => { Feel.Instance.Ui(FeelEvent.UiClick); Select(tech); });
            }
        }

        // ───────────────────────── DNA ─────────────────────────

        bool Fits(DnaPrey row, Grade? grade, TechType? cell) => _found.Contains(row) &&
            (grade.HasValue ? row.Data.grade == grade : _grades.Count == 0 || _grades.Contains(row.Data.grade)) &&
            (cell.HasValue ? row.Data.recommended == cell : _cells.Count == 0 || _cells.Contains(row.Data.recommended));

        bool Any(Grade? grade, TechType? cell) => _dnas.Exists(d => Fits(d, grade, cell));

        /// <summary>검색어와 고른 등급, 세포를 전부 푼다.</summary>
        void ShowAll()
        {
            _grades.Clear();
            _cells.Clear();
            search.Clear();
            Find();
        }

        /// <summary>검색어에 맞는 DNA를 추린다. 그대로 맞는 것이 없으면 덜 쓴 글자로 보고 한 번 더 찾는다.</summary>
        void Find()
        {
            string[] words = HangulSearch.Words(search.Query);
            _found.Clear();
            for (int pass = 0; pass < 2 && _found.Count == 0; pass++)
                for (int i = 0; i < _dnas.Count; i++) if (HangulSearch.Match(_words[i], words, pass > 0)) _found.Add(_dnas[i]);
            Filter();
        }

        /// <summary>여러 개를 함께 고를 수 있고, 다시 누르면 풀린다. 아무것도 고르지 않으면 전부 보인다.</summary>
        void Toggle<T>(HashSet<T> set, T value, System.Action clearOther)
        {
            if (!set.Remove(value)) set.Add(value);
            if (!Any(null, null)) clearOther();
            Filter();
        }

        void Filter()
        {
            Mark(allButton, _grades.Count == 0 && _cells.Count == 0 && string.IsNullOrWhiteSpace(search.Query), true);
            for (int i = 0; i < gradeFilters.Length; i++) Mark(gradeFilters[i], _grades.Contains(GradeAt(i)), Any(GradeAt(i), null));
            for (int i = 0; i < cellFilters.Length; i++) Mark(cellFilters[i], _cells.Contains(_cellOrder[i]), Any(null, _cellOrder[i]));

            // 등급 글자 자리를 빼고 남은 여백을 열 사이에 나눈다.
            float width = dnaScroll.content.rect.width - gutter;
            float step = dnaColumns > 1 ? Mathf.Floor((width - dnaPrefab.Rect.rect.width) / (dnaColumns - 1)) : 0f;
            float y = 0f;
            int at = 0;
            for (int g = 0; g < gradeSigns.Length; g++)
            {
                float top = y, tall = 0f;
                int n = 0;
                for (; at < _dnas.Count && _dnas[at].Data.grade == GradeAt(g); at++)
                {
                    var row = _dnas[at];
                    bool on = Fits(row, null, null);
                    row.gameObject.SetActive(on);
                    if (!on) continue;
                    if (n == 0 && y > 0f) { y += dnaGap.x; top = y; }
                    if (n > 0 && n % dnaColumns == 0) { y += tall + dnaGap.y; tall = 0f; }
                    row.Rect.anchorMin = row.Rect.anchorMax = row.Rect.pivot = new Vector2(0f, 1f);
                    row.Rect.anchoredPosition = new Vector2(gutter + n % dnaColumns * step, -y);
                    tall = Mathf.Max(tall, row.Height);
                    n++;
                }
                gradeSigns[g].gameObject.SetActive(n > 0);
                _spans[g] = new Vector2(top, y + tall);
                y += tall;
            }
            nothing.SetActive(y <= 0f);
            if (y > 0f) y += dnaGap.y;
            dnaScroll.content.sizeDelta = new Vector2(dnaScroll.content.sizeDelta.x, y);
            dnaScroll.StopMovement();
            dnaScroll.verticalNormalizedPosition = 1f;
        }

        static void Mark(FleshButton button, bool chosen, bool any)
        {
            button.Chosen = chosen;
            button.Quiet = !chosen;
            button.Dead = !chosen && !any;
            button.GetComponent<Button>().interactable = chosen || any;
        }

        /// <summary>등급 글자는 그 등급이 보이는 동안 목록 맨 위에 붙어 따라온다.</summary>
        void LateUpdate()
        {
            if (!dnaPage.activeSelf) return;
            float top = dnaScroll.content.anchoredPosition.y;
            for (int i = 0; i < gradeSigns.Length; i++)
            {
                var r = gradeSigns[i].rectTransform;
                float y = Mathf.Clamp(top, _spans[i].x, Mathf.Max(_spans[i].x, _spans[i].y - r.sizeDelta.y));
                r.anchoredPosition = new Vector2(r.anchoredPosition.x, -Mathf.Round(y));
            }
        }

        // ───────────────────────── 성장 ─────────────────────────

        void Select(TechTreeData tech)
        {
            for (int i = 0; i < techSlots.Length && i < _techs.Count; i++) techSlots[i].Chosen = _techs[i] == tech;
            while (_nodes.Count < tech.nodes.Count) _nodes.Add(Instantiate(nodePrefab, nodeScroll.content));
            for (int i = 0; i < _nodes.Count; i++)
            {
                _nodes[i].gameObject.SetActive(i < tech.nodes.Count);
                if (i >= tech.nodes.Count) continue;
                var only = tech.nodes[i].only != TechType.None ? Db.Tech(tech.nodes[i].only) : null;
                _nodes[i].Bind(tech.nodes[i], tech.type == TechType.None ? null : tech, only != null ? only.look : null);
            }
            Group(tech.nodes.Count);
            nodeScroll.StopMovement();
            nodeScroll.verticalNormalizedPosition = 1f;
        }

        /// <summary>비슷한 능력끼리 모아 놓는다. 묶음마다 왼쪽에 이름이 서고 세로줄 하나가 그 묶음을 잇는다.</summary>
        void Group(int count)
        {
            float y = 0f;
            int used = 0;
            for (int g = 0; g < StatGroups.Count; g++)
            {
                float top = y, tall = 0f;
                int n = 0;
                for (int i = 0; i < count; i++)
                {
                    if (_nodes[i].Group != (StatGroup)g) continue;
                    if (n == 0 && y > 0f) { y += groupGap; top = y; }
                    if (n > 0 && n % columns == 0) { y += tall + nodeGap.y; tall = 0f; }
                    _nodes[i].Rect.anchoredPosition = new Vector2(nodeGutter + n % columns * (_nodes[i].Rect.sizeDelta.x + nodeGap.x), -y - 3f);
                    tall = Mathf.Max(tall, _nodes[i].Height);
                    n++;
                }
                if (n == 0) continue;
                y += tall;
                if (used == _groups.Count) _groups.Add(Instantiate(groupSign, groupSign.transform.parent));
                var sign = _groups[used++];
                sign.gameObject.SetActive(true);
                sign.text = StatGroups.NameOf((StatGroup)g);
                sign.rectTransform.anchoredPosition = new Vector2(sign.rectTransform.anchoredPosition.x, -top - 10f);
                var line = (RectTransform)sign.transform.GetChild(0);
                line.sizeDelta = new Vector2(line.sizeDelta.x, y - top - 6f);
            }
            for (int i = used; i < _groups.Count; i++) _groups[i].gameObject.SetActive(false);
            nodeScroll.content.sizeDelta = new Vector2(nodeScroll.content.sizeDelta.x, y + 12f);
        }
    }
}
