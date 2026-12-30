using System;
using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 연구 화면을 덮는 세포 조직. 씨앗(노드의 자리)마다 세포가 하나씩 자라 서로 맞닿고, 남는 자리는 이름 없는 세포가 메운다.
    /// 노드의 세포는 ResearchNode가 여기서 모양을 받아 제 색으로 칠하고, 이름 없는 세포의 희미한 막만 여기서 그린다.
    /// 자리는 모두 화면 한가운데에서 잰 도트이고, 아래쪽이 +y다.
    /// </summary>
    [RequireComponent(typeof(DotPicture))]
    public class CellTissue : MonoBehaviour
    {
        /// <summary>세포가 자라는 자리. weight가 클수록 이웃을 밀어내고 크게 자란다.</summary>
        public struct Seed { public Vector2 place; public float weight; }

        /// <summary>다 자란 세포. half는 center에서 가장 먼 도트까지의 거리다.</summary>
        public struct Cell { public Vector2Int center, half; }

        const int Block = 16, Near = 10, Nobody = -1;

        [Tooltip("이름 없는 세포끼리의 거리 (도트)")] [SerializeField] float pitch = 52f;
        [Tooltip("막과 막 사이 틈의 절반 (도트)")] [SerializeField] float gap = 1.8f;
        [Tooltip("모서리가 둥근 정도 (도트)")] [SerializeField] float round = 5f;
        [Tooltip("막이 구불거리는 폭과 길이 (도트)")] [SerializeField] Vector2 wobble = new Vector2(21f, 42f);
        [Tooltip("노드에서 이만큼 멀어지면 흐려지기 시작하고, 이만큼 멀어지면 사라진다 (도트)")] [SerializeField] Vector2 fade = new Vector2(50f, 84f);
        [Tooltip("글자와 버튼. 이 둘레에는 이름 없는 세포를 그리지 않는다")] [SerializeField] RectTransform[] quiet;

        DotPicture _picture;
        int _wide, _high;
        short[] _owner;
        float[] _depth;
        Cell[] _cells = Array.Empty<Cell>();

        DotPicture Picture => _picture != null ? _picture : _picture = GetComponent<DotPicture>();

        /// <summary>DotPicture가 내주는 그림판과 같은 크기.</summary>
        Vector2Int Size { get { Vector2 s = Picture.rectTransform.rect.size; return new Vector2Int(Mathf.Max(2, Mathf.RoundToInt(s.x * 0.5f) * 2), Mathf.Max(2, Mathf.RoundToInt(s.y * 0.5f) * 2)); } }

        /// <summary>아직 자라지 않았거나, 자란 뒤에 화면 크기가 바뀌었다.</summary>
        public bool Stale => _owner == null || Size != new Vector2Int(_wide, _high);

        public Cell this[int node] => _cells[node];

        /// <summary>이 자리가 몇 번째 씨앗의 땅인지. 막과 막 사이의 틈도 가까운 쪽의 땅이다.</summary>
        public int OwnerAt(int x, int y) => Find(x, y, out int at) ? _owner[at] : Nobody;

        /// <summary>막에서 안쪽으로 얼마나 들어왔는지 (도트). 막 밖이면 0 이하다.</summary>
        public float DepthAt(int x, int y) => Find(x, y, out int at) ? _depth[at] : 0f;

        /// <summary>이 도트가 그 세포의 살인지. 화면 밖으로는 살이 이어져 있다고 본다.</summary>
        public bool IsFlesh(int x, int y, int who) => !Find(x, y, out int at) || _owner[at] == who && _depth[at] > 0f;

        bool Find(int x, int y, out int at)
        {
            x += _wide / 2;
            y += _high / 2;
            at = y * _wide + x;
            return (uint)x < (uint)_wide && (uint)y < (uint)_high;
        }

        // ───────────────────────── 자라기 ─────────────────────────

        /// <summary>씨앗마다 세포를 키우고 이름 없는 세포까지 그린다. 같은 씨앗이면 늘 같은 모양이 나온다.</summary>
        public void Grow(IReadOnlyList<Seed> nodes)
        {
            _wide = Size.x;
            _high = Size.y;
            _owner = new short[_wide * _high];
            _depth = new float[_wide * _high];
            var seeds = new List<Seed>(nodes);
            AddNameless(seeds, nodes);
            // 씨앗과 도트를 같은 물결로 휘어 두면 곧은 경계가 구불거리면서도 씨앗은 제자리에 남는다
            var bent = seeds.ConvertAll(s => s.place + Bend(s.place)).ToArray();
            var near = new int[Near];
            var far = new float[Near];
            for (int top = 0; top < _high; top += Block)
                for (int left = 0; left < _wide; left += Block)
                {
                    Vector2 middle = new Vector2(left + (Block - _wide) * 0.5f, top + (Block - _high) * 0.5f);
                    bool empty = NodeDistance(nodes, middle) > fade.y + Block;
                    int count = empty ? 0 : Nearest(seeds, middle, near, far);
                    for (int j = top; j < Mathf.Min(_high, top + Block); j++)
                        for (int i = left; i < Mathf.Min(_wide, left + Block); i++)
                        {
                            int at = j * _wide + i;
                            if (empty) { _owner[at] = Nobody; continue; }
                            Vector2 p = new Vector2(i + 0.5f - _wide / 2, j + 0.5f - _high / 2);
                            _owner[at] = (short)Settle(seeds, bent, near, count, p + Bend(p), out _depth[at]);
                        }
                }
            Measure(nodes);
            Paint(nodes);
        }

        /// <summary>노드가 없는 자리에 이름 없는 씨앗을 흩뿌린다. 화면 한가운데를 기준으로 하므로 모니터가 달라져도 자리가 같다.</summary>
        void AddNameless(List<Seed> seeds, IReadOnlyList<Seed> nodes)
        {
            float row = pitch * 0.87f;
            int across = Mathf.CeilToInt(_wide * 0.5f / pitch) + 2, down = Mathf.CeilToInt(_high * 0.5f / row) + 2;
            for (int j = -down; j <= down; j++)
                for (int i = -across; i <= across; i++)
                {
                    Vector2 p = new Vector2((i + (j & 1) * 0.5f) * pitch + (DotCanvas.Hash(i, j) - 0.5f) * 20f, j * row + (DotCanvas.Hash(j, i + 40f) - 0.5f) * 20f);
                    if (NodeDistance(nodes, p) > pitch * 0.85f) seeds.Add(new Seed { place = p });
                }
        }

        static float NodeDistance(IReadOnlyList<Seed> nodes, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < nodes.Count; i++) best = Mathf.Min(best, (nodes[i].place - p).sqrMagnitude);
            return Mathf.Sqrt(best);
        }

        Vector2 Bend(Vector2 p)
        {
            float u = p.x / wobble.y + 100f, v = p.y / wobble.y + 100f;
            return new Vector2(Mathf.PerlinNoise(u, v) - 0.5f, Mathf.PerlinNoise(u + 57f, v + 23f) - 0.5f) * wobble.x;
        }

        /// <summary>가까운 씨앗부터 추린다. 멀리 있는 씨앗은 이 근처의 경계에 닿지 않는다.</summary>
        static int Nearest(List<Seed> seeds, Vector2 p, int[] near, float[] far)
        {
            int count = 0;
            for (int s = 0; s < seeds.Count; s++)
            {
                float d = (seeds[s].place - p).sqrMagnitude;
                if (count == Near && d >= far[count - 1]) continue;
                int k = count < Near ? count++ : count - 1;
                for (; k > 0 && far[k - 1] > d; k--) { far[k] = far[k - 1]; near[k] = near[k - 1]; }
                far[k] = d;
                near[k] = s;
            }
            return count;
        }

        /// <summary>이 자리의 주인을 정하고, 이웃들과의 경계까지 거리를 부드럽게 이어 모서리를 둥글린다.</summary>
        int Settle(List<Seed> seeds, Vector2[] bent, int[] near, int count, Vector2 p, out float depth)
        {
            int own = near[0];
            float best = float.MaxValue;
            for (int k = 0; k < count; k++)
            {
                float d = (bent[near[k]] - p).sqrMagnitude - seeds[near[k]].weight;
                if (d < best) { best = d; own = near[k]; }
            }
            float sum = 0f;
            for (int k = 0; k < count; k++)
            {
                int s = near[k];
                if (s == own) continue;
                float edge = ((bent[s] - p).sqrMagnitude - seeds[s].weight - best) / (2f * Mathf.Max(1f, (bent[s] - bent[own]).magnitude));
                if (edge < round * 6f) sum += Mathf.Exp(-edge / round);
            }
            depth = (sum > 0f ? Mathf.Min(round * 6f, -round * Mathf.Log(sum)) : round * 6f) - gap;
            return own;
        }

        void Measure(IReadOnlyList<Seed> nodes)
        {
            int n = nodes.Count;
            var sum = new Vector3[n];
            var low = new Vector2Int[n];
            var high = new Vector2Int[n];
            for (int at = 0; at < _owner.Length; at++)
            {
                int s = _owner[at];
                if (s < 0 || s >= n) continue;
                int x = at % _wide - _wide / 2, y = at / _wide - _high / 2;
                if (low[s] == high[s]) { low[s] = new Vector2Int(x, y); high[s] = new Vector2Int(x + 1, y + 1); }
                low[s] = Vector2Int.Min(low[s], new Vector2Int(x, y));
                high[s] = Vector2Int.Max(high[s], new Vector2Int(x + 1, y + 1));
                if (_depth[at] > 0f) sum[s] += new Vector3(x + 0.5f, y + 0.5f, 1f);
            }
            _cells = new Cell[n];
            for (int s = 0; s < n; s++)
            {
                Vector2 middle = sum[s].z > 0f ? new Vector2(sum[s].x, sum[s].y) / sum[s].z : nodes[s].place;
                var center = Vector2Int.RoundToInt(middle);
                _cells[s] = new Cell { center = center, half = Vector2Int.Max(Vector2Int.one * 4, Vector2Int.Max(center - low[s], high[s] - center)) };
            }
        }

        // ───────────────────────── 이름 없는 세포 ─────────────────────────

        void Paint(IReadOnlyList<Seed> nodes)
        {
            var c = Picture.Begin();
            var hush = Array.ConvertAll(quiet, RectOf);
            for (int at = 0; at < _owner.Length; at++)
            {
                c.Dots[at] = 0;
                int who = _owner[at], x = at % _wide - _wide / 2, y = at / _wide - _high / 2;
                if (who < nodes.Count || _depth[at] <= 0f) continue;
                if (IsFlesh(x - 1, y, who) && IsFlesh(x + 1, y, who) && IsFlesh(x, y - 1, who) && IsFlesh(x, y + 1, who)) continue;
                Vector2 p = new Vector2(x, y);
                float clear = Mathf.InverseLerp(fade.y, fade.x, NodeDistance(nodes, p));
                foreach (var r in hush) clear *= Mathf.Clamp01((new Vector2(Mathf.Max(r.xMin - x, x - r.xMax, 0f), Mathf.Max(r.yMin - y, y - r.yMax, 0f)).magnitude - 4f) / 20f);
                if (clear - 0.12f > DotCanvas.Gate(x, y) * 0.88f) c.Dots[at] = 1;
            }
            Picture.End();
        }

        Rect RectOf(RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 a = transform.InverseTransformPoint(corners[0]), b = transform.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(a.x, -b.y, b.x, -a.y);
        }
    }
}
