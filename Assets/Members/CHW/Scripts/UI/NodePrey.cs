using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 성장 화면에서 고르는 먹이 하나. 넓은 막 안에 장면, 이름, 효과가 늘 같은 자리에 놓여서 옆의 것과 바로 견줄 수 있다.
    /// 누르면 내 세포가 삼킨다.
    /// </summary>
    [RequireComponent(typeof(SacPicture))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class NodePrey : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        /// <summary>능력치 하나만 올려 주는 노드. 수치를 크게 적을 수 있다.</summary>
        static readonly Regex Single = new Regex(@"^([^<\n]+) (<color=#\w+>[+\-][^<]+</color>)$");

        [Tooltip("막 안의 장면")] [SerializeField] PreyPicture picture;
        [SerializeField] RectTransform words;
        [SerializeField] Text nameText;
        [Tooltip("능력치 하나만 오를 때 크게 적는 수치")] [SerializeField] Text figureText;
        [Tooltip("그 능력치의 이름")] [SerializeField] Text statText;
        [SerializeField] Text effectText;
        [Tooltip("시작 노드의 핵심 수치. 왼쪽에 이름, 오른쪽에 값")] [SerializeField] Text[] rowNames;
        [SerializeField] Text[] rowValues;
        [Tooltip("시작 노드와 잘 맞는 DNA 중 이미 가진 것")] [SerializeField] DotPicture match;
        [Tooltip("막 가운데에서 장면까지의 높이 (도트)")] [SerializeField] float sceneUp = 48f;
        [Tooltip("장면의 반지름 (도트)")] [SerializeField] float sceneRadius = 48f;

        SacPicture _sac;
        Action<NodePrey> _click;
        Vector2 _home;

        public TechTreeData Tech { get; private set; }
        public NodePick Pick { get; private set; }
        public SacPicture Sac => _sac != null ? _sac : _sac = GetComponent<SacPicture>();
        /// <summary>왼쪽 위를 0으로 본 자리 (도트, 아래가 +y).</summary>
        public Vector2 At => new Vector2(Sac.Rect.anchoredPosition.x, -Sac.Rect.anchoredPosition.y);
        public bool Inside { get; private set; }
        /// <summary>아직 연구에서 열지 않은 시작 노드.</summary>
        public bool Locked { get; private set; }

        /// <param name="locked">연구에서 열기 전이면 누구인지 짐작만 되게 어둡게 하고, 수치 대신 여는 곳을 적는다</param>
        public void BindStart(TechTreeData tech, RunState run, bool can, bool locked, Vector2 half, Action<NodePrey> click)
        {
            Locked = locked;
            can &= !locked;
            Tech = tech;
            Pick = null;
            _click = click;
            Sac.Show(half, Grade.C, transform.GetSiblingIndex() * 2.1f);
            picture.Show(tech.look, sceneRadius - 3f);
            picture.Look = locked ? PreyPicture.Mood.Asleep : PreyPicture.Mood.Plain;
            Write(tech.displayName, locked ? "연구에서 해금" : "", can, half.x * 2f - 26f, 24f);
            picture.Rect.anchoredPosition = new Vector2(0f, sceneUp + 6f);
            ShowFigures(locked ? null : tech, can, half.x - 10f);
            if (locked) { ShowMatch(null); return; }
            var list = run.dna.FindAll(d => d.recommended == tech.type);
            list.Sort((a, b) => b.grade.CompareTo(a.grade));
            ShowMatch(list);
        }

        public void BindNode(NodePick pick, TechTreeData tech, bool can, Vector2 half, Action<NodePrey> click)
        {
            Locked = false;
            Tech = tech;
            Pick = pick;
            _click = click;
            Sac.Show(half, NodePick.Look, transform.GetSiblingIndex() * 2.1f);
            picture.Show(pick, tech, sceneRadius);
            picture.Look = PreyPicture.Mood.Plain;
            Write(pick.Title, StatText.Describe(pick.node.description, pick.stats), can, Sac.Half.x * 2f - 30f, 5f);
            ShowFigures(null, can, 0f);
            ShowMatch(null);
        }

        /// <param name="up">글이 길어도 막에 닿지 않게 올려 적는 높이</param>
        void Write(string title, string effect, bool can, float width, float up)
        {
            Sac.Dead = !can;
            picture.SetDead(!can);
            picture.Scale = 1f;
            picture.Rect.anchoredPosition = new Vector2(0f, sceneUp);
            words.gameObject.SetActive(true);
            words.anchoredPosition = new Vector2(0f, up);

            nameText.text = title;
            nameText.color = Palette.Dots[can ? 7 : 5];
            nameText.fontSize = 24;
            if (nameText.preferredWidth > width + 4f) nameText.fontSize = 20;

            // 먹을 수 없을 때는 수치 색까지 빼서 한눈에 구별된다
            var single = Single.Match(effect);
            figureText.enabled = statText.enabled = single.Success;
            effectText.enabled = !single.Success;
            if (single.Success)
            {
                figureText.text = can ? single.Groups[2].Value : DotText.Plain(single.Groups[2].Value);
                figureText.color = Palette.Dots[4];
                statText.text = single.Groups[1].Value;
                statText.color = Palette.Dots[can ? 6 : 4];
                return;
            }
            effectText.color = Palette.Dots[can ? 6 : 4];
            int lines = effectText.Fit(can ? effect : DotText.Plain(effect), width);
            effectText.rectTransform.sizeDelta = new Vector2(width, lines * 15f);
        }

        /// <param name="reach">막 가운데에서 글이 닿아도 되는 데까지의 거리</param>
        void ShowFigures(TechTreeData tech, bool can, float reach)
        {
            var player = CellWorld.Instance.Player;
            var config = GameFlow.Instance.Database.config;
            float edge = 54f;
            for (int i = 0; i < rowNames.Length; i++)
            {
                bool on = tech != null && i < tech.figures.Count;
                rowNames[i].enabled = rowValues[i].enabled = on;
                if (!on) continue;
                rowNames[i].text = tech.figures[i].label;
                rowNames[i].color = Palette.Dots[can ? 5 : 4];
                rowValues[i].text = tech.ValueOf(tech.figures[i], config, player.Cells.Count > 0 ? player.TotalSize : config.startSize);
                rowValues[i].color = Palette.Dots[!can ? 4 : tech.figures[i].loss ? 11 : 18];
                edge = Mathf.Max(edge, Mathf.Ceil((DotText.WidthOf(rowNames[i], rowNames[i].text) + DotText.WidthOf(rowValues[i], rowValues[i].text)) * 0.5f) + 4f);
            }
            // 이름과 값이 맞닿을 만큼 길면 줄을 양옆으로 넓힌다
            edge = Mathf.Min(edge, reach);
            for (int i = 0; tech != null && i < rowNames.Length; i++)
            {
                rowNames[i].rectTransform.anchoredPosition = new Vector2(-edge, rowNames[i].rectTransform.anchoredPosition.y);
                rowValues[i].rectTransform.anchoredPosition = new Vector2(edge, rowValues[i].rectTransform.anchoredPosition.y);
            }
        }

        void ShowMatch(List<DnaData> list)
        {
            int n = list != null ? Mathf.Min(5, list.Count) : 0;
            match.gameObject.SetActive(n > 0);
            if (n == 0) return;
            var c = match.Begin();
            var cast = GameFlow.Instance.Database.sceneCast;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) * 0.5f) * 22f, inner = Flesh.PreyBody(c, x, 0f, Grade.C, 9f, 0f, 0f, true);
                c.Clip(x, 0f, inner + 0.6f);
                AbilityScene.Draw(c, AbilityScene.KeyOf(list[i]), cast, Tech.look, Tech.type, 0, x, 0f, inner, 0f, false);
                c.Unclip();
            }
            match.End();
        }

        // ───────────────────────── 움직임 ─────────────────────────

        public void Place(Vector2 at)
        {
            _home = new Vector2(Mathf.Round(at.x), -Mathf.Round(at.y));
            Sac.Rect.DOKill();
            Sac.Rect.anchoredPosition = _home;
        }

        /// <summary>오른쪽에서 흘러 들어온다.</summary>
        public void DriftIn(float delay)
        {
            Sac.Rect.anchoredPosition = _home + new Vector2(660f, 0f);
            Sac.Rect.DOAnchorPos(_home, 0.34f).SetEase(Ease.OutCubic).SetDelay(delay).SetUpdate(true).OnStart(() => Feel.Instance.Ui(FeelEvent.UiHover, 1.1f + delay));
        }

        /// <summary>먹히지 않은 먹이는 오른쪽으로 달아난다.</summary>
        public void DriftOut()
        {
            Leave();
            Sac.Rect.DOKill();
            Sac.Rect.DOAnchorPos(_home + new Vector2(660f, 0f), 0.4f).SetEase(Ease.InQuad).SetUpdate(true);
        }

        /// <summary>내 세포 속으로 빨려 들어가며 작아진다.</summary>
        public void Swallowed(Vector2 mouth, float seconds)
        {
            Leave();
            words.gameObject.SetActive(false);
            transform.SetAsLastSibling();
            Sac.Rect.DOKill();
            Sac.Rect.DOAnchorPos(new Vector2(mouth.x, -mouth.y), seconds).SetEase(Ease.InCubic).SetDelay(0.1f).SetUpdate(true);
            DOVirtual.Float(1f, 0.08f, seconds, v =>
            {
                Sac.Scale = picture.Scale = v;
                picture.Rect.anchoredPosition = new Vector2(0f, Mathf.Round(sceneUp * v));
            }).SetEase(Ease.InCubic).SetDelay(0.1f).SetUpdate(true).SetTarget(Sac.Rect);
        }

        /// <summary>아직 고르지 않았다는 걸 알려 줄 때 톡 튄다.</summary>
        public void Call(float delay) => DOVirtual.DelayedCall(delay, () => { if (isActiveAndEnabled) words.Hop(6f); }).SetLink(gameObject);

        public void Refuse() => words.Refuse();

        void OnDisable()
        {
            Sac.Rect.DOKill();
            Leave();
        }

        // ───────────────────────── 마우스 ─────────────────────────

        void Leave() => Inside = Sac.Hot = picture.Hot = false;

        public void OnPointerEnter(PointerEventData e)
        {
            Inside = Sac.Hot = picture.Hot = true;
            Feel.Instance.Ui(FeelEvent.UiHover);
        }

        public void OnPointerExit(PointerEventData e) => Leave();
        public void OnPointerClick(PointerEventData e) => _click?.Invoke(this);
    }
}
