using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>맵 이름, 보스 이름, 정복을 알리는 큰 글자. 보스는 위아래에서 살이 조여들며 등장한다.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class BannerView : MonoBehaviour
    {
        [SerializeField] Text titleText;
        [Tooltip("위아래에서 조여드는 살. 그림의 높이가 들어오는 깊이다")] [SerializeField] DotPicture lidTop;
        [SerializeField] DotPicture lidBottom;
        [Tooltip("글자의 높이 위치. 0이 화면 가운데. 가운데 있는 내 세포를 가리지 않게 위에 둔다")] [SerializeField] float titleY = 78f;
        [Tooltip("보스 등장 때 글자의 높이 위치. 카메라가 보스를 비추므로 아래에 둔다")] [SerializeField] float bossY = -104f;

        CanvasGroup _group;
        Sequence _sequence;
        bool _drawn;

        void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            Close(0f);
        }

        void OnDestroy() => _sequence?.Kill();

        /// <summary>조여든 정도 0~1.</summary>
        void Close(float amount)
        {
            float h = lidTop.rectTransform.sizeDelta.y;
            lidTop.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Round(h * (1f - amount)));
            lidBottom.rectTransform.anchoredPosition = new Vector2(0f, -Mathf.Round(h * (1f - amount)));
        }

        /// <summary>가장자리가 울퉁불퉁한 살. 화면 쪽 끝에 막이 있다.</summary>
        static void Lid(DotPicture picture, int side)
        {
            var c = picture.Begin();
            for (int x = c.Left; x <= c.Right; x++)
            {
                float edge = c.Bottom - 9f - 5f * Mathf.Sin(x * 0.021f + side) - 3f * Mathf.Sin(x * 0.053f + side * 2f) - 1.4f * Mathf.Sin(x * 0.13f);
                for (int y = c.Top; y <= c.Bottom; y++)
                {
                    float d = y - edge;
                    if (d > 1f) break;
                    int color = d > 0f ? 0 : d > -2f ? 11 : d > -5f ? 10 : d > -7f ? 9 : -d - 7f < 12f * DotCanvas.Gate(x, y * side) ? 8 : 0;
                    c.Px(x, side > 0 ? y : -y - 1, color);
                }
            }
            picture.End();
        }

        /// <param name="trait">맵 특징의 이름. 맵을 고를 때 그림으로 이미 보여 줬으므로 화면에 적지 않는다</param>
        public void Show(string title, float seconds, bool danger = false, string trait = "")
        {
            titleText.text = title;

            _sequence?.Kill();
            Close(0f);
            _group.alpha = 1f;
            float y = danger ? bossY : titleY;
            var text = titleText.rectTransform;
            text.anchoredPosition = new Vector2(-460f, y);

            // 글자가 왼쪽에서 들어와 잠깐 머물다 오른쪽으로 빠진다
            _sequence = DOTween.Sequence().SetUpdate(true);
            _sequence.Insert(0f, text.DOAnchorPosX(0f, 0.32f).SetEase(Ease.OutBack, 0.9f));
            _sequence.Insert(seconds, text.DOAnchorPosX(460f, 0.24f).SetEase(Ease.InCubic));
            _sequence.AppendCallback(() => _group.alpha = 0f);
        }

        public void ShowBoss(string title, float seconds)
        {
            if (!_drawn) { _drawn = true; Lid(lidTop, 1); Lid(lidBottom, -1); }
            Show(title, seconds, true);
            _sequence.Insert(0f, DOVirtual.Float(0f, 1f, 0.25f, Close).SetEase(Ease.OutCubic));
            _sequence.Insert(seconds, DOVirtual.Float(1f, 0f, 0.3f, Close).SetEase(Ease.InCubic));
        }
    }
}
