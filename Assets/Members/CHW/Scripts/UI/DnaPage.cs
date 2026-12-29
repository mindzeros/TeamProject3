using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 정비 화면의 "DNA 부착" 쪽. 고른 세포의 칸, 보관함, 뽑기 화면을 여는 버튼이 있다.
    /// 보관함 DNA를 누르면 빈 칸에 붙고, 칸이 꽉 찼으면 깜빡이는 칸 중 바꿀 곳을 누르면 된다. 칸의 DNA를 누르면 떼어진다.
    /// </summary>
    public class DnaPage : MonoBehaviour
    {
        [Header("고른 세포")]
        [SerializeField] CellPortrait portrait;
        [SerializeField] Text sizeText;
        [SerializeField] RectTransform slotRoot;
        [SerializeField] DnaCard slotPrefab;

        [Header("보관함")]
        [SerializeField] RectTransform storageRoot;
        [SerializeField] DnaCard storagePrefab;

        [Header("뽑기")]
        [SerializeField] Button rollButton;
        [SerializeField] Graphic[] rollInk;
        [SerializeField] Text rollCount;

        [Header("자동 장착")]
        [SerializeField] Button autoButton;
        [SerializeField] Text autoText;

        readonly List<DnaCard> _slots = new List<DnaCard>();
        readonly List<DnaCard> _storage = new List<DnaCard>();
        MaintenanceView _owner;
        int _picked = -1;

        RunState Run => GameFlow.Instance.Run;
        PlayerCell Cell => _owner.Selected;

        void Awake()
        {
            rollButton.onClick.AddListener(() =>
            {
                if (Run.tickets > 0) { GameFlow.Instance.OpenGacha(); return; }
                Feel.Instance.Ui(FeelEvent.Denied);
                rollButton.Refuse();
            });
            autoButton.onClick.AddListener(AutoEquip);
        }

        /// <summary>보관함의 DNA를 모든 세포에 한꺼번에 붙인다.</summary>
        void AutoEquip()
        {
            var player = CellWorld.Instance.Player;
            if (!player.CanAutoEquip)
            {
                Feel.Instance.Ui(FeelEvent.Denied);
                autoButton.Refuse();
                return;
            }
            player.AutoEquip();
            _picked = -1;
            Feel.Instance.Ui(FeelEvent.DnaAttach);
            _owner.RefreshAll(true);
            foreach (var s in _slots) if (s.gameObject.activeSelf && s.Data != null) s.Pop();
        }

        public void Open(MaintenanceView owner)
        {
            _owner = owner;
            _picked = -1;
            Refresh();
        }

        public void Refresh()
        {
            if (Cell == null) return;
            portrait.Show(CellWorld.Instance.Player.Look);
            sizeText.text = Mathf.RoundToInt(Cell.Size).ToString();

            while (_slots.Count < Cell.DnaCapacity) _slots.Add(Instantiate(slotPrefab, slotRoot));
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].gameObject.SetActive(i < Cell.DnaCapacity);
                if (i < Cell.DnaCapacity) _slots[i].Bind(i < Cell.Dna.Count ? Cell.Dna[i] : null, i, false, ClickSlot, _picked >= 0);
            }

            // 좋은 것이 늘 앞에 오게 한다. 바꿀 DNA를 고르는 중에는 순서가 바뀌면 안 된다
            if (_picked < 0) Run.storage.Sort((a, b) => a.grade != b.grade ? b.grade.CompareTo(a.grade) : string.CompareOrdinal(a.name, b.name));
            while (_storage.Count < Run.storage.Count) _storage.Add(Instantiate(storagePrefab, storageRoot));
            for (int i = 0; i < _storage.Count; i++)
            {
                _storage[i].gameObject.SetActive(i < Run.storage.Count);
                if (i < Run.storage.Count) _storage[i].Bind(Run.storage[i], i, i == _picked, ClickStorage);
            }

            bool can = Run.tickets > 0;
            rollCount.text = Run.tickets.ToString();
            rollButton.image.color = can ? UiPalette.ActionReady : UiPalette.ActionMuted;
            foreach (var g in rollInk) g.color = can ? UiPalette.Ink : UiPalette.ActionMutedText;

            bool auto = CellWorld.Instance.Player.CanAutoEquip;
            autoButton.image.color = auto ? UiPalette.ActionReady : UiPalette.ActionMuted;
            autoText.color = auto ? UiPalette.Ink : UiPalette.ActionMutedText;
        }

        void ClickStorage(DnaCard card)
        {
            if (Cell.Dna.Count < Cell.DnaCapacity)
            {
                Cell.Dna.Add(card.Data);
                Run.storage.RemoveAt(card.Index);
                _picked = -1;
                Attached(Cell.Dna.Count - 1);
                return;
            }
            _picked = _picked == card.Index ? -1 : card.Index;
            Feel.Instance.Ui(FeelEvent.UiClick);
            Refresh();
        }

        void ClickSlot(DnaCard card)
        {
            int slot = card.Index;
            if (_picked >= 0 && slot < Cell.Dna.Count)
            {
                (Cell.Dna[slot], Run.storage[_picked]) = (Run.storage[_picked], Cell.Dna[slot]);
                _picked = -1;
                Attached(slot);
                return;
            }
            if (slot >= Cell.Dna.Count) return;
            Run.storage.Add(Cell.Dna[slot]);
            Cell.Dna.RemoveAt(slot);
            Feel.Instance.Ui(FeelEvent.UiClick, 0.8f);
            Changed();
        }

        void Attached(int slot)
        {
            Feel.Instance.Ui(FeelEvent.DnaAttach);
            Changed();
            _slots[slot].Pop();
        }

        void Changed()
        {
            Cell.Rebuild();
            _owner.RefreshAll(false);
            _owner.PopSelected();
        }

    }
}
