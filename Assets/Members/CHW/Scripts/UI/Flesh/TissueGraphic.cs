using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 메뉴 뒤에 깔리는 조직. 전투 배경과 같은 무늬다. 맵을 고를 때는 두꺼운 세포막으로 갈라져 셋까지 나란히 보인다.
    /// 조직은 멈춰 있다가 마우스를 올린 쪽만 움직인다.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class TissueGraphic : MaskableGraphic
    {
        const float Far = 9999f;
        static readonly int SizeId = Shader.PropertyToID("_Size"), BorderId = Shader.PropertyToID("_Border"), ClockId = Shader.PropertyToID("_Clock"), DimId = Shader.PropertyToID("_Dim"), ZoomId = Shader.PropertyToID("_Zoom"), PaleId = Shader.PropertyToID("_Pale");
        static readonly int[] DarkId = Ids("_Dark"), MidId = Ids("_Mid"), VeinId = Ids("_Vein"), GrainId = Ids("_Grain");

        [SerializeField] Material tissueMaterial;
        [Tooltip("무늬를 크게 보는 정도")] [SerializeField] float zoom = 1.2f;
        [Tooltip("어둡게 하는 정도. 글자가 많은 화면일수록 어둡게 둔다")] [Range(0f, 1f)] [SerializeField] float shade = 0.15f;

        [Tooltip("빛깔을 빼는 정도. 글자를 읽는 화면에서는 색이 튀지 않게 한다")] [Range(0f, 1f)] [SerializeField] float pale;

        Material _mine;
        Vector4 _clock = new Vector4(4f, 9f, 15f, 0f), _dim;

        /// <summary>막이 지나가는 가로 자리 (도트).</summary>
        public Vector2 Borders { get; private set; } = new Vector2(Far, Far);

        static int[] Ids(string name) => new[] { Shader.PropertyToID(name + "0"), Shader.PropertyToID(name + "1"), Shader.PropertyToID(name + "2") };

        Material Mine
        {
            get
            {
                if (_mine == null && tissueMaterial != null)
                {
                    _mine = new Material(tissueMaterial) { hideFlags = HideFlags.HideAndDontSave };
                    material = _mine;
                }
                return _mine;
            }
        }

        protected override void OnDestroy()
        {
            if (_mine != null) DestroyImmediate(_mine);
            base.OnDestroy();
        }

        /// <summary>어둡게 하는 정도를 바꾼다.</summary>
        public float Shade { set { shade = value; _dim = Vector4.one * value; if (Mine != null) Push(); } }

        public void Show(StageData stage)
        {
            if (stage == null || Mine == null) return;
            Look(0, stage);
            Split(Far, Far);
            _dim = Vector4.one * shade;
            Push();
        }

        public void Show(IReadOnlyList<StageData> stages)
        {
            if (Mine == null) return;
            for (int i = 0; i < 3 && stages.Count > 0; i++) Look(i, stages[Mathf.Min(i, stages.Count - 1)]);
            Push();
        }

        void Look(int i, StageData stage)
        {
            Mine.SetColor(DarkId[i], stage.tissueDark);
            Mine.SetColor(MidId[i], stage.tissueMid);
            Mine.SetColor(VeinId[i], stage.tissueLine);
            Mine.SetVector(GrainId[i], new Vector4(stage.tissueStretch.x, stage.tissueStretch.y, stage.tissueScale, stage.tissueLineWidth));
        }

        public void Split(float first, float second)
        {
            Borders = new Vector2(first, second);
            Mine.SetVector(BorderId, Borders);
        }

        /// <summary>한 조직만 살아 움직이게 하고 나머지는 어둡게 둔다.</summary>
        /// <param name="darken">나머지를 어둡게 하는 정도</param>
        public void Stir(int which, float dt, float darken)
        {
            if (which >= 0) _clock[which] += dt * 6f;
            for (int i = 0; i < 3; i++) _dim[i] = Mathf.Lerp(_dim[i], which < 0 || which == i ? shade : darken, 1f - Mathf.Exp(-12f * dt));
            Push();
        }

        void Push()
        {
            Mine.SetVector(ClockId, _clock);
            Mine.SetVector(DimId, _dim);
            Mine.SetFloat(ZoomId, zoom);
            Mine.SetFloat(PaleId, pale);
            Resize();
        }

        void Resize() { if (_mine != null) _mine.SetVector(SizeId, rectTransform.rect.size); }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            Resize();
        }

        /// <summary>이 자리(도트, 왼쪽 위가 0)가 몇 번째 조직인지. 셰이더와 같은 식이다.</summary>
        public int At(Vector2 p) => p.x + Bend(p, 0) < Borders.x ? 0 : p.x + Bend(p, 1) < Borders.y ? 1 : 2;

        /// <summary>이 높이에서 조직 한 칸의 가운데 (도트).</summary>
        public float Middle(int which, float y)
        {
            float left = which == 0 ? 0f : Edge(which - 1, y), right = which == 2 ? 640f : Edge(which, y);
            return (Mathf.Clamp(left, 0f, 640f) + Mathf.Clamp(right, 0f, 640f)) * 0.5f;
        }

        float Edge(int border, float y)
        {
            float at = border == 0 ? Borders.x : Borders.y;
            return at - Bend(new Vector2(at, y), border);
        }

        static float Bend(Vector2 p, int which) =>
            9f * Mathf.Sin(p.y * 0.045f + 1.3f + which * 2.1f) + 5f * Mathf.Sin(p.y * 0.093f + 0.4f - which * 1.2f) + 2.5f * Mathf.Sin(p.x * 0.06f + p.y * 0.05f) + (p.y - 180f) * (which == 0 ? 0.16f : -0.16f);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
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
