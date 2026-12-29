using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>메뉴에서 막이 터질 때 튀는 방울. 도트 칸에 맞춰 그린다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class Droplets : MaskableGraphic
    {
        struct Drop { public Vector2 at, velocity; public float size, age, life; public Color32 color; }

        [SerializeField] float gravity = 420f;
        readonly List<Drop> _drops = new List<Drop>();

        /// <param name="at">화면 가운데를 0으로 본 자리</param>
        public void Burst(Vector2 at, int count, float force, params int[] colors)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                _drops.Add(new Drop
                {
                    at = at + dir * Random.Range(4f, 30f), velocity = dir * (force * Random.Range(0.3f, 1f)) + new Vector2(0f, force * 0.2f),
                    size = Random.Range(1.6f, 6f), life = Random.Range(0.5f, 1.3f), color = Palette.Dots[colors[Random.Range(0, colors.Length)]],
                });
            }
        }

        public void Stop() { _drops.Clear(); SetVerticesDirty(); }

        void Update()
        {
            if (_drops.Count == 0) return;
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            for (int i = _drops.Count - 1; i >= 0; i--)
            {
                var d = _drops[i];
                d.age += dt;
                d.velocity.y -= gravity * dt;
                d.velocity *= Mathf.Exp(-1.6f * dt);
                d.at += d.velocity * dt;
                if (d.age > d.life) _drops.RemoveAt(i); else _drops[i] = d;
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var d in _drops)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(d.size * (1f - 0.7f * d.age / d.life)));
                float x = Mathf.Round(d.at.x), y = Mathf.Round(d.at.y);
                // 큰 방울은 귀퉁이를 깎아 둥글게 보인다
                if (n < 3) { Quad(vh, x, y, n, n, d.color); continue; }
                Quad(vh, x, y + 1f, n, n - 2f, d.color);
                Quad(vh, x + 1f, y, n - 2f, n, d.color);
                Quad(vh, x + 1f, y + n - 2f, 1f, 1f, Palette.Dots[7]);
            }
        }

        static void Quad(VertexHelper vh, float x, float y, float w, float h, Color32 c)
        {
            int f = vh.currentVertCount;
            vh.AddVert(new Vector3(x, y), c, Vector2.zero);
            vh.AddVert(new Vector3(x, y + h), c, Vector2.zero);
            vh.AddVert(new Vector3(x + w, y + h), c, Vector2.zero);
            vh.AddVert(new Vector3(x + w, y), c, Vector2.zero);
            vh.AddTriangle(f, f + 1, f + 2);
            vh.AddTriangle(f + 2, f + 3, f);
        }
    }
}
