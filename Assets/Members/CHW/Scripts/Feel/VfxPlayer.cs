using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 이펙트 그림을 화면에 틀어 준다. 그림 한 장을 크게 늘리면 도트가 굵어져서 다른 것과 어긋나므로,
    /// 큰 이펙트는 제 크기의 그림 여러 개로 채우거나 둘레로 퍼뜨린다.
    /// </summary>
    public class VfxPlayer
    {
        class Shot
        {
            public SpriteRenderer renderer;
            public VfxClip clip;
            public Vector2 from, to;
            public float age, life;
            public Color color;
            public bool flash;
        }

        /// <summary>도트가 굵어 보이지 않는 한계 배율.</summary>
        const float Stretch = 1.5f;
        const float Smallest = 0.6f, Biggest = 3f;
        const int Crowd = 14, Limit = 420;
        /// <summary>세포를 가리지 않도록 물결은 세포 아래에, 터지는 그림은 위에 그린다.</summary>
        const int WaveOrder = 95, BurstOrder = 540;

        readonly SpriteRenderer _prefab;
        readonly Transform _parent;
        readonly List<Shot> _shots = new List<Shot>();
        readonly Stack<Shot> _pool = new Stack<Shot>();

        public VfxPlayer(SpriteRenderer prefab, Transform parent)
        {
            _prefab = prefab;
            _parent = parent;
        }

        /// <summary>그 자리에서 터진다. radius만큼을 채운다.</summary>
        /// <param name="flash">처음에 하얗게 번쩍인다. 설정에서 반짝임을 끄면 언제나 제 색으로 시작한다</param>
        public void Burst(VfxClip clip, Vector2 at, float radius, Color color, bool flash = true)
        {
            flash &= GameFlow.Instance.Save.flash;
            float dot = CameraRig.Instance.DotSize, want = radius / (clip.reach * dot);
            if (clip.single || want <= Stretch)
            {
                Add(clip.Pick(), at, at, Tidy(want), 0f, color, 1f, flash, BurstOrder);
                return;
            }

            float room = Mathf.Max(0f, radius - clip.reach * dot * Stretch);
            int count = Mathf.Clamp(Mathf.RoundToInt(want * want / (Stretch * Stretch) * 1.2f), 3, Crowd);
            float turn = Random.value * Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                // 가운데부터 바깥으로 이어서 터진다
                float far = Mathf.Sqrt(i / (float)count), a = turn + i * 2.4f;
                Vector2 spot = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (room * far);
                Add(clip.Pick(), spot, spot, i == 0 ? Stretch : Random.Range(0.8f, Stretch), far * 0.14f, color, Random.Range(0.85f, 1.15f), flash, BurstOrder);
            }
        }

        /// <summary>작은 그림들이 둘레를 이루고 from에서 to까지 퍼지거나 모여든다.</summary>
        public void Wave(VfxClip clip, Vector2 center, float from, float to, Color color, float life)
        {
            float size = clip.reach * CameraRig.Instance.DotSize;
            int count = Mathf.Clamp(Mathf.RoundToInt(Mathf.PI * 2f * Mathf.Max(from, to) / (size * 1.7f)), 7, 56);
            float step = Mathf.PI * 2f / count, turn = Random.value * step;
            from = Mathf.Max(0f, from - size * 0.5f);
            to = Mathf.Max(0f, to - size * 0.5f);
            for (int i = 0; i < count; i++)
            {
                float a = turn + (i + Random.Range(-0.2f, 0.2f)) * step;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Add(clip.Pick(), center + dir * from, center + dir * to, Random.Range(0.8f, 1.2f), 0f, color, life / clip.seconds * Random.Range(0.85f, 1.15f), false, WaveOrder);
            }
        }

        public void Clear()
        {
            for (int i = _shots.Count - 1; i >= 0; i--) Return(i);
        }

        public void Tick(float dt)
        {
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                var s = _shots[i];
                s.age += dt;
                if (s.age >= s.life) Return(i);
                else Draw(s);
            }
        }

        /// <summary>제 크기에 가까우면 딱 맞춰서 도트가 고르게 나오게 한다.</summary>
        static float Tidy(float scale)
        {
            scale = Mathf.Clamp(scale, Smallest, Biggest);
            return Mathf.Abs(scale - 1f) < 0.25f || scale > Stretch ? Mathf.Round(scale) : scale;
        }

        void Add(VfxClip clip, Vector2 from, Vector2 to, float scale, float delay, Color color, float slow, bool flash, int order)
        {
            if (_shots.Count >= Limit || clip.sheet == null) return;
            var s = _pool.Count > 0 ? _pool.Pop() : new Shot { renderer = Object.Instantiate(_prefab, _parent) };
            s.clip = clip;
            s.from = from;
            s.to = to;
            s.age = -delay;
            s.life = clip.seconds * slow;
            s.color = clip.ownColor ? Color.white : color;
            s.flash = flash && !clip.ownColor;
            var r = s.renderer;
            r.sortingOrder = order;
            // 네 방향으로만 돌려야 도트가 비스듬해지지 않는다
            r.transform.rotation = clip.upright ? Quaternion.identity : Quaternion.Euler(0f, 0f, 90f * Random.Range(0, 4));
            r.flipX = !clip.upright && Random.value < 0.5f;
            r.transform.localScale = Vector3.one * (scale * clip.cell * CameraRig.Instance.DotSize);
            r.gameObject.SetActive(true);
            _shots.Add(s);
            Draw(s);
        }

        static void Draw(Shot s)
        {
            bool waiting = s.age < 0f;
            s.renderer.enabled = !waiting;
            if (waiting) return;

            float t = s.age / s.life, rest = 1f - t;
            s.renderer.sprite = s.clip.At(t);
            Vector2 p = Vector2.Lerp(s.from, s.to, 1f - rest * rest * rest);
            float dot = CameraRig.Instance.DotSize;
            s.renderer.transform.position = new Vector3(Mathf.Round(p.x / dot) * dot, Mathf.Round(p.y / dot) * dot, 0f);

            // 흐려지는 대신 번쩍임 → 제 색 → 어두운 색으로 딱딱 끊어 바뀐다
            Color c = s.flash && t < 0.16f ? (Color)Palette.Dots[7] : t < 0.62f || s.clip.ownColor ? s.color : Color.Lerp(s.color, Palette.Tissue, 0.38f);
            s.renderer.color = c.WithAlpha(s.color.a);
        }

        void Return(int i)
        {
            var s = _shots[i];
            s.renderer.gameObject.SetActive(false);
            _pool.Push(s);
            _shots[i] = _shots[_shots.Count - 1];
            _shots.RemoveAt(_shots.Count - 1);
        }
    }
}
