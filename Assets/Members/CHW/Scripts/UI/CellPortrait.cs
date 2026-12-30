using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>메뉴의 세포. 전투와 같은 셰이더로 그려서 생김새가 똑같다. 평소에는 멈춰 있고, Alive를 켠 동안만 구른다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class CellPortrait : MaskableGraphic
    {
        static readonly Dictionary<CellLook, Material> Materials = new Dictionary<CellLook, Material>();
        static readonly int ClockId = Shader.PropertyToID("_Clock"), BulgeId = Shader.PropertyToID("_Bulge"), RimId = Shader.PropertyToID("_RimColor");
        /// <summary>세포 몸이 그림 칸의 반지름에서 차지하는 비율. 셰이더의 FILL과 같다.</summary>
        public const float Fill = 0.78f;

        [SerializeField] Material cellMaterial;
        [SerializeField] CellLook look;
        [Tooltip("켜면 이 세포만의 재질을 써서 따로 움직이고 늘어난다")] [SerializeField] bool own;

        Material _mine;
        float _clock = 1.2f;

        /// <summary>구르고 출렁이는 중인지. 마우스를 올렸을 때처럼 답이 필요할 때만 켠다.</summary>
        public bool Alive { get; set; }

        public void Show(CellLook newLook)
        {
            if (look == newLook) return;
            look = newLook;
            if (_mine != null) { DestroyImmediate(_mine); _mine = null; }
            SetMaterialDirty();
        }

        /// <summary>한쪽으로 늘어난다. 위쪽이 +y다. own이 켜져 있어야 한다.</summary>
        public void Bulge(Vector2 toward)
        {
            if (Mine != null) _mine.SetVector(BulgeId, toward);
        }

        public void Rim(Color c) { if (Mine != null) _mine.SetColor(RimId, c); }

        void Update()
        {
            if (!own || !Alive || Mine == null) return;
            _clock += Time.unscaledDeltaTime;
            _mine.SetFloat(ClockId, _clock);
        }

        protected override void OnDestroy()
        {
            if (_mine != null) DestroyImmediate(_mine);
            base.OnDestroy();
        }

        Material Mine
        {
            get
            {
                if (_mine != null || !own) return _mine;
                var shared = MaterialOf(look);
                if (shared == null) return null;
                _mine = new Material(shared) { hideFlags = HideFlags.HideAndDontSave };
                _mine.SetFloat(ClockId, _clock);
                return _mine;
            }
        }

        public override Material defaultMaterial => (own ? Mine : MaterialOf(look)) ?? base.defaultMaterial;

        /// <summary>같은 모양은 재질을 하나만 만들어 같이 쓴다.</summary>
        Material MaterialOf(CellLook l)
        {
            if (l == null || cellMaterial == null) return null;
            if (Materials.TryGetValue(l, out var cached) && cached != null) return cached;
            var m = new Material(cellMaterial) { name = l.name, hideFlags = HideFlags.HideAndDontSave };
            m.EnableKeyword("CELL_PORTRAIT");
            if (l.core != null) m.SetTexture("_CoreTex", l.core);
            m.SetFloat("_Gaze", l.gazes ? 1f : 0f);
            m.SetColor("_Inner", l.inner);
            m.SetColor("_Outer", l.outer);
            m.SetColor("_Spike", l.spike);
            m.SetVector("_SpikeShape", new Vector4(l.spikeCount, l.spikeLength, l.spikeWidth, l.spikeTip));
            m.SetFloat("_Phase", Materials.Count * 1.7f);
            m.SetFloat(ClockId, 1.2f);
            Materials[l] = m;
            return m;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (look == null) return;
            Rect r = GetPixelAdjustedRect();
            vh.AddVert(new Vector3(r.xMin, r.yMin), color, new Vector2(0f, 0f));
            vh.AddVert(new Vector3(r.xMin, r.yMax), color, new Vector2(0f, 1f));
            vh.AddVert(new Vector3(r.xMax, r.yMax), color, new Vector2(1f, 1f));
            vh.AddVert(new Vector3(r.xMax, r.yMin), color, new Vector2(1f, 0f));
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }
    }
}
