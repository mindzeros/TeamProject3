using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>맵 이름, 보스 이름, 정복을 알리는 큰 글자. 보스는 화면 위아래가 좁아지며 등장한다.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class BannerView : MonoBehaviour
    {
        [SerializeField] RectTransform strip;
        [SerializeField] Image stripImage;
        [SerializeField] Text titleText;
        [Tooltip("띠 아래에 작게 붙는 쪽지. 맵 특징 이름을 적는다")] [SerializeField] RectTransform note;
        [SerializeField] Text noteText;
        [SerializeField] RectTransform barTop;
        [SerializeField] RectTransform barBottom;
        [SerializeField] float barHeight = 34f;
        [Tooltip("띠의 높이 위치. 0이 화면 가운데. 가운데 있는 내 세포를 가리지 않게 위에 둔다")] [SerializeField] float stripY = 78f;
        [Tooltip("보스 등장 때 띠의 높이 위치. 카메라가 보스를 비추므로 아래에 둔다")] [SerializeField] float bossStripY = -104f;

        CanvasGroup _group;
        Sequence _sequence;

        void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            SetBars(0f);
        }

        void OnDestroy() => _sequence?.Kill();

        void SetBars(float height)
        {
            barTop.sizeDelta = new Vector2(0f, height);
            barBottom.sizeDelta = new Vector2(0f, height);
        }

        public void Show(string title, float seconds, bool danger = false, string small = "")
        {
            titleText.text = title;
            stripImage.color = danger ? UiPalette.Blood : UiPalette.Paper;
            titleText.color = danger ? UiPalette.Paper : UiPalette.Ink;
            noteText.text = small;
            note.gameObject.SetActive(!string.IsNullOrEmpty(small));

            _sequence?.Kill();
            SetBars(0f);
            _group.alpha = 1f;
            strip.anchoredPosition = new Vector2(0f, stripY);
            strip.localScale = new Vector3(1f, 0f, 1f);
            note.anchoredPosition = new Vector2(0f, 60f);
            var text = titleText.rectTransform;
            text.anchoredPosition = new Vector2(-420f, 0f);

            // 글자가 왼쪽에서 들어와 잠깐 머물다 오른쪽으로 빠진다
            _sequence = DOTween.Sequence().SetUpdate(true);
            _sequence.Append(strip.DOScaleY(1f, 0.14f).SetEase(Ease.OutQuad));
            _sequence.Insert(0.08f, text.DOAnchorPosX(0f, 0.32f).SetEase(Ease.OutBack, 0.9f));
            _sequence.Insert(0.42f, note.DOAnchorPosY(24f, 0.22f).SetEase(Ease.OutBack));
            _sequence.Insert(seconds, text.DOAnchorPosX(420f, 0.24f).SetEase(Ease.InCubic));
            _sequence.Insert(seconds, note.DOAnchorPosY(60f, 0.14f).SetEase(Ease.InQuad));
            _sequence.Insert(seconds + 0.12f, strip.DOScaleY(0f, 0.14f).SetEase(Ease.InQuad));
            _sequence.AppendCallback(() => _group.alpha = 0f);
        }

        public void ShowBoss(string title, float seconds)
        {
            Show(title, seconds, true);
            strip.anchoredPosition = new Vector2(0f, bossStripY);
            _sequence.Insert(0f, DOVirtual.Float(0f, barHeight, 0.25f, SetBars).SetEase(Ease.OutCubic));
            _sequence.Insert(seconds, DOVirtual.Float(barHeight, 0f, 0.3f, SetBars).SetEase(Ease.InCubic));
        }
    }
}
