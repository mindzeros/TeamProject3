using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>먹이에 마우스를 올리면 바로 아래(또는 위)에 붙는 설명. 뒤에는 글자가 읽히게 어두운 얼룩만 깔린다. 화면에 하나만 있고 모두가 같이 쓴다.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class InfoTip : MonoBehaviour
    {
        public static InfoTip Instance { get; private set; }

        [SerializeField] RectTransform box;
        [Tooltip("글 뒤에 깔리는 어두운 얼룩")] [SerializeField] DotPicture stain;
        [SerializeField] Text titleText;
        [SerializeField] Text bodyText;
        [SerializeField] float maxWidth = 170f;
        [SerializeField] Vector2 padding = new Vector2(9f, 6f);

        /// <summary>수치에 쓰는 색.</summary>
        public static Color Figure => Palette.Figure;

        RectTransform _target;

        void Awake()
        {
            Instance = this;
            box.gameObject.SetActive(false);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Show(RectTransform target, string title, string body, bool above = false)
        {
            _target = target;
            titleText.text = title;
            bodyText.text = body;
            box.gameObject.SetActive(true);

            float width = Mathf.Ceil(Mathf.Min(maxWidth, Mathf.Max(titleText.preferredWidth, bodyText.preferredWidth)));
            bodyText.rectTransform.sizeDelta = new Vector2(width, 10f);
            float height = Mathf.Ceil(bodyText.preferredHeight), top = -bodyText.rectTransform.anchoredPosition.y;
            bodyText.rectTransform.sizeDelta = new Vector2(width, height);
            // 도트 그림이라 크기를 짝수로 맞춘다
            box.sizeDelta = new Vector2(Mathf.Ceil((width + padding.x * 2f) * 0.5f) * 2f, Mathf.Ceil((top + height + padding.y) * 0.5f) * 2f);
            Stain();
            Place(above);
        }

        void Stain()
        {
            var c = stain.Begin();
            float w = c.Width * 0.5f - 9f, h = c.Height * 0.5f - 9f;
            for (int j = c.Top; j <= c.Bottom; j++)
                for (int i = c.Left; i <= c.Right; i++)
                {
                    float x = Mathf.Max(0f, Mathf.Abs(i + 0.5f) - w), y = Mathf.Max(0f, Mathf.Abs(j + 0.5f) - h);
                    float d = Mathf.Sqrt(x * x + y * y) - 7.4f - 0.9f * Mathf.Sin(i * 0.16f + j * 0.1f) - 0.6f * Mathf.Sin(j * 0.23f - i * 0.07f);
                    if (d < 0f) c.Px(i, j, d > -1.2f ? 1 : 0);
                }
            stain.End();
        }

        /// <summary>창이 새로 열릴 때 떠 있던 쪽지를 치운다.</summary>
        public void Clear() => Hide(_target);

        /// <summary>다른 아이콘이 이미 쪽지를 가져갔으면 건드리지 않는다.</summary>
        public void Hide(RectTransform target)
        {
            if (_target != target) return;
            _target = null;
            if (box != null) box.gameObject.SetActive(false);
        }

        /// <summary>아이콘 아래나 위에 붙이고, 자리가 없으면 반대쪽에 붙인다. 화면 밖으로는 나가지 않는다.</summary>
        void Place(bool above)
        {
            var area = (RectTransform)transform;
            var corners = new Vector3[4];
            _target.GetWorldCorners(corners);
            Vector2 low = area.InverseTransformPoint(corners[0]), high = area.InverseTransformPoint(corners[2]);
            float middle = (low.x + high.x) * 0.5f;
            Vector2 size = box.sizeDelta;
            Rect screen = area.rect;
            float x = Mathf.Clamp(middle, screen.xMin + size.x * 0.5f + 3f, screen.xMax - size.x * 0.5f - 3f);
            float under = low.y - 4f, over = high.y + 4f + size.y;
            bool fitsUnder = under - size.y >= screen.yMin + 3f, fitsOver = over <= screen.yMax - 3f;
            float y = above ? (fitsOver ? over : under) : (fitsUnder ? under : over);
            box.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(y));
        }
    }
}
