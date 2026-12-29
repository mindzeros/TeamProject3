using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>글자 둘레의 어두운 테두리. 종이 없이 조직 위에 바로 적은 글자를 읽히게 한다.</summary>
    public class DotOutline : BaseMeshEffect
    {
        [SerializeField] Color ink = new Color32(0x12, 0x06, 0x0A, 255);
        [Tooltip("테두리 굵기 (도트). 0이면 테두리 없이 bold만 쓴다")] [Range(0, 2)] [SerializeField] int width = 1;

        [Tooltip("가는 글꼴을 오른쪽으로 한 도트 겹쳐 두껍게 한다")] [SerializeField] bool bold;

        static readonly List<UIVertex> From = new List<UIVertex>(), To = new List<UIVertex>();

        public Color Ink { set { if (ink == value) return; ink = value; if (graphic != null) graphic.SetVerticesDirty(); } }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            From.Clear();
            To.Clear();
            vh.GetUIVertexStream(From);
            if (bold)
                for (int i = 0, n = From.Count; i < n; i++)
                {
                    var copy = From[i];
                    copy.position += Vector3.right;
                    From.Add(copy);
                }
            for (int y = -width; y <= width; y++)
                for (int x = -width; x <= width; x++)
                {
                    int far = Mathf.Abs(x) + Mathf.Abs(y);
                    if (far == 0 || far > width + (width > 1 ? 1 : 1)) continue;
                    // 두꺼운 테두리는 바깥 둘레만 겹쳐도 안쪽이 메워진다
                    if (width > 1 && far == 1) continue;
                    foreach (var v in From)
                    {
                        var copy = v;
                        copy.position += new Vector3(x, y, 0f);
                        Color c = ink;
                        c.a *= v.color.a / 255f;
                        copy.color = c;
                        To.Add(copy);
                    }
                }
            To.AddRange(From);
            vh.Clear();
            vh.AddUIVertexTriangleStream(To);
        }
    }
}
