using UnityEngine;

namespace CellGame
{
    /// <summary>글자 뒤를 조용하게 누르는 그늘. 가장자리는 점무늬로 흩어져 조직과 이어진다.</summary>
    [RequireComponent(typeof(DotPicture))]
    public class Hush : MonoBehaviour
    {
        [Tooltip("가장자리에서 흩어지는 폭 (도트)")] [SerializeField] float fade = 14f;
        [Tooltip("모서리의 둥근 정도 (도트)")] [SerializeField] float round = 12f;

        int _color, _drawn = -1;
        Vector2 _size;

        /// <summary>그늘의 색. Palette.Dots의 번호다.</summary>
        public int Color { set => _color = value; }

        void OnEnable() => _drawn = -1;

        void LateUpdate()
        {
            Vector2 size = ((RectTransform)transform).rect.size;
            if (_drawn == _color && size == _size) return;
            _drawn = _color;
            _size = size;
            var picture = GetComponent<DotPicture>();
            var c = picture.Begin();
            float w = c.Width * 0.5f - fade - round, h = c.Height * 0.5f - fade - round;
            for (int y = c.Top; y <= c.Bottom; y++)
                for (int x = c.Left; x <= c.Right; x++)
                {
                    float a = Mathf.Max(0f, Mathf.Abs(x + 0.5f) - w), b = Mathf.Max(0f, Mathf.Abs(y + 0.5f) - h), d = Mathf.Sqrt(a * a + b * b) - round;
                    if (d < 0f || DotCanvas.Gate(x, y) > d / fade) c.Px(x, y, _color);
                }
            picture.End();
        }
    }
}
