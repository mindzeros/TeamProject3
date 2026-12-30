using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 먹이 하나. 등급은 크기와 겉모습으로, 능력은 막 안에서 벌어지는 장면으로 보여 준다.
    /// 마우스를 올린 먹이만 살아 움직이고, 나머지는 한 번 그린 그림을 그대로 둔다.
    /// </summary>
    [RequireComponent(typeof(DotPicture))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class PreyPicture : MonoBehaviour, ICanvasRaycastFilter
    {
        static int _frame;
        static float _spent;

        [Tooltip("장면이 없는 능력일 때만 보이는 아이콘")] [SerializeField] Image fallback;
        [Tooltip("누를 수 없고 보기만 하는 것이면 켠다. 막이 뼈 색이 된다")] [SerializeField] bool still;
        [Tooltip("넓은 막 안에 들어 있어서 제 막은 그리지 않는다")] [SerializeField] bool bare;

        DotPicture _picture;
        string _key;
        TechType _tech;
        CellLook _me, _cell;
        int _count;
        float _hot, _time, _wait, _scale = 1f;
        bool _dirty, _dead, _shown;

        /// <summary>Asleep은 아직 열지 않은 것이다. 장면까지 어둡게 한다.</summary>
        public enum Mood { Plain, Asleep }

        Mood _mood;
        public Mood Look { set { if (_mood == value) return; _mood = value; _dirty = true; } }

        public Grade Grade { get; private set; }
        public float Radius { get; private set; } = 25f;
        /// <summary>마우스를 올렸는지.</summary>
        public bool Hot { get; set; }
        /// <summary>움직이지는 않고 밝혀만 둔 상태. 여러 개 중 고른 것에 쓴다.</summary>
        public bool Lit { get; set; }
        /// <summary>부푼 정도 0~1.</summary>
        public float Swell => _hot;

        /// <summary>삼켜지거나 태어날 때의 크기. 도트가 깨지지 않게 늘리지 않고 새로 그린다.</summary>
        public float Scale
        {
            get => _scale;
            set { if (Mathf.Approximately(_scale, value)) return; _scale = value; _dirty = true; _wait = 0f; }
        }

        DotPicture Picture => _picture != null ? _picture : _picture = GetComponent<DotPicture>();
        public RectTransform Rect => (RectTransform)transform;

        /// <summary>성장 노드.</summary>
        public void Show(NodePick pick, TechTreeData mine, float radius) =>
            Show(AbilityScene.KeyOf(pick.node, GameFlow.Instance.Database), pick.node.icon, NodePick.Look, mine, AbilityScene.CountOf(pick.stats, null), radius);

        public void Show(DnaData dna, float radius)
        {
            var run = GameFlow.Instance.Run;
            Show(AbilityScene.KeyOf(dna), dna.icon, dna.grade, run != null ? run.tech : null, AbilityScene.CountOf(dna.stats, dna.abilities), radius);
        }

        /// <summary>노드나 DNA가 아닌 것의 장면. 연구와 뽑기권에 쓴다.</summary>
        /// <param name="scene">AbilityScene의 이름표. 없는 장면이면 아이콘만 든다</param>
        public void Show(string scene, Sprite icon, Grade grade, float radius) => Show(scene, icon, grade, null, 0, radius);

        /// <summary>세포가 통째로 든 막. 시작 노드에 쓴다.</summary>
        public void Show(CellLook cell, float radius)
        {
            Show(null, null, Grade.C, null, 0, radius);
            _cell = cell;
        }

        void Show(string key, Sprite icon, Grade grade, TechTreeData mine, int count, float radius)
        {
            bool scene = AbilityScene.Has(key);
            _key = scene ? key : null;
            _cell = null;
            _tech = mine != null ? mine.type : TechType.Zombie;
            _me = mine != null ? mine.look : null;
            _count = count;
            Grade = grade;
            Radius = radius;
            if (fallback != null)
            {
                fallback.gameObject.SetActive(!scene && icon != null);
                fallback.sprite = icon;
            }
            int half = Mathf.CeilToInt(Flesh.ReachOf(grade, radius) * 1.07f) + 3;
            Rect.sizeDelta = new Vector2(half * 2, half * 2);
            _scale = 1f;
            _hot = 0f;
            _dirty = true;
            _wait = 0f;
            _shown = false;
            Picture.enabled = false;
        }

        /// <summary>아직 먹을 수 없으면 막에서 핏기가 빠진다.</summary>
        public void SetDead(bool dead) { if (_dead == dead) return; _dead = dead; _dirty = true; }

        /// <summary>그림 칸의 네모 귀퉁이는 눌리지 않게 한다.</summary>
        public bool IsRaycastLocationValid(Vector2 screen, Camera eye)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, screen, eye, out var at)) return false;
            return at.magnitude < Radius + 7f || at.y < -Radius;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float to = (Hot || Lit) && !_dead ? 1f : 0f;
            if (!Mathf.Approximately(_hot, to)) { _hot = Mathf.MoveTowards(Mathf.Lerp(_hot, to, 1f - Mathf.Exp(-16f * dt)), to, dt); _dirty = true; }
            if (Hot && _hot > 0.4f) { _time += dt; _dirty = true; }
            _wait -= dt;
            if (!_dirty || _wait > 0f || _shown && Picture.canvasRenderer.cull) return;

            // 목록이 한꺼번에 열려도 멈칫하지 않게 한 프레임에 그리는 양을 나눈다
            if (_frame != Time.frameCount) { _frame = Time.frameCount; _spent = 0f; }
            if (_spent > 0.008f) return;
            float start = Time.realtimeSinceStartup;
            Paint();
            _spent += Time.realtimeSinceStartup - start;
        }

        void Paint()
        {
            _dirty = false;
            // 큰 먹이는 그릴 도트가 많으므로 조금 드문드문 그린다
            _wait = _scale < 1f ? 0f : Radius > 60f ? 1f / 20f : 1f / 30f;
            _shown = true;
            Picture.enabled = true;
            var c = Picture.Begin();
            float r = Radius * _scale;
            if (r > 2f)
            {
                float inner;
                if (bare) inner = r;
                else if (_dead)
                {
                    float thick = Mathf.Max(1.5f, r * 0.08f);
                    Flesh.Body(c, 0f, 0f, r, Grade, Flesh.Dead(thick, r * 0.3f), 0.3f, (int)Grade * 2);
                    inner = r - thick - 1f;
                }
                else if (_mood == Mood.Asleep)
                {
                    float size = r * (1f + _hot * 0.07f), thick = Mathf.Max(1.5f, size * 0.12f), depth = size * 0.3f;
                    Flesh.Body(c, 0f, 0f, size, Grade, Flesh.Asleep(thick, depth, _hot > 0.4f), 0.3f);
                    inner = size - thick - 1f;
                }
                else inner = Flesh.PreyBody(c, 0f, 0f, Grade, r, _hot, _time, still);
                c.Clip(0f, 0f, inner);
                if (_key != null) AbilityScene.Draw(c, _key, GameFlow.Instance.Database.sceneCast, _me, _tech, _count, 0f, 0f, inner * (Grade == Grade.S ? 0.92f : 0.96f), _time, Hot && _hot > 0.4f);
                else if (_cell != null) CellSprite.Draw(c, _cell, 0f, 0f, inner * 0.72f, new CellSprite.Pose { time = 0.6f + _time });
                c.Unclip();
                if (_mood == Mood.Asleep) c.Dusk(0f, 0f, inner);
            }
            Picture.End();
        }
    }
}
