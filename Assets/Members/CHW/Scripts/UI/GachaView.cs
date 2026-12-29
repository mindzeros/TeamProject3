using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// DNA 뽑기. 가운데 막 안에서 DNA가 돌고, 등급이 한 단계씩 오를 때마다 막에서 섬모, 혹, 뿔이 차례로 돋는다.
    /// S급은 돋기 직전에 모든 것이 멈췄다가 터진다. 빈 곳이나 스페이스를 누르면 빨리 감는다.
    /// 전부 뽑기는 가장 높은 등급까지 한 번만 자란 뒤 터지고, 뽑은 DNA가 낮은 등급부터 차례로 맺힌다.
    /// </summary>
    public class GachaView : UiScreen
    {
        static readonly float[] Sizes = { 54f, 59f, 64f, 69f };

        [SerializeField] TissueGraphic tissue;
        [Tooltip("조직을 누르면 빨리 감는다")] [SerializeField] Button skipArea;
        [SerializeField] GachaVessel vessel;
        [Tooltip("뽑은 DNA")] [SerializeField] DnaPrey hero;
        [SerializeField] Droplets droplets;

        [Header("지금까지 뽑은 것")]
        [SerializeField] RectTransform slotRoot;
        [SerializeField] PreySlot slotPrefab;
        [SerializeField] int maxSlots = 11;
        [Tooltip("칸 사이 거리 (도트)")] [SerializeField] float slotGap = 31f;

        [Header("버튼")]
        [SerializeField] FleshButton pullButton;
        [SerializeField] FleshButton allButton;
        [SerializeField] FleshButton closeButton;
        [Tooltip("스페이스로 뽑을 수 있을 때 뽑기 버튼 옆에 보이는 키")] [SerializeField] GameObject spaceKey;

        [Header("전부 뽑기")]
        [SerializeField] ScrollRect grid;
        [SerializeField] DnaPrey gridPrefab;

        readonly List<DnaPrey> _grid = new List<DnaPrey>();
        readonly List<PreySlot> _slots = new List<PreySlot>();
        readonly List<DnaData> _results = new List<DnaData>();
        CanvasGroup _gridGroup;
        Sequence _sequence;
        bool _rolling;

        RunState Run => GameFlow.Instance.Run;
        RectTransform Vessel => (RectTransform)vessel.transform;

        protected override void Awake()
        {
            base.Awake();
            _gridGroup = grid.GetComponent<CanvasGroup>();
            pullButton.GetComponent<Button>().onClick.AddListener(() => { if (Run.tickets > 0) Pull(); else Close(); });
            allButton.GetComponent<Button>().onClick.AddListener(PullAll);
            closeButton.GetComponent<Button>().onClick.AddListener(Close);
            skipArea.onClick.AddListener(Hurry);
        }

        void Hurry() { if (_rolling) _sequence.timeScale = 5f; }

        public void Open()
        {
            _results.Clear();
            Show();
        }

        protected override void OnShow()
        {
            var stages = GameFlow.Instance.Database.stages;
            tissue.Show(GameFlow.Instance.Stage != null ? GameFlow.Instance.Stage : stages[0]);
            hero.gameObject.SetActive(false);
            grid.gameObject.SetActive(false);
            droplets.Stop();
            Rest();
            RefreshSlots();
            RefreshButtons();
            Feel.Instance.Sound.MusicOver(Feel.Instance.Settings.gachaMusic);
        }

        protected override void OnHide()
        {
            _sequence?.Kill();
            _rolling = false;
            Feel.Instance.StopSound(FeelEvent.GachaHush);
            Feel.Instance.Sound.MusicOver(null);
        }

        void Close()
        {
            if (_rolling) return;
            Hide();
            GameFlow.Instance.RefreshMaintenance();
        }

        /// <summary>뽑기 전. 매끈한 막 안에 DNA가 멈춰 있다.</summary>
        void Rest()
        {
            _rolling = false;
            vessel.gameObject.SetActive(true);
            vessel.Look = Grade.C;
            vessel.Radius = Sizes[0];
            vessel.Speed = vessel.Shake = vessel.Split = 0f;
            vessel.Dark = false;
            tissue.Shade = 0.3f;
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame && !GameFlow.Instance.Paused)
            {
                // 연달아 누르다가 마지막 결과를 못 보고 닫히면 안 되므로, 스페이스는 뽑기만 한다
                if (_rolling) Hurry();
                else if (Run.tickets > 0) Pull();
            }
            // 뽑기 버튼에 마우스를 올리면 DNA가 돌기 시작한다
            if (!_rolling && vessel.isActiveAndEnabled) vessel.Speed = pullButton.Inside || allButton.Inside ? 3f : 0f;
        }

        void RefreshButtons()
        {
            bool more = Run.tickets > 0;
            pullButton.Dead = allButton.Dead = _rolling;
            pullButton.Mark = more ? FleshButton.Sign.Ticket : FleshButton.Sign.None;
            pullButton.Label.text = more ? "뽑기" : "확인";
            pullButton.Label.rectTransform.anchoredPosition = new Vector2(more ? 15f : 0f, pullButton.Label.rectTransform.anchoredPosition.y);
            pullButton.GetComponent<Button>().interactable = allButton.GetComponent<Button>().interactable = !_rolling;
            spaceKey.SetActive(more && !_rolling);
            allButton.gameObject.SetActive(Run.tickets > 1);
            allButton.Label.text = "전부 <color=#" + ColorUtility.ToHtmlStringRGB(Palette.Figure) + ">" + Run.tickets + "</color>";
            closeButton.gameObject.SetActive(more && !_rolling);
        }

        // ───────────────────────── 뽑기 ─────────────────────────

        public void Pull()
        {
            if (_rolling) return;
            var dna = Run.Pull(GameFlow.Instance.Database);
            if (dna == null) { Feel.Instance.Ui(FeelEvent.Denied); return; }

            float t = Roll(dna.grade);
            _sequence.InsertCallback(t, () => Reveal(dna));
            _sequence.AppendInterval(dna.grade == Grade.S ? 0.9f : dna.grade == Grade.A ? 0.55f : 0.3f);
        }

        /// <summary>가진 뽑기권을 전부 써서 한꺼번에 뽑는다.</summary>
        public void PullAll()
        {
            if (_rolling) return;
            var got = new List<DnaData>();
            while (Run.tickets > 0)
            {
                var dna = Run.Pull(GameFlow.Instance.Database);
                if (dna == null) break;
                got.Add(dna);
            }
            if (got.Count == 0) { Feel.Instance.Ui(FeelEvent.Denied); return; }
            got.Sort((a, b) => a.grade != b.grade ? b.grade.CompareTo(a.grade) : string.CompareOrdinal(a.name, b.name));
            _results.AddRange(got);

            float t = Roll(got[0].grade);
            _sequence.InsertCallback(t, () => LayOut(got));
            // 낮은 등급부터 맺혀서 가장 좋은 것이 마지막에 나온다
            float step = Mathf.Min(0.11f, 1.6f / got.Count);
            t += 0.12f;
            for (int i = got.Count - 1; i >= 0; i--)
            {
                int index = i;
                var dna = got[i];
                if (dna.grade >= Grade.A) t += 0.16f;
                if (dna.grade == Grade.S) t += 0.2f;
                _sequence.InsertCallback(t, () => Hatch(index, dna));
                t += step;
            }
            _sequence.InsertCallback(t + 0.35f, () => { });
        }

        /// <summary>막이 이 등급까지 자라 터지는 데까지의 연출. 결과가 나올 시각을 돌려준다.</summary>
        float Roll(Grade grade)
        {
            _sequence?.Kill();
            grid.gameObject.SetActive(false);
            hero.gameObject.SetActive(false);
            Rest();
            _rolling = true;
            RefreshButtons();
            var s = _sequence = DOTween.Sequence().SetUpdate(true);
            float t = 0f, wind = 0.7f;

            // 감아 올리기
            s.InsertCallback(0f, () => Feel.Instance.Ui(FeelEvent.DashCharge, 0.8f));
            s.Insert(0f, DOTween.To(() => vessel.Speed, v => vessel.Speed = v, 13f, wind).SetEase(Ease.InQuad));
            for (int i = 0; i < 7; i++)
            {
                float pitch = 0.75f + i * 0.09f;
                s.InsertCallback(wind * Mathf.Sqrt(i / 7f), () => Feel.Instance.Ui(FeelEvent.GachaRoll, pitch));
            }
            t += wind;

            // 등급이 한 칸씩 오른다. 어디서 멈출지 모르는 것이 재미다
            for (int g = 1; g <= (int)grade; g++)
            {
                var now = (Grade)g;
                if (now == Grade.S)
                {
                    s.InsertCallback(t, Hush);
                    s.InsertCallback(t + 0.55f, Beat);
                    s.InsertCallback(t + 1.05f, Beat);
                    t += 1.5f;
                    continue;
                }
                s.InsertCallback(t, () => StepUp(now));
                t += 0.42f + 0.1f * g;
            }

            // 두 가닥이 갈라지며 막 밖으로 나간다
            s.InsertCallback(t, () =>
            {
                if (grade == Grade.S)
                {
                    vessel.Dark = false;
                    tissue.Shade = 0.3f;
                    Grow(Grade.S);
                    Feel.Instance.StopSound(FeelEvent.GachaHush);
                }
                Feel.Instance.Ui(FeelEvent.Split, 1.2f);
            });
            s.Insert(t, DOTween.To(() => vessel.Split, v => vessel.Split = v, 1f, 0.16f).SetEase(Ease.InCubic));
            s.OnComplete(() => { _rolling = false; _gridGroup.blocksRaycasts = true; RefreshButtons(); });
            return t + 0.16f;
        }

        /// <summary>다음 등급의 겉모습이 돋아나며 커진다.</summary>
        void Grow(Grade grade)
        {
            vessel.Look = grade;
            float to = Sizes[(int)grade];
            DOTween.To(() => vessel.Radius, v => vessel.Radius = v, to, 0.3f).From(to * 0.8f).SetEase(Ease.OutBack, 2.4f).SetUpdate(true).SetLink(vessel.gameObject);
        }

        void StepUp(Grade grade)
        {
            float power = (float)grade;
            Grow(grade);
            vessel.Speed = 13f + 5f * power;
            vessel.Shake = power * 0.8f;
            Feel.Instance.Ui(FeelEvent.GachaUp, 0.9f + 0.2f * power);
            droplets.Burst(Vessel.anchoredPosition, 10 * (int)power, 260f, 38, 37, 36);
        }

        /// <summary>S급 직전. 막에서 핏기가 빠지고 DNA가 거의 멈춘다. 소리는 터지는 순간까지 차오른다.</summary>
        void Hush()
        {
            vessel.Dark = true;
            vessel.Speed = 0.35f;
            vessel.Shake = 0f;
            tissue.Shade = 0.8f;
            Feel.Instance.Sound.Duck(0f);
            Feel.Instance.Ui(FeelEvent.GachaHush);
        }

        void Beat()
        {
            float r = Sizes[(int)Grade.A];
            DOTween.To(() => vessel.Radius, v => vessel.Radius = v, r, 0.4f).From(r * 1.14f).SetEase(Ease.OutElastic).SetUpdate(true).SetLink(vessel.gameObject);
            vessel.Speed += 1.5f;
        }

        void Reveal(DnaData dna)
        {
            bool high = dna.grade >= Grade.A, top = dna.grade == Grade.S;
            Cheer(dna.grade);
            if (high) Feel.Instance.Flash(Palette.Dots[38], top ? 0.8f : 0.3f);
            Present(dna);
            droplets.Burst(Vessel.anchoredPosition, top ? 90 : high ? 40 : 16, top ? 560f : 360f, 38, 37, 36, 18);

            _results.Add(dna);
            RefreshSlots();
            _slots[Mathf.Min(_results.Count, maxSlots) - 1].Hop(6f);
        }

        static void Cheer(Grade grade) =>
            Feel.Instance.Ui(grade == Grade.S ? FeelEvent.GachaS : grade == Grade.A ? FeelEvent.GachaJackpot : FeelEvent.GachaReveal, grade == Grade.B ? 1.12f : 1f);

        void Present(DnaData dna)
        {
            vessel.gameObject.SetActive(false);
            hero.gameObject.SetActive(true);
            hero.Bind(dna, Sizes[(int)dna.grade]);
            hero.Hatch(0.75f, 0.35f);
        }

        /// <summary>전부 뽑은 DNA의 자리를 비워 두고 깔아 둔다.</summary>
        void LayOut(List<DnaData> got)
        {
            bool high = got[0].grade >= Grade.A;
            if (high) Feel.Instance.Flash(Palette.Dots[38], got[0].grade == Grade.S ? 0.5f : 0.2f);
            droplets.Burst(Vessel.anchoredPosition, 70, 520f, 38, 37, 36, 18);
            vessel.gameObject.SetActive(false);
            slotRoot.gameObject.SetActive(false);
            tissue.Shade = 0.76f;
            grid.gameObject.SetActive(true);
            // 맺히는 동안에는 목록 위를 눌러도 빨리 감기가 되게 한다
            _gridGroup.blocksRaycasts = false;
            while (_grid.Count < got.Count) _grid.Add(Instantiate(gridPrefab, grid.content));
            for (int i = 0; i < _grid.Count; i++)
            {
                _grid[i].gameObject.SetActive(i < got.Count);
                if (i >= got.Count) continue;
                _grid[i].Bind(got[i]);
                _grid[i].Empty();
            }
            // 몇 개든 가운데에 고르게 놓이게 한다
            DnaPrey.LayOut(_grid, got.Count, grid, got.Count <= 4 ? 1 : 2, true);
            grid.verticalNormalizedPosition = 1f;
        }

        void Hatch(int index, DnaData dna)
        {
            _grid[index].Hatch(0.1f, 0.25f);
            Cheer(dna.grade);
            if (dna.grade < Grade.A) return;
            Vector2 at = ((RectTransform)transform).InverseTransformPoint(_grid[index].Picture.transform.position);
            droplets.Burst(at, dna.grade == Grade.S ? 40 : 16, 300f, 38, 37, 18);
        }

        // ───────────────────────── 뽑은 목록 ─────────────────────────

        void RefreshSlots()
        {
            slotRoot.gameObject.SetActive(true);
            int total = Mathf.Min(maxSlots, _results.Count), skip = _results.Count - total;
            while (_slots.Count < total)
            {
                int index = _slots.Count;
                var slot = Instantiate(slotPrefab, slotRoot);
                slot.Picture.Rect.anchoredPosition = new Vector2(0f, -index * slotGap);
                slot.OnClick(() => Look(index));
                _slots.Add(slot);
            }
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].gameObject.SetActive(i < total);
                if (i < total) _slots[i].Picture.Show(_results[skip + i], 11f);
            }
        }

        /// <summary>뽑은 것을 다시 본다.</summary>
        void Look(int index)
        {
            int at = Mathf.Max(0, _results.Count - maxSlots) + index;
            if (_rolling || at >= _results.Count) return;
            Feel.Instance.Ui(FeelEvent.UiClick);
            Present(_results[at]);
        }
    }
}
