using DG.Tweening;
using UnityEngine;

namespace CellGame
{
    /// <summary>모든 화면의 부모. 종이가 미끄러져 들어오듯 나타난다.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class UiScreen : MonoBehaviour
    {
        [Tooltip("들어올 때 움직이는 종이들")] [SerializeField] RectTransform[] sheets;
        [SerializeField] Vector2 slideFrom = new Vector2(0f, -40f);

        CanvasGroup _group;
        Vector2[] _home;

        public bool Visible { get; private set; }

        protected virtual void Awake() => Cache();

        void Cache()
        {
            if (_group != null) return;
            _group = GetComponent<CanvasGroup>();
            _home = new Vector2[sheets != null ? sheets.Length : 0];
            for (int i = 0; i < _home.Length; i++) _home[i] = sheets[i].anchoredPosition;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            Cache();
            Visible = true;
            _group.interactable = _group.blocksRaycasts = true;
            for (int i = 0; i < _home.Length; i++)
            {
                sheets[i].DOKill();
                sheets[i].anchoredPosition = _home[i] + slideFrom;
                // 세로 등장 중에도 탭이 가로 위치를 바꿀 수 있다.
                var slide = slideFrom.x == 0f
                    ? sheets[i].DOAnchorPosY(_home[i].y, 0.36f)
                    : sheets[i].DOAnchorPos(_home[i], 0.36f);
                slide.SetEase(Ease.OutBack, 1.2f).SetDelay(i * 0.06f).SetUpdate(true);
            }
            OnShow();
        }

        public void Hide()
        {
            Cache();
            gameObject.SetActive(false);
            if (!Visible) return;
            Visible = false;
            _group.interactable = _group.blocksRaycasts = false;
            OnHide();
        }

        protected virtual void OnShow() { }
        protected virtual void OnHide() { }
    }
}
