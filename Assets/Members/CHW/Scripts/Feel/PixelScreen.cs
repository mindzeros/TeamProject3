using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 다 그린 화면을 마지막에 한 번, 같은 크기의 도트와 정해진 색으로 바꾼다.
    /// 렌더러 설정 파일을 건드리지 않으려고 이 카메라에만 직접 끼워 넣는다.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class PixelScreen : MonoBehaviour
    {
        static readonly int LutId = Shader.PropertyToID("_Lut");
        static readonly int DotId = Shader.PropertyToID("_Dot");
        static readonly int DitherId = Shader.PropertyToID("_Dither");
        static readonly int GlobalDotId = Shader.PropertyToID("_CellGameDot");
        static readonly int ShadeId = Shader.PropertyToID("_CellGameShade");
        static readonly int LensId = Shader.PropertyToID("_CellGameLens");
        static readonly int AnchorId = Shader.PropertyToID("_CellGameAnchor");
        const int Steps = 32;

        [SerializeField] PixelLook look;
        [SerializeField] Shader shader;
        [Tooltip("도트 크기에 맞춰 배율을 바꿀 화면들")] [SerializeField] CanvasScaler[] canvases;
        [Tooltip("번지지 않게 할 글꼴들")] [SerializeField] Font[] fonts;

        Camera _camera;
        Material _material;
        Texture2D _lut;
        DotPass _pass;
        int _lutKey;
        Vector2 _seen;
        int _anchorX, _anchorY;

        /// <summary>도트 한 칸이 실제 화면에서 차지하는 픽셀 수. 어떤 모니터에서도 16:9 화면 한 장이 다 들어가는 가장 큰 수다.</summary>
        public int Dot
        {
            get
            {
                float high = Mathf.Max(90, look.dotsHigh);
                return Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(_camera.pixelHeight / high, _camera.pixelWidth * 9f / (high * 16f))));
            }
        }
        /// <summary>도트 한 칸의 월드 크기.</summary>
        public float WorldDot => _camera.orthographicSize * 2f * Dot / Mathf.Max(1, _camera.pixelHeight);

        void OnEnable()
        {
            _camera = GetComponent<Camera>();
            _pass = new DotPass { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing };
            _lutKey = 0;
            RenderPipelineManager.beginCameraRendering += Inject;
            Font.textureRebuilt += Sharpen;
            if (fonts != null) foreach (var f in fonts) Sharpen(f);
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Inject;
            Font.textureRebuilt -= Sharpen;
            CoreUtils.Destroy(_material);
            CoreUtils.Destroy(_lut);
        }

        /// <summary>글자 그림은 새로 구워질 때마다 부드러운 보간으로 돌아가므로 다시 꺼 준다.</summary>
        static void Sharpen(Font font)
        {
            if (font != null && font.material != null && font.material.mainTexture != null) font.material.mainTexture.filterMode = FilterMode.Point;
        }

        void Update()
        {
            if (look == null || canvases == null) return;
            foreach (var c in canvases) if (c != null && !Mathf.Approximately(c.scaleFactor, Dot)) c.scaleFactor = Dot;
        }

        void Inject(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _camera || look == null || shader == null || look.colors.Count == 0) return;
            if (_material == null) _material = CoreUtils.CreateEngineMaterial(shader);
            BuildLut();
            _material.SetTexture(LutId, _lut);
            _material.SetFloat(DotId, Dot);
            _material.SetFloat(DitherId, look.dither);
            Shader.SetGlobalFloat(GlobalDotId, Dot);
            Shader.SetGlobalFloat(ShadeId, look.dotShading ? 1f : 0f);
            Shader.SetGlobalFloat(LensId, look.lens);
            FollowBackdrop();
            _pass.Material = _material;
            camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(_pass);
        }

        /// <summary>
        /// 배경의 점무늬가 배경에 붙어 있도록 카메라가 지나간 도트 수를 센다. 위치에서 바로 구하면
        /// 화면이 커지거나 작아질 때마다 무늬가 통째로 튀므로, 움직인 만큼만 더한다. 무늬는 4칸마다 되풀이된다.
        /// </summary>
        void FollowBackdrop()
        {
            Vector2 at = _camera.transform.position;
            Vector2 moved = (at - _seen) / WorldDot;
            _seen = at;
            _anchorX = (_anchorX + Mathf.RoundToInt(moved.x)) & 3;
            _anchorY = (_anchorY + Mathf.RoundToInt(moved.y)) & 3;
            Shader.SetGlobalVector(AnchorId, new Vector4(_anchorX, _anchorY, 0f, 0f));
        }

        // ───────────────────────── 색 목록 ─────────────────────────

        /// <summary>모든 색을 "가장 비슷한 팔레트 색"으로 바꿔 둔 표. 팔레트가 바뀔 때만 다시 만든다.</summary>
        void BuildLut()
        {
            int key = 17;
            foreach (var c in look.colors) key = key * 31 + ((Color32)c).GetHashCode();
            if (_lut != null && key == _lutKey) return;
            _lutKey = key;

            if (_lut == null)
                _lut = new Texture2D(Steps * Steps, Steps, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };

            var labs = new Vector3[look.colors.Count];
            for (int i = 0; i < labs.Length; i++) labs[i] = ToLab(look.colors[i]);
            var pixels = new Color32[Steps * Steps * Steps];
            float s = 1f / (Steps - 1);
            for (int b = 0; b < Steps; b++)
                for (int g = 0; g < Steps; g++)
                    for (int r = 0; r < Steps; r++)
                    {
                        Vector3 lab = ToLab(new Color(r * s, g * s, b * s));
                        int best = 0;
                        float bestDistance = float.MaxValue;
                        for (int i = 0; i < labs.Length; i++)
                        {
                            float d = (labs[i] - lab).sqrMagnitude;
                            if (d < bestDistance) { bestDistance = d; best = i; }
                        }
                        pixels[g * Steps * Steps + b * Steps + r] = look.colors[best];
                    }
            _lut.SetPixels32(pixels);
            _lut.Apply(false);
        }

        /// <summary>사람 눈에 비슷한 정도를 재기 좋은 색 좌표(OKLab).</summary>
        public static Vector3 ToLab(Color c)
        {
            c = c.linear;
            float l = Cbrt(0.4122214708f * c.r + 0.5363325363f * c.g + 0.0514459929f * c.b);
            float m = Cbrt(0.2119034982f * c.r + 0.6806995451f * c.g + 0.1073969566f * c.b);
            float s = Cbrt(0.0883024619f * c.r + 0.2817188376f * c.g + 0.6299787005f * c.b);
            return new Vector3(
                0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s,
                (1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s) * 1.25f,
                (0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s) * 1.25f);
        }

        static float Cbrt(float v) => Mathf.Pow(Mathf.Max(0f, v), 1f / 3f);

        class DotPass : ScriptableRenderPass
        {
            public Material Material;

            public DotPass() => requiresIntermediateTexture = true;

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var resources = frame.Get<UniversalResourceData>();
                if (Material == null || resources.isActiveTargetBackBuffer) return;
                var source = resources.activeColorTexture;
                var desc = graph.GetTextureDesc(source);
                desc.name = "CellGame Dots";
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                desc.depthBufferBits = DepthBits.None;
                var target = graph.CreateTexture(desc);
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, target, Material, 0), "CellGame Dots");
                resources.cameraColor = target;
            }
        }
    }
}
