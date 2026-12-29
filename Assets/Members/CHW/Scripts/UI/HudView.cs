using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>전투 중 화면. 그림과 숫자만 둔다. 숫자가 바뀌면 그 자리가 톡 튄다.</summary>
    public class HudView : UiScreen
    {
        [Header("위 가운데")]
        [SerializeField] GameObject timerGroup;
        [SerializeField] Text timerText;
        [SerializeField] Image timerFill;
        [Tooltip("이 맵의 라운드 수만큼 생기는 점")] [SerializeField] RectTransform roundRoot;
        [SerializeField] Image roundPrefab;

        [Header("왼쪽 위")]
        [SerializeField] CellPortrait portrait;
        [SerializeField] Text sizeText;
        [Tooltip("최대 크기가 정해진 서큐버스만, 크기 숫자 바로 뒤에 작게 붙는다")] [SerializeField] Text limitText;
        [SerializeField] Text cellText;
        [SerializeField] Image xpFill;
        [SerializeField] Text pointText;

        [Header("대쉬")]
        [Tooltip("평소에는 대기시간, 누르고 있을 때는 모은 힘을 보여 준다")] [SerializeField] Image dashFill;

        [Tooltip("이어서 쓸 수 있는 대쉬 횟수. 둘 이상일 때만 보인다")] [SerializeField] RectTransform dashPipRoot;

        [Header("거대 적")]
        [Tooltip("등장할 때 위에서 내려오는 쪽지")] [SerializeField] RectTransform giantNote;
        [SerializeField] CellPortrait giantPortrait;
        [SerializeField] Text giantName;
        [Tooltip("화면 밖에 있을 때 그쪽 가장자리에 붙는 화살표")] [SerializeField] RectTransform giantArrow;

        [Header("오른쪽 위")]
        [SerializeField] Text ticketText;

        [Header("보스")]
        [SerializeField] GameObject bossGroup;
        [SerializeField] Text bossName;
        [SerializeField] Text bossCount;
        [SerializeField] Image bossFill;
        [SerializeField] Image bossGhost;
        [Tooltip("보스 체력 줄 위에서 내 크기를 가리키는 표시. 줄이 여기까지 줄면 먹을 수 있다")] [SerializeField] RectTransform mySizeMarker;

        [Header("아래")]
        [SerializeField] GameObject splitHint;
        [SerializeField] GameObject mergeHint;
        [SerializeField] GameObject dashHint;
        [SerializeField] GameObject throwHint;

        readonly List<Image> _rounds = new List<Image>(), _dashPips = new List<Image>();
        int _lastPoints = -1, _lastTickets = -1, _lastSecond = -1, _lastCells = -1;
        float _shownSize, _ghost = 1f;

        protected override void OnShow()
        {
            _lastPoints = _lastTickets = _lastSecond = _lastCells = -1;
            _ghost = 1f;
            var group = GetComponent<CanvasGroup>();
            group.DOKill();
            group.alpha = 1f;
            giantNote.DOKill();
            giantNote.gameObject.SetActive(false);
            giantArrow.gameObject.SetActive(false);
        }

        /// <summary>보스가 등장하는 동안 비켜 준다.</summary>
        public void StepAside(float seconds)
        {
            var group = GetComponent<CanvasGroup>();
            group.DOKill();
            group.alpha = 0f;
            group.DOFade(1f, 0.25f).SetDelay(seconds).SetUpdate(true);
        }

        /// <summary>거대 적이 나타났다고 알린다.</summary>
        public void Announce(EnemyCell giant)
        {
            giantPortrait.Show(giant.Data.look);
            giantName.text = giant.Data.displayName;
            giantNote.gameObject.SetActive(true);
            giantNote.DOKill();
            giantNote.anchoredPosition = new Vector2(0f, 40f);
            DOTween.Sequence().SetTarget(giantNote).SetUpdate(true)
                .Append(giantNote.DOAnchorPosY(-58f, 0.3f).SetEase(Ease.OutBack))
                .AppendInterval(1.9f)
                .Append(giantNote.DOAnchorPosY(40f, 0.22f).SetEase(Ease.InCubic))
                .OnComplete(() => giantNote.gameObject.SetActive(false));
        }

        /// <summary>화면 밖에 있는 거대 적의 방향.</summary>
        void UpdateGiantArrow(CellWorld world)
        {
            EnemyCell giant = null;
            foreach (var e in world.Enemies) if (e.Alive && e.Giant) { giant = e; break; }
            var cam = CameraRig.Instance;
            bool show = giant != null && !giant.OnScreen;
            if (giantArrow.gameObject.activeSelf != show) giantArrow.gameObject.SetActive(show);
            if (!show) return;
            Vector2 dir = (giant.Position - cam.Position).normalized;
            Vector2 half = ((RectTransform)transform).rect.size * 0.5f - new Vector2(16f, 16f);
            float t = Mathf.Min(half.x / Mathf.Max(0.001f, Mathf.Abs(dir.x)), half.y / Mathf.Max(0.001f, Mathf.Abs(dir.y)));
            float push = Mathf.Repeat(Time.unscaledTime * 2.5f, 1f) < 0.5f ? 0f : -4f;
            giantArrow.anchoredPosition = dir * (t + push);
            giantArrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
        }

        void Update()
        {
            var flow = GameFlow.Instance;
            var run = flow.Run;
            var world = CellWorld.Instance;
            if (run == null) return;
            var player = world.Player;
            float dt = Time.unscaledDeltaTime;

            portrait.Show(player.Look);
            _shownSize = Mathf.Lerp(_shownSize, player.TotalSize, 1f - Mathf.Exp(-10f * dt));
            sizeText.text = Mathf.RoundToInt(_shownSize).ToString();
            limitText.enabled = player.SizeLimit > 0f;
            if (limitText.enabled)
            {
                limitText.text = "/" + Mathf.RoundToInt(player.SizeLimit);
                var at = limitText.rectTransform.anchoredPosition;
                at.x = sizeText.rectTransform.anchoredPosition.x + Mathf.Ceil(sizeText.preferredWidth) + 1f;
                limitText.rectTransform.anchoredPosition = at;
            }
            if (player.Cells.Count != _lastCells)
            {
                if (_lastCells >= 0) cellText.Hop();
                _lastCells = player.Cells.Count;
                cellText.text = player.UnlimitedCells ? "x" + _lastCells : _lastCells + "/" + player.MaxCells;
            }

            float need = world.Config.XpForPoint(run.pointsEarned);
            xpFill.fillAmount = Mathf.Lerp(xpFill.fillAmount, run.xp / need, 1f - Mathf.Exp(-12f * dt));
            if (run.nodePoints != _lastPoints)
            {
                if (_lastPoints >= 0 && run.nodePoints > _lastPoints) { xpFill.fillAmount = 0f; pointText.Hop(8f); }
                _lastPoints = run.nodePoints;
                pointText.text = _lastPoints.ToString();
            }
            if (run.tickets != _lastTickets)
            {
                if (_lastTickets >= 0) ticketText.Hop(8f);
                _lastTickets = run.tickets;
                ticketText.text = _lastTickets.ToString();
            }

            UpdateTimer(flow);
            UpdateBoss(world, player, dt);
            UpdateDash(player.Dash);
            UpdateGiantArrow(world);
            // 조작 안내는 한 번에 하나만. 적혈구는 던지기가 전부이므로 그것부터 보여 준다
            bool toss = player.Thrower.Unlocked && !run.hasThrown;
            bool merge = !toss && run.hasSplit && !run.hasMerged && player.Cells.Count > 1;
            throwHint.SetActive(toss);
            splitHint.SetActive(!toss && !run.hasSplit);
            mergeHint.SetActive(merge);
            dashHint.SetActive(!toss && run.hasSplit && !run.hasDashed && !merge);
        }

        void UpdateDash(DashController dash)
        {
            bool full = dash.Charging && dash.Charge >= 1f;
            dashFill.fillAmount = dash.Charging ? dash.Charge : dash.Ready;
            dashFill.color = full && Mathf.Repeat(Time.unscaledTime * 8f, 1f) < 0.5f ? UiPalette.Paper : dash.Charging ? UiPalette.Gold : UiPalette.Wine;
            int max = dash.MaxStock > 1 ? dash.MaxStock : 0;
            while (_dashPips.Count < max) _dashPips.Add(Instantiate(roundPrefab, dashPipRoot));
            for (int i = 0; i < _dashPips.Count; i++)
            {
                _dashPips[i].gameObject.SetActive(i < max);
                _dashPips[i].color = i < dash.Stock ? UiPalette.Gold : UiPalette.InkSoft;
            }
        }

        void UpdateTimer(GameFlow flow)
        {
            bool fighting = flow.State == GameState.Fighting;
            timerGroup.SetActive(fighting);
            if (!fighting) return;

            int count = flow.Stage.rounds.Count;
            while (_rounds.Count < count) _rounds.Add(Instantiate(roundPrefab, roundRoot));
            for (int i = 0; i < _rounds.Count; i++)
            {
                _rounds[i].gameObject.SetActive(i < count);
                _rounds[i].color = i < flow.RoundIndex ? UiPalette.Ink : i == flow.RoundIndex ? UiPalette.Blood : UiPalette.PaperShade;
            }

            int left = Mathf.CeilToInt(flow.RoundTimeLeft);
            timerFill.fillAmount = flow.RoundTimeLeft / Mathf.Max(0.01f, flow.RoundDuration);
            if (left == _lastSecond) return;
            _lastSecond = left;
            timerText.text = left.ToString();
            bool hurry = left <= 5;
            timerText.color = hurry ? UiPalette.Blood : UiPalette.Ink;
            if (hurry && left > 0) timerText.Hop();
        }

        void UpdateBoss(CellWorld world, PlayerController player, float dt)
        {
            var boss = world.Boss;
            bool show = GameFlow.Instance.State == GameState.Boss && boss.Data != null;
            if (bossGroup.activeSelf != show) bossGroup.SetActive(show);
            if (!show) return;

            float percent = boss.Percent / 100f;
            bossName.text = boss.Data.displayName;
            bossFill.fillAmount = Mathf.Lerp(bossFill.fillAmount, percent, 1f - Mathf.Exp(-18f * dt));
            _ghost = Mathf.MoveTowards(_ghost, percent, dt * 0.35f);
            bossGhost.fillAmount = Mathf.Max(_ghost, bossFill.fillAmount);

            bool swarm = boss.Data.bodyCount > 1;
            bossCount.text = swarm ? "x" + boss.Bodies.Count : "";
            mySizeMarker.gameObject.SetActive(!swarm);
            var leader = boss.Leader;
            float mine = player.Biggest != null ? player.Biggest.JudgeSize : 0f;
            bool edible = !swarm && leader != null && mine > leader.JudgeSize * world.Config.evenRatio;
            // 먹을 수 있게 되면 체력 줄이 노랗게 깜빡인다
            bossFill.color = edible && Mathf.Repeat(Time.unscaledTime * 4f, 1f) < 0.6f ? UiPalette.Gold : UiPalette.Blood;
            float x = Mathf.Clamp01(mine / Mathf.Max(1f, boss.StartSize));
            mySizeMarker.anchorMin = new Vector2(x, 0f);
            mySizeMarker.anchorMax = new Vector2(x, 1f);
        }
    }
}
