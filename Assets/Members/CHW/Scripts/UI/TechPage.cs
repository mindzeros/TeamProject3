using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 정비 화면의 "성장" 쪽. 위에는 지금까지 고른 노드가 한 줄로, 아래에는 바로 다음 선택지만 보인다.
    /// 첫 선택지는 시작 노드 넷이고, 하나를 고르면 그 가지로만 이어진다.
    /// </summary>
    public class TechPage : MonoBehaviour
    {
        [Header("지나온 길")]
        [SerializeField] RectTransform pathRoot;
        [SerializeField] CellPortrait startPortrait;
        [SerializeField] HoverArea startHover;
        [Tooltip("고른 노드 하나. 자식 0번 그림이 아이콘이고, HoverArea가 붙어 있어야 한다")] [SerializeField] Image pathPrefab;
        [SerializeField] Image linePrefab;
        [SerializeField] float pathStep = 30f;
        [Tooltip("한 줄에 보이는 최대 노드 수. 넘치면 최근 것만 보인다")] [SerializeField] int pathMax = 12;

        [Header("다음 선택지")]
        [SerializeField] RectTransform cardRoot;
        [SerializeField] NodeCard cardPrefab;
        [Tooltip("카드 폭: 넷 이상일 때, 셋 이하일 때")] [SerializeField] Vector2 cardWidth = new Vector2(98f, 130f);
        [SerializeField] float cardGap = 6f;
        [SerializeField] RectTransform branchRoot;

        readonly List<NodeCard> _cards = new List<NodeCard>();
        readonly List<Image> _path = new List<Image>(), _pathLines = new List<Image>(), _branches = new List<Image>();
        MaintenanceView _owner;
        Sequence _moving;

        RunState Run => GameFlow.Instance.Run;

        void Awake()
        {
            var at = (RectTransform)startHover.transform;
            startHover.Entered = () => Explain(at, Run.tech.displayName, Run.tech.description, Run.tech.baseStats, null);
            startHover.Left = () => InfoTip.Instance.Hide(at);
        }

        static void Explain(RectTransform at, string title, string description, IReadOnlyList<StatModifier> stats, IReadOnlyList<CellAbility> abilities)
        {
            Feel.Instance.Ui(FeelEvent.UiHover);
            InfoTip.Instance.Show(at, title, StatText.Describe(description, stats, abilities, InfoTip.Figure));
        }

        public void Open(MaintenanceView owner)
        {
            _owner = owner;
            _moving?.Kill();
            _moving = null;
            BuildPath(false);
            Deal();
        }

        void OnDisable()
        {
            _moving?.Kill();
            _moving = null;
        }

        /// <summary>선택지를 다시 나눠 주지 않고 살 수 있는지만 새로 칠한다.</summary>
        public void Refresh()
        {
            if (_moving == null) Bind();
        }

        int Bind()
        {
            var starts = Run.tech == null ? GameFlow.Instance.Database.StartNodes() : null;
            int count = starts != null ? starts.Count : Run.choices.Count;
            bool can = Run.nodePoints > 0;
            float width = count >= 4 ? cardWidth.x : cardWidth.y;
            while (_cards.Count < count) _cards.Add(Instantiate(cardPrefab, cardRoot));
            for (int i = 0; i < _cards.Count; i++)
            {
                _cards[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                if (starts != null) _cards[i].BindStart(starts[i], Run, can, Pick);
                else _cards[i].BindNode(Run.choices[i], Run.tech, can, Pick);
                _cards[i].Rect.sizeDelta = new Vector2(width, _cards[i].Rect.sizeDelta.y);
                _cards[i].Rect.anchoredPosition = new Vector2(Mathf.Round((i - (count - 1) * 0.5f) * (width + cardGap)), 0f);
            }
            return count;
        }

        void Deal()
        {
            int count = Bind();
            for (int i = 0; i < count; i++) _cards[i].Deal(0.08f + i * 0.07f);
            GrowBranches(count);
        }

        void Pick(NodeCard card)
        {
            if (_moving != null) return;
            var db = GameFlow.Instance.Database;
            bool start = Run.tech == null;
            bool ok = start ? Run.TryStart(card.Tech, db) : Run.TryPick(card.Node, db);
            if (!ok)
            {
                Feel.Instance.Ui(FeelEvent.Denied);
                card.Refuse();
                _owner.RefusePoints();
                return;
            }

            CellWorld.Instance.Player.RebuildStats();
            Feel.Instance.Ui(start ? FeelEvent.GachaJackpot : FeelEvent.NodeBuy, start ? 1f : 1f + Run.picked.Count * 0.04f);
            if (start) Feel.Instance.Flash(Run.tech.color, 0.35f);
            card.Take();
            for (int i = 0, n = 0; i < _cards.Count; i++) if (_cards[i] != card && _cards[i].gameObject.activeSelf) _cards[i].Fold(0.04f * n++);
            foreach (var b in _branches) b.gameObject.SetActive(false);
            _moving = DOTween.Sequence().SetUpdate(true).AppendInterval(0.42f).AppendCallback(() =>
            {
                BuildPath(true);
                _owner.RefreshAll(start);
            }).AppendInterval(0.12f).OnComplete(() => { _moving = null; Deal(); });
        }

        /// <summary>고르지 않고 나가려 할 때 카드들이 차례로 튄다.</summary>
        public void CallCards()
        {
            for (int i = 0; i < _cards.Count; i++) if (_cards[i].gameObject.activeInHierarchy) _cards[i].Call(i * 0.07f);
        }

        // ───────────────────────── 지나온 길 ─────────────────────────

        void BuildPath(bool popLast)
        {
            startPortrait.transform.parent.gameObject.SetActive(Run.tech != null);
            if (Run.tech != null) startPortrait.Show(Run.tech.look);
            int skip = Mathf.Max(0, Run.picked.Count - pathMax);
            int count = Run.picked.Count - skip;
            while (_path.Count < count)
            {
                _pathLines.Add(Instantiate(linePrefab, pathRoot));
                _path.Add(Instantiate(pathPrefab, pathRoot));
            }
            for (int i = 0; i < _path.Count; i++)
            {
                _path[i].gameObject.SetActive(i < count);
                _pathLines[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                _path[i].rectTransform.anchoredPosition = new Vector2(PathX(i + 1), 0f);
                _path[i].color = Run.tech.color;
                var icon = _path[i].transform.GetChild(0).GetComponent<Image>();
                var node = Run.picked[skip + i];
                icon.sprite = node.icon;
                var hover = _path[i].GetComponent<HoverArea>();
                var at = _path[i].rectTransform;
                hover.Entered = () => Explain(at, node.displayName, node.description, node.stats, node.abilities);
                hover.Left = () => InfoTip.Instance.Hide(at);
                Stretch(_pathLines[i], new Vector2(PathX(i) + 13f, 0f), new Vector2(PathX(i + 1) - 13f, 0f), UiPalette.Blood);
            }
            if (!popLast) return;
            var last = count > 0 ? _path[count - 1].transform : startPortrait.transform.parent;
            last.Hop(10f);
        }

        float PathX(int index) => index * pathStep;

        /// <summary>마지막 노드에서 카드마다 가지가 뻗어 내려온다.</summary>
        void GrowBranches(int count)
        {
            bool show = Run.tech != null;
            while (_branches.Count < count * 3) _branches.Add(Instantiate(linePrefab, branchRoot));
            for (int i = 0; i < _branches.Count; i++) _branches[i].gameObject.SetActive(show && i < count * 3);
            if (!show) return;

            int last = Mathf.Min(Run.picked.Count, pathMax);
            Vector2 from = branchRoot.InverseTransformPoint(pathRoot.TransformPoint(new Vector2(PathX(last), -13f)));
            for (int i = 0; i < count; i++)
            {
                var card = _cards[i].Rect;
                Vector2 to = branchRoot.InverseTransformPoint(cardRoot.TransformPoint(card.anchoredPosition + new Vector2(0f, card.sizeDelta.y * 0.5f)));
                float middle = Mathf.Round((from.y + to.y) * 0.5f);
                Color color = Run.nodePoints > 0 ? UiPalette.Blood : UiPalette.PaperDark;
                Grow(_branches[i * 3], from, new Vector2(from.x, middle), color, 0f);
                Grow(_branches[i * 3 + 1], new Vector2(from.x, middle), new Vector2(to.x, middle), color, 0.08f);
                Grow(_branches[i * 3 + 2], new Vector2(to.x, middle + 1f), to, color, 0.2f);
            }
        }

        static void Stretch(Image line, Vector2 a, Vector2 b, Color color)
        {
            Vector2 diff = b - a;
            var r = line.rectTransform;
            r.pivot = new Vector2(0f, 0.5f);
            r.anchoredPosition = new Vector2(Mathf.Round(a.x), Mathf.Round(a.y));
            r.sizeDelta = new Vector2(diff.magnitude, 2f);
            r.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);
            line.color = color;
        }

        static void Grow(Image line, Vector2 a, Vector2 b, Color color, float delay)
        {
            Stretch(line, a, b, color);
            var t = line.rectTransform;
            t.DOKill();
            t.localScale = new Vector3(0f, 1f, 1f);
            t.DOScaleX(1f, 0.12f).SetEase(Ease.Linear).SetDelay(delay).SetUpdate(true);
        }
    }
}
