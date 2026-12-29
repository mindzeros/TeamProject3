using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 전투 화면에 줄, 원, 경고 표시, 위성 같은 것을 "이번 프레임만" 그리는 도구.
    /// 매 프레임 다시 부르면 계속 보이고, 부르지 않으면 저절로 사라진다. 그래서 치우는 코드가 필요 없다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class WorldDraw : MonoBehaviour
    {
        public static WorldDraw Instance { get; private set; }

        class BallItem { public CellVisual visual; public CellLook look; public Vector2 last; public int frame; }
        class Bolt { public Vector2 a, b; public float width, age, life; public Color color; public int seed; }
        class Stain { public Sprite sprite; public Vector2 at; public float height, angle, age, life; public bool flip; public Color color; }

        [SerializeField] SpriteRenderer prefab;
        [SerializeField] CellVisual ballPrefab;
        [Tooltip("속이 찬 1x1 네모")] [SerializeField] Sprite square;
        [SerializeField] Sprite disc;
        [SerializeField] Sprite ring;
        [SerializeField] Sprite warnCircle;
        [SerializeField] Shader warningShader;
        [SerializeField] Sprite puddle;
        [Tooltip("가운데가 뚫린 안개")] [SerializeField] Sprite fog;
        [Tooltip("안개 그림에서 뚫린 구멍의 반지름: 그림 절반 크기의 배수")] [SerializeField] float fogHole = 0.2f;

        readonly List<SpriteRenderer> _items = new List<SpriteRenderer>();
        int _used;
        readonly List<SpriteRenderer> _warnings = new List<SpriteRenderer>();
        MaterialPropertyBlock _warningProps;
        Material _warningMaterial;
        int _warningsUsed;
        static readonly int ShapeId = Shader.PropertyToID("_Shape");
        static readonly int InkId = Shader.PropertyToID("_Ink");
        readonly Dictionary<long, BallItem> _balls = new Dictionary<long, BallItem>();
        readonly Stack<BallItem> _ballPool = new Stack<BallItem>();
        readonly List<long> _dead = new List<long>();
        readonly List<Bolt> _bolts = new List<Bolt>();
        readonly List<Stain> _stains = new List<Stain>();

        void Awake() => Instance = this;
        void OnDestroy()
        {
            if (_warningMaterial != null) Destroy(_warningMaterial);
            if (Instance == this) Instance = null;
        }

        public void Clear()
        {
            _bolts.Clear();
            _stains.Clear();
            foreach (var r in _warnings) r.enabled = false;
            _warningsUsed = 0;
        }

        SpriteRenderer Next(Sprite sprite, Color color, int order)
        {
            if (_used == _items.Count) _items.Add(Instantiate(prefab, transform));
            var r = _items[_used++];
            if (!r.enabled) r.enabled = true;
            r.sprite = sprite;
            r.color = color;
            r.flipX = false;
            r.sortingOrder = order;
            return r;
        }

        void Round(Sprite sprite, Vector2 center, float radius, Color color, int order)
        {
            if (color.a <= 0.003f || radius <= 0f) return;
            var t = Next(sprite, color, order).transform;
            t.SetPositionAndRotation(center, Quaternion.identity);
            t.localScale = Vector3.one * (radius * 2f / sprite.bounds.size.x);
        }

        /// <summary>둥근 테두리.</summary>
        public void Ring(Vector2 center, float radius, Color color) => Round(ring, center, radius, color, 90);
        /// <summary>천천히 도는 점선 원. 두께가 도트 두 칸으로 늘 같아서 여러 개가 겹쳐도 화면을 덮지 않는다.</summary>
        public void Dashes(Vector2 center, float radius, Color color, float spin)
        {
            const int count = 22;
            float width = CameraRig.Instance.DotSize * 2f, step = Mathf.PI * 2f / count;
            for (int i = 0; i < count; i++)
            {
                float a = i * step + spin, b = a + step * 0.5f;
                Line(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, center + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius, width, color, 90);
            }
        }
        /// <summary>속이 찬 원.</summary>
        public void Disc(Vector2 center, float radius, Color color) => Round(disc, center, radius, color, 495);
        /// <summary>바닥에 깔리는 얼룩.</summary>
        public void Puddle(Vector2 center, float radius, float angle, Color color)
        {
            var t = Next(puddle, color, -60).transform;
            t.SetPositionAndRotation(center, Quaternion.Euler(0f, 0f, angle));
            t.localScale = Vector3.one * (radius * 2f / puddle.bounds.size.x);
        }

        public void Line(Vector2 a, Vector2 b, float width, Color color, bool ground = false) => Line(a, b, width, color, ground ? -55 : 480);

        void Line(Vector2 a, Vector2 b, float width, Color color, int order)
        {
            Vector2 d = b - a;
            float length = d.magnitude;
            if (length < 0.01f || color.a <= 0.003f) return;
            // 화면이 멀어져도 도트 한 칸보다 가늘어지지 않게 한다
            width = Mathf.Max(width, CameraRig.Instance.DotSize);
            var t = Next(square, color, order).transform;
            t.SetPositionAndRotation((a + b) * 0.5f, Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg));
            Vector2 size = square.bounds.size;
            t.localScale = new Vector3((length + width * 0.5f) / size.x, width / size.y, 1f);
        }

        // Warning.shader와 같은 순서. 길이가 0인 캡슐은 원이다.
        enum Mark { Fill, Rush, Landing, Aim }

        public void WarnCircle(Vector2 center, float radius, Color color, float progress) =>
            Warning(center, center, radius, color, progress, Mark.Fill);

        // 내 낙하 공격은 적의 시간이 멈춰 있어도 진행된다. 별도 색과 그리기 목록을 쓴다.
        public void DropCircle(Vector2 center, float radius, Color color, float progress)
        {
            float blink = 0.45f + 0.25f * Mathf.Sin(Time.time * (8f + 18f * progress));
            Round(warnCircle, center, radius, color.WithAlpha(blink), -50);
            Round(disc, center, radius * Mathf.Clamp01(progress), color.WithAlpha(0.22f), -52);
        }

        public void WarnLanding(Vector2 center, float radius, Color color, float progress) =>
            Warning(center, center, radius, color, progress, Mark.Landing);

        public void WarnLine(Vector2 a, Vector2 b, float width, Color color, float progress) =>
            Warning(a, b, width * 0.5f, color, progress, Mark.Aim);

        /// <summary>끝점은 몸 중심이 도착하는 곳. 양 끝에는 반지름만큼 둥근 부분이 붙는다.</summary>
        public void WarnRush(Vector2 a, Vector2 b, float radius, Color color, float progress) =>
            Warning(a, b, radius, color, progress, Mark.Rush);

        void Warning(Vector2 a, Vector2 b, float radius, Color color, float progress, Mark mark)
        {
            if (radius <= 0f) return;
            if (_warningsUsed == _warnings.Count)
            {
                if (_warningMaterial == null)
                {
                    _warningMaterial = new Material(warningShader);
                    _warningProps = new MaterialPropertyBlock();
                }
                var item = Instantiate(prefab, transform);
                item.sprite = square;
                item.sharedMaterial = _warningMaterial;
                item.sortingOrder = -50;
                _warnings.Add(item);
            }
            var r = _warnings[_warningsUsed++];
            r.enabled = true;
            Vector2 delta = b - a, size = square.bounds.size;
            float length = delta.magnitude, dot = Mathf.Max(0.0001f, CameraRig.Instance.DotSize);
            r.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg));
            r.transform.localScale = new Vector3((length + radius * 2f) / size.x, radius * 2f / size.y, 1f);
            _warningProps.SetVector(ShapeId, new Vector4(length * 0.5f / dot, radius / dot, Mathf.Clamp01(progress), (int)mark));
            _warningProps.SetColor(InkId, Color.Lerp(Palette.Dots[11], color, 0.18f));
            r.SetPropertyBlock(_warningProps);
        }

        public void Image(Sprite sprite, Vector2 center, float height, float angle, bool flip, Color color, int order)
        {
            if (sprite == null) return;
            var r = Next(sprite, color, order);
            r.flipX = flip;
            r.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, 0f, angle));
            r.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
        }

        /// <summary>바닥에 찍혀서 life초 동안 남는 그림.</summary>
        public void Decal(Sprite sprite, Vector2 center, float height, float angle, bool flip, Color color, float life)
        {
            if (sprite != null) _stains.Add(new Stain { sprite = sprite, at = center, height = height, angle = angle, flip = flip, color = color, life = life });
        }

        /// <summary>지그재그 번개. 한 번만 부르면 life초 동안 보인다.</summary>
        public void Zap(Vector2 a, Vector2 b, float width, Color color, float life)
        {
            if (_bolts.Count < 80) _bolts.Add(new Bolt { a = a, b = b, width = width, color = color, life = life, seed = Random.Range(0, 9999) });
        }

        /// <summary>구르는 공. 같은 key로 매 프레임 부르면 같은 공이 이어서 움직인다.</summary>
        public void Ball(long key, Vector2 center, float radius, CellLook look, int order = 520)
        {
            if (!_balls.TryGetValue(key, out var ball))
            {
                ball = _ballPool.Count > 0 ? _ballPool.Pop() : new BallItem { visual = Instantiate(ballPrefab, transform) };
                ball.visual.gameObject.SetActive(true);
                ball.visual.Setup(look, 1.15f, Color.clear, order);
                ball.last = center;
                _balls[key] = ball;
            }
            float dt = Mathf.Max(0.001f, Time.deltaTime);
            ball.frame = Time.frameCount;
            ball.visual.transform.position = center;
            ball.visual.SetRadius(radius);
            ball.visual.SetVelocity(Vector2.ClampMagnitude((center - ball.last) / dt, 30f));
            ball.last = center;
        }

        /// <summary>가운데 원만 남기고 화면을 덮는다.</summary>
        public void Fog(Vector2 center, float radius, Color color)
        {
            Round(fog, center, radius / fogHole, color, 590);
        }

        void LateUpdate()
        {
            // 시간 정지 중에는 적의 패턴도 멈추므로 마지막 경계를 그대로 둔다.
            if (!CellWorld.Instance.Frozen || _warningsUsed > 0)
                for (int i = _warningsUsed; i < _warnings.Count && _warnings[i].enabled; i++) _warnings[i].enabled = false;
            _warningsUsed = 0;
            float dt = Time.deltaTime;
            for (int i = _bolts.Count - 1; i >= 0; i--)
            {
                var bolt = _bolts[i];
                DrawBolt(bolt);
                bolt.age += dt;
                if (bolt.age >= bolt.life) _bolts.RemoveAt(i);
            }
            for (int i = _stains.Count - 1; i >= 0; i--)
            {
                var s = _stains[i];
                Image(s.sprite, s.at, s.height, s.angle, s.flip, s.color.WithAlpha(s.color.a * Mathf.Clamp01((s.life - s.age) / s.life * 2f)), -58);
                s.age += dt;
                if (s.age >= s.life) _stains.RemoveAt(i);
            }

            for (int i = _used; i < _items.Count && _items[i].enabled; i++) _items[i].enabled = false;
            _used = 0;

            _dead.Clear();
            foreach (var pair in _balls) if (pair.Value.frame < Time.frameCount) _dead.Add(pair.Key);
            foreach (long key in _dead)
            {
                _balls[key].visual.gameObject.SetActive(false);
                _ballPool.Push(_balls[key]);
                _balls.Remove(key);
            }
        }

        void DrawBolt(Bolt bolt)
        {
            Vector2 d = bolt.b - bolt.a, side = new Vector2(-d.y, d.x).normalized;
            float fade = 1f - bolt.age / bolt.life;
            int parts = Mathf.Clamp(Mathf.RoundToInt(d.magnitude * 1.2f), 3, 26);
            // 짧은 순간에도 두세 번 모양이 바뀌어야 번개처럼 보인다
            int shape = bolt.seed + Mathf.FloorToInt(bolt.age * 24f) * 31;
            Vector2 last = bolt.a;
            for (int i = 1; i <= parts; i++)
            {
                float jag = i == parts ? 0f : (Mathf.Repeat(Mathf.Sin((shape + i) * 12.9898f) * 43758.5f, 1f) - 0.5f) * Mathf.Min(1.6f, d.magnitude * 0.22f);
                Vector2 p = bolt.a + d * ((float)i / parts) + side * jag;
                Line(last, p, bolt.width * (0.4f + 0.6f * fade), bolt.color.WithAlpha(bolt.color.a * Mathf.Clamp01(fade * 1.6f)), 545);
                last = p;
            }
        }
    }
}
