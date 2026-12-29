using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 정비 화면의 "DNA" 쪽. 지금까지 뽑은 DNA가 등급 순으로 놓이고, 뽑은 것은 전부 늘 적용된다.
    /// 합성을 켜면 짝이 있는 등급만 남고 위에 막 둘이 열린다. 하나를 넣으면 그 등급끼리만 넣을 수 있고,
    /// 둘을 채우면 녹아서 가운데의 뽑기권 한 장이 된다. 높은 등급을 녹일수록 좋은 뽑기권이 나온다.
    /// </summary>
    public class DnaPage : MonoBehaviour
    {
        [SerializeField] ScrollRect scroll;
        [SerializeField] RectTransform scrollbar;
        [SerializeField] DnaPrey rowPrefab;
        [Tooltip("DNA 줄과 줄 사이 (도트). 합성 중에는 목록이 좁아서 띄우지 않는다")] [SerializeField] float rowGap = 43f;
        [SerializeField] FleshButton rollButton;

        [Tooltip("가진 DNA가 없을 때만 보이는 안내")] [SerializeField] GameObject emptyNote;
        [SerializeField] DotPicture emptySign;

        [Header("합성")]
        [SerializeField] FleshButton fuseButton;
        [Tooltip("합성을 켰을 때만 보이는 것 전체")] [SerializeField] GameObject fusePanel;
        [Tooltip("DNA를 넣는 막. 누르면 도로 꺼낸다")] [SerializeField] PreySlot[] sockets;
        [Tooltip("가운데에서 나오는 뽑기권")] [SerializeField] PreyPicture ticket;
        [Tooltip("막에서 뽑기권으로 이어지는 핏줄")] [SerializeField] DotPicture vessels;
        [SerializeField] FleshButton allButton;
        [Tooltip("전부 합성했을 때 나오는 뽑기권 수")] [SerializeField] Text allCount;
        [Tooltip("합성을 켰을 때 목록이 내려가는 만큼 (도트)")] [SerializeField] float fuseHeight = 74f;

        const float SocketRadius = 20f, TicketRadius = 25f;

        readonly List<DnaPrey> _rows = new List<DnaPrey>();
        readonly List<DnaData> _sorted = new List<DnaData>();
        /// <summary>막에 넣은 DNA. 녹기 전까지는 아직 내 것이다.</summary>
        readonly List<DnaData> _given = new List<DnaData>();
        MaintenanceView _view;
        Sequence _melt;
        bool _fusing;
        Vector2 _listAt, _listSize, _barAt, _barSize;

        RunState Run => GameFlow.Instance.Run;
        GameConfig Config => GameFlow.Instance.Database.config;
        RectTransform List => (RectTransform)scroll.transform;

        void Awake()
        {
            _listAt = List.anchoredPosition;
            _listSize = List.sizeDelta;
            _barAt = scrollbar.anchoredPosition;
            _barSize = scrollbar.sizeDelta;
            rollButton.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (Run.Tickets > 0) { GameFlow.Instance.OpenGacha(); return; }
                Feel.Instance.Ui(FeelEvent.Denied);
                rollButton.Refuse();
            });
            fuseButton.GetComponent<Button>().onClick.AddListener(ToggleFuse);
            allButton.GetComponent<Button>().onClick.AddListener(FuseAll);
            for (int i = 0; i < sockets.Length; i++)
            {
                int index = i;
                sockets[i].OnClick(() => TakeOut(index));
            }
        }

        public void Open(MaintenanceView view)
        {
            _view = view;
            SetFusing(false);
        }

        void OnDisable() => _melt?.Kill();

        public void Refresh()
        {
            _sorted.Clear();
            _sorted.AddRange(_fusing ? Run.Fusable(Config) : Run.dna);
            if (_fusing) foreach (var d in _given) _sorted.Remove(d);
            _sorted.Sort((a, b) => a.grade != b.grade ? b.grade.CompareTo(a.grade) : string.CompareOrdinal(a.name, b.name));
            while (_rows.Count < _sorted.Count) _rows.Add(Instantiate(rowPrefab, scroll.content));
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].gameObject.SetActive(i < _sorted.Count);
                if (i < _sorted.Count && _rows[i].Data != _sorted[i]) _rows[i].Bind(_sorted[i]);
                _rows[i].Clicked = _fusing ? PutIn : null;
                if (i < _sorted.Count) _rows[i].Dim = _given.Count > 0 && _given[0].grade != _sorted[i].grade;
            }
            DnaPrey.LayOut(_rows, _sorted.Count, scroll, 2, false, _fusing ? 0f : rowGap);
            rollButton.Dead = Run.Tickets <= 0;
            rollButton.Ticket = Run.NextTicket;
            rollButton.Quiet = _fusing;
            bool none = Run.dna.Count == 0;
            emptyNote.SetActive(none);
            rollButton.Call = none && Run.Tickets > 0;
            rollButton.Alert = Run.Tickets > 0;
            if (none)
            {
                var c = emptySign.Begin();
                FleshSigns.Helix(c, 0f, 0f, 34f, 15f, 0.4f, 0f, true);
                emptySign.End();
            }
            fuseButton.Chosen = _fusing;
            fuseButton.Dead = !_fusing && !CanFuse;
            int pairs = Run.Pairs(AllGrade, Config);
            allButton.Dead = pairs == 0;
            allCount.text = pairs.ToString();
            allCount.color = Palette.Dots[pairs == 0 ? 3 : AllGrade == Grade.C ? 18 : DnaPrey.TintOf(AllGrade)];
        }

        // ───────────────────────── 합성 ─────────────────────────

        /// <summary>같은 등급끼리 짝이 하나라도 있는지.</summary>
        bool CanFuse => Run.Fusable(Config).Count > 0;

        /// <summary>전부 버튼이 녹이는 등급. 좋은 DNA가 실수로 녹지 않게, 먼저 하나를 넣어 등급을 정하지 않으면 C급만 녹인다.</summary>
        Grade AllGrade => _given.Count > 0 ? _given[0].grade : Grade.C;

        void ToggleFuse()
        {
            if (!_fusing && !CanFuse)
            {
                Feel.Instance.Ui(FeelEvent.Denied);
                fuseButton.Refuse();
                return;
            }
            SetFusing(!_fusing);
        }

        void SetFusing(bool on)
        {
            _melt?.Kill();
            _melt = null;
            _fusing = on;
            _given.Clear();
            fusePanel.SetActive(on);
            float down = on ? fuseHeight : 0f;
            List.anchoredPosition = _listAt - new Vector2(0f, down);
            List.sizeDelta = _listSize - new Vector2(0f, down);
            scrollbar.anchoredPosition = _barAt - new Vector2(0f, down);
            scrollbar.sizeDelta = _barSize - new Vector2(0f, down);
            if (on) Reset();
            Refresh();
            scroll.verticalNormalizedPosition = 1f;
        }

        /// <summary>막을 비우고 뽑기권에서 핏기를 뺀다.</summary>
        void Reset()
        {
            for (int i = 0; i < sockets.Length; i++) { sockets[i].gameObject.SetActive(i < Config.fuseCost); Clear(sockets[i].Picture); }
            ShowTicket();
            DrawVessels();
        }

        /// <summary>넣은 것을 녹이면 나올 뽑기권을 미리 보여 준다.</summary>
        void ShowTicket()
        {
            ticket.Show("Ticket." + (_given.Count > 0 ? Config.TicketFrom(_given[0].grade).ToString() : "None"), null, Grade.C, TicketRadius);
            ticket.SetDead(true);
        }

        static void Clear(PreyPicture socket)
        {
            socket.Show((string)null, null, Grade.C, SocketRadius);
            socket.SetDead(true);
        }

        void ShowGiven()
        {
            for (int i = 0; i < sockets.Length; i++)
            {
                if (i >= _given.Count) { Clear(sockets[i].Picture); continue; }
                sockets[i].Picture.Show(_given[i], SocketRadius);
                sockets[i].Picture.SetDead(false);
            }
            ShowTicket();
            DrawVessels();
        }

        void PutIn(DnaPrey row)
        {
            // 빠르게 이어 눌러도 앞의 것이 마저 녹은 뒤에 들어간다
            var data = row.Data;
            if (_melt != null) Finish();
            if (!_fusing || _given.Count >= Config.fuseCost) return;
            if (_given.Count > 0 && _given[0].grade != data.grade)
            {
                Feel.Instance.Ui(FeelEvent.Denied);
                return;
            }
            _given.Add(data);
            ShowGiven();
            Swell(sockets[_given.Count - 1].Picture, 0.4f, 0.16f);
            Feel.Instance.Ui(FeelEvent.UiClick, 0.9f + 0.2f * _given.Count);
            if (_given.Count < Config.fuseCost) { Refresh(); return; }

            var melting = new List<DnaData>(_given);
            Run.Fuse(melting, Config);
            _given.Clear();
            Refresh();
            Melt(0.16f);
        }

        void TakeOut(int index)
        {
            if (_melt != null || index >= _given.Count) return;
            _given.RemoveAt(index);
            Feel.Instance.Ui(FeelEvent.UiClick, 0.8f);
            ShowGiven();
            Refresh();
        }

        void FuseAll()
        {
            if (_melt != null) Finish();
            var grade = AllGrade;
            int cost = Config.fuseCost, count = Run.Pairs(grade, Config);
            if (!_fusing || count == 0)
            {
                Feel.Instance.Ui(FeelEvent.Denied);
                allButton.Refuse();
                return;
            }
            var all = Run.dna.FindAll(d => d.grade == grade);
            // 수가 홀수여도 막에 넣어 둔 것은 꼭 녹는다
            foreach (var d in _given) { all.Remove(d); all.Insert(0, d); }
            _given.Clear();
            for (int i = 0; i < count; i++) Run.Fuse(all.GetRange(i * cost, cost), Config);
            for (int i = 0; i < cost; i++) _given.Add(all[i]);
            ShowGiven();
            _given.Clear();
            Refresh();
            Melt(0.12f);
        }

        /// <summary>두 막이 오그라들며 핏줄을 따라 흘러들고, 가운데에서 뽑기권이 부푼다.</summary>
        void Melt(float wait)
        {
            _melt = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            _melt.InsertCallback(wait, () => Feel.Instance.Ui(FeelEvent.Split, 1.2f));
            foreach (var socket in sockets)
            {
                var picture = socket.Picture;
                _melt.Insert(wait, DOTween.To(() => picture.Scale, v => picture.Scale = v, 0f, 0.14f).SetEase(Ease.InQuad));
            }
            _melt.InsertCallback(wait + 0.14f, () =>
            {
                ticket.SetDead(false);
                Swell(ticket, 0.6f, 0.26f);
                Feel.Instance.Ui(FeelEvent.Ticket);
                _view.RefreshAll();
            });
            _melt.InsertCallback(wait + 0.6f, Finish);
        }

        void Finish()
        {
            _melt?.Kill();
            _melt = null;
            _view.RefreshAll();
            // 더 넣을 것이 없으면 목록으로 돌아간다
            if (!CanFuse) SetFusing(false); else Reset();
        }

        static void Swell(PreyPicture picture, float from, float seconds)
        {
            picture.DOKill();
            picture.Scale = from;
            DOTween.To(() => picture.Scale, v => picture.Scale = v, 1f, seconds).SetEase(Ease.OutBack, 1.6f).SetUpdate(true).SetTarget(picture).SetLink(picture.gameObject);
        }

        /// <summary>채운 막에서 뽑기권까지의 핏줄만 밝다.</summary>
        void DrawVessels()
        {
            var c = vessels.Begin();
            Vector2 to = Local(ticket.Rect);
            for (int i = 0; i < Config.fuseCost && i < sockets.Length; i++)
            {
                Vector2 from = Local(sockets[i].Picture.Rect);
                bool full = i < _given.Count;
                c.Line(from.x, from.y, to.x, to.y, 0, 7f);
                c.Line(from.x, from.y, to.x, to.y, full ? 4 : 2, 5f);
                c.Line(from.x, from.y - 1f, to.x, to.y - 1f, full ? 6 : 3, 1.4f);
            }
            vessels.End();
        }

        /// <summary>핏줄 그림의 가운데에서 잰 자리. 아래가 +y다.</summary>
        Vector2 Local(RectTransform target)
        {
            Vector2 d = target.anchoredPosition - ((RectTransform)vessels.transform).anchoredPosition;
            return new Vector2(d.x, -d.y);
        }
    }
}
