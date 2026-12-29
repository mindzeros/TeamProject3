using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 전투 중 화면. 왼쪽 위는 나, 가운데 위는 남은 시간이나 보스, 오른쪽 위는 모은 것이다.
    /// 글자 뒤에는 늘 어두운 그늘이 깔려서 어떤 맵에서도 읽힌다. 맞으면 왼쪽 그늘이 붉어진다.
    /// </summary>
    public class HudView : UiScreen
    {
        const float Rate = 1f / 30f;

        [Header("왼쪽 위")]
        [Tooltip("글자 뒤의 그늘. 맞으면 붉어진다")] [SerializeField] Hush plate;
        [Tooltip("내 세포와 둘레의 경험치, 그 아래의 대쉬, 세포 수 그림")] [SerializeField] DotPicture me;
        [SerializeField] Text sizeText;
        [Tooltip("최대 크기가 정해진 서큐버스만, 크기 숫자 바로 뒤에 작게 붙는다")] [SerializeField] Text limitText;
        [SerializeField] Text cellText;

        [Header("위 가운데")]
        [SerializeField] GameObject timerGroup;
        [SerializeField] DotPicture timer;
        [SerializeField] Text timerText;
        [Tooltip("몇 번째 라운드인지")] [SerializeField] Text roundText;

        [Header("오른쪽 위")]
        [Tooltip("성장 포인트와 뽑기권 그림")] [SerializeField] DotPicture countSigns;
        [SerializeField] Text pointText;
        [SerializeField] Text ticketText;

        [Header("보스")]
        [SerializeField] GameObject bossGroup;
        [SerializeField] DotPicture boss;
        [SerializeField] Text bossName;
        [Tooltip("떼로 나오는 보스의 남은 수")] [SerializeField] Text bossCount;

        [Header("거대 적")]
        [Tooltip("등장할 때 위에서 내려온다")] [SerializeField] RectTransform giantNote;
        [SerializeField] CellPortrait giantPortrait;
        [SerializeField] Text giantName;
        [Tooltip("화면 밖에 있을 때 그쪽 가장자리에 붙는 뿔")] [SerializeField] DotPicture giantArrow;

        [Header("아래")]
        [SerializeField] GameObject moveHint;
        [SerializeField] GameObject splitHint;
        [SerializeField] GameObject mergeHint;
        [SerializeField] GameObject dashHint;
        [SerializeField] GameObject throwHint;
        [SerializeField] Text throwAction;
        [SerializeField] Text dashAction;

        int _lastPoints, _lastTickets, _lastSecond, _lastCells, _lastRound;
        float _shownSize, _lastSize, _xp, _dash, _ghost, _hp;
        float _hurt, _eat, _tick, _meWait, _bossWait, _bossHurt;
        string _sizeWas;
        int _arrowTurn = 999;
        float _meterWait;

        protected override void OnShow()
        {
            _lastPoints = _lastTickets = _lastSecond = _lastCells = _lastRound = -1;
            _ghost = _hp = 1f;
            _hurt = _eat = _tick = _bossHurt = 9f;
            _meWait = _bossWait = 0f;
            _lastSize = _shownSize = CellWorld.Instance.Player.TotalSize;
            var group = GetComponent<CanvasGroup>();
            group.DOKill();
            group.alpha = 1f;
            giantNote.DOKill();
            giantNote.gameObject.SetActive(false);
            giantArrow.gameObject.SetActive(false);
            var c = countSigns.Begin();
            FleshSigns.Growth(c, 0f, -11f, 5f);
            FleshSigns.Ticket(c, 0f, 11f);
            countSigns.End();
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
            giantPortrait.Alive = true;
            giantName.text = giant.Data.displayName;
            giantNote.gameObject.SetActive(true);
            giantNote.sizeDelta = new Vector2(Mathf.Ceil((62f + giantName.preferredWidth) * 0.5f) * 2f, giantNote.sizeDelta.y);
            giantNote.DOKill();
            giantNote.anchoredPosition = new Vector2(0f, 60f);
            DOTween.Sequence().SetTarget(giantNote).SetUpdate(true)
                .Append(giantNote.DOAnchorPosY(-58f, 0.3f).SetEase(Ease.OutBack))
                .AppendInterval(1.9f)
                .Append(giantNote.DOAnchorPosY(60f, 0.22f).SetEase(Ease.InCubic))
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
            giantArrow.rectTransform.anchoredPosition = Vector2Int.RoundToInt(dir * (t + push));

            // 돌린 그림은 도트가 뭉개지므로 방향마다 새로 그린다
            int turn = Mathf.RoundToInt(Mathf.Atan2(-dir.y, dir.x) / (Mathf.PI * 2f) * 48f);
            if (turn == _arrowTurn) return;
            _arrowTurn = turn;
            float a = turn / 48f * Mathf.PI * 2f, u = Mathf.Cos(a), v = Mathf.Sin(a);
            var c = giantArrow.Begin();
            c.Tri(-u * 9f - v * 10f, -v * 9f + u * 10f, -u * 9f + v * 10f, -v * 9f - u * 10f, u * 15f, v * 15f, 0);
            c.Tri(-u * 7f - v * 7f, -v * 7f + u * 7f, -u * 7f + v * 7f, -v * 7f - u * 7f, u * 11f, v * 11f, 10);
            float side = v * 0.6f - u * 0.8f > 0f ? 1f : -1f;
            c.Tri(-u * 7f - v * 7f * side, -v * 7f + u * 7f * side, -u * 7f, -v * 7f, u * 11f, v * 11f, 11);
            giantArrow.End();
        }

        void Update()
        {
            var flow = GameFlow.Instance;
            var run = flow.Run;
            var world = CellWorld.Instance;
            if (run == null) return;
            var player = world.Player;
            float dt = Time.unscaledDeltaTime;
            _hurt += dt;
            _eat += dt;
            _tick += dt;
            _bossHurt += dt;

            UpdateSize(player, dt);
            UpdateCounts(run, player);
            UpdateMe(world, run, player, dt);
            UpdateTimer(flow);
            UpdateBoss(world, player, dt);
            UpdateGiantArrow(world);

            if (world.Running && !flow.Paused && (flow.State == GameState.Fighting || flow.State == GameState.Boss))
                run.UpdateHint(Time.deltaTime, player.FollowedMouse, player.Cells.Count);
            moveHint.SetActive(run.Hint == ControlHint.Move);
            dashHint.SetActive(run.Hint == ControlHint.Dash);
            throwHint.SetActive(run.Hint == ControlHint.Throw);
            splitHint.SetActive(run.Hint == ControlHint.Split);
            mergeHint.SetActive(run.Hint == ControlHint.Merge);
            if (run.Hint == ControlHint.Dash)
                dashAction.text = player.Dash.Charging ? "좌클릭을 떼면 그쪽으로 대쉬" : "좌클릭을 꾹 눌렀다 떼서 대쉬";
            if (run.Hint == ControlHint.Throw)
                throwAction.text = player.Thrower.Holding ? "우클릭을 떼서 마우스 방향으로 던지기" : "우클릭으로 작은 적이나 덩어리 던지기";
        }

        // ───────────────────────── 왼쪽 위 ─────────────────────────

        void UpdateSize(PlayerController player, float dt)
        {
            float size = player.TotalSize;
            if (size < _lastSize * 0.992f) { _hurt = 0f; _lastSize = size; }
            else if (size > _lastSize * 1.004f) { if (_eat > 0.12f) _eat = 0f; _lastSize = size; }
            _shownSize = Mathf.Lerp(_shownSize, size, 1f - Mathf.Exp(-10f * dt));

            bool hit = _hurt < 0.25f;
            plate.Color = hit ? 9 : 0;
            sizeText.rectTransform.anchoredPosition = new Vector2(52f, -23f + (hit ? Mathf.Round(Mathf.Sin(_hurt * 60f) * 1.5f) : 0f));
            string text = Mathf.RoundToInt(_shownSize).ToString();
            limitText.enabled = player.SizeLimit > 0f;
            string limit = limitText.enabled ? "/" + Mathf.RoundToInt(player.SizeLimit) : "";
            if (_sizeWas == text + limit) return;
            _sizeWas = text + limit;
            sizeText.fontSize = text.Length >= 5 || limitText.enabled && text.Length >= 4 ? 30 : 40;
            sizeText.text = text;
            limitText.text = limit;
            float right = 52f + Mathf.Ceil(sizeText.preferredWidth) + 2f;
            limitText.rectTransform.anchoredPosition = new Vector2(right, limitText.rectTransform.anchoredPosition.y);
            if (limitText.enabled) right += Mathf.Ceil(limitText.preferredWidth);
            // 그늘은 숫자가 길어진 만큼만 늘어난다
            var under = (RectTransform)plate.transform;
            under.sizeDelta = new Vector2(Mathf.Ceil(Mathf.Max(152f, right + 6f) * 0.5f) * 2f + 52f, under.sizeDelta.y);
        }

        void UpdateCounts(RunState run, PlayerController player)
        {
            if (player.Cells.Count != _lastCells)
            {
                if (_lastCells >= 0) cellText.Hop();
                _lastCells = player.Cells.Count;
                cellText.text = player.UnlimitedCells ? _lastCells.ToString() : _lastCells + "/" + player.MaxCells;
            }
            if (run.nodePoints != _lastPoints)
            {
                if (_lastPoints >= 0 && run.nodePoints > _lastPoints) { _xp = 0f; pointText.Hop(8f); }
                _lastPoints = run.nodePoints;
                pointText.text = _lastPoints.ToString();
            }
            if (run.tickets != _lastTickets)
            {
                if (_lastTickets >= 0) ticketText.Hop(8f);
                _lastTickets = run.tickets;
                ticketText.text = _lastTickets.ToString();
            }
        }

        void UpdateMe(CellWorld world, RunState run, PlayerController player, float dt)
        {
            var dash = player.Dash;
            _xp = Mathf.Lerp(_xp, Mathf.Clamp01(run.xp / world.Config.XpForPoint(run.pointsEarned)), 1f - Mathf.Exp(-12f * dt));
            _dash = dash.Charging ? dash.Charge : dash.Ready;
            _meWait -= dt;
            if (_meWait > 0f) return;
            _meWait = Rate;

            var c = me.Begin();
            float x = c.Left + 27f, y = c.Top + 24f, pop = Mathf.Clamp01(1f - _eat / 0.18f);
            CellSprite.Draw(c, player.Look, x, y, 15f + pop * 1.5f, new CellSprite.Pose { time = Time.unscaledTime, rim = _hurt < 0.25f ? 11 : 23 });
            // 둘레를 도는 호박색 줄이 다 차면 성장 포인트 하나가 된다
            c.Ring(x, y, 22f, 5f, 0);
            c.Ring(x, y, 21f, 3f, 2);
            if (_xp > 0.01f) c.Arc(x, y, 21f, 3f, 17, -Mathf.PI * 0.5f + _xp * Mathf.PI, _xp * Mathf.PI);
            DrawDash(c, c.Left + 7, c.Top + 51, 92, dash);
            FleshSigns.Cells(c, c.Left + 113f, c.Top + 54f);
            me.End();
        }

        /// <summary>대쉬 줄. 이어서 쓸 수 있는 만큼 칸이 나뉘고, 힘을 모으는 동안에는 희게 차오른다.</summary>
        void DrawDash(DotCanvas c, int x, int y, int wide, DashController dash)
        {
            const int high = 7;
            int max = Mathf.Max(1, dash.MaxStock), now = dash.Charging ? Mathf.Max(0, dash.Stock - 1) : dash.Stock;
            c.Rect(x - 1, y - 1, wide + 2, high + 2, 0);
            for (int i = 0; i < max; i++)
            {
                int from = x + i * (wide + 1) / max, to = x + (i + 1) * (wide + 1) / max - 1;
                float fill = max == 1 || i == now ? _dash : i < now ? 1f : 0f;
                if (max > 1 && i == now && !dash.Charging && dash.Stock > 0) fill = 0f;
                int n = Mathf.RoundToInt((to - from) * fill);
                bool charge = dash.Charging && i == now, ready = fill >= 1f;
                bool blink = charge && ready && Mathf.Repeat(Time.unscaledTime * 8f, 1f) < 0.5f;
                c.Rect(from, y, to - from, high, 2);
                if (n <= 0) continue;
                c.Rect(from, y, n, high, blink ? 23 : charge ? 6 : ready ? 22 : 20);
                c.Rect(from, y, n, 2, charge ? 7 : ready ? 23 : 21);
            }
        }

        // ───────────────────────── 시간 ─────────────────────────

        void UpdateTimer(GameFlow flow)
        {
            bool fighting = flow.State == GameState.Fighting;
            if (timerGroup.activeSelf != fighting) timerGroup.SetActive(fighting);
            if (!fighting) return;
            int left = Mathf.CeilToInt(flow.RoundTimeLeft);
            bool second = left != _lastSecond || flow.RoundIndex != _lastRound;
            if (second)
            {
                _lastSecond = left;
                _lastRound = flow.RoundIndex;
                _tick = 0f;
                timerText.text = left.ToString();
                roundText.text = flow.RoundIndex + 1 + "라운드";
                bool hurry = left <= 5;
                timerText.color = Palette.Dots[hurry ? 11 : 7];
                if (hurry && left > 0)
                {
                    timerText.Hop();
                    Feel.Instance.Ui(FeelEvent.Countdown, left == 1 ? 1.26f : 1f);
                }
            }
            _meterWait -= Time.unscaledDeltaTime;
            if (_meterWait > 0f) return;
            _meterWait = Rate;
            var c = timer.Begin();
            const int wide = 76, high = 4;
            int n = Mathf.RoundToInt(wide * Mathf.Clamp01(flow.RoundTimeLeft / Mathf.Max(0.01f, flow.RoundDuration)));
            c.Rect(-wide / 2 - 1, -high / 2 - 1, wide + 2, high + 2, 0);
            c.Rect(-wide / 2, -high / 2, wide, high, 2);
            c.Rect(-wide / 2, -high / 2, n, high, left <= 5 ? 10 : 6);
            c.Rect(-wide / 2, -high / 2, n, 1, left <= 5 ? 11 : 7);
            timer.End();
        }

        // ───────────────────────── 보스 ─────────────────────────

        void UpdateBoss(CellWorld world, PlayerController player, float dt)
        {
            var foe = world.Boss;
            bool show = GameFlow.Instance.State == GameState.Boss && foe.Data != null;
            if (bossGroup.activeSelf != show) bossGroup.SetActive(show);
            if (!show) return;

            float percent = foe.Percent / 100f;
            if (percent < _hp - 0.004f) _bossHurt = 0f;
            _hp = Mathf.Lerp(_hp, percent, 1f - Mathf.Exp(-18f * dt));
            if (_bossHurt > 0.35f) _ghost = Mathf.MoveTowards(_ghost, _hp, dt * 0.5f);
            _ghost = Mathf.Max(_ghost, _hp);
            // 이름이 바뀔 때만 자리를 다시 잡는다
            bool fresh = bossName.text != foe.Data.displayName;
            bossName.text = foe.Data.displayName;
            bool swarm = foe.Data.bodyCount > 1;
            string left = swarm ? foe.Bodies.Count + "마리" : "";
            if (fresh || bossCount.text != left)
            {
                bossCount.text = left;
                float n = Mathf.Ceil(bossName.preferredWidth), more = swarm ? Mathf.Ceil(bossCount.preferredWidth) + 9f : 0f, from = -Mathf.Round((n + more) * 0.5f);
                bossName.rectTransform.anchoredPosition = new Vector2(from, bossName.rectTransform.anchoredPosition.y);
                bossCount.rectTransform.anchoredPosition = new Vector2(from + n + 9f, bossCount.rectTransform.anchoredPosition.y);
            }

            _bossWait -= dt;
            if (_bossWait > 0f) return;
            _bossWait = Rate;
            var leader = foe.Leader;
            float mine = player.Biggest != null ? player.Biggest.JudgeSize : 0f;
            bool edible = !swarm && leader != null && mine > leader.JudgeSize * world.Config.evenRatio;
            DrawBoss(swarm ? -1f : Mathf.Clamp01(mine / Mathf.Max(1f, foe.StartSize)), edible);
        }

        /// <summary>보스 체력. 초록 눈금 아래로 줄면 지금 크기로 삼킬 수 있다.</summary>
        void DrawBoss(float mine, bool edible)
        {
            const int wide = 240, high = 9, x = -wide / 2, y = -high / 2;
            var c = boss.Begin();
            int now = Mathf.RoundToInt(wide * _hp), ghost = Mathf.RoundToInt(wide * _ghost);
            bool blink = edible && Mathf.Repeat(Time.unscaledTime * 5f, 1f) < 0.5f;
            c.Rect(x - 2, y - 2, wide + 4, high + 4, 0);
            c.Rect(x - 1, y - 1, wide + 2, high + 2, 3);
            c.Rect(x, y, wide, high, 8);
            c.Rect(x, y, ghost, high, 6);
            // 삼킬 수 있게 되면 남은 체력이 내 색으로 깜박인다
            c.Rect(x, y, now, high, blink ? 21 : 10);
            c.Rect(x, y, now, 3, blink ? 22 : 11);
            c.Rect(x, y + high - 2, now, 2, blink ? 20 : 9);
            if (now > 1 && now < wide) c.Rect(x + now - 1, y, 1, high, blink ? 23 : 12);
            if (mine >= 0f)
            {
                int at = x + Mathf.Clamp(Mathf.RoundToInt(wide * mine), 1, wide - 1);
                c.Rect(at - 2, y - 5, 5, high + 10, 0);
                c.Rect(at - 1, y - 4, 3, high + 8, edible ? 7 : 22);
            }
            boss.End();
        }
    }
}
