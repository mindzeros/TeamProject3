using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 정비 화면의 "성장" 쪽. 고를 수 있는 노드가 내 세포 앞에 먹이로 떠 있다. 하나를 삼키면 나머지는 달아나고 다음 먹이가 흘러온다.
    /// 첫 먹이는 시작 노드 넷이고, 하나를 고르면 그 가지로만 이어진다. 연구에서 열지 않은 시작 노드는 어둡게 잠들어 있다.
    /// </summary>
    public class TechPage : MonoBehaviour
    {
        [SerializeField] MyCell me;
        [SerializeField] NodePrey preyPrefab;
        [Tooltip("막의 가운데 높이 (도트)")] [SerializeField] float middle = 166f;
        [Tooltip("노드 막의 반너비와 반높이")] [SerializeField] Vector2 half = new Vector2(86f, 112f);
        [Tooltip("노드 막 사이의 거리")] [SerializeField] float step = 190f;
        [Tooltip("시작 노드 넷은 조금 좁다")] [SerializeField] Vector2 startHalf = new Vector2(70f, 112f);
        [SerializeField] float startStep = 148f;

        readonly List<NodePrey> _preys = new List<NodePrey>();
        MaintenanceView _owner;
        Sequence _moving;
        NodePrey _eaten, _last;
        float _eating;

        RunState Run => GameFlow.Instance.Run;

        public void Open(MaintenanceView owner)
        {
            _owner = owner;
            Stop();
            // 다른 쪽에 다녀왔을 뿐 고를 것이 그대로면, 먹이가 다시 흘러 들어오지 않고 있던 자리에 있다
            if (SameAsShown()) Bind(); else Deal();
        }

        readonly List<object> _shown = new List<object>();

        /// <summary>정비 화면을 새로 열 때 부른다. 그때는 먹이가 다시 흘러 들어온다.</summary>
        public void Forget() => _shown.Clear();

        List<object> Offered()
        {
            var list = new List<object>();
            if (Run.tech == null) list.AddRange(GameFlow.Instance.Database.StartNodes()); else list.AddRange(Run.choices);
            return list;
        }

        bool SameAsShown()
        {
            var now = Offered();
            if (_shown.Count == 0 || now.Count != _shown.Count) return false;
            for (int i = 0; i < now.Count; i++) if (now[i] != _shown[i]) return false;
            return true;
        }

        void OnDisable() => Stop();

        void Stop()
        {
            _moving?.Kill();
            _moving = null;
            _eaten = _last = null;
            me.Busy = false;
        }

        /// <summary>먹이를 다시 나눠 주지 않고 살 수 있는지만 새로 칠한다.</summary>
        public void Refresh()
        {
            if (_moving == null) Bind();
        }

        void Bind()
        {
            var flow = GameFlow.Instance;
            var starts = Run.tech == null ? flow.Database.StartNodes() : null;
            int count = starts != null ? starts.Count : Run.choices.Count;
            bool can = Run.nodePoints > 0;
            while (_preys.Count < count) _preys.Add(Instantiate(preyPrefab, transform));
            for (int i = 0; i < _preys.Count; i++) _preys[i].gameObject.SetActive(i < count);

            // 몇 개든 같은 높이, 같은 간격으로 가운데에 모은다
            bool start = starts != null;
            float gap = start ? startStep : step;
            for (int i = 0; i < count; i++)
            {
                if (start) _preys[i].BindStart(starts[i], Run, can, !flow.Database.IsUnlocked(starts[i].type, flow.Save), startHalf, Pick);
                else _preys[i].BindNode(Run.choices[i], Run.tech, can, half, Pick);
                _preys[i].Place(new Vector2(320f + (i - (count - 1) * 0.5f) * gap, middle));
            }
        }

        void Deal()
        {
            Bind();
            _shown.Clear();
            _shown.AddRange(Offered());
            for (int i = 0; i < _preys.Count; i++) if (_preys[i].gameObject.activeSelf) _preys[i].DriftIn(0.02f + i * 0.06f);
        }

        void Pick(NodePrey prey)
        {
            if (_moving != null) return;
            if (prey.Locked)
            {
                Feel.Instance.Ui(FeelEvent.Denied);
                prey.Refuse();
                return;
            }
            var db = GameFlow.Instance.Database;
            bool start = Run.tech == null;
            bool ok = start ? Run.TryStart(prey.Tech, db) : Run.TryPick(prey.Pick, db);
            if (!ok)
            {
                Feel.Instance.Ui(FeelEvent.Denied);
                prey.Refuse();
                _owner.RefusePoints();
                return;
            }

            CellWorld.Instance.Player.RebuildStats();
            Feel.Instance.Ui(start ? FeelEvent.GachaJackpot : FeelEvent.NodeBuy, start ? 1f : 1f + Run.picked.Count * 0.04f);
            _owner.RefreshHeader();
            me.Busy = true;
            _eaten = prey;
            _eating = 0f;
            prey.Swallowed(me.Center + new Vector2(6f, -6f), 0.36f);
            foreach (var other in _preys) if (other != prey && other.gameObject.activeSelf) other.DriftOut();
            _moving = DOTween.Sequence().SetUpdate(true).AppendInterval(0.46f).AppendCallback(() =>
            {
                prey.gameObject.SetActive(false);
                me.Gulp();
                _owner.RefreshAll();
            }).AppendInterval(0.1f).OnComplete(() => { _moving = null; _eaten = null; me.Busy = false; Deal(); });
        }

        /// <summary>올려 둔 먹이 쪽으로 몸이 기울고, 고른 먹이는 뻗어서 문다.</summary>
        void Update()
        {
            if (_eaten != null)
            {
                _eating += Time.unscaledDeltaTime;
                float reach = _eating < 0.22f ? Mathf.Lerp(0.16f, 0.66f, DotCanvas.Smooth(_eating / 0.22f)) : 0.66f * (1f - DotCanvas.Smooth((_eating - 0.22f) / 0.3f));
                me.Lean(_eaten.At, reach);
                return;
            }
            foreach (var p in _preys) if (p.Inside && p.gameObject.activeSelf) _last = p;
            if (_last == null) { me.Lean(Vector2.zero, 0f); return; }
            me.Lean(_last.At, 0.16f * _last.Sac.Swell);
        }

        /// <summary>고르지 않고 나가려 할 때 먹이들이 차례로 튄다.</summary>
        public void CallPreys()
        {
            for (int i = 0; i < _preys.Count; i++) if (_preys[i].gameObject.activeInHierarchy && !_preys[i].Locked) _preys[i].Call(i * 0.07f);
        }
    }
}
