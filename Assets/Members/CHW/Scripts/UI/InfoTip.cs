using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>아이콘에 마우스를 올리면 바로 아래(또는 위)에 붙는 검은 쪽지. 화면에 하나만 있고 모두가 같이 쓴다.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class InfoTip : MonoBehaviour
    {
        public static InfoTip Instance { get; private set; }

        [SerializeField] RectTransform box;
        [SerializeField] Text titleText;
        [SerializeField] Text bodyText;
        [SerializeField] float maxWidth = 170f;
        [SerializeField] Vector2 padding = new Vector2(9f, 6f);

        /// <summary>검은 쪽지 위에서 수치에 쓰는 색.</summary>
        public static Color Figure => UiPalette.Gold;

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
            box.sizeDelta = new Vector2(width + padding.x * 2f, top + height + padding.y);
            Place(above);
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
            Vector2 size = box.sizeDelta;
            Rect screen = area.rect;
            float x = Mathf.Clamp((low.x + high.x) * 0.5f, screen.xMin + size.x * 0.5f + 3f, screen.xMax - size.x * 0.5f - 3f);
            float under = low.y - 4f, over = high.y + 4f + size.y;
            bool fitsUnder = under - size.y >= screen.yMin + 3f, fitsOver = over <= screen.yMax - 3f;
            float y = above ? (fitsOver ? over : under) : (fitsUnder ? under : over);
            box.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(y));
        }
    }
}
