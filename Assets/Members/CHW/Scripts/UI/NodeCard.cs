using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>지금 고를 수 있는 노드 한 장. 시작 노드일 때는 세포 모습이, 그 뒤로는 아이콘이 보인다.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class NodeCard : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image paper;
        [SerializeField] CellPortrait portrait;
        [SerializeField] Image disc;
        [SerializeField] Image icon;
        [SerializeField] Text nameText;
        [SerializeField] Text effectText;
        [Tooltip("가지고 있는 DNA 중 이 시작 노드와 잘 맞는 것들")] [SerializeField] RectTransform dnaRoot;
        [SerializeField] Image dnaPrefab;

        readonly List<Image> _dna = new List<Image>();
        Action<NodeCard> _onClick;
        CanvasGroup _group;
        bool _can;

        public TechTreeData Tech { get; private set; }
        public TechNode Node { get; private set; }
        public RectTransform Rect => (RectTransform)transform;
        CanvasGroup Group => _group != null ? _group : _group = GetComponent<CanvasGroup>();

        void Awake() => button.onClick.AddListener(() => _onClick?.Invoke(this));

        public void BindStart(TechTreeData tech, RunState run, bool can, Action<NodeCard> onClick)
        {
            Bind(tech, null, can, onClick);
            portrait.Show(tech.look);
            nameText.text = tech.displayName;
            effectText.text = tech.description;

            var match = new List<DnaData>();
            foreach (var d in run.storage) if (d.recommended == tech.type) match.Add(d);
            foreach (var cell in CellWorld.Instance.Player.Cells) foreach (var d in cell.Dna) if (d.recommended == tech.type) match.Add(d);
            ShowDna(match);
        }

        public void BindNode(TechNode node, TechTreeData tech, bool can, Action<NodeCard> onClick)
        {
            Bind(tech, node, can, onClick);
            icon.sprite = node.icon;
            disc.color = can ? tech.color : UiPalette.ActionMuted;
            nameText.text = node.displayName;
            effectText.text = StatText.Describe(node.description, node.stats, node.abilities,
                can ? UiPalette.Blood : Color.Lerp(UiPalette.Ink, UiPalette.Tissue, 0.4f));
            ShowDna(null);
        }

        void Bind(TechTreeData tech, TechNode node, bool can, Action<NodeCard> onClick)
        {
            Tech = tech;
            Node = node;
            _can = can;
            _onClick = onClick;
            portrait.gameObject.SetActive(node == null);
            disc.gameObject.SetActive(node != null);
            paper.color = can ? UiPalette.Paper : UiPalette.ActionMuted;
            nameText.color = can ? UiPalette.Ink : UiPalette.Tissue;
            effectText.color = can ? UiPalette.InkSoft : UiPalette.Tissue;
            icon.color = can ? UiPalette.Ink : UiPalette.Tissue;
        }

        void ShowDna(List<DnaData> list)
        {
            int count = list != null ? Mathf.Min(5, list.Count) : 0;
            while (_dna.Count < count) _dna.Add(Instantiate(dnaPrefab, dnaRoot));
            for (int i = 0; i < _dna.Count; i++)
            {
                _dna[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                _dna[i].sprite = list[i].icon;
                _dna[i].color = list[i].grade == DnaGrade.C ? UiPalette.InkSoft : UiPalette.Grade(list[i].grade);
            }
        }

        /// <summary>뒤집히며 나타난다.</summary>
        public void Deal(float delay)
        {
            transform.DOKill();
            Group.DOKill();
            Group.alpha = 1f;
            Group.blocksRaycasts = false;
            transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            transform.DOLocalRotate(Vector3.zero, 0.34f).SetEase(Ease.OutBack, 1.4f).SetDelay(delay).SetUpdate(true)
                .OnStart(() => Feel.Instance.Ui(FeelEvent.UiHover, 1.1f + delay))
                .OnComplete(() => Group.blocksRaycasts = true);
        }

        /// <summary>고르지 않은 카드가 뒤집혀 사라진다.</summary>
        public void Fold(float delay)
        {
            transform.DOKill();
            Group.blocksRaycasts = false;
            transform.DOLocalRotate(new Vector3(0f, 90f, 0f), 0.2f).SetEase(Ease.InCubic).SetDelay(delay).SetUpdate(true);
        }

        /// <summary>고른 카드는 빙그르르 돌고 사라진다.</summary>
        public void Take()
        {
            transform.DOKill();
            Group.blocksRaycasts = false;
            paper.color = UiPalette.Gold;
            transform.DOLocalRotate(new Vector3(0f, 450f, 0f), 0.46f, RotateMode.FastBeyond360).SetEase(Ease.InCubic).SetUpdate(true);
        }

        /// <summary>아직 고르지 않았다는 걸 알려 줄 때 톡 튄다.</summary>
        public void Call(float delay) => DOVirtual.DelayedCall(delay, () => nameText.Hop(6f)).SetLink(gameObject);

        public void Refuse() => nameText.Refuse();

        void OnDisable()
        {
            transform.DOKill();
            transform.localRotation = Quaternion.identity;
        }
    }
}
