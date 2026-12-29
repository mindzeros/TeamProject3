using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>버튼 손맛. 올리면 떠오르고, 누르면 쑥 들어가고, 떼면 튀어 오른다.</summary>
    [RequireComponent(typeof(Button))]
    public class UiButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [Tooltip("움직일 부분. 비워 두면 자기 자신")] [SerializeField] RectTransform moving;
        [Tooltip("올렸을 때 떠오르는 도트 수")] [SerializeField] float hoverLift = 2f;
        [Tooltip("눌렀을 때 들어가는 도트 수")] [SerializeField] float pressDepth = 2f;
        [SerializeField] bool clickSound = true;

        Button _button;
        Vector2 _home;
        bool _hover, _moved;

        void Awake()
        {
            _button = GetComponent<Button>();
            if (moving == null) moving = (RectTransform)transform;
            if (clickSound) _button.onClick.AddListener(() => Feel.Instance.Ui(FeelEvent.UiClick));
        }

        void OnDisable()
        {
            moving.DOKill();
            if (_moved) moving.anchoredPosition = _home;
            _hover = _moved = false;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (!_button.interactable) return;
            _hover = true;
            Feel.Instance.Ui(FeelEvent.UiHover);
            To(hoverLift, 0.16f, Ease.OutBack);
        }

        public void OnPointerExit(PointerEventData e)
        {
            _hover = false;
            To(0f, 0.12f, Ease.OutQuad);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (_button.interactable) To(-pressDepth, 0.04f, Ease.OutQuad);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (_button.interactable) To(_hover ? hoverLift : 0f, 0.24f, Ease.OutBack);
        }

        void To(float lift, float time, Ease ease)
        {
            // 깨어날 때는 아직 줄 맞추기가 끝나지 않아 자리가 틀리다. 처음 움직이기 직전의 자리를 원래 자리로 삼는다
            moving.DOKill(!_moved);
            if (!_moved) _home = moving.anchoredPosition;
            _moved = true;
            var tween = moving.DOAnchorPos(_home + new Vector2(0f, lift), time).SetEase(ease).SetUpdate(true);
            if (lift == 0f) tween.OnComplete(() => _moved = false);
        }
    }
}
