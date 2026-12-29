using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 정비 화면의 "DNA" 쪽. 지금까지 뽑은 DNA가 등급 순으로 놓이고, 뽑은 것은 전부 늘 적용된다.
    /// 합성을 켜면 C급만 남고 위에 막 둘이 열린다. 둘을 채우면 녹아서 가운데의 뽑기권 한 장이 된다.
    /// </summary>
    public class DnaPage : MonoBehaviour
    {
        [SerializeField] ScrollRect scroll;
        [SerializeField] RectTransform scrollbar;
        [SerializeField] DnaPrey rowPrefab;
        [SerializeField] FleshButton rollButton;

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
                if (Run.tickets > 0) { GameFlow.Instance.OpenGacha(); return; }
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

        const int SumColumns = 3;
        Text _sumTitle;
        readonly Text[] _sums = new Text[SumColumns];

        /// <summary>목록 맨 위에 가진 DNA의 숫자를 전부 더해서 적고, 차지한 높이를 돌려준다.</summary>
        float ShowSum()
        {
            var sum = _fusing ? new List<StatModifier>() : Run.SumOfDna();
            if (_sumTitle == null)
            {
                _sumTitle = Line(0f, 0f);
                for (int i = 0; i < SumColumns; i++) _sums[i] = Line(i * 200f, 19f);
            }
            bool any = sum.Count > 0;
            _sumTitle.text = any ? "DNA 합계" : "";
            _sumTitle.color = Palette.Dots[7];
            int rows = Mathf.CeilToInt(sum.Count / (float)SumColumns);
            for (int i = 0; i < SumColumns; i++)
            {
                int from = i * rows;
                _sums[i].text = any && from < sum.Count ? StatText.Describe("", sum.GetRange(from, Mathf.Min(rows, sum.Count - from))) : "";
            }
            return any ? 19f + rows * 15f + 14f : 0f;
        }

        Text Line(float x, float y)
        {
            var text = Instantiate(rowPrefab.EffectText, scroll.content);
            var r = text.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x + 4f, -y);
            r.sizeDelta = new Vector2(150f, 15f);
            text.raycastTarget = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }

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
            }
            DnaPrey.LayOut(_rows, _sorted.Count, scroll, 2, false, ShowSum());
            rollButton.Dead = Run.tickets <= 0;
            rollButton.Quiet = _fusing;
            fuseButton.Chosen = _fusing;
            fuseButton.Dead = !_fusing && Pairs == 0;
            allButton.Dead = Pairs == 0;
            allCount.text = Pairs.ToString();
            allCount.color = Palette.Dots[Pairs == 0 ? 3 : 18];
        }

        // ───────────────────────── 합성 ─────────────────────────

        /// <summary>지금 가진 것을 전부 녹이면 나오는 뽑기권 수.</summary>
        int Pairs => Run.Fusable(Config).Count / Config.fuseCost;

        void ToggleFuse()
        {
            if (!_fusing && Pairs == 0)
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
            ticket.Show("Meta.Buy", null, Grade.C, TicketRadius);
            ticket.SetDead(true);
            DrawVessels();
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
            DrawVessels();
        }

        void PutIn(DnaPrey row)
        {
            // 빠르게 이어 눌러도 앞의 것이 마저 녹은 뒤에 들어간다
            var data = row.Data;
            if (_melt != null) Finish();
            if (!_fusing || _given.Count >= Config.fuseCost) return;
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
            if (!_fusing || Pairs == 0)
            {
                Feel.Instance.Ui(FeelEvent.Denied);
                allButton.Refuse();
                return;
            }
            _given.Clear();
            var all = Run.Fusable(Config);
            int cost = Config.fuseCost, count = all.Count / cost;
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
            if (Pairs == 0) SetFusing(false); else Reset();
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
