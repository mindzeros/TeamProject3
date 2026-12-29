using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>메뉴에서 터지는 종잇조각. 앞뒤로 뒤집히며 떨어진다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class ConfettiGraphic : MaskableGraphic
    {
        struct Piece { public Vector2 at, velocity; public float spin, phase, size, age, life; public Color color; }

        [SerializeField] float gravity = 420f;
        readonly List<Piece> _pieces = new List<Piece>();

        public void Burst(Vector2 at, Color main, int count, float force)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                dir.y = Mathf.Abs(dir.y) * 0.9f + dir.y * 0.3f;
                _pieces.Add(new Piece
                {
                    at = at + Random.insideUnitCircle * 12f,
                    velocity = dir * (force * Random.Range(0.35f, 1f)),
                    spin = Random.Range(6f, 16f), phase = Random.value * 6f,
                    size = Random.Range(1.5f, 3.6f), life = Random.Range(0.8f, 1.9f),
                    color = Random.value < 0.55f ? main : Color.Lerp(main, UiPalette.Paper, Random.Range(0.4f, 1f)),
                });
            }
        }

        public void Stop() { _pieces.Clear(); SetVerticesDirty(); }

        void Update()
        {
            if (_pieces.Count == 0) return;
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            for (int i = _pieces.Count - 1; i >= 0; i--)
            {
                var p = _pieces[i];
                p.age += dt;
                p.velocity.y -= gravity * dt;
                p.velocity *= Mathf.Exp(-1.4f * dt);
                p.at += p.velocity * dt;
                if (p.age > p.life) _pieces.RemoveAt(i); else _pieces[i] = p;
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var p in _pieces)
            {
                float flip = Mathf.Cos(p.phase + p.age * p.spin);
                Vector2 half = new Vector2(p.size, Mathf.Max(0.5f, p.size * Mathf.Abs(flip)));
                Color c = flip > 0f ? p.color : p.color * new Color(0.7f, 0.7f, 0.7f, 1f);
                int f = vh.currentVertCount;
                vh.AddVert(p.at + new Vector2(-half.x, -half.y), c, Vector2.zero);
                vh.AddVert(p.at + new Vector2(-half.x, half.y), c, Vector2.zero);
                vh.AddVert(p.at + new Vector2(half.x, half.y), c, Vector2.zero);
                vh.AddVert(p.at + new Vector2(half.x, -half.y), c, Vector2.zero);
                vh.AddTriangle(f, f + 1, f + 2);
                vh.AddTriangle(f + 2, f + 3, f);
            }
        }
    }
}
