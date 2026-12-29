using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CellGame.EditorTools
{
    /// <summary>
    /// 원본 그림 한 장을 세포 모양(CellLook)으로 가공한다.
    /// 1) 줄이면서 잡티 제거  2) 몸과 돌기 나누기  3) 몸 색에서 벗어난 부분만 세포핵 무늬로 떼어 내기  4) 색 수 줄이기
    /// </summary>
    public static class CellLookBaker
    {
        const int Size = 32;
        const string Folder = "Assets/Members/CHW/Art/Looks";

        [MenuItem("세포게임/선택한 그림으로 세포 모양 만들기")]
        static void BakeSelection()
        {
            foreach (var o in Selection.objects)
                if (o is Texture2D t) Selection.activeObject = Bake(AssetDatabase.GetAssetPath(t), "Look_" + t.name);
        }

        public static CellLook Bake(string texturePath, string name)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            source.LoadImage(File.ReadAllBytes(texturePath));
            int w = source.width, h = source.height;
            var px = source.GetPixels();
            Object.DestroyImmediate(source);

            FindShape(px, w, h, out Vector2 center, out float body, out float full, out int bumps);
            var small = Shrink(px, w, h, center, body);
            Median(small);

            // 반지름마다 평균 색 = 몸 색. 거기서 많이 벗어난 도트만 무늬로 남긴다
            var ring = new Color[12];
            var ringCount = new int[12];
            ForDisc((i, r) => { int k = Mathf.Min(11, (int)(r * 12f)); ring[k] += small[i]; ringCount[k]++; });
            for (int k = 0; k < 12; k++) ring[k] /= Mathf.Max(1, ringCount[k]);
            var core = new Color32[Size * Size];
            ForDisc((i, r) =>
            {
                Color b = ring[Mathf.Min(11, (int)(r * 12f))], c = small[i];
                float diff = Mathf.Abs(c.r - b.r) + Mathf.Abs(c.g - b.g) + Mathf.Abs(c.b - b.b);
                if (diff > 0.2f && r < 0.94f) core[i] = Posterize(Push(c, b));
            });
            Clean(core);

            Directory.CreateDirectory(Folder);
            string corePath = Folder + "/" + name + "_core.png";
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.SetPixels32(core);
            File.WriteAllBytes(corePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(corePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(corePath);
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            string path = Folder + "/" + name + ".asset";
            var look = AssetDatabase.LoadAssetAtPath<CellLook>(path);
            if (look == null) { look = ScriptableObject.CreateInstance<CellLook>(); AssetDatabase.CreateAsset(look, path); }
            look.core = AssetDatabase.LoadAssetAtPath<Texture2D>(corePath);
            look.inner = Vivid((ring[1] + ring[2] + ring[3]) / 3f);
            look.outer = Vivid((ring[8] + ring[9] + ring[10]) / 3f);
            look.spike = Vivid(Average(px, w, h, center, body * 1.04f, full));
            bool spiky = full > body * 1.08f;
            look.spikeCount = spiky ? Mathf.Clamp(Mathf.RoundToInt(bumps * 1.9f), 12, 34) : 0;
            look.spikeLength = spiky ? Mathf.Clamp(1f - body / full, 0.08f, 0.45f) : 0f;
            look.spikeWidth = spiky ? 0.085f : 0.05f;
            EditorUtility.SetDirty(look);
            return look;
        }

        static void FindShape(Color[] px, int w, int h, out Vector2 center, out float body, out float full, out int bumps)
        {
            int x0 = w, x1 = 0, y0 = h, y1 = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (px[y * w + x].a > 0.3f) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
            center = new Vector2(x0 + x1, y0 + y1) * 0.5f;
            full = Mathf.Max(x1 - x0, y1 - y0) * 0.5f;

            // 한 바퀴가 거의 다 차 있는 가장 큰 반지름까지가 몸
            body = full;
            for (float r = full; r > full * 0.3f; r -= 1f)
                if (Coverage(px, w, h, center, r, out _) > 0.93f) { body = r; break; }
            Coverage(px, w, h, center, (body + full) * 0.5f, out bumps);
        }

        static float Coverage(Color[] px, int w, int h, Vector2 center, float r, out int runs)
        {
            int filled = 0;
            runs = 0;
            bool last = false;
            for (int a = 0; a < 360; a++)
            {
                bool on = Sample(px, w, h, center + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * r).a > 0.5f;
                if (on) filled++;
                if (on && !last) runs++;
                last = on;
            }
            return filled / 360f;
        }

        static Color Sample(Color[] px, int w, int h, Vector2 p)
        {
            int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y);
            return x < 0 || y < 0 || x >= w || y >= h ? Color.clear : px[y * w + x];
        }

        static Color[] Shrink(Color[] px, int w, int h, Vector2 center, float body)
        {
            var result = new Color[Size * Size];
            const int n = 6;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    Color sum = Color.clear;
                    float weight = 0f;
                    for (int j = 0; j < n; j++)
                        for (int i = 0; i < n; i++)
                        {
                            var p = new Vector2((x + (i + 0.5f) / n) / Size * 2f - 1f, (y + (j + 0.5f) / n) / Size * 2f - 1f);
                            var c = Sample(px, w, h, center + p * body);
                            sum += c * c.a;
                            weight += c.a;
                        }
                    result[y * Size + x] = weight > 0f ? sum / weight : Color.black;
                }
            return result;
        }

        static void Median(Color[] c)
        {
            var copy = (Color[])c.Clone();
            var around = new List<Color>(9);
            for (int y = 1; y < Size - 1; y++)
                for (int x = 1; x < Size - 1; x++)
                {
                    around.Clear();
                    for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) around.Add(copy[(y + j) * Size + x + i]);
                    around.Sort((a, b) => a.grayscale.CompareTo(b.grayscale));
                    c[y * Size + x] = around[4];
                }
        }

        /// <summary>같은 색끼리 뭉치게 하고, 몇 칸 안 되는 점은 지운다. 화면에서 자글거리는 잡티가 여기서 없어진다.</summary>
        static void Clean(Color32[] core)
        {
            // 1. 많이 쓰인 색 셋만 남긴다
            var tones = new List<Color32>();
            for (int n = 0; n < 3; n++)
            {
                var count = new Dictionary<int, int>();
                int best = 0, bestKey = -1;
                foreach (var c in core)
                {
                    if (c.a == 0 || tones.Exists(t => Distance(t, c) < 90)) continue;
                    int key = c.r << 16 | c.g << 8 | c.b;
                    count.TryGetValue(key, out int k);
                    count[key] = k + 1;
                    if (k + 1 > best) { best = k + 1; bestKey = key; }
                }
                if (bestKey >= 0) tones.Add(new Color32((byte)(bestKey >> 16), (byte)(bestKey >> 8), (byte)bestKey, 255));
            }
            for (int i = 0; i < core.Length; i++)
            {
                if (core[i].a == 0) continue;
                var near = tones[0];
                foreach (var t in tones) if (Distance(t, core[i]) < Distance(near, core[i])) near = t;
                core[i] = near;
            }

            // 2. 주변 아홉 칸에서 가장 많은 색을 따라간다
            for (int pass = 0; pass < 3; pass++)
            {
                var copy = (Color32[])core.Clone();
                for (int y = 1; y < Size - 1; y++)
                    for (int x = 1; x < Size - 1; x++)
                    {
                        int best = 0;
                        for (int j = -1; j <= 1; j++)
                            for (int i = -1; i <= 1; i++)
                            {
                                var c = copy[(y + j) * Size + x + i];
                                int same = 0;
                                for (int v = -1; v <= 1; v++) for (int u = -1; u <= 1; u++) if (Distance(copy[(y + v) * Size + x + u], c) == 0) same++;
                                if (same > best) { best = same; core[y * Size + x] = c; }
                            }
                    }
            }

            // 3. 작은 섬 지우기
            var seen = new bool[core.Length];
            var island = new List<int>();
            for (int s = 0; s < core.Length; s++)
            {
                if (seen[s] || core[s].a == 0) continue;
                island.Clear();
                island.Add(s);
                seen[s] = true;
                for (int k = 0; k < island.Count; k++)
                {
                    int x = island[k] % Size, y = island[k] / Size;
                    Visit(x + 1, y); Visit(x - 1, y); Visit(x, y + 1); Visit(x, y - 1);
                }
                if (island.Count < 9) foreach (int i in island) core[i] = new Color32(0, 0, 0, 0);
            }

            void Visit(int x, int y)
            {
                if (x < 0 || y < 0 || x >= Size || y >= Size) return;
                int i = y * Size + x;
                if (seen[i] || core[i].a == 0) return;
                seen[i] = true;
                island.Add(i);
            }
        }

        static int Distance(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) + Mathf.Abs(a.a - b.a);

        static void ForDisc(System.Action<int, float> action)
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float r = new Vector2((x + 0.5f) / Size * 2f - 1f, (y + 0.5f) / Size * 2f - 1f).magnitude;
                    if (r < 1f) action(y * Size + x, r);
                }
        }

        static Color Average(Color[] px, int w, int h, Vector2 center, float from, float to)
        {
            Color sum = Color.clear;
            float weight = 0f;
            for (int a = 0; a < 360; a += 3)
                for (float r = from; r <= to; r += 2f)
                {
                    var c = Sample(px, w, h, center + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * r);
                    float k = c.a * (0.2f + c.maxColorComponent);
                    sum += c * k;
                    weight += k;
                }
            return weight > 0f ? sum / weight : Color.gray;
        }

        /// <summary>평균을 내면 탁해지므로 채도와 밝기를 조금 되돌린다.</summary>
        static Color Vivid(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            var r = Color.HSVToRGB(h, Mathf.Clamp01(s * 1.2f), Mathf.Clamp01(v * 1.15f + 0.05f));
            r.a = 1f;
            return r;
        }

        static Color Push(Color c, Color from) => new Color(Mathf.Clamp01(from.r + (c.r - from.r) * 1.35f), Mathf.Clamp01(from.g + (c.g - from.g) * 1.35f), Mathf.Clamp01(from.b + (c.b - from.b) * 1.35f), 1f);
        static Color32 Posterize(Color c) => new Color32(Step(c.r), Step(c.g), Step(c.b), 255);
        static byte Step(float v) => (byte)Mathf.RoundToInt(Mathf.Round(Mathf.Clamp01(v) * 6f) / 6f * 255f);
    }
}
