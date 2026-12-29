using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 연구 하나. 아직 닿지 않은 노드는 핏기 없는 작은 알이고, 앞 노드를 연구하면 막이 부풀어 값이 적힌다. 연구하면 막에 호박색 알이 박힌다.
    /// 마우스를 올리면 이름과 효과가 나온다.
    /// </summary>
    [RequireComponent(typeof(PreyPicture))]
    public class ResearchNode : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [Tooltip("연구한 노드에 박히는 알")] [SerializeField] DotPicture beads;
        [SerializeField] Text costText;
        [Tooltip("막의 반지름 (도트)")] [SerializeField] float radius = 13f;
        [Tooltip("모든 가지가 시작되는 뿌리의 반지름")] [SerializeField] float rootRadius = 18f;
        [Tooltip("아직 닿지 않은 노드의 반지름")] [SerializeField] float lockedRadius = 6f;

        PreyPicture _picture;
        Action<ResearchNode> _onClick;
        bool _inside, _open, _bought, _rich;
        float _shown, _pulseDelay;

        public MetaUpgradeData Data { get; private set; }
        public RectTransform Rect => (RectTransform)transform;
        /// <summary>노드 가운데에서 잰, 값을 적을 자리.</summary>
        public Vector2 CostSpot { get; set; }
        /// <summary>첫 연출에서 이 알까지 핏줄이 닿는 시각.</summary>
        public float BudTime { get; set; }
        /// <summary>닿은 뒤의 반지름.</summary>
        public float RadiusOf(MetaUpgradeData data) => data.requires.Count == 0 ? rootRadius : radius;
        PreyPicture Picture => _picture != null ? _picture : _picture = GetComponent<PreyPicture>();

        public void Bind(MetaUpgradeData data, SaveData save, Action<ResearchNode> onClick)
        {
            bool first = Data == null;
            Data = data;
            if (first) _pulseDelay = data.place.magnitude * 0.003f;
            _onClick = onClick;
            _bought = save.Has(data);
            _open = save.IsOpen(data);
            _rich = save.currency >= data.cost;

            float r = _open ? RadiusOf(data) : lockedRadius;
            if (!Mathf.Approximately(_shown, r))
            {
                bool grew = !first && r > _shown;
                _shown = r;
                Picture.DOKill();
                Picture.Show(_open ? data.scene : null, _open ? data.icon : null, Grade.C, r);
                if (grew)
                {
                    Picture.Scale = lockedRadius / r;
                    DOTween.To(() => Picture.Scale, v => Picture.Scale = v, 1f, 0.3f).SetDelay(0.22f).SetEase(Ease.OutBack, 1.6f).SetUpdate(true).SetTarget(Picture).SetLink(gameObject);
                }
            }
            Picture.SetDead(!_open);
            costText.rectTransform.anchoredPosition = CostSpot;
            costText.text = data.cost.ToString();
            ShowCost();

            var c = beads.Begin();
            if (_bought)
            {
                c.Disc(0f, r + 1f, 4.3f, 0);
                c.Disc(0f, r + 1f, 3.2f, 17);
                c.Disc(-0.7f, r + 0.3f, 1.4f, 18);
            }
            beads.End();
        }

        /// <summary>핏줄 끝에 알이 맺히고, 이후 열린 막만 한 도트 정도 부푼다. 가격과 클릭 영역은 움직이지 않는다.</summary>
        public void Pulse(float elapsed)
        {
            if (!_open)
            {
                Picture.Scale = _inside ? 1f : Mathf.SmoothStep(0f, 1f, (elapsed - BudTime + 0.11f) / 0.16f);
                return;
            }
            if (DOTween.IsTweening(Picture)) return;
            if (_inside || _bought || elapsed < _pulseDelay)
            {
                Picture.Scale = 1f;
                return;
            }
            float phase = Mathf.Repeat(elapsed - _pulseDelay, 1.9f);
            float beat = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase / 1.3f));
            Picture.Scale = 1f + beat * beat * (_rich ? 0.075f : 0.055f);
        }

        /// <summary>지금 살 수 있는 자리의 값만 늘 적고, 먼 노드의 값은 마우스를 올렸을 때만 적는다.</summary>
        void ShowCost()
        {
            costText.enabled = !_bought && (_open || _inside);
            costText.color = Palette.Dots[_open && _rich ? 28 : 4];
        }

        /// <summary>방금 연구한 노드.</summary>
        public void Pop() => this.Hop(6f);

        public void OnPointerEnter(PointerEventData e)
        {
            _inside = Picture.Hot = true;
            Feel.Instance.Ui(FeelEvent.UiHover);
            ShowCost();
            InfoTip.Instance.Show(Rect, Data.displayName, StatText.Describe("", Data.stats, null, InfoTip.Figure), true);
        }

        public void OnPointerExit(PointerEventData e) => Leave();
        void OnDisable()
        {
            Picture.DOKill();
            Picture.Scale = 1f;
            Leave();
        }
        public void OnPointerClick(PointerEventData e) => _onClick?.Invoke(this);

        void Leave()
        {
            _inside = Picture.Hot = false;
            if (Data != null) ShowCost();
            if (InfoTip.Instance != null) InfoTip.Instance.Hide(Rect);
        }
    }
}
