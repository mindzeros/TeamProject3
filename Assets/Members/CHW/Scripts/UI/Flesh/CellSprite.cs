using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 세포를 도트 그림판에 그린다. CellBall 셰이더와 같은 계산이라 전투의 세포와 생김새가 똑같다.
    /// 막 안에 갇힌 작은 장면처럼, 다른 그림과 순서대로 겹쳐야 할 때 쓴다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CellSprite
    {
        public struct Pose
        {
            /// <summary>굴러간 정도(초)와 세포마다 다른 시작점.</summary>
            public float time, phase;
            /// <summary>늘어나는 방향과 정도. 아래쪽이 +y다.</summary>
            public Vector2 bulge;
            /// <summary>0이면 원래 테두리, 아니면 이 번호의 색.</summary>
            public int rim;
            public float infect, flash;
        }

        class Baked { public Vector3 inner, outer, spike; public Vector4[] core; public int width, height; }

        const float Fill = 0.78f;
        static readonly Dictionary<CellLook, Baked> Looks = new Dictionary<CellLook, Baked>();
        static readonly float[] Bands = { 0.38f, 0.66f, 1f, 1.3f };
        static readonly Vector3 Light = new Vector3(-0.48f, 0.62f, 0.62f).normalized, Glint = new Vector3(-0.42f, 0.55f, 1.35f).normalized;
        static byte[] _nearest, _steps;
        static readonly float[] Spikes = new float[40 * 5];

        static Vector3 Linear(Color c) { c = c.linear; return new Vector3(c.r, c.g, c.b); }

        static Baked Of(CellLook look)
        {
            if (Looks.TryGetValue(look, out var b)) return b;
            b = new Baked { inner = Linear(look.inner), outer = Linear(look.outer), spike = Linear(look.spike) };
            if (look.core != null && look.core.isReadable)
            {
                var pixels = look.core.GetPixels32();
                b.width = look.core.width;
                b.height = look.core.height;
                b.core = new Vector4[pixels.Length];
                for (int i = 0; i < pixels.Length; i++) { var l = Linear(pixels[i]); b.core[i] = new Vector4(l.x, l.y, l.z, pixels[i].a / 255f); }
            }
            Looks[look] = b;
            return b;
        }

        // ───────────────────────── 가장 가까운 색 ─────────────────────────

        static void BuildTables()
        {
            _steps = new byte[4097];
            for (int i = 0; i <= 4096; i++) _steps[i] = (byte)Mathf.RoundToInt(Mathf.LinearToGammaSpace(i / 4096f) * 31f);
            var colors = Palette.Dots;
            var labs = new Vector3[colors.Length];
            for (int i = 0; i < labs.Length; i++) labs[i] = Lab(colors[i]);
            _nearest = new byte[32 * 32 * 32];
            for (int r = 0; r < 32; r++)
                for (int g = 0; g < 32; g++)
                    for (int b = 0; b < 32; b++)
                    {
                        Vector3 at = Lab(new Color(r / 31f, g / 31f, b / 31f));
                        int best = 0;
                        float far = float.MaxValue;
                        for (int i = 0; i < labs.Length; i++) { float d = (labs[i] - at).sqrMagnitude; if (d < far) { far = d; best = i; } }
                        _nearest[r << 10 | g << 5 | b] = (byte)best;
                    }
        }

        static Vector3 Lab(Color c) => PixelScreen.ToLab(c);

        /// <summary>빛의 세기(선형)를 화면에 나올 색 번호로 바꾼다. PixelScreen 셰이더와 같은 규칙이다.</summary>
        static int Nearest(float r, float g, float b)
        {
            float m = Mathf.Max(r, Mathf.Max(g, b));
            if (m > 1f)
            {
                float k = Mathf.Min(1f, (m - 1f) * 0.3f);
                r = Mathf.Lerp(r / m, 1f, k);
                g = Mathf.Lerp(g / m, 1f, k);
                b = Mathf.Lerp(b / m, 1f, k);
            }
            return _nearest[_steps[(int)(r * 4096f)] << 10 | _steps[(int)(g * 4096f)] << 5 | _steps[(int)(b * 4096f)]];
        }

        // ───────────────────────── 그리기 ─────────────────────────

        static int BandOf(float x, float y, float z, float gate)
        {
            float d = Mathf.Clamp01((x * Light.x + y * Light.y + z * Light.z) * 0.62f + 0.38f);
            return Mathf.Clamp(Mathf.FloorToInt(d * 4f + (gate - 0.5f) * 0.9f), 0, 3);
        }

        public static void Draw(DotCanvas canvas, CellLook look, float cx, float cy, float radius, Pose pose = default)
        {
            if (look == null || radius < 0.8f) return;
            if (_nearest == null) BuildTables();
            var L = Of(look);
            float half = radius / Fill, dot = 1f / half, turn = pose.time * 0.7f + pose.phase;
            float ca = Mathf.Cos(turn), sa = Mathf.Sin(turn);
            const float cb = 0.921f, sb = 0.389f;
            float r0 = ca, r1 = 0f, r2 = sa, r3 = sb * sa, r4 = cb, r5 = -sb * ca, r6 = -sa * cb, r7 = sb, r8 = cb * ca;
            int n = Mathf.Min(40, look.spikeCount);
            float rb = n > 0 ? Fill * (1f - look.spikeLength) : Fill;
            for (int s = 0; s < n; s++)
            {
                float y = 1f - 2f * (s + 0.5f) / n, q = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = s * 2.399963f, X = Mathf.Cos(a) * q, Z = Mathf.Sin(a) * q;
                float dx = r0 * X + r1 * y + r2 * Z, dy = r3 * X + r4 * y + r5 * Z, dz = r6 * X + r7 * y + r8 * Z, f = 0.86f + 0.14f * Mathf.Sin(s * 5.1f + 1f);
                int k = s * 5;
                Spikes[k] = dx * rb * 0.8f;
                Spikes[k + 1] = dy * rb * 0.8f;
                Spikes[k + 2] = dx * (Fill * f - rb * 0.8f);
                Spikes[k + 3] = dy * (Fill * f - rb * 0.8f);
                Spikes[k + 4] = dz;
            }

            float bx = pose.bulge.x, by = -pose.bulge.y, bulge = Mathf.Sqrt(bx * bx + by * by);
            float rim = Mathf.Max(0.07f, dot * 1.5f / rb), ri = rb * 0.88f;
            Vector3 rimColor = pose.rim > 0 ? Linear(Palette.Dots[pose.rim]) : Vector3.zero;
            int gx = Mathf.RoundToInt(cx), gy = Mathf.RoundToInt(cy);
            float reach = half * (1f + bulge * 0.8f + 0.03f) + 1f;
            int left = Mathf.Max(canvas.Left, Mathf.FloorToInt(cx - reach)), right = Mathf.Min(canvas.Right, Mathf.CeilToInt(cx + reach));
            int top = Mathf.Max(canvas.Top, Mathf.FloorToInt(cy - reach)), bottom = Mathf.Min(canvas.Bottom, Mathf.CeilToInt(cy + reach));
            for (int py = top; py <= bottom; py++)
                for (int px = left; px <= right; px++)
                {
                    float X = (px + 0.5f - cx) / half, Y = -(py + 0.5f - cy) / half, rr = Mathf.Sqrt(X * X + Y * Y);
                    if (rr > 1.7f) continue;
                    float edge = DotCanvas.Smooth((rr - 0.1f) / (Fill - 0.1f)), stretch = 1f, angle = Mathf.Atan2(Y, X);
                    stretch += 0.03f * (Mathf.Sin(angle * 3f + pose.time * 1.9f + pose.phase) * 0.5f + Mathf.Sin(angle * 5f - pose.time * 2.6f + pose.phase * 1.7f) * 0.32f + Mathf.Sin(angle * 2f + pose.time * 1.1f - pose.phase) * 0.4f) * edge;
                    if (bulge > 0.001f)
                    {
                        float along = (X * bx + Y * by) / Mathf.Max(rr, 0.001f) / bulge, front = Mathf.Max(0f, along);
                        stretch += bulge * front * front * front * 0.75f * edge - bulge * 0.28f * (1f - Mathf.Abs(along)) * edge;
                    }
                    float qx = X / stretch, qy = Y / stretch, len = Mathf.Sqrt(qx * qx + qy * qy);
                    if (len > Fill + 0.12f) continue;
                    float gate = DotCanvas.Gate(px - gx, py - gy), depth = -9f;
                    Vector3 col = Vector3.zero;
                    bool hit = false;

                    for (int s = 0; s < n; s++)
                    {
                        int k = s * 5;
                        float dx = qx - Spikes[k], dy = qy - Spikes[k + 1], sx = Spikes[k + 2], sy = Spikes[k + 3];
                        float h = Mathf.Clamp01((dx * sx + dy * sy) / Mathf.Max(sx * sx + sy * sy, 0.00001f)), ox = dx - sx * h, oy = dy - sy * h;
                        float w = Mathf.Max(look.spikeWidth * Mathf.Lerp(1f, look.spikeTip, h) * Fill, dot * 0.62f), d2 = ox * ox + oy * oy;
                        if (d2 > w * w) continue;
                        float bump = Mathf.Sqrt(Mathf.Max(0f, 1f - d2 / (w * w))), z = Spikes[k + 4] * Mathf.Lerp(rb * 0.8f, Fill, h) + bump * w;
                        if (z < depth) continue;
                        depth = z;
                        float inv = 1f / Mathf.Sqrt(d2 / (w * w) + (bump + 0.15f) * (bump + 0.15f));
                        float light = Bands[BandOf(ox / w * inv, oy / w * inv, (bump + 0.15f) * inv, gate)] * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(z / Fill * 0.8f + 0.6f));
                        col = (h > 0.72f ? Vector3.Lerp(L.spike, Vector3.one, 0.45f) : L.spike) * light;
                        hit = true;
                    }

                    float body = len < rb ? Mathf.Sqrt(rb * rb - len * len) : -10f;
                    if (body > depth)
                    {
                        float nx = qx / rb, ny = qy / rb, nz = body / rb, light = Bands[BandOf(nx, ny, nz, gate)];
                        col = Vector3.Lerp(L.outer, L.inner, DotCanvas.Smooth((nz - 0.15f) / 0.8f));
                        if (L.core != null && len < ri)
                        {
                            float a1 = qx / ri, a2 = qy / ri, a3 = Mathf.Sqrt(ri * ri - len * len) / ri;
                            float c0 = a1 * r0 + a2 * r3 + a3 * r6, c1 = a1 * r1 + a2 * r4 + a3 * r7, c2 = a1 * r2 + a2 * r5 + a3 * r8;
                            float polar = Mathf.Acos(Mathf.Clamp01(Mathf.Abs(c2))) / 1.5707963f, flat = Mathf.Max(Mathf.Sqrt(c0 * c0 + c1 * c1), 0.0001f);
                            int u = Mathf.Clamp((int)((c0 / flat * polar * 0.5f + 0.5f) * L.width), 0, L.width - 1), v = Mathf.Clamp((int)((c1 / flat * polar * 0.5f + 0.5f) * L.height), 0, L.height - 1);
                            Vector4 core = L.core[v * L.width + u];
                            if (core.w > 0f) col = Vector3.Lerp(col, new Vector3(core.x, core.y, core.z), core.w);
                        }
                        col *= light;
                        if (nx * Glint.x + ny * Glint.y + nz * Glint.z > 0.972f) col = Vector3.Lerp(col, Vector3.one, 0.8f);
                        if (pose.infect > 0.001f)
                        {
                            bool spot = DotCanvas.Hash(Mathf.Floor((nx * r0 + ny * r3 + nz * r6) * 5f), Mathf.Floor((nx * r1 + ny * r4 + nz * r7) * 5f)) > 0.45f;
                            var sick = spot ? new Vector3(0.1f, 0.5f, 0.01f) * light : new Vector3(col.x * 0.7f, col.y * 0.95f, col.z * 0.45f);
                            col = Vector3.Lerp(col, sick, pose.infect);
                        }
                        if (len / rb > 1f - rim) col = pose.rim > 0 ? rimColor : col * 0.55f;
                        hit = true;
                    }
                    if (!hit) continue;
                    if (pose.flash > 0f) col = Vector3.Lerp(col, new Vector3(1.2f, 1.15f, 1f), pose.flash);
                    canvas.Px(px, py, Nearest(col.x, col.y, col.z));
                }
        }
    }
}
