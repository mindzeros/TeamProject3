using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CellGame
{
    /// <summary>내 세포 전체를 관리한다. 이동, 분열, 대쉬, 합체, 경험치.</summary>
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] PlayerCell cellPrefab;
        [SerializeField] Transform cellRoot;
        [SerializeField] ThrowController thrower;
        [SerializeField] DashController dash;
        [Tooltip("테크를 고르기 전 모습")] [SerializeField] CellLook defaultLook;
        [SerializeField] Color defaultColor = new Color(0.55f, 0.85f, 1f);

        public readonly List<PlayerCell> Cells = new List<PlayerCell>();
        public readonly StatSheet SharedStats = new StatSheet();
        public readonly List<CellAbility> SharedAbilities = new List<CellAbility>();

        public CellLook Look { get; private set; }
        public Color CellColor { get; private set; }
        public Vector2 AimPoint { get; private set; }
        public Vector2 Center { get; private set; }
        public float TotalSize { get; private set; }
        public PlayerCell Biggest { get; private set; }
        public ThrowController Thrower => thrower;
        public DashController Dash => dash;
        public bool FollowedMouse { get; private set; }
        bool _mouseMoved;
        Vector2? _firstPointer;
        float _followDistance;

        /// <summary>자동 시연이나 테스트에서 마우스 대신 쓸 목표 지점. 비어 있으면 마우스를 따른다.</summary>
        public Vector2? AimOverride { get; set; }

        readonly Stack<PlayerCell> _pool = new Stack<PlayerCell>();
        readonly List<PlayerCell> _splitQueue = new List<PlayerCell>();
        readonly List<(Vector2 at, float size)> _hatching = new List<(Vector2, float)>();
        Camera _camera;
        float _gather, _mergeBeat, _idle, _idleBeat;
        /// <summary>합체 키를 눌러서 세포들이 모여드는 중인지.</summary>
        public bool Gathering => _gather > 0f && Cells.Count > 1;

        GameConfig Config => CellWorld.Instance.Config;
        RunState Run => GameFlow.Instance.Run;

        public int MaxCells => Config.baseMaxCells <= 0 ? Config.hardCellLimit : Mathf.Clamp(Mathf.RoundToInt(SharedStats.Get(StatType.MaxCells, Config.baseMaxCells)), 1, Config.hardCellLimit);
        /// <summary>사실상 제한이 없는지. 화면에 최대 수를 표시할지 정할 때 쓴다.</summary>
        public bool UnlimitedCells => MaxCells >= Config.hardCellLimit;
        /// <summary>세포를 전부 합친 크기의 한계. 0이면 한계가 없다.</summary>
        public float SizeLimit => SharedStats.Get(StatType.SizeLimit);
        /// <summary>혼자일 때 커지는 능력까지 친 지금의 한계.</summary>
        float LimitNow => SizeLimit * (Cells.Count == 1 ? Cells[0].Solo : 1f);
        /// <summary>한계까지 남은 크기.</summary>
        public float RoomToGrow
        {
            get
            {
                if (SizeLimit <= 0f) return float.MaxValue;
                float total = 0f;
                foreach (var cell in Cells) total += cell.Size;
                return Mathf.Max(0f, LimitNow - total);
            }
        }

        void Awake()
        {
            _camera = Camera.main;
            Look = defaultLook;
            CellColor = defaultColor;
        }

        // ───────────────────────── 시작과 능력치 ─────────────────────────

        public void BeginRun()
        {
            ClearCells();
            FollowedMouse = _mouseMoved = false;
            _firstPointer = null;
            _followDistance = 0f;
            RebuildStats();
            SpawnCell(Vector2.zero, SharedStats.Get(StatType.StartSize, Config.startSize));
            Refresh();
        }

        public void ClearCells()
        {
            foreach (var cell in Cells) Recycle(cell);
            Cells.Clear();
            Biggest = null;
            CancelActions();
        }

        /// <summary>전투가 멈출 때 붙잡기와 대쉬를 취소한다.</summary>
        public void CancelActions()
        {
            thrower.Cancel();
            dash.Cancel();
            _gather = _idle = 0f;
            _hatching.Clear();
        }

        /// <summary>노드, DNA, 연구 노드가 바뀔 때마다 부른다.</summary>
        public void RebuildStats()
        {
            float limitBefore = SizeLimit;
            Run.BuildSharedStats(SharedStats, GameFlow.Instance.Database, GameFlow.Instance.Save);
            Run.CollectAbilities(SharedAbilities);
            Look = Run.tech != null && Run.tech.look != null ? Run.tech.look : defaultLook;
            CellColor = Run.tech != null ? Run.tech.color : defaultColor;
            foreach (var cell in Cells) cell.Rebuild();
            // 최대 크기가 오르면 지금 크기도 같은 비율로 오른다
            float raise = limitBefore > 0f ? SizeLimit / limitBefore : 1f;
            if (raise > 1f && TotalSize * raise <= LimitNow * 1.001f) foreach (var cell in Cells) cell.SetSize(cell.Size * raise);
            Refresh();
        }

        /// <summary>새 맵에 들어갈 때 세포들을 가운데로 모은다. 크기는 그대로다.</summary>
        public void GatherAtCenter()
        {
            for (int i = 0; i < Cells.Count; i++)
            {
                float angle = i * 2.4f;
                Cells[i].Position = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (0.9f * Mathf.Sqrt(i) * Cells[0].Radius);
                Cells[i].Velocity = Cells[i].Knock = Vector2.zero;
                Cells[i].transform.position = Cells[i].Position;
            }
            Refresh();
        }

        PlayerCell SpawnCell(Vector2 position, float size)
        {
            var cell = _pool.Count > 0 ? _pool.Pop() : Instantiate(cellPrefab, cellRoot);
            cell.gameObject.SetActive(true);
            cell.Spawn(this, position, size);
            Cells.Add(cell);
            return cell;
        }

        void Recycle(PlayerCell cell)
        {
            cell.RemoveQuietly();
            cell.gameObject.SetActive(false);
            _pool.Push(cell);
        }

        // ───────────────────────── 매 프레임 ─────────────────────────

        public void Tick(float dt)
        {
            if (Cells.Count == 0) return;
            ReadAim();
            dash.Tick(dt);
            _gather -= dt;
            float charging = dash.Charging ? Config.dashChargeSlow : 1f;

            for (int i = Cells.Count - 1; i >= 0; i--)
            {
                if (i >= Cells.Count) continue;
                var cell = Cells[i];
                if (cell.Dashing)
                {
                    cell.Velocity = dash.VelocityNow;
                    cell.Tick(dt);
                    continue;
                }
                if (Gathering && cell != Biggest)
                {
                    Vector2 home = (Biggest.Position - cell.Position).normalized * Config.gatherSpeed + Biggest.Velocity;
                    cell.Velocity = Vector2.Lerp(cell.Velocity, home, 1f - Mathf.Exp(-9f * dt));
                    cell.Tick(dt);
                    continue;
                }
                Vector2 to = AimPoint - cell.Position;
                float speed = cell.MoveSpeed * charging;
                // 마우스가 세포 안쪽에 있으면 천천히 멈춘다
                float slow = Mathf.Clamp01(to.magnitude / Mathf.Max(0.4f, cell.Radius));
                Vector2 want = to.sqrMagnitude > 0.0001f ? to.normalized * (speed * slow) : Vector2.zero;
                cell.Velocity = Vector2.Lerp(cell.Velocity, want, 1f - Mathf.Exp(-Config.moveResponse * dt));
                Vector2 before = cell.Position;
                cell.Tick(dt);
                // 첫 화면에서 커서가 이미 세포 밖에 있거나, 밀려나기만 한 경우는 제외한다.
                if (!FollowedMouse && _mouseMoved && cell == Biggest && !AimOverride.HasValue)
                {
                    float forward = Vector2.Dot(cell.Position - before, to.normalized);
                    _followDistance += Mathf.Clamp(forward, 0f, cell.Velocity.magnitude * dt);
                    FollowedMouse = _followDistance >= 0.4f;
                }
            }

            TickIdle(dt);
            TickRot(dt);
            ResolveOwnCells(dt);
            thrower.Tick(dt);
            SpawnHatched();

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) Split();
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame) Gather();
            Refresh();
        }

        /// <summary>적과 싸우는 시간인지. 라운드가 끝난 뒤나 보스가 되살아나는 동안은 아니다.</summary>
        static bool InFight
        {
            get
            {
                var flow = GameFlow.Instance;
                var boss = CellWorld.Instance.Boss;
                return (flow.State == GameState.Fighting && flow.RoundTimeLeft > 0f) || (flow.State == GameState.Boss && boss.Active && !boss.Reviving);
            }
        }

        /// <summary>나뉘어 있는 더 좀비는 계속 썩는다. 잘게 나뉠수록 빨리 썩고, 뜯어 먹는 동안은 멈춘다.</summary>
        void TickRot(float dt)
        {
            if (Cells.Count < 2 || Gathering || !SharedStats.Has(StatType.Rot) || !InFight) return;
            float worse = Mathf.Min(Config.rotWorst, 1f + (Cells.Count - 2) * Config.rotPerCell / 100f);
            for (int i = Cells.Count - 1; i >= 0; i--)
                if (i < Cells.Count) Cells[i].Decay(Cells[i].Stats.Get(StatType.Rot) * worse, dt);
        }

        /// <summary>
        /// 가만히 있으면 굶는 세포(서큐버스)를 줄인다. 오래 서 있을수록 빨리 줄어든다.
        /// 밀고 있는데 큰 적에게 막힌 것은 멈춘 것으로 치지 않는다. 굶기려는 것은 가만히 서 있을 때뿐이다.
        /// </summary>
        void TickIdle(float dt)
        {
            const float beat = 0.5f;
            if (!InFight || !SharedStats.Has(StatType.IdleDrain)) { _idle = 0f; return; }

            // 나뉜 세포들이 마우스 둘레에 뭉쳐 서로 밀고 있는 것도 멈춘 것이므로, 속도를 전부 더해서 본다
            Vector2 move = Vector2.zero;
            float total = 0f;
            foreach (var cell in Cells) { move += cell.Velocity * cell.Size; total += cell.Size; }
            if (Biggest == null || move.magnitude > total * Biggest.MoveSpeed * Config.idleSpeed / 100f)
            {
                _idle = Mathf.Max(0f, _idle - dt * 3f);
                return;
            }

            _idle += dt;
            float over = _idle - Config.idleGrace;
            if (over < 0f) { _idleBeat = 0f; return; }
            if ((_idleBeat -= dt) > 0f) return;
            _idleBeat += beat;
            float worse = Mathf.Lerp(1f, Config.idleWorst, over / Mathf.Max(0.1f, Config.idleWorstAfter));
            for (int i = Cells.Count - 1; i >= 0; i--)
                if (i < Cells.Count) Cells[i].Starve(Cells[i].PeakSize * Cells[i].Stats.Get(StatType.IdleDrain) / 100f * worse * beat);
        }

        void ReadAim()
        {
            if (AimOverride.HasValue) { AimPoint = AimOverride.Value; return; }
            var mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 screen = mouse.position.ReadValue();
            if (!_mouseMoved && Time.deltaTime > 0f)
            {
                _firstPointer ??= screen;
                _mouseMoved = (screen - _firstPointer.Value).sqrMagnitude >= 4f || mouse.delta.ReadValue().sqrMagnitude > 0f;
            }
            AimPoint = _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_camera.transform.position.z));
        }

        void Refresh()
        {
            TotalSize = 0f;
            Biggest = null;
            Vector2 sum = Vector2.zero;
            foreach (var cell in Cells)
            {
                TotalSize += cell.Size;
                sum += cell.Position * cell.Size;
                if (Biggest == null || cell.Size > Biggest.Size) Biggest = cell;
            }
            if (TotalSize > 0f) Center = sum / TotalSize;
            if (Run != null) Run.biggestSize = Mathf.Max(Run.biggestSize, TotalSize);
        }

        public PlayerCell Nearest(Vector2 from, out float distance)
        {
            PlayerCell best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < Cells.Count; i++)
            {
                float sqr = (Cells[i].Position - from).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; best = Cells[i]; }
            }
            distance = best != null ? Mathf.Sqrt(bestSqr) : float.MaxValue;
            return best;
        }

        // ───────────────────────── 분열과 합체 ─────────────────────────

        /// <summary>큰 세포부터 마우스 방향으로 둘로 나뉜다. 광란 능력치가 있으면 둘 다 날뛴다.</summary>
        public void Split()
        {
            _gather = 0f;
            _splitQueue.Clear();
            foreach (var cell in Cells)
                if (cell.CanSplit) _splitQueue.Add(cell);
            _splitQueue.Sort((a, b) => b.Size.CompareTo(a.Size));

            bool any = false;
            foreach (var cell in _splitQueue)
            {
                if (Cells.Count >= MaxCells) break;
                Vector2 dir = (AimPoint - cell.Position).normalized;
                if (dir == Vector2.zero) dir = Random.insideUnitCircle.normalized;

                cell.RefreshSolo(false);
                float half = cell.Size * 0.5f;
                cell.SetSize(half);
                var child = SpawnCell(cell.Position + dir * (cell.Radius * 0.6f), half);
                child.Visual.SnapRadius(cell.Radius * 0.7f);
                child.Knock = dir * Config.splitForce;
                cell.Knock -= dir * (Config.splitForce * 0.18f);
                child.Visual.Pull(-dir, 0.4f);
                cell.Visual.Pull(dir, 0.35f);
                child.SplitTimer = cell.SplitTimer = Config.splitCooldown;
                cell.ResetPeak();
                cell.Enrage();
                child.Enrage();
                cell.Raise(AbilityTrigger.Split, child, child.Position, half);
                Feel.Instance.Play(FeelEvent.Split, cell.Position + dir * cell.Radius, 1f, CellColor);
                any = true;
                Run.hasSplit = true;
            }
            if (!any && Cells.Count > 0) Feel.Instance.Denied(Biggest);
            Refresh();
        }

        /// <summary>합체 키. 나뉜 세포들이 가장 큰 세포로 모여들고, 닿는 대로 합쳐진다.</summary>
        public void Gather()
        {
            if (Cells.Count < 2)
            {
                if (Biggest != null) Feel.Instance.Denied(Biggest);
                return;
            }
            _gather = Config.gatherTime;
            _mergeBeat = 0f;
            foreach (var cell in Cells)
                if (cell != Biggest) cell.Visual.Pull((Biggest.Position - cell.Position).normalized, 0.4f);
        }

        /// <summary>적이 죽은 자리에서 새 세포를 태어나게 한다. 목록을 도는 도중에 불릴 수 있어서 프레임 끝에 만든다.</summary>
        public void Hatch(Vector2 at, float size, int maxCells, float biggestPercent)
        {
            if (Biggest == null || Cells.Count + _hatching.Count >= Mathf.Min(maxCells, MaxCells)) return;
            // 먹어서 클 때와 같은 비율로 줄이지 않으면, 부화와 합체를 되풀이해 끝없이 불어난다
            size *= Mathf.Min(1f, Config.GrowthAt(TotalSize) * Config.hatchGrowth);
            size = Mathf.Min(size, Biggest.Size * biggestPercent / 100f, RoomToGrow);
            if (size > Config.deathSize * 1.5f) _hatching.Add((at, size));
        }

        void SpawnHatched()
        {
            foreach (var (at, size) in _hatching)
            {
                var cell = SpawnCell(at, size);
                cell.Enrage();
                cell.Visual.Punch(0.8f);
                Feel.Instance.Play(FeelEvent.Split, at, 0.9f, CellColor);
            }
            _hatching.Clear();
        }

        void ResolveOwnCells(float dt)
        {
            // 모여들 때는 한꺼번에 사라지지 않고 톡톡톡 이어서 빨려 들어간다
            int merges = 0;
            if (Gathering && (_mergeBeat -= dt) <= 0f)
            {
                _mergeBeat = Config.gatherBeat;
                merges = Mathf.CeilToInt(Cells.Count * 0.1f);
            }

            for (int i = 0; i < Cells.Count; i++)
            {
                for (int j = Cells.Count - 1; j > i; j--)
                {
                    var a = Cells[i];
                    var b = Cells[j];
                    Vector2 diff = b.Position - a.Position;
                    float reach = a.Radius + b.Radius;
                    if (diff.sqrMagnitude >= reach * reach) continue;

                    if (Gathering)
                    {
                        // 가장 큰 세포에 반쯤 파묻힌 것부터 삼킨다
                        bool swallowed = (a == Biggest || b == Biggest) && diff.magnitude < Mathf.Max(a.Radius, b.Radius);
                        if (merges <= 0 || !swallowed) continue;
                        merges--;
                        Merge(a, b);
                        continue;
                    }
                    float d = Mathf.Max(0.001f, diff.magnitude);
                    Vector2 dir = d > 0.002f ? diff / d : Random.insideUnitCircle.normalized;
                    CellWorld.Separate(a, b, dir, reach - d, 8f * dt);
                }
            }
        }

        /// <summary>둘을 하나로 합친다. 큰 쪽이 남는다.</summary>
        void Merge(PlayerCell a, PlayerCell b)
        {
            var keep = a.Size >= b.Size ? a : b;
            var gone = keep == a ? b : a;
            Vector2 dir = (gone.Position - keep.Position).normalized;
            keep.SetSize(keep.Size + gone.Size);
            keep.ResetPeak();
            Cells.Remove(gone);
            Recycle(gone);
            Run.hasMerged = true;
            keep.Raise(AbilityTrigger.Merge, null, keep.Position, keep.Size);
            keep.Visual.Pull(dir, 0.35f);
            keep.Visual.Punch(0.5f);
            Feel.Instance.Play(FeelEvent.Merge, keep.Position, 1f, CellColor);
        }

        // ───────────────────────── 성장과 죽음 ─────────────────────────

        public void GainXp(float amount)
        {
            if (Run == null || amount <= 0f) return;
            Run.xp += amount * SharedStats.Multiplier(StatType.XpGain);
            float need = Config.XpForPoint(Run.pointsEarned);
            while (Run.xp >= need)
            {
                Run.xp -= need;
                Run.pointsEarned++;
                Run.nodePoints++;
                need = Config.XpForPoint(Run.pointsEarned);
                if (Biggest != null) Feel.Instance.NodePoint(Biggest);
            }
        }

        public void OnCellDied(PlayerCell cell, Cell killer)
        {
            Feel.Instance.PlayerCellDied(cell, killer);
            Cells.Remove(cell);
            Recycle(cell);
            Refresh();
            if (Cells.Count > 0) return;
            CancelActions();
            GameFlow.Instance.OnPlayerDead();
        }

        public static bool PointerOverUI => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
