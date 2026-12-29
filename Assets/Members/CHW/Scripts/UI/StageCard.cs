using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>다음 맵 후보 한 장. 보스, 맵 특징, 나오는 적을 그림으로 보여 준다. 누르면 바로 들어간다.</summary>
    public class StageCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] Button button;
        [SerializeField] Text nameText;
        [SerializeField] CellPortrait boss;
        [SerializeField] Text bossName;
        [SerializeField] Image traitIcon;
        [SerializeField] Text traitName;
        [SerializeField] CellPortrait[] enemies;
        [SerializeField] RectTransform ticketRoot;
        [SerializeField] Image ticketPrefab;

        readonly List<Image> _tickets = new List<Image>();
        Action<StageCard> _onClick;
        Action<StageCard, bool> _onHover;

        public StageData Stage { get; private set; }

        void Awake() => button.onClick.AddListener(() => _onClick?.Invoke(this));

        public void Bind(StageData stage, Action<StageCard> onClick, Action<StageCard, bool> onHover)
        {
            Stage = stage;
            _onClick = onClick;
            _onHover = onHover;
            nameText.text = stage.displayName;
            boss.Show(stage.boss != null ? stage.boss.look : null);
            bossName.text = stage.boss != null ? stage.boss.displayName : "";
            traitIcon.enabled = stage.trait != null && stage.trait.icon != null;
            if (traitIcon.enabled) traitIcon.sprite = stage.trait.icon;
            traitName.text = stage.trait != null ? stage.trait.displayName : "";

            // 거대한 적일수록 앞에, 크게
            var kinds = new List<EnemyData>();
            foreach (var round in stage.rounds)
                foreach (var s in round.spawns)
                    if (s.enemy != null && !kinds.Contains(s.enemy)) kinds.Add(s.enemy);
            kinds.Sort((a, b) => b.playerSizeRatio.y.CompareTo(a.playerSizeRatio.y));
            for (int i = 0; i < enemies.Length; i++)
            {
                enemies[i].transform.parent.gameObject.SetActive(i < kinds.Count);
                if (i < kinds.Count) enemies[i].Show(kinds[i].look);
            }

            int tickets = stage.clearTickets + stage.ticketsOnMap;
            while (_tickets.Count < tickets) _tickets.Add(Instantiate(ticketPrefab, ticketRoot));
            for (int i = 0; i < _tickets.Count; i++) _tickets[i].gameObject.SetActive(i < tickets);
        }

        public void Deal(float delay)
        {
            transform.DOKill();
            transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            transform.DOLocalRotate(Vector3.zero, 0.38f).SetEase(Ease.OutBack, 1.3f).SetDelay(delay).SetUpdate(true).OnStart(() => Feel.Instance.Ui(FeelEvent.UiHover, 0.9f + delay));
        }

        public void Take()
        {
            transform.DOKill();
            transform.DOLocalRotate(new Vector3(0f, 360f, 0f), 0.4f, RotateMode.FastBeyond360).SetEase(Ease.InOutCubic).SetUpdate(true);
        }

        public void Fold(float delay)
        {
            transform.DOKill();
            transform.DOLocalRotate(new Vector3(0f, 90f, 0f), 0.2f).SetEase(Ease.InCubic).SetDelay(delay).SetUpdate(true);
        }

        public void OnPointerEnter(PointerEventData e)
        {
            _onHover?.Invoke(this, true);
            boss.transform.DOKill(true);
            boss.transform.DOPunchScale(Vector3.one * 0.18f, 0.4f, 6).SetUpdate(true);
        }

        public void OnPointerExit(PointerEventData e) => _onHover?.Invoke(this, false);
    }
}
