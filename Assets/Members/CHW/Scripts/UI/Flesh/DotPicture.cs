using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>DotCanvas에 그린 그림을 화면에 올린다. 그림판의 한 칸이 화면의 도트 한 칸이므로 크기는 늘 짝수로 둔다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class DotPicture : MaskableGraphic
    {
        static Color32[] _buffer = new Color32[0];

        DotCanvas _dots;
        Texture2D _texture;

        public override Texture mainTexture => _texture != null ? _texture : s_WhiteTexture;

        /// <summary>빈 그림판을 내준다. 다 그린 뒤에는 End를 불러야 화면에 나온다.</summary>
        public DotCanvas Begin()
        {
            Vector2 size = rectTransform.rect.size;
            int w = Mathf.Max(2, Mathf.RoundToInt(size.x * 0.5f) * 2), h = Mathf.Max(2, Mathf.RoundToInt(size.y * 0.5f) * 2);
            if (_dots == null || _dots.Width != w || _dots.Height != h) _dots = new DotCanvas(w, h);
            else _dots.Clear();
            _dots.Unclip();
            return _dots;
        }

        public void End()
        {
            int w = _dots.Width, h = _dots.Height;
            if (_texture == null || _texture.width != w || _texture.height != h)
            {
                if (_texture != null) Destroy(_texture);
                _texture = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                SetMaterialDirty();
                SetVerticesDirty();
            }
            if (_buffer.Length != w * h) _buffer = new Color32[w * h];
            var from = _dots.Dots;
            var colors = Palette.Dots;
            for (int y = 0; y < h; y++)
            {
                int row = y * w, to = (h - 1 - y) * w;
                for (int x = 0; x < w; x++)
                {
                    int c = from[row + x];
                    _buffer[to + x] = c < colors.Length ? colors[c] : default;
                }
            }
            _texture.SetPixels32(_buffer);
            _texture.Apply(false);
        }

        protected override void OnDestroy()
        {
            if (_texture != null) Destroy(_texture);
            base.OnDestroy();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_texture == null) return;
            Rect r = rectTransform.rect;
            vh.AddVert(new Vector3(r.xMin, r.yMin), color, new Vector2(0f, 0f));
            vh.AddVert(new Vector3(r.xMin, r.yMax), color, new Vector2(0f, 1f));
            vh.AddVert(new Vector3(r.xMax, r.yMax), color, new Vector2(1f, 1f));
            vh.AddVert(new Vector3(r.xMax, r.yMin), color, new Vector2(1f, 0f));
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }
    }
}
