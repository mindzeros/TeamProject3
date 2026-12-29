using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>메인 화면의 제목 "미생물". 막 갈라지려는 내 세포의 작은 쪽에 "미", 큰 쪽에 "생물"이 들어 있다. 시작에 마우스를 올리면 더 벌어지고, 누르면 둘로 나뉜다.</summary>
    [RequireComponent(typeof(DotPicture))]
    public class DividingCell : MonoBehaviour
    {
        [SerializeField] Text left;
        [SerializeField] Text right;
        [Tooltip("왼쪽과 오른쪽 세포의 반지름 (도트)")] [SerializeField] Vector2 radius = new Vector2(50f, 71f);
        [Tooltip("평소, 올렸을 때, 나뉘었을 때 두 세포 사이의 거리")] [SerializeField] Vector3 apart = new Vector3(104f, 115f, 136f);
        [Tooltip("잘록한 목이 이어지는 정도")] [SerializeField] float neck = 40f;

        DotPicture _picture;
        float _at, _shown = -1f;
        bool _split;

        void OnEnable()
        {
            this.DOKill();
            _split = false;
            _at = apart.x;
        }

        void OnDisable() => this.DOKill();

        public void Pull(bool on) { if (!_split) Move(on ? apart.y : apart.x, 0.25f, Ease.OutBack); }

        public void Split()
        {
            _split = true;
            Move(apart.z, 0.22f, Ease.OutCubic);
        }

        void Move(float to, float seconds, Ease ease)
        {
            this.DOKill();
            DOTween.To(() => _at, v => _at = v, to, seconds).SetEase(ease).SetUpdate(true).SetTarget(this);
        }

        void Update()
        {
            if (Mathf.Abs(_at - _shown) < 0.2f) return;
            _shown = _at;
            Paint();
            left.rectTransform.anchoredPosition = new Vector2(Mathf.Round(Left), 0f);
            right.rectTransform.anchoredPosition = new Vector2(Mathf.Round(Right), 0f);
        }

        // 통째로 보아 가운데에 오게 한다
        float Left => (radius.x - radius.y - _at) * 0.5f;
        float Right => Left + _at;

        void Paint()
        {
            if (_picture == null) _picture = GetComponent<DotPicture>();
            var c = _picture.Begin();
            float l = Left, r = Right, k = Mathf.Lerp(neck, 3f, Mathf.InverseLerp(apart.y, apart.z, _at));
            for (int j = c.Top; j <= c.Bottom; j++)
                for (int i = c.Left; i <= c.Right; i++)
                {
                    float x = i + 0.5f, y = j + 0.5f, ax = x - l, bx = x - r, la = Mathf.Sqrt(ax * ax + y * y), lb = Mathf.Sqrt(bx * bx + y * y);
                    float a = la - radius.x, b = lb - radius.y, h = Mathf.Max(0f, k - Mathf.Abs(a - b)) / k, d = Mathf.Min(a, b) - h * h * k * 0.25f;
                    if (d > 1.6f) continue;
                    if (d > 0f) { c.Px(i, j, 0); continue; }
                    float t = a < b ? h * 0.5f : 1f - h * 0.5f, u = Mathf.Lerp(ax / Mathf.Max(la, 0.01f), bx / Mathf.Max(lb, 0.01f), t), v = Mathf.Lerp(y / Mathf.Max(la, 0.01f), y / Mathf.Max(lb, 0.01f), t);
                    float flat = 1f - Mathf.Min(1f, -d / Mathf.Lerp(radius.x, radius.y, t)), up = Mathf.Sqrt(1f - flat * flat), lit = -u * flat * 0.5f - v * flat * 0.62f + up * 0.6f, gate = DotCanvas.Gate(i, j) - 0.5f;
                    if (d > -3.4f) { c.Px(i, j, lit > -0.35f + gate * 0.3f ? 23 : 22); continue; }
                    c.Px(i, j, lit > 0.93f + gate * 0.1f ? 23 : lit > 0.24f + gate * 0.34f ? 22 : lit > -0.16f + gate * 0.3f ? 21 : 20);
                }
            Organs(c, l, radius.x);
            Organs(c, r, radius.y);
            _picture.End();
        }

        /// <summary>빛 받는 점과 소기관.</summary>
        static void Organs(DotCanvas c, float x, float r)
        {
            c.Disc(x - r * 0.42f, -r * 0.62f, r * 0.13f, 7);
            c.Disc(x - r * 0.64f, -r * 0.44f, r * 0.055f, 7);
            c.Disc(x + r * 0.26f, r * 0.68f, r * 0.12f, 20);
            c.Disc(x + r * 0.52f, r * 0.54f, r * 0.06f, 20);
            c.Disc(x - r * 0.35f, r * 0.7f, r * 0.07f, 20);
        }
    }
}
