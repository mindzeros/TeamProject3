using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 도트 한 칸 한 칸을 직접 찍는 그림판. 색은 화면에 나올 수 있는 색의 번호(Palette.Dots)로만 저장한다.
    /// 가로는 오른쪽, 세로는 아래쪽으로 커지고, 원점은 그림의 가운데다.
    /// </summary>
    public sealed class DotCanvas
    {
        public const int None = 255;
        static readonly float[] Bayer = Gates();

        public readonly int Width, Height;
        public readonly byte[] Dots;
        readonly int _ox, _oy;

        bool _clipped;
        float _clipX, _clipY, _clipR;

        public DotCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            _ox = width / 2;
            _oy = height / 2;
            Dots = new byte[width * height];
            Clear();
        }

        static float[] Gates()
        {
            int[] m = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            var g = new float[16];
            for (int i = 0; i < 16; i++) g[i] = (m[i] + 0.5f) / 16f;
            return g;
        }

        public void Clear() { for (int i = 0; i < Dots.Length; i++) Dots[i] = None; }

        public int Left => -_ox;
        public int Top => -_oy;
        public int Right => Width - _ox - 1;
        public int Bottom => Height - _oy - 1;

        /// <summary>명암을 점무늬로 흩뜨릴 때의 문턱값. 그림에 붙어 있어서 그림이 움직여도 어른거리지 않는다.</summary>
        public static float Gate(int x, int y) => Bayer[(x & 3) + (y & 3) * 4];

        /// <summary>이 동그라미 안에만 그린다.</summary>
        public void Clip(float x, float y, float r) { _clipped = true; _clipX = x; _clipY = y; _clipR = r; }
        public void Unclip() => _clipped = false;

        public void Px(int x, int y, int c)
        {
            int i = x + _ox, j = y + _oy;
            if (c < 0 || (uint)i >= (uint)Width || (uint)j >= (uint)Height) return;
            if (_clipped)
            {
                float a = x + 0.5f - _clipX, b = y + 0.5f - _clipY;
                if (a * a + b * b > _clipR * _clipR) return;
            }
            Dots[j * Width + i] = (byte)c;
        }

        public void Px(float x, float y, int c) => Px(Mathf.FloorToInt(x), Mathf.FloorToInt(y), c);

        public void Rect(int x, int y, int w, int h, int c)
        {
            for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Px(i, j, c);
        }

        /// <param name="thin">0보다 크면 그만큼 점무늬로 비친다</param>
        public void Disc(float x, float y, float r, int c, float thin = 0f)
        {
            for (int j = Mathf.FloorToInt(y - r); j <= y + r; j++)
                for (int i = Mathf.FloorToInt(x - r); i <= x + r; i++)
                {
                    float a = i + 0.5f - x, b = j + 0.5f - y;
                    if (a * a + b * b <= r * r && (thin <= 0f || Gate(i, j) > thin)) Px(i, j, c);
                }
        }

        /// <param name="dash">0보다 크면 그 수만큼 끊어진 고리가 된다</param>
        public void Ring(float x, float y, float r, float w, int c, int dash = 0, float turn = 0f)
        {
            for (int j = Mathf.FloorToInt(y - r); j <= y + r; j++)
                for (int i = Mathf.FloorToInt(x - r); i <= x + r; i++)
                {
                    float a = i + 0.5f - x, b = j + 0.5f - y, d = Mathf.Sqrt(a * a + b * b);
                    if (d > r || d <= r - w) continue;
                    if (dash > 0 && Mathf.Repeat((Mathf.Atan2(b, a) / (Mathf.PI * 2f) + turn) * dash, 1f) >= 0.55f) continue;
                    Px(i, j, c);
                }
        }

        /// <summary>고리의 한 토막. 방향 dir을 가운데로 양쪽 half만큼 그린다.</summary>
        public void Arc(float x, float y, float r, float w, int c, float dir, float half)
        {
            for (int j = Mathf.FloorToInt(y - r); j <= y + r; j++)
                for (int i = Mathf.FloorToInt(x - r); i <= x + r; i++)
                {
                    float a = i + 0.5f - x, b = j + 0.5f - y, d = Mathf.Sqrt(a * a + b * b);
                    if (d > r || d <= r - w) continue;
                    float q = Mathf.Repeat(Mathf.Atan2(b, a) - dir + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
                    if (Mathf.Abs(q) <= half) Px(i, j, c);
                }
        }

        public void Line(float x0, float y0, float x1, float y1, int c, float w = 1f)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))));
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(x0, x1, (float)i / n), y = Mathf.Lerp(y0, y1, (float)i / n);
                if (w <= 1f) Px(Mathf.RoundToInt(x), Mathf.RoundToInt(y), c);
                else Disc(x + 0.5f, y + 0.5f, w / 2f + 0.2f, c);
            }
        }

        public void Tri(float ax, float ay, float bx, float by, float cx, float cy, int c)
        {
            float sign = Side(ax, ay, bx, by, cx, cy) < 0f ? -1f : 1f;
            int x0 = Mathf.FloorToInt(Mathf.Min(ax, Mathf.Min(bx, cx))), y0 = Mathf.FloorToInt(Mathf.Min(ay, Mathf.Min(by, cy)));
            float x1 = Mathf.Max(ax, Mathf.Max(bx, cx)), y1 = Mathf.Max(ay, Mathf.Max(by, cy));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float X = x + 0.5f, Y = y + 0.5f;
                    if (Side(ax, ay, bx, by, X, Y) * sign >= 0f && Side(bx, by, cx, cy, X, Y) * sign >= 0f && Side(cx, cy, ax, ay, X, Y) * sign >= 0f) Px(x, y, c);
                }
        }

        static float Side(float px, float py, float qx, float qy, float rx, float ry) => (qx - px) * (ry - py) - (qy - py) * (rx - px);

        /// <summary>그림 파일의 모양만 빌려 찍는다. 색은 왼쪽 위에서 오는 빛에 맞춰 새로 입힌다.</summary>
        /// <param name="step">그림의 몇 칸을 도트 하나로 볼지</param>
        /// <param name="shadow">0 이상이면 그 색 하나로, 점무늬로 성기게 찍는다</param>
        public void Stamp(Texture2D picture, int step, int x, int y, int[] tones, int shadow = -1, float thick = 0.6f)
        {
            var pixels = picture.GetPixels32();
            int w = picture.width / step, h = picture.height / step;
            bool Out(int i, int j) => i < 0 || j < 0 || i >= w || j >= h || pixels[(picture.height - 1 - j * step - step / 2) * picture.width + i * step + step / 2].a < 110;
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    if (Out(i, j)) continue;
                    int u = x - w / 2 + i, v = y - h / 2 + j;
                    float gate = Gate(u, v);
                    if (shadow >= 0) { if (gate < thick) Px(u, v, shadow); continue; }
                    bool line = Out(i - 1, j) || Out(i, j - 1) || Out(i + 1, j) || Out(i, j + 1);
                    bool dark = Out(i + 5, j + 4) || Out(i + 3, j + 6), light = Out(i - 4, j - 4);
                    Px(u, v, line ? 0 : dark ? tones[gate > 0.5f ? 0 : 1] : light ? tones[gate > 0.45f ? 4 : 3] : tones[gate > 0.82f ? 3 : 2]);
                }
        }

        static byte[] _light;
        static readonly byte[] Night = { 0, 24, 25, 26 };

        /// <summary>이 번호의 색이 얼마나 밝은지. 0(검다)부터 3(밝다)까지다.</summary>
        public static int LightOf(int color)
        {
            if (_light == null)
            {
                _light = new byte[Palette.Dots.Length];
                for (int i = 0; i < _light.Length; i++)
                {
                    Color c = Palette.Dots[i];
                    float light = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                    _light[i] = (byte)(light < 0.06f ? 0 : light < 0.16f ? 1 : light < 0.45f ? 2 : 3);
                }
            }
            return color < _light.Length ? _light[color] : 0;
        }

        /// <summary>동그라미 안의 그림을 어두운 청록 세 단계로 바꾼다. 무엇이 그려졌는지는 보이지만 아직 내 것이 아닌 것에 쓴다.</summary>
        public void Dusk(float x, float y, float r)
        {
            for (int j = Mathf.FloorToInt(y - r); j <= y + r; j++)
                for (int i = Mathf.FloorToInt(x - r); i <= x + r; i++)
                {
                    float a = i + 0.5f - x, b = j + 0.5f - y;
                    int u = i + _ox, v = j + _oy;
                    if (a * a + b * b > r * r || (uint)u >= (uint)Width || (uint)v >= (uint)Height) continue;
                    int at = v * Width + u;
                    if (Dots[at] != None) Dots[at] = Night[LightOf(Dots[at])];
                }
        }

        /// <summary>먹이 알갱이.</summary>
        public void Pellet(float x, float y, float r, int c, int light)
        {
            Disc(x, y, r, c);
            if (r > 1.4f) Px(x - r * 0.3f, y - r * 0.35f, light);
        }

        /// <summary>늘 같은 값이 나오는 0~1 난수.</summary>
        public static float Hash(float a, float b = 0f)
        {
            float v = Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        public static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    }
}
