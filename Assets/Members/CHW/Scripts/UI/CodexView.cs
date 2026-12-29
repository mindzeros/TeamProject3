using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 도감. 메인 화면과 설정창에서 연다. "DNA"에는 모든 DNA가 등급 순으로,
    /// "성장"에는 시작 노드마다 고를 수 있는 수치 강화가 차례대로 놓인다.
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

        [Header("성장")]
        [Tooltip("시작 노드 다섯 자리. 마지막은 공용 변이다")] [SerializeField] PreySlot[] techSlots;
        [SerializeField] ScrollRect nodeScroll;
        [SerializeField] CodexNode nodePrefab;
        [Tooltip("노드 사이 간격")] [SerializeField] Vector2 nodeGap = new Vector2(12f, 6f);
        [SerializeField] int columns = 5;

        readonly List<DnaPrey> _dnas = new List<DnaPrey>();
        readonly List<TechTreeData> _techs = new List<TechTreeData>();
        readonly List<CodexNode> _nodes = new List<CodexNode>();
        int _used;

        GameDatabase Db => GameFlow.Instance.Database;

        protected override void Awake()
        {
            base.Awake();
            dnaTab.GetComponent<Button>().onClick.AddListener(() => OpenTab(true));
            growthTab.GetComponent<Button>().onClick.AddListener(() => OpenTab(false));
            closeButton.onClick.AddListener(Hide);
        }

        protected override void OnShow()
        {
            tissue.Show(GameFlow.Instance.Stage != null ? GameFlow.Instance.Stage : Db.stages[0]);
            if (_dnas.Count == 0) Build();
            OpenTab(true);
            // 판 도중에 열면 지금 고른 시작 노드부터 보여 준다
            var run = GameFlow.Instance.Run;
            Select(run != null && run.tech != null ? run.tech : _techs[0]);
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
            var list = Db.dnas.FindAll(d => d != null && d.inGacha);
            list.Sort((a, b) => a.grade != b.grade ? b.grade.CompareTo(a.grade) : string.CompareOrdinal(a.name, b.name));
            foreach (var dna in list)
            {
                var row = Instantiate(dnaPrefab, dnaScroll.content);
                row.Bind(dna);
                _dnas.Add(row);
            }
            DnaPrey.LayOut(_dnas, _dnas.Count, dnaScroll, 3, false);

            _techs.AddRange(Db.StartNodes());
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

        // ───────────────────────── 성장 ─────────────────────────

        void Select(TechTreeData tech)
        {
            for (int i = 0; i < techSlots.Length && i < _techs.Count; i++) techSlots[i].Chosen = _techs[i] == tech;
            _used = 0;
            float y = 0f;

            // 한 줄의 높이는 그 줄에서 효과가 가장 긴 노드를 따른다
            for (int i = 0; i < tech.nodes.Count; i += columns)
            {
                float tall = 0f;
                for (int x = 0; x < columns && i + x < tech.nodes.Count; x++) tall = Mathf.Max(tall, Place(tech, tech.nodes[i + x], x, y));
                y += tall + nodeGap.y;
            }

            for (int i = _used; i < _nodes.Count; i++) _nodes[i].gameObject.SetActive(false);
            nodeScroll.content.sizeDelta = new Vector2(nodeScroll.content.sizeDelta.x, y + 6f);
            nodeScroll.StopMovement();
            nodeScroll.verticalNormalizedPosition = 1f;
        }

        /// <summary>노드 하나를 놓고 그 높이를 돌려준다.</summary>
        float Place(TechTreeData tech, TechNode node, int column, float top)
        {
            if (_used == _nodes.Count) _nodes.Add(Instantiate(nodePrefab, nodeScroll.content));
            var row = _nodes[_used++];
            var only = node.only != TechType.None ? Db.Tech(node.only) : null;
            row.gameObject.SetActive(true);
            row.Bind(node, tech.type == TechType.None ? null : tech, only != null ? only.look : null);
            row.Rect.anchoredPosition = new Vector2(column * (row.Rect.sizeDelta.x + nodeGap.x), -Mathf.Round(top + 3f));
            return row.Height;
        }
    }
}
