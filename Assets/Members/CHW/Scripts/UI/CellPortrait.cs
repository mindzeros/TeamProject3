using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>메뉴에서 돌고 있는 세포. 전투와 같은 셰이더로 그려서 생김새가 똑같다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class CellPortrait : MaskableGraphic
    {
        static readonly Dictionary<CellLook, Material> Materials = new Dictionary<CellLook, Material>();

        [SerializeField] Material cellMaterial;
        [SerializeField] CellLook look;

        public void Show(CellLook newLook)
        {
            if (look == newLook) return;
            look = newLook;
            SetMaterialDirty();
        }

        public override Material defaultMaterial => MaterialOf(look) ?? base.defaultMaterial;

        /// <summary>같은 모양은 재질을 하나만 만들어 같이 쓴다.</summary>
        Material MaterialOf(CellLook l)
        {
            if (l == null || cellMaterial == null) return null;
            if (Materials.TryGetValue(l, out var cached) && cached != null) return cached;
            var m = new Material(cellMaterial) { name = l.name, hideFlags = HideFlags.HideAndDontSave };
            m.EnableKeyword("CELL_PORTRAIT");
            if (l.core != null) m.SetTexture("_CoreTex", l.core);
            m.SetColor("_Inner", l.inner);
            m.SetColor("_Outer", l.outer);
            m.SetColor("_Spike", l.spike);
            m.SetVector("_SpikeShape", new Vector4(l.spikeCount, l.spikeLength, l.spikeWidth, l.spikeTip));
            m.SetFloat("_Phase", Materials.Count * 1.7f);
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
