using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 내 세포. 정비 화면에서는 왼쪽 아래에 작게 있고 지금까지 삼킨 노드가 그 옆에 늘어선다. 몸에 마우스를 올리면 그 세포의 고유 능력이 나온다.
    /// 결과 화면에서는 크게 나오고 삼킨 노드가 배 속에 보인다.
    /// </summary>
    public class MyCell : MonoBehaviour, IPointerExitHandler, IPointerMoveHandler, ICanvasRaycastFilter
    {
        const float Golden = 2.39996f;
        /// <summary>마우스가 올라간 것. 0부터는 삼킨 노드의 순서다.</summary>
        const int Nothing = -1, Body = -2;

        [SerializeField] CellPortrait portrait;
        [Tooltip("배 속의 먹이")] [SerializeField] DotPicture belly;
        [Tooltip("큰 세포 둘레의 다른 세포들")] [SerializeField] DotPicture others;
        [SerializeField] Text sizeText;
        [SerializeField] DotPicture countSign;
        [SerializeField] Text countText;
        [Tooltip("설명 쪽지가 붙는 자리")] [SerializeField] RectTransform pin;
        [Tooltip("큰 세포의 반지름 (도트)")] [SerializeField] float radius = 82f;
        [Tooltip("켜면 삼킨 것이 배 속이 아니라 옆에 늘어선다")] [SerializeField] bool beside;
        [Tooltip("옆에 늘어설 때의 오른쪽 끝. 내 세포 가운데가 0이다")] [SerializeField] float room = 440f;

        struct Food { public Vector2 at; public float r; public NodePick pick; }

        readonly List<Food> _food = new List<Food>();
        int _over = Nothing;

        RunState Run => GameFlow.Instance.Run;
        PlayerController Player => CellWorld.Instance.Player;
        RectTransform Rect => (RectTransform)transform;

        void Awake() { if (beside) portrait.raycastTarget = true; }

        /// <summary>왼쪽 위를 0으로 본 자리 (도트, 아래가 +y).</summary>
        public Vector2 Center => new Vector2(Rect.anchoredPosition.x, -Rect.anchoredPosition.y);
        /// <summary>쪽지를 띄우지 않을 때 (먹이를 삼키는 중).</summary>
        public bool Busy { get; set; }

        /// <summary>삼킨 것을 보일지. DNA 쪽에서는 치운다.</summary>
        public bool ShowFood { set { belly.enabled = value; if (!value) Forget(); } }

        /// <summary>판이 끝난 뒤의 내 세포. 삼킨 것과 가장 컸을 때의 크기가 남는다.</summary>
        /// <param name="alive">false면 핏기가 빠져 있다</param>
        public void Remember(int size, bool alive)
        {
            Dress();
            portrait.color = alive ? Color.white : (Color)Palette.Dots[4];
            belly.color = alive ? Color.white : (Color)Palette.Dots[5];
            others.Begin();
            others.End();
            sizeText.text = size.ToString();
            countSign.gameObject.SetActive(false);
            countText.text = "";
        }

        void Dress()
        {
            portrait.Show(Player.Look);
            portrait.Rim(Palette.Dots[23]);
            if (!beside) DrawBelly();
        }

        public void Refresh()
        {
            Dress();
            if (!beside) DrawOthers();
            sizeText.text = Mathf.RoundToInt(Player.TotalSize).ToString();
            bool many = Player.Cells.Count > 1;
            countSign.gameObject.SetActive(many);
            countText.text = !many ? "" : Player.UnlimitedCells ? Player.Cells.Count.ToString() : Player.Cells.Count + "/" + Player.MaxCells;
            if (many)
            {
                var c = countSign.Begin();
                FleshSigns.Cells(c, 0f, 0f);
                countSign.End();
                countSign.rectTransform.anchoredPosition = new Vector2(sizeText.rectTransform.anchoredPosition.x + Mathf.Ceil(sizeText.preferredWidth) + 16f, countSign.rectTransform.anchoredPosition.y);
                countText.rectTransform.anchoredPosition = new Vector2(countSign.rectTransform.anchoredPosition.x + 14f, countText.rectTransform.anchoredPosition.y);
            }
            if (!beside) return;
            var last = many ? countText : sizeText;
            DrawRow(last.rectTransform.anchoredPosition.x + Mathf.Ceil(last.preferredWidth) + 22f);
        }

        /// <summary>몸을 이 자리 쪽으로 늘인다.</summary>
        public void Lean(Vector2 target, float amount)
        {
            Vector2 d = target - Center;
            d.y = -d.y;
            portrait.Bulge(d.sqrMagnitude > 1f ? d.normalized * amount : Vector2.zero);
        }

        /// <summary>꿀꺽. 삼킨 순간 한 번 부푼다.</summary>
        public void Gulp()
        {
            var t = portrait.rectTransform;
            t.DOKill(true);
            t.DOPunchScale(Vector3.one * 0.12f, 0.4f, 5).SetUpdate(true);
        }

        // ───────────────────────── 배 속 ─────────────────────────

        void DrawBelly()
        {
            _food.Clear();
            var c = belly.Begin();
            int n = Run.picked.Count;
            // 많이 삼킬수록 촘촘해진다
            float gap = n <= 7 ? 26f : n <= 18 ? 19f : n <= 34 ? 14.5f : 11.5f, size = gap / 26f;
            for (int i = 0; i < n; i++)
            {
                var pick = Run.picked[i];
                float a = i * Golden + 2f, d = Mathf.Sqrt(i + 0.35f) * gap;
                var at = new Vector2(8f + Mathf.Cos(a) * d, 6f + Mathf.Sin(a) * d * 0.92f);
                float r = Mathf.Max(4f, 13f * size);
                if (at.magnitude > radius - r - 6f) at = at.normalized * (radius - r - 6f);
                _food.Add(new Food { at = at, r = r, pick = pick });
                Vesicle(c, at.x, at.y, r, pick);
            }
            belly.End();
        }

        void Vesicle(DotCanvas c, float x, float y, float r, NodePick pick)
        {
            c.Disc(x, y, r + 1.4f, 20);
            Flesh.Round(c, x, y, r, Flesh.Mine(Mathf.Min(1.5f, r * 0.2f)));
            c.Clip(x, y, r - 2f);
            AbilityScene.Draw(c, AbilityScene.KeyOf(pick.node, GameFlow.Instance.Database), GameFlow.Instance.Database.sceneCast, Run.tech.look, Run.tech.type, 0, x, y, r * 0.95f, 0f, false);
            c.Unclip();
        }

        /// <summary>삼킨 순서대로 늘어놓는다. 많아지면 줄을 늘리고 작게 그린다.</summary>
        void DrawRow(float start)
        {
            _food.Clear();
            var c = belly.Begin();
            float shift = belly.rectTransform.anchoredPosition.x, gap = 28f;
            int n = Run.picked.Count, rows = 1;
            while (rows < 4 && Mathf.Ceil(n / (float)rows) * gap > room - start) { rows++; gap = rows == 2 ? 21f : rows == 3 ? 16f : 12f; }
            float r = gap * 0.5f - (rows == 1 ? 3f : 1.5f);
            for (int i = 0; i < n; i++)
            {
                var at = new Vector2(start + r + i / rows * gap, (i % rows - (rows - 1) * 0.5f) * gap);
                _food.Add(new Food { at = at, r = r, pick = Run.picked[i] });
                Vesicle(c, at.x - shift, at.y, r, Run.picked[i]);
            }
            belly.End();
        }

        /// <summary>큰 세포를 뺀 나머지. 큰 것부터 둘레의 위쪽에 붙는다.</summary>
        void DrawOthers()
        {
            var sizes = new List<float>();
            foreach (var cell in Player.Cells) sizes.Add(cell.Size);
            sizes.Sort((a, b) => b.CompareTo(a));
            var c = others.Begin();
            float angle = -1.95f;
            for (int i = 1; i < sizes.Count; i++)
            {
                float r = Mathf.Clamp(26f * Mathf.Sqrt(sizes[i] / Mathf.Max(1f, sizes[0])), 6f, 24f), step = r / (radius + r) * 1.05f;
                angle += step;
                if (angle > 0.35f) break;
                float d = radius + r * 0.72f;
                CellSprite.Draw(c, Player.Look, Mathf.Cos(angle) * d, Mathf.Sin(angle) * d, r, new CellSprite.Pose { time = i * 0.7f, phase = i, rim = 23 });
                angle += step;
            }
            others.End();
        }

        // ───────────────────────── 설명 ─────────────────────────

        public bool IsRaycastLocationValid(Vector2 screen, Camera eye)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, screen, eye, out var at)) return false;
            if (!beside) return at.magnitude < radius;
            at.y = -at.y;
            return OnBody(at) || belly.enabled && _food.Exists(f => (f.at - at).magnitude < f.r + 3f);
        }

        /// <summary>정비 화면의 내 몸 위인지. 시작 노드를 고르기 전에는 아직 고유 능력이 없다.</summary>
        bool OnBody(Vector2 at) => beside && Run != null && Run.tech != null && at.magnitude < radius;

        /// <summary>고른 세포가 처음부터 가진 능력. 시작 노드를 고를 때 본 것과 같은 말, 같은 색으로 적는다.</summary>
        string Core()
        {
            var config = GameFlow.Instance.Database.config;
            var sb = new System.Text.StringBuilder();
            foreach (var figure in Run.tech.figures)
            {
                if (sb.Length > 0) sb.Append('\n');
                string hex = ColorUtility.ToHtmlStringRGB(figure.loss ? (Color)Palette.Dots[11] : Palette.Figure);
                sb.Append(figure.label).Append(" <color=#").Append(hex).Append('>').Append(Run.tech.ValueOf(figure, config, Player.TotalSize)).Append("</color>");
            }
            return sb.ToString();
        }

        public void OnPointerMove(PointerEventData e)
        {
            if (Busy || Run == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, e.position, e.enterEventCamera, out var at)) return;
            at.y = -at.y;
            int over = OnBody(at) ? Body : Nothing;
            float near = 3f;
            for (int i = 0; over != Body && (belly.enabled || !beside) && i < _food.Count; i++) { float d = (_food[i].at - at).magnitude - _food[i].r; if (d < near) { near = d; over = i; } }
            if (over == _over) return;
            Forget();
            _over = over;
            if (over == Nothing) return;
            Feel.Instance.Ui(FeelEvent.UiHover);
            if (over == Body)
            {
                pin.anchoredPosition = Vector2.zero;
                pin.sizeDelta = Vector2.one * Mathf.Round(radius * 2f + 4f);
                InfoTip.Instance.Show(pin, Run.tech.displayName + " 고유 능력", Core(), true);
                return;
            }
            var f = _food[over];
            pin.anchoredPosition = new Vector2(Mathf.Round(f.at.x), -Mathf.Round(f.at.y));
            pin.sizeDelta = Vector2.one * Mathf.Round(f.r * 2f + 4f);
            InfoTip.Instance.Show(pin, f.pick.Title, StatText.Describe(f.pick.node.description, f.pick.stats), true);
        }

        public void OnPointerExit(PointerEventData e) => Forget();
        void OnDisable() => Forget();

        void Forget()
        {
            if (_over == Nothing) return;
            _over = Nothing;
            if (InfoTip.Instance != null) InfoTip.Instance.Hide(pin);
        }
    }
}
