using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>맵 고르기 왼쪽의 막 하나. 그 맵의 조직이 그대로 차 있고, 보스와 맵 이름, 위험도가 들어 있다. 누르면 그 맵으로 간다.</summary>
    public class StageRegion : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, ICanvasRaycastFilter
    {
        const float Square = 4.6f;

        [SerializeField] TissueGraphic tissue;
        [Tooltip("조직 위에 얹는 막. 막 바깥은 검게 가린다")] [SerializeField] DotPicture wall;
        [SerializeField] CellPortrait boss;
        [SerializeField] Text nameText;
        [Tooltip("막의 크기 (도트)")] [SerializeField] Vector2 body = new Vector2(236f, 86f);
        [Tooltip("보고 있는 맵일 때 커지는 만큼")] [SerializeField] Vector2 swell = new Vector2(16f, 6f);

        Action<StageRegion> _look, _take;
        float _hot, _phase;
        bool _chosen, _dirty;

        public StageData Stage { get; private set; }
        RectTransform Rect => (RectTransform)transform;
        Vector2 Size => body + swell * _hot;

        /// <summary>오른쪽에 크게 보이고 있는 맵인지.</summary>
        public bool Chosen { set { if (_chosen == value) return; _chosen = value; _dirty = true; } }

        public void Bind(StageData stage, float y, Action<StageRegion> look, Action<StageRegion> take)
        {
            Stage = stage;
            _look = look;
            _take = take;
            _hot = 0f;
            _phase = transform.GetSiblingIndex() * 1.9f;
            _chosen = false;
            Rect.anchoredPosition = new Vector2(Rect.anchoredPosition.x, -y);
            tissue.Show(stage);
            boss.Show(stage.boss != null ? stage.boss.look : null);
            boss.Alive = false;
            nameText.text = stage.displayName;
            Paint();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime, to = _chosen ? 1f : 0f;
            boss.Alive = _chosen;
            if (_chosen) tissue.Stir(0, dt, 0f);
            if (!Mathf.Approximately(_hot, to)) { _hot = Mathf.MoveTowards(Mathf.Lerp(_hot, to, 1f - Mathf.Exp(-18f * dt)), to, dt); _dirty = true; }
            if (_dirty) Paint();
        }

        /// <summary>막의 왼쪽 끝은 늘 같은 자리에 있고 오른쪽으로만 커진다.</summary>
        float Middle(float left) => left + 6f + Size.x * 0.5f;

        void Paint()
        {
            _dirty = false;
            var c = wall.Begin();
            Vector2 half = Size * 0.5f;
            float x = Middle(c.Left);
            var skin = Flesh.Prey(4f, 0f, _chosen);
            skin.fill = DotCanvas.None;
            skin.shade = -1;
            c.Rect(c.Left, c.Top, c.Width, c.Height, 0);
            Flesh.Sac(c, x, 0f, half.x, half.y, Grade.C, skin, 0.6f, _phase, 1f, false, Square);

            // 보스와 이름 뒤만 어둡게 누른다. 막과 바깥은 건드리지 않는다
            float edge = nameText.rectTransform.anchoredPosition.x + Mathf.Max(62f, Mathf.Ceil(nameText.preferredWidth)) + c.Left;
            for (int j = c.Top; j <= c.Bottom; j++)
                for (int i = c.Left; i <= c.Right; i++)
                {
                    int at = (j - c.Top) * c.Width + i - c.Left;
                    if (c.Dots[at] == DotCanvas.None && 1f - (i - edge) / 34f > DotCanvas.Gate(i, j)) c.Dots[at] = 0;
                }
            FleshSigns.Danger(c, c.Left + nameText.rectTransform.anchoredPosition.x + 7f, 24f, Stage.danger);
            wall.End();
        }

        public bool IsRaycastLocationValid(Vector2 screen, Camera eye)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, screen, eye, out var at)) return false;
            return Flesh.InSac(at.x - Middle(Rect.rect.xMin), at.y - Rect.rect.center.y, Size.x * 0.5f, Size.y * 0.5f, Square) < 1f;
        }

        public void OnPointerEnter(PointerEventData e) => _look?.Invoke(this);
        public void OnPointerClick(PointerEventData e) => _take?.Invoke(this);
    }
}
