using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// DNA 뽑기. 화면 전체를 덮고, 도는 DNA가 한 단계씩 색을 바꾸며 등급이 올라간다.
    /// S급은 올라가기 직전에 모든 것이 멈췄다가 터진다. 빈 곳이나 스페이스를 누르면 빨리 감는다.
    /// 전부 뽑기는 나선이 가장 높은 등급까지 한 번만 올라가고, 카드가 낮은 등급부터 차례로 뒤집힌다.
    /// </summary>
    public class GachaView : UiScreen
    {
        [SerializeField] Image dim;
        [SerializeField] Button skipArea;
        [SerializeField] Image rays;
        [SerializeField] HelixGraphic helix;
        [SerializeField] Image ring;
        [SerializeField] ConfettiGraphic confetti;
        [SerializeField] DnaCard card;
        [SerializeField] CanvasGroup cardGroup;

        [Header("지금까지 뽑은 것")]
        [SerializeField] RectTransform slotRoot;
        [Tooltip("자식 0번이 움직이는 안쪽 원판, 그 안의 0번 그림이 아이콘이다")] [SerializeField] Button slotPrefab;
        [SerializeField] int maxSlots = 12;

        [Header("버튼")]
        [SerializeField] Button pullButton;
        [SerializeField] Text pullText;
        [SerializeField] GameObject ticketGroup;
        [SerializeField] Text ticketText;
        [SerializeField] Button closeButton;
        [Tooltip("스페이스로 뽑을 수 있을 때 뽑기 버튼 옆에 보이는 키")] [SerializeField] GameObject spaceKey;

        [Header("전부 뽑기")]
        [SerializeField] Button allButton;
        [SerializeField] Text allTicketText;
        [SerializeField] CanvasGroup grid;
        [SerializeField] ScrollRect gridScroll;
        [SerializeField] DnaCard gridPrefab;

        readonly List<DnaCard> _grid = new List<DnaCard>();
        readonly List<Button> _slots = new List<Button>();
        readonly List<DnaData> _results = new List<DnaData>();
        Sequence _sequence;
        bool _rolling;
        float _raySpeed;
        RectTransform[] _actions;

        static readonly Color Idle = UiPalette.PaperDark;
        RunState Run => GameFlow.Instance.Run;

        protected override void Awake()
        {
            base.Awake();
            pullButton.onClick.AddListener(() => { if (Run.tickets > 0) Pull(); else Close(); });
            allButton.onClick.AddListener(PullAll);
            closeButton.onClick.AddListener(Close);
            skipArea.onClick.AddListener(Hurry);
            // 버튼 자체는 누름/호버 애니메이션이 움직이므로 바깥 칸만 정렬한다.
            _actions = new[] { ActionSlot(spaceKey.transform), ActionSlot(pullButton.transform),
                ActionSlot(allButton.transform), ActionSlot(closeButton.transform) };
        }

        static RectTransform ActionSlot(Transform action)
        {
            var rect = (RectTransform)action;
            var slot = new GameObject(action.name + " 칸", typeof(RectTransform)).GetComponent<RectTransform>();
            slot.SetParent(rect.parent, false);
            slot.sizeDelta = rect.sizeDelta;
            rect.SetParent(slot, false);
            rect.anchoredPosition = Vector2.zero;
            return slot;
        }

        void CenterActions()
        {
            const float gap = 10f;
            float width = -gap;
            foreach (var slot in _actions)
                if (slot.GetChild(0).gameObject.activeSelf) width += slot.rect.width + gap;

            float x = -width * 0.5f;
            foreach (var slot in _actions)
            {
                if (!slot.GetChild(0).gameObject.activeSelf) continue;
                slot.anchoredPosition = new Vector2(x + slot.rect.width * 0.5f, -146f);
                x += slot.rect.width + gap;
            }
        }

        void Hurry() { if (_rolling) _sequence.timeScale = 5f; }

        public void Open()
        {
            _results.Clear();
            Show();
        }

        protected override void OnShow()
        {
            cardGroup.alpha = 0f;
            grid.gameObject.SetActive(false);
            slotRoot.gameObject.SetActive(true);
            confetti.Stop();
            Rest();
            RefreshSlots();
            RefreshButtons();
        }

        protected override void OnHide()
        {
            _sequence?.Kill();
            _rolling = false;
        }

        void Close()
        {
            if (_rolling) return;
            Hide();
            GameFlow.Instance.RefreshMaintenance();
        }

        /// <summary>뽑기 전, 천천히 도는 상태.</summary>
        void Rest()
        {
            _rolling = false;
            helix.gameObject.SetActive(true);
            helix.color = Idle;
            helix.Speed = 1.3f;
            helix.Split = helix.Jitter = 0f;
            rays.color = Color.clear;
            ring.color = Color.clear;
            dim.color = UiPalette.Tissue;
        }

        void Update()
        {
            rays.transform.Rotate(0f, 0f, _raySpeed * Time.unscaledDeltaTime);
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame && !GameFlow.Instance.Paused)
            {
                // 연달아 누르다가 마지막 결과를 못 보고 닫히면 안 되므로, 스페이스는 뽑기만 한다
                if (_rolling) Hurry();
                else if (Run.tickets > 0) Pull();
            }
            if (!_rolling && Run != null && Run.tickets > 0 && Mathf.Repeat(Time.unscaledTime, 1.6f) < Time.unscaledDeltaTime) pullText.Hop(3f);
        }

        void RefreshButtons()
        {
            bool more = Run.tickets > 0;
            pullButton.interactable = !_rolling;
            pullButton.image.color = _rolling ? UiPalette.InkSoft : more ? UiPalette.Blood : UiPalette.Paper;
            pullText.color = more || _rolling ? UiPalette.Paper : UiPalette.Ink;
            pullText.text = more ? "뽑기" : "확인";
            // 버튼마다 그 버튼이 쓰는 장수를 적는다
            ticketGroup.SetActive(more);
            ticketText.text = "1";
            spaceKey.SetActive(more);
            allButton.gameObject.SetActive(Run.tickets > 1);
            allButton.interactable = !_rolling;
            allButton.image.color = _rolling ? UiPalette.InkSoft : UiPalette.Gold;
            allTicketText.text = Run.tickets.ToString();
            closeButton.gameObject.SetActive(more && !_rolling);
            CenterActions();
        }

        // ───────────────────────── 뽑기 ─────────────────────────

        public void Pull()
        {
            if (_rolling) return;
            var dna = Run.Pull(GameFlow.Instance.Database);
            if (dna == null) { Feel.Instance.Ui(FeelEvent.Denied); return; }

            float t = Roll(dna.grade);
            _sequence.InsertCallback(t, () => Reveal(dna));
            _sequence.AppendInterval(dna.grade == DnaGrade.S ? 0.9f : dna.grade == DnaGrade.A ? 0.55f : 0.3f);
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
            // 낮은 등급부터 뒤집어서 가장 좋은 것이 마지막에 나온다
            float step = Mathf.Min(0.11f, 1.6f / got.Count);
            t += 0.12f;
            for (int i = got.Count - 1; i >= 0; i--)
            {
                int index = i;
                var dna = got[i];
                if (dna.grade >= DnaGrade.A) t += 0.16f;
                if (dna.grade == DnaGrade.S) t += 0.2f;
                _sequence.InsertCallback(t, () => Flip(index, dna));
                t += step;
            }
            _sequence.InsertCallback(t + 0.35f, () => { });
        }

        /// <summary>나선이 이 등급까지 올라가 갈라지는 데까지의 연출. 결과가 나올 시각을 돌려준다.</summary>
        float Roll(DnaGrade grade)
        {
            _sequence?.Kill();
            grid.gameObject.SetActive(false);
            Rest();
            _rolling = true;
            RefreshButtons();
            bool had = cardGroup.alpha > 0f;
            var s = _sequence = DOTween.Sequence().SetUpdate(true);
            float t = 0f;
            if (had)
            {
                // 앞 카드가 접히며 나선이 드러난다
                s.Insert(0f, card.transform.DOLocalRotate(new Vector3(0f, 90f, 0f), 0.14f).SetEase(Ease.InCubic));
                s.InsertCallback(0.14f, () => cardGroup.alpha = 0f);
                t = 0.12f;
            }

            // 감아 올리기
            float wind = 0.7f;
            s.Insert(t, DOTween.To(() => helix.Speed, v => helix.Speed = v, 13f, wind).SetEase(Ease.InQuad));
            s.InsertCallback(t, () => { helix.color = UiPalette.Grade(DnaGrade.C); Feel.Instance.Ui(FeelEvent.DashCharge, 0.8f); });
            for (int i = 0; i < 7; i++)
            {
                float pitch = 0.75f + i * 0.09f;
                s.InsertCallback(t + wind * Mathf.Sqrt(i / 7f), () => Feel.Instance.Ui(FeelEvent.GachaRoll, pitch));
            }
            t += wind;

            // 등급이 한 칸씩 오른다. 어디서 멈출지 모르는 것이 재미다
            for (int g = 1; g <= (int)grade; g++)
            {
                var now = (DnaGrade)g;
                if (now == DnaGrade.S)
                {
                    s.InsertCallback(t, Hush);
                    s.InsertCallback(t + 0.55f, () => Beat(0.9f));
                    s.InsertCallback(t + 1.05f, () => Beat(1.05f));
                    t += 1.5f;
                    continue;
                }
                float at = t, power = g;
                s.InsertCallback(at, () => StepUp(now, power));
                s.Insert(at, helix.rectTransform.DOPunchScale(new Vector3(0.5f, 0.08f, 0f), 0.3f, 6));
                t += 0.42f + 0.1f * g;
            }

            // 두 가닥이 갈라지며 카드가 나온다
            s.InsertCallback(t, () => { helix.color = UiPalette.Grade(grade); Feel.Instance.Ui(FeelEvent.Split, 1.2f); });
            s.Insert(t, DOTween.To(() => helix.Split, v => helix.Split = v, 1f, 0.16f).SetEase(Ease.InCubic));
            s.OnComplete(() => { _rolling = false; grid.blocksRaycasts = true; RefreshButtons(); });
            return t + 0.16f;
        }

        /// <summary>전부 뽑은 카드를 옆으로 세운 채 깔아 둔다. 뒤집힐 때까지는 보이지 않는다.</summary>
        void LayOut(List<DnaData> got)
        {
            helix.gameObject.SetActive(false);
            dim.color = Color.Lerp(UiPalette.Tissue, UiPalette.Grade(got[0].grade), got[0].grade == DnaGrade.S ? 0.2f : got[0].grade == DnaGrade.A ? 0.1f : 0f);
            slotRoot.gameObject.SetActive(false);
            grid.gameObject.SetActive(true);
            // 뒤집히는 동안에는 카드 위를 눌러도 빨리 감기가 되게 한다
            grid.blocksRaycasts = false;
            while (_grid.Count < got.Count) _grid.Add(Instantiate(gridPrefab, gridScroll.content));
            for (int i = 0; i < _grid.Count; i++)
            {
                _grid[i].gameObject.SetActive(i < got.Count);
                if (i >= got.Count) continue;
                _grid[i].Bind(got[i], i, false, null);
                _grid[i].transform.DOKill();
                _grid[i].transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }
            // 몇 장이든 가운데에 고르게 놓이게 한다
            var cells = gridScroll.content.GetComponent<GridLayoutGroup>();
            int columns = got.Count <= 3 ? got.Count : got.Count == 5 || got.Count == 6 || got.Count == 9 ? 3 : 4;
            int rows = (got.Count + columns - 1) / columns;
            float empty = gridScroll.viewport.rect.height - rows * (cells.cellSize.y + cells.spacing.y) + cells.spacing.y;
            cells.constraintCount = columns;
            cells.padding.top = Mathf.Max(3, Mathf.FloorToInt(empty * 0.5f));
            gridScroll.verticalNormalizedPosition = 1f;
        }

        void Flip(int index, DnaData dna)
        {
            Color c = UiPalette.Grade(dna.grade);
            bool high = dna.grade >= DnaGrade.A, top = dna.grade == DnaGrade.S;
            var t = (RectTransform)_grid[index].transform;
            t.DOLocalRotate(Vector3.zero, top ? 0.5f : 0.3f).SetEase(Ease.OutBack, 1.4f).SetUpdate(true);
            Feel.Instance.Ui(top ? FeelEvent.GachaS : high ? FeelEvent.GachaJackpot : FeelEvent.GachaReveal, dna.grade == DnaGrade.B ? 1.12f : 1f);
            if (!high) return;
            Vector2 at = ((RectTransform)transform).InverseTransformPoint(t.position);
            Feel.Instance.Flash(c, top ? 0.6f : 0.2f);
            confetti.Burst(at, c, top ? 110 : 26, top ? 520f : 300f);
        }

        void StepUp(DnaGrade grade, float power)
        {
            Color c = UiPalette.Grade(grade);
            helix.color = c;
            helix.Speed = 13f + 5f * power;
            helix.Jitter = power * 1.2f;
            Feel.Instance.Ui(FeelEvent.GachaUp, 0.9f + 0.2f * power);
            Feel.Instance.Flash(c, 0.12f + 0.1f * power);
            confetti.Burst(helix.rectTransform.anchoredPosition, c, 8 * (int)power, 200f);
            RingOut(c, 0.8f + 0.3f * power, 0.4f);
        }

        /// <summary>S급 직전. 불이 꺼지고 나선이 거의 멈춘다.</summary>
        void Hush()
        {
            helix.color = new Color(0.16f, 0.07f, 0.08f);
            helix.Speed = 0.35f;
            helix.Jitter = 0f;
            dim.color = Color.black;
            Feel.Instance.Sound.Duck(0f);
        }

        void Beat(float pitch)
        {
            Feel.Instance.Ui(FeelEvent.GachaHush, pitch);
            helix.rectTransform.DOKill(true);
            helix.rectTransform.DOPunchScale(new Vector3(0.7f, 0.1f, 0f), 0.35f, 4).SetUpdate(true);
            helix.color = Color.Lerp(helix.color, UiPalette.Grade(DnaGrade.S), 0.3f);
            helix.Speed += 1.5f;
        }

        void Reveal(DnaData dna)
        {
            Color c = UiPalette.Grade(dna.grade);
            bool high = dna.grade >= DnaGrade.A, top = dna.grade == DnaGrade.S;
            Feel.Instance.Ui(top ? FeelEvent.GachaS : high ? FeelEvent.GachaJackpot : FeelEvent.GachaReveal, dna.grade == DnaGrade.B ? 1.12f : 1f);
            Feel.Instance.Flash(top ? UiPalette.Paper : c, top ? 1f : high ? 0.5f : 0.15f);
            helix.gameObject.SetActive(false);
            dim.color = Color.Lerp(UiPalette.Tissue, c, top ? 0.2f : high ? 0.1f : 0f);

            Present(dna, high ? (top ? 1080f : 720f) : 270f, high ? 0.85f : 0.45f);
            RingOut(c, top ? 3.2f : high ? 2.4f : 1.4f, 0.6f);
            confetti.Burst(card.GetComponent<RectTransform>().anchoredPosition, c, top ? 170 : high ? 60 : dna.grade == DnaGrade.B ? 14 : 0, top ? 640f : 420f);
            rays.color = high ? c.WithAlpha(top ? 0.55f : 0.28f) : Color.clear;
            _raySpeed = top ? 26f : 12f;
            rays.transform.localScale = Vector3.one * 0.2f;
            rays.transform.DOKill();
            rays.transform.DOScale(1f, 0.5f).SetEase(Ease.OutBack).SetUpdate(true);
            if (top) DOVirtual.DelayedCall(0.45f, () => confetti.Burst(new Vector2(0f, 40f), UiPalette.Gold, 90, 520f)).SetLink(gameObject);

            _results.Add(dna);
            RefreshSlots();
            _slots[Mathf.Min(_results.Count, maxSlots) - 1].transform.GetChild(0).Hop(9f);
        }

        /// <summary>카드가 세로축으로 돌며 앞면을 보인다.</summary>
        void Present(DnaData dna, float turn, float seconds)
        {
            card.Bind(dna, 0, false, null);
            cardGroup.alpha = 1f;
            var t = card.transform;
            t.DOKill();
            t.localRotation = Quaternion.Euler(0f, turn, 0f);
            t.DOLocalRotate(Vector3.zero, seconds, RotateMode.FastBeyond360).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        void RingOut(Color c, float scale, float seconds)
        {
            ring.DOKill();
            ring.transform.DOKill();
            ring.color = c;
            ring.transform.localScale = Vector3.one * 0.3f;
            ring.transform.DOScale(scale, seconds).SetEase(Ease.OutCubic).SetUpdate(true);
            ring.DOFade(0f, seconds).SetUpdate(true);
        }

        // ───────────────────────── 뽑은 목록 ─────────────────────────

        void RefreshSlots()
        {
            int skip = Mathf.Max(0, _results.Count - maxSlots);
            int total = Mathf.Min(maxSlots, _results.Count - skip + Run.tickets);
            while (_slots.Count < total)
            {
                var slot = Instantiate(slotPrefab, slotRoot);
                int index = _slots.Count;
                slot.onClick.AddListener(() => Look(index));
                _slots.Add(slot);
            }
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].gameObject.SetActive(i < total);
                if (i >= total) continue;
                var dna = skip + i < _results.Count ? _results[skip + i] : null;
                // 아직 안 뽑은 칸은 눌러도 볼 것이 없으므로 반응하지 않게 한다
                _slots[i].interactable = dna != null;
                var disc = _slots[i].transform.GetChild(0);
                disc.GetComponent<Image>().color = dna != null ? UiPalette.Grade(dna.grade) : UiPalette.Ink;
                var icon = disc.GetChild(0).GetComponent<Image>();
                icon.enabled = dna != null;
                if (dna != null) icon.sprite = dna.icon;
            }
        }

        /// <summary>뽑은 것을 다시 본다.</summary>
        void Look(int index)
        {
            int at = Mathf.Max(0, _results.Count - maxSlots) + index;
            if (_rolling || at >= _results.Count) return;
            helix.gameObject.SetActive(false);
            Present(_results[at], 180f, 0.3f);
            bool high = _results[at].grade >= DnaGrade.A;
            rays.color = high ? UiPalette.Grade(_results[at].grade).WithAlpha(0.3f) : Color.clear;
        }
    }
}
