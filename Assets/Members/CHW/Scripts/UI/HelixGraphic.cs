using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>뽑기 가운데에서 도는 입체 DNA. 뒤로 돌아간 구슬은 작고 어둡게 그려서 깊이를 만든다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class HelixGraphic : MaskableGraphic
    {
        [SerializeField] int rungs = 15;
        [SerializeField] float twist = 0.52f;
        [SerializeField] float ball = 6f;

        /// <summary>도는 빠르기 (초당 라디안).</summary>
        public float Speed { get; set; } = 1.2f;
        /// <summary>두 가닥이 벌어진 정도. 0이면 붙어 있고 1이면 완전히 갈라진다.</summary>
        public float Split { get; set; }
        /// <summary>떨림.</summary>
        public float Jitter { get; set; }

        float _angle;

        void Update()
        {
            _angle += Speed * Time.unscaledDeltaTime;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float half = r.width * 0.5f * (1f + Split * 1.6f);
            // 뒤쪽 가닥, 다리, 앞쪽 가닥 순서로 겹친다
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < rungs; i++)
                {
                    float y = Mathf.Lerp(r.yMin, r.yMax, (i + 0.5f) / rungs);
                    float a = _angle + i * twist;
                    float x = Mathf.Cos(a) * half, z = Mathf.Sin(a);
                    var shake = Jitter > 0f ? Random.insideUnitCircle * Jitter : Vector2.zero;
                    Vector2 left = new Vector2(-x, y) + shake, right = new Vector2(x, y) + shake;
                    if (pass == 1)
                    {
                        if (Split < 0.98f) Bar(vh, Vector2.Lerp(left, right, Split * 0.5f), Vector2.Lerp(right, left, Split * 0.5f), 2f, color * new Color(0.62f, 0.62f, 0.62f, 1f - Split));
                        continue;
                    }
                    bool front = pass == 2;
                    if (z > 0f == front) Dot(vh, right, z, color);
                    if (-z > 0f == front) Dot(vh, left, -z, Color.Lerp(color, UiPalette.Paper, 0.55f));
                }
        }

        void Dot(VertexHelper vh, Vector2 at, float depth, Color c)
        {
            float size = ball * (0.72f + 0.38f * depth), light = 0.55f + 0.45f * (depth * 0.5f + 0.5f);
            c = new Color(c.r * light, c.g * light, c.b * light, c.a);
            int first = vh.currentVertCount;
            vh.AddVert(at, c, Vector2.zero);
            const int n = 8;
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) / n * Mathf.PI * 2f;
                vh.AddVert(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * size, c, Vector2.zero);
            }
            for (int i = 0; i < n; i++) vh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % n);
            // 빛 받는 점
            Quad(vh, at + new Vector2(-size * 0.35f, size * 0.35f), Vector2.one * Mathf.Max(1f, size * 0.22f), Color.Lerp(c, Color.white, 0.75f));
        }

        static void Bar(VertexHelper vh, Vector2 a, Vector2 b, float thick, Color c)
        {
            Quad(vh, (a + b) * 0.5f, new Vector2(Mathf.Abs(b.x - a.x) * 0.5f, thick * 0.5f), c);
        }

        static void Quad(VertexHelper vh, Vector2 at, Vector2 half, Color c)
        {
            int f = vh.currentVertCount;
            vh.AddVert(at + new Vector2(-half.x, -half.y), c, Vector2.zero);
            vh.AddVert(at + new Vector2(-half.x, half.y), c, Vector2.zero);
            vh.AddVert(at + new Vector2(half.x, half.y), c, Vector2.zero);
            vh.AddVert(at + new Vector2(half.x, -half.y), c, Vector2.zero);
            vh.AddTriangle(f, f + 1, f + 2);
            vh.AddTriangle(f + 2, f + 3, f);
        }
    }
}
