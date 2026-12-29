using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CellGame
{
    public enum GameState { Title, Preparing, Map, Fighting, Maintenance, Boss, Cleared, Result }

    /// <summary>
    /// 게임 전체 순서.
    /// 메인 화면 → 시작 뽑기 → 준비(시작 노드, DNA) → 맵 3갈래 → [전투 → 정비] x 라운드 수 → 보스 → 준비 → 맵 3갈래 → ... → 엔딩
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance { get; private set; }

        [SerializeField] GameDatabase database;
        [SerializeField] CellWorld world;
        [SerializeField] Backdrop backdrop;
        [SerializeField] UiRoot ui;
        [Tooltip("메인 화면 배경에 떠다니는 적 수")] [SerializeField] int titleCells = 11;

        public GameDatabase Database => database;
        public SaveData Save { get; private set; }
        public RunState Run { get; private set; }
        public StageData Stage { get; private set; }
        public GameState State { get; private set; }
        public bool Paused { get; private set; }

        public int RoundIndex { get; private set; }
        public float RoundTimeLeft { get; private set; }
        public float RoundDuration { get; private set; }

        Coroutine _stageRoutine;
        bool _bossDead;

        public static GameDatabase LoadDatabase() => Instance.database;

        void Awake()
        {
            Instance = this;
            Save = SaveData.Load();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        void Start()
        {
            ApplyVolumes();
            EnterTitle();
        }

        void Update()
        {
            if (Run != null && world.Running && !Paused) Run.playTime += Time.deltaTime;
            if (State == GameState.Title) KeepTitleClear(Time.deltaTime);
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Back();
        }

        /// <summary>ESC. 맨 위에 열린 창부터 하나씩 닫고, 닫을 것이 없으면 설정창을 연다.</summary>
        void Back()
        {
            if (ui.Fader.Closing) return;
            if (ui.Codex.Visible) ui.Codex.Back();
            else if (State == GameState.Title) ui.Title.Back();
            else TogglePause();
        }

        public void ApplyVolumes()
        {
            AudioListener.volume = Save.masterVolume;
            Feel.Instance.Sound.BgmVolume = Save.bgmVolume;
            Feel.Instance.Sound.SfxVolume = Save.sfxVolume;
        }

        // ───────────────────────── 메인 화면 ─────────────────────────

        public void GoToTitle() => ui.Fader.Cover(EnterTitle);

        void EnterTitle()
        {
            StopStage();
            SetPaused(false);
            Run = null;
            State = GameState.Title;
            world.Player.ClearCells();
            world.Player.SharedStats.Clear();
            Feel.Instance.ClearWorldEffects();

            ui.Gacha.Hide();
            ui.Codex.Hide();
            var start = TitleStage();
            Stage = start;
            if (start != null)
            {
                world.Setup(start);
                backdrop.Apply(start);
                CameraRig.Instance.SnapTo(Vector2.zero);
                SpawnTitleCells();
            }
            world.Running = true;
            Feel.Instance.Sound.Music(database.feel.menuMusic);
            ui.ShowOnly(ui.Title);
        }

        void SpawnTitleCells()
        {
            var kinds = new List<EnemyData>();
            foreach (var stage in database.stages)
                foreach (var round in stage.rounds)
                    foreach (var s in round.spawns)
                        if (s.enemy != null && !s.enemy.drift && !kinds.Contains(s.enemy)) kinds.Add(s.enemy);
            // 거대 적 하나가 글자에 가리지 않는 오른쪽에 자리 잡는다
            var giants = kinds.FindAll(k => k.giant);
            kinds.RemoveAll(k => k.giant);
            if (giants.Count > 0) world.SpawnEnemy(giants[Random.Range(0, giants.Count)], new Vector2(5f, 0.5f), Random.Range(900f, 1400f));
            for (int i = 0; i < titleCells && kinds.Count > 0; i++) world.SpawnEnemy(kinds[Random.Range(0, kinds.Count)], new Vector2(Random.Range(1f, 14f), Random.Range(-9f, 9f)), Random.Range(25f, 260f));
        }

        /// <summary>제목과 메뉴 뒤로는 세포가 지나가지 않게 오른쪽으로 밀어낸다.</summary>
        void KeepTitleClear(float dt)
        {
            var cam = CameraRig.Instance;
            float edge = cam.Position.x - 24f * cam.DotSize;
            foreach (var e in world.Enemies)
            {
                float over = edge + e.Radius * 1.3f - e.Position.x;
                if (over > 0f) e.Position += new Vector2(Mathf.Min(over, 4f * dt), 0f);
            }
        }

        /// <summary>메인 화면 배경은 켤 때마다 다른 맵이다.</summary>
        StageData TitleStage() => database.stages.Count > 0 ? database.stages[Random.Range(0, database.stages.Count)] : null;

        // ───────────────────────── 한 판 ─────────────────────────

        public void StartRun()
        {
            ui.Fader.Cover(() =>
            {
                // 버튼이 연달아 눌려도 한 번만 시작한다
                if (Run != null) return;
                Run = new RunState();
                Stage = null;
                world.Running = false;
                world.ClearAll();
                Feel.Instance.ClearWorldEffects();
                world.Player.BeginRun();
                Run.nodePoints = database.config.startNodePoints + Mathf.RoundToInt(world.Player.SharedStats.Get(StatType.StartNodePoints));
                Run.AddTickets(database.config.startPulls + Mathf.RoundToInt(world.Player.SharedStats.Get(StatType.StartTickets)) + Save.TakeTickets());
                Prepare();
                ui.Gacha.Open();
            });
        }

        /// <summary>맵을 고르기 전 준비 화면. 노드를 고르고 DNA를 붙인다.</summary>
        void Prepare()
        {
            State = GameState.Preparing;
            world.Running = false;
            Run.RollStages(database);
            Feel.Instance.Sound.Music(database.feel.menuMusic);
            ui.ShowOnly(ui.Maintenance);
        }

        /// <summary>맵 하나를 끝까지 깼을 때 받는 것. 맵 고르기 화면에 적는다.</summary>
        public struct Reward { public int tickets, points, data; }

        public Reward RewardOf(StageData stage)
        {
            var c = database.config;
            var stats = world.Player.SharedStats;
            var reward = new Reward { tickets = stage.rounds.Count * c.ticketsPerRound };
            float data = c.rewardPerStage + (stage.boss != null ? c.rewardPerBoss : 0);
            // 마지막 맵을 깨면 판이 끝나서 뽑기권과 성장 포인트를 쓸 곳이 없다
            if (stage.isFinal) data += c.rewardForClear;
            else
            {
                reward.points = c.pointsPerStage;
                reward.tickets += TicketsFor(stage, Run.cleared.Count == 0);
            }
            reward.data = Mathf.RoundToInt(data * stats.Multiplier(StatType.RewardGain));
            return reward;
        }

        int TicketsFor(StageData stage, bool first) => stage.clearTickets + (first ? Mathf.RoundToInt(world.Player.SharedStats.Get(StatType.StageTickets)) : 0);

        void OpenMap()
        {
            State = GameState.Map;
            world.Running = false;
            Feel.Instance.Sound.Music(database.feel.menuMusic);
            ui.ShowOnly(ui.Map);
        }

        /// <summary>지도에서 지금 고를 수 있는 맵.</summary>
        public bool IsAvailable(StageData stage) => Run != null && Run.stageChoices.Contains(stage);

        public void EnterStage(StageData stage)
        {
            if (State != GameState.Map || !IsAvailable(stage)) return;
            ui.Fader.Cover(() =>
            {
                // 버튼이 연달아 눌려도 한 번만 들어간다
                if (_stageRoutine != null) return;
                Stage = stage;
                Feel.Instance.ClearWorldEffects();
                world.Setup(stage);
                world.Player.GatherAtCenter();
                backdrop.Apply(stage);
                CameraRig.Instance.Snap();
                ui.ShowOnly(ui.Hud);
                _stageRoutine = StartCoroutine(PlayStage(stage));
            });
        }

        IEnumerator PlayStage(StageData stage)
        {
            Feel.Instance.Sound.Music(database.feel.battleMusic);
            ui.Banner.Show(stage.displayName, 1.8f, false, stage.trait != null ? stage.trait.displayName : "");

            for (RoundIndex = 0; RoundIndex < stage.rounds.Count; RoundIndex++)
            {
                var round = stage.rounds[RoundIndex];
                State = GameState.Fighting;
                RoundDuration = RoundTimeLeft = round.duration;
                world.Spawner.Begin(round.spawns, world.Level.extra);
                world.Running = true;

                while (RoundTimeLeft > 0f)
                {
                    RoundTimeLeft -= Time.deltaTime;
                    yield return null;
                }
                RoundTimeLeft = 0f;

                world.Spawner.Stop();
                world.Player.CancelActions();
                world.Running = false;
                Feel.Instance.Play(FeelEvent.RoundEnd, world.Player.Center, 1f, Palette.Amber);
                Run.AddTickets(database.config.ticketsPerRound);
                State = GameState.Maintenance;
                Feel.Instance.Sound.Music(database.feel.menuMusic);
                // 시간이 끝나면 곧장 정비로 넘어간다. 남은 적과 탄은 화면이 덮인 사이에 조용히 치운다
                ui.Fader.Cover(() => { world.RemoveEnemies(); ui.ShowOnly(ui.Maintenance); });
                yield return new WaitUntil(() => State != GameState.Maintenance);
                Feel.Instance.Sound.Music(database.feel.battleMusic);
                yield return new WaitForSeconds(0.35f);
            }

            if (stage.boss != null) yield return FightBoss(stage);

            State = GameState.Cleared;
            Run.cleared.Add(stage);
            Run.nodePoints += database.config.pointsPerStage;
            world.Player.RebuildStats();
            Run.AddTickets(TicketsFor(stage, Run.cleared.Count == 1));
            Feel.Instance.Play(FeelEvent.StageClear, world.Player.Center, 1f, Palette.Amber);
            ui.Banner.Show(stage.displayName + " 정복", 2.6f);
            yield return new WaitForSeconds(3.2f);

            world.Running = false;
            _stageRoutine = null;
            if (stage.isFinal) FinishRun(true);
            else ui.Fader.Cover(Prepare);
        }

        IEnumerator FightBoss(StageData stage)
        {
            State = GameState.Boss;
            _bossDead = false;
            world.Running = true;
            Feel.Instance.Sound.Music(database.feel.bossMusic, database.feel.bossLoopEnd);
            world.Boss.Begin(stage.boss);
            world.Spawner.Begin(stage.bossSpawns);
            ui.Banner.ShowBoss(stage.boss.displayName, 1.7f);
            ui.Hud.StepAside(1.7f);
            yield return new WaitUntil(() => _bossDead);

            Run.bossKills++;
            world.Spawner.Stop();
            Feel.Instance.Sound.Music(database.feel.battleMusic);
            yield return new WaitForSeconds(0.7f);
            yield return world.PopAllEnemies(0.3f);
            world.Pellets.Vacuum(2.5f);
        }

        public void OnBossDead() => _bossDead = true;

        /// <summary>쓰러진 보스가 새 모습으로 다시 일어났을 때.</summary>
        public void OnBossRisen(BossData form)
        {
            Feel.Instance.Sound.Music(database.feel.bossMusic, database.feel.bossLoopEnd);
            world.Spawner.Begin(Stage.bossSpawns);
            ui.Banner.ShowBoss(form.displayName, 1.9f);
            ui.Hud.StepAside(1.9f);
        }

        public void AnnounceGiant(EnemyCell giant) => ui.Hud.Announce(giant);
        public void OpenGacha() => ui.Gacha.Open();
        public void OpenCodex()
        {
            InfoTip.Instance.Clear();
            ui.Codex.Show();
        }

        /// <summary>뽑기 화면을 닫은 뒤, 새로 얻은 DNA가 보이게 한다.</summary>
        public void RefreshMaintenance() { if (ui.Maintenance.Visible) ui.Maintenance.Reopen(); }

        /// <summary>정비 화면의 "전투" 또는 "맵 고르기" 버튼.</summary>
        public void EndMaintenance()
        {
            if (State == GameState.Preparing) { ui.Fader.Cover(OpenMap); return; }
            if (State != GameState.Maintenance) return;
            ui.Fader.Cover(() =>
            {
                ui.ShowOnly(ui.Hud);
                CameraRig.Instance.Snap();
                State = GameState.Fighting;
            });
        }

        // ───────────────────────── 끝 ─────────────────────────

        public void OnPlayerDead()
        {
            if (State != GameState.Fighting && State != GameState.Boss) return;
            StopStage();
            Feel.Instance.Play(FeelEvent.GameOver, world.Player.Center, 1f, Palette.Blood);
            Feel.Instance.SlowMotion(0.25f, 1.1f);
            StartCoroutine(FinishAfter(1.4f));
        }

        IEnumerator FinishAfter(float seconds)
        {
            State = GameState.Result;
            yield return new WaitForSecondsRealtime(seconds);
            world.Running = false;
            FinishRun(false);
        }

        void FinishRun(bool cleared)
        {
            State = GameState.Result;
            var c = database.config;
            int reward = Run.cleared.Count * c.rewardPerStage + Run.bossKills * c.rewardPerBoss + Run.giants * c.rewardPerGiant
                       + Mathf.FloorToInt(Run.kills * c.rewardPerKill) + (cleared ? c.rewardForClear : 0);
            reward = Mathf.RoundToInt(reward * world.Player.SharedStats.Multiplier(StatType.RewardGain));
            Save.currency += reward;
            Save.Save();
            Feel.Instance.Sound.Music(database.feel.menuMusic);
            ui.Result.Prepare(Run, Stage, cleared, reward);
            ui.Fader.Cover(() => ui.ShowOnly(ui.Result));
        }

        void StopStage()
        {
            if (_stageRoutine != null) StopCoroutine(_stageRoutine);
            _stageRoutine = null;
            world.Spawner.Stop();
            world.Boss.StopAllCoroutines();
            world.StopAllCoroutines();
        }

        // ───────────────────────── 일시 정지 ─────────────────────────

        public void TogglePause()
        {
            if (!Paused && !CanPause) return;
            SetPaused(!Paused);
            InfoTip.Instance.Clear();
            if (Paused) ui.Pause.Show(); else ui.Pause.Hide();
        }

        /// <summary>맵을 깬 직후의 연출과 결과 화면에서는 설정창을 열지 않는다.</summary>
        bool CanPause => State == GameState.Preparing || State == GameState.Map || State == GameState.Fighting || State == GameState.Maintenance || State == GameState.Boss;

        void SetPaused(bool on)
        {
            Paused = on;
            Time.timeScale = on ? 0f : 1f;
            if (!on) ui.Pause.Hide();
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
