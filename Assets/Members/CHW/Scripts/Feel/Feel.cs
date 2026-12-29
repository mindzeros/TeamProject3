using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 모든 타격감과 피드백이 지나가는 곳. 게임 규칙 코드는 "무슨 일이 일어났는지"만 알려 주고,
    /// 얼마나 흔들고 멈추고 소리 낼지는 FeelSettings 파일이 정한다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class Feel : MonoBehaviour
    {
        public static Feel Instance { get; private set; }

        class Droplet
        {
            public Transform transform;
            public SpriteRenderer renderer;
            public Cell target;
            public Vector2 position, velocity;
            public float age, size;
            public bool feeds;
        }

        class Ring
        {
            public SpriteRenderer renderer;
            public float age, life, from, to;
            public Color color;
        }

        [SerializeField] Sfx sfx;
        [SerializeField] FloatingTexts texts;
        [SerializeField] ParticleSystem splash;
        [SerializeField] ParticleSystem chunks;
        [SerializeField] SpriteRenderer dropletPrefab;
        [SerializeField] SpriteRenderer ringPrefab;
        [SerializeField] Image flashImage;
        [SerializeField] Image hurtImage;

        readonly List<Droplet> _droplets = new List<Droplet>();
        readonly Stack<Droplet> _dropletPool = new Stack<Droplet>();
        readonly List<Ring> _rings = new List<Ring>();
        readonly Stack<Ring> _ringPool = new Stack<Ring>();

        FeelSettings _settings;
        VfxPlayer _vfx;
        /// <summary>보스 처치처럼 드문 순간의 멈춤. 이보다 길게 적힌 것은 언제나 멈춘다.</summary>
        const float BigStop = 100f;

        readonly Dictionary<FeelEvent, float> _lastPlayed = new Dictionary<FeelEvent, float>();
        float _stopUntil, _slowUntil, _slowScale = 1f;
        float _hurt, _flash;
        int _combo;
        float _comboTimer, _numberTimer;
        float _pelletPitch;

        public Sfx Sound => sfx;
        public FeelSettings Settings => _settings;

        void Awake()
        {
            Instance = this;
            _settings = GameFlow.LoadDatabase().feel;
            _vfx = new VfxPlayer(ringPrefab, transform);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        // ───────────────────────── 공통 ─────────────────────────

        /// <summary>설정 파일에 적힌 대로 반응한다. power는 그 순간의 세기.</summary>
        /// <param name="atLeast">이펙트가 적어도 이 반지름은 덮는다. 터지는 몸이 클 때 쓴다</param>
        public void Play(FeelEvent e, Vector2 position, float power, Color color, float pitchScale = 1f, float atLeast = 0f)
        {
            var s = _settings.Find(e);
            if (s == null) return;

            sfx.Play(s.clip, s.volume * Mathf.Clamp(power, 0.4f, 1.3f), s.pitch * pitchScale * (1f + Random.Range(-s.pitchRandom, s.pitchRandom)), s.skip, s.length);
            var cam = CameraRig.Instance;
            if (s.shake > 0f) cam.Shake(s.shake * power * _settings.shakeScale);
            if (s.hitStop >= BigStop || !Repeating(e))
            {
                if (s.zoom != 0f) cam.Punch(s.zoom * Mathf.Min(1.5f, power));
                if (s.hitStop > 0f) HitStop(s.hitStop, power);
            }
            if (s.flash > 0f) Flash(color, s.flash);
            if (s.particles > 0) Splash(position, color, Mathf.RoundToInt(s.particles * power), s.particleSpeed, s.particleSize);
            if (s.ring <= 0f) return;
            float radius = Mathf.Max(atLeast, s.ring * power * CameraRig.Instance.HalfHeight / 7f);
            if (s.effect != null) _vfx.Burst(s.effect, position, radius, color);
            else Shockwave(position, radius, color, 0.5f);
        }

        /// <summary>메뉴 소리. 흔들림이나 입자는 없다.</summary>
        public void Ui(FeelEvent e, float pitchScale = 1f)
        {
            var s = _settings.Find(e);
            if (s != null) sfx.Play(s.clip, s.volume, s.pitch * pitchScale * (1f + Random.Range(-s.pitchRandom, s.pitchRandom)), s.skip, s.length);
        }

        /// <summary>나고 있는 소리를 거둔다. 빨리 감기로 연출이 먼저 끝났을 때 쓴다.</summary>
        public void StopSound(FeelEvent e)
        {
            var s = _settings.Find(e);
            if (s != null) sfx.Stop(s.clip);
        }

        /// <summary>같은 일이 쉴 새 없이 이어지는 중인지. 쏟아지는 타격마다 멈추고 당기면 화면이 끊겨 보이므로 첫 번째만 강조한다.</summary>
        bool Repeating(FeelEvent e)
        {
            float now = Time.unscaledTime;
            bool again = _lastPlayed.TryGetValue(e, out float last) && now - last < _settings.hitStopRest;
            _lastPlayed[e] = now;
            return again;
        }

        /// <summary>아주 짧게 멈춰서 맞는 순간을 강조한다. 서로 다른 일이 겹쳐도 멈춤 사이에는 간격을 둔다.</summary>
        void HitStop(float milliseconds, float power)
        {
            float now = Time.unscaledTime;
            if (milliseconds < BigStop && now - _stopUntil < _settings.hitStopRest) return;
            _stopUntil = Mathf.Max(_stopUntil, now + milliseconds * Mathf.Min(1.6f, power) * _settings.hitStopScale / 1000f);
        }

        public void SlowMotion(float scale, float seconds)
        {
            _slowScale = scale;
            _slowUntil = Time.unscaledTime + seconds;
        }

        public void Flash(Color color, float alpha)
        {
            if (alpha < _flash || !GameFlow.Instance.Save.flash) return;
            _flash = alpha;
            flashImage.color = color.WithAlpha(alpha);
        }

        public void Splash(Vector2 position, Color color, int count, float speed, float size)
        {
            count = Mathf.RoundToInt(count * _settings.particleScale);
            float zoom = CameraRig.Instance.HalfHeight / 7f;
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                p.position = position + dir * 0.1f;
                p.velocity = dir * (Random.Range(0.25f, 1f) * speed * zoom);
                p.startSize = size * Random.Range(0.5f, 1.4f) * zoom;
                p.startLifetime = Random.Range(0.25f, 0.6f);
                p.rotation = Random.value * 360f;
                p.startColor = Color.Lerp(color, Color.white, Random.value * 0.35f);
                splash.Emit(p, 1);
            }
        }

        /// <summary>대쉬가 지나간 자리에 남는 줄기.</summary>
        public void Streak(Vector2 position, Vector2 dir, float radius, Color color)
        {
            var side = new Vector2(-dir.y, dir.x);
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < 2; i++)
            {
                p.position = position + side * (radius * Random.Range(-0.85f, 0.85f));
                p.velocity = dir * Random.Range(-2f, 1f);
                p.startSize = Mathf.Max(0.08f, radius * Random.Range(0.2f, 0.5f));
                p.startLifetime = Random.Range(0.18f, 0.38f);
                p.startColor = Color.Lerp(color, Palette.Paper, Random.value * 0.5f);
                splash.Emit(p, 1);
            }
        }

        /// <summary>세포 조각. 완전히 먹거나 죽을 때 큰 덩어리가 튄다.</summary>
        public void Chunks(Vector2 position, Color color, int count, float radius)
        {
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                p.position = position + dir * (radius * Random.value);
                p.velocity = dir * Random.Range(1.5f, 6f) * Mathf.Sqrt(Mathf.Max(0.4f, radius));
                p.startSize = Mathf.Clamp(radius * Random.Range(0.16f, 0.42f), 0.08f, 1.4f);
                p.startLifetime = Random.Range(0.35f, 0.85f);
                p.rotation = Random.value * 360f;
                p.startColor = Color.Lerp(color, Palette.Tissue, Random.value * 0.45f);
                chunks.Emit(p, 1);
            }
        }

        public void Shockwave(Vector2 position, float radius, Color color, float life)
        {
            if (_settings.wave == null) AddRing(position, radius * 0.15f, radius, color, life);
            else if (Small(radius) && _settings.waveSmall != null) _vfx.Burst(_settings.waveSmall, position, radius, color);
            else _vfx.Wave(_settings.wave, position, radius * 0.15f, radius, color, life);
        }

        public void ShockwaveInward(Vector2 position, float radius, Color color, float life)
        {
            if (_settings.wave == null) AddRing(position, radius, radius * 0.1f, color, life);
            else if (Small(radius) && _settings.pullSmall != null) _vfx.Burst(_settings.pullSmall, position, radius, color);
            else _vfx.Wave(_settings.wave, position, radius, radius * 0.1f, color, life);
        }

        /// <summary>둘레를 여러 그림으로 채우기에는 좁은지.</summary>
        static bool Small(float radius) => radius < CameraRig.Instance.DotSize * 46f;

        void AddRing(Vector2 position, float from, float to, Color color, float life)
        {
            if (_rings.Count > 60) return;
            var ring = _ringPool.Count > 0 ? _ringPool.Pop() : new Ring { renderer = Instantiate(ringPrefab, transform) };
            ring.renderer.gameObject.SetActive(true);
            ring.renderer.transform.position = position;
            ring.age = 0f;
            ring.life = life;
            ring.from = from;
            ring.to = to;
            ring.color = color;
            _rings.Add(ring);
        }

        public void Number(Vector2 position, string text, Color color, float scale) => texts.Show(position, text, color, scale);

        // ───────────────────────── 순간별 연출 ─────────────────────────

        public void PelletEaten(PlayerCell cell, Vector2 position, Color color)
        {
            // 연속으로 먹으면 음이 조금씩 올라간다
            _pelletPitch = Mathf.Min(_pelletPitch + 0.035f, 0.7f);
            Play(FeelEvent.Pellet, position, 1f, color, 1f + _pelletPitch);
            cell.Visual.Punch(0.05f);
        }

        /// <summary>
        /// 내 전체 크기에 비해 얼마나 큰 일인지. 0 = 티도 안 남, 1 = 내 크기만큼.
        /// 세기를 숫자 그대로 재면 후반에는 모든 타격이 최대 세기가 되므로 비율로 잰다.
        /// </summary>
        static float Share(float amount) => Mathf.Clamp01(amount / Mathf.Max(1f, CellWorld.Instance.Player.TotalSize));

        /// <summary>한 번 뜯을 때. 작은 쪽은 큰 쪽으로 쭉 늘어나고, 뜯긴 살점이 빨려 들어간다.</summary>
        /// <param name="gained">내가 뜯었을 때 실제로 커진 크기. 이 값이 숫자로 뜬다</param>
        public void Bite(Cell attacker, Cell victim, Vector2 point, Vector2 dirToVictim, float amount, bool playerAttacks, float gained = 0f)
        {
            float power = Mathf.Clamp(0.55f + Share(amount) * 1.6f, 0.55f, 1.5f);
            Color color = victim.Team == Team.Player ? CellWorld.Instance.Player.CellColor : GlowOf(victim);

            victim.Visual.Pull(-dirToVictim, 0.2f + power * 0.16f);
            victim.Visual.Punch(-0.3f * power);
            victim.Visual.Flash(Color.white, 0.11f);
            attacker.Visual.Pull(dirToVictim, 0.13f + power * 0.08f);
            Drops(point, dirToVictim, attacker, color, Mathf.Clamp(Mathf.RoundToInt(amount / 4f), 3, 9), Mathf.Clamp(victim.Radius * 0.22f, 0.1f, 0.5f));

            if (playerAttacks)
            {
                Play(FeelEvent.Bite, point, power, color, 1f + _combo * _settings.comboPitchStep * 0.5f);
                if (_numberTimer <= 0f)
                {
                    // 커졌으면 실제로 커진 만큼을, 커지지 못했으면 깎은 만큼을 보여 준다
                    bool grew = gained >= 0.5f;
                    Number(victim.Position, (grew ? "+" + Mathf.RoundToInt(gained) : "-" + Mathf.CeilToInt(amount)), grew ? Palette.Paper : Palette.PaperShade, 0.6f + power * 0.3f);
                    _numberTimer = 0.07f;
                }
            }
            else
            {
                Play(FeelEvent.PlayerHurt, point, power, new Color(1f, 0.2f, 0.18f));
                Number(victim.Position, "-" + Mathf.CeilToInt(amount), new Color(1f, 0.35f, 0.3f), 0.8f + power * 0.3f);
                Hurt(0.45f + power * 0.25f);
            }
        }

        /// <summary>던진 것이 맞았을 때.</summary>
        public void ThrowHit(Vector2 point, float lost) => Play(FeelEvent.ThrowHit, point, Mathf.Clamp(0.6f + Share(lost) * 1.6f, 0.6f, 1.6f), Palette.Amber);

        /// <summary>끝까지 먹었을 때. 여기서 가장 크게 반응한다.</summary>
        public void Devour(EnemyCell victim, Cell killer)
        {
            Color color = victim.Data != null ? victim.Data.glow : Color.white;
            var mine = CellWorld.Instance.Player.Biggest;
            float power = Mathf.Clamp(0.35f + (mine != null ? victim.Radius / mine.Radius : 1f) * 0.9f, 0.55f, 1.6f);
            Chunks(victim.Position, color, Mathf.RoundToInt(8 + power * 7), Mathf.Max(0.35f, victim.Radius));

            if (killer != null && killer.Team == Team.Player)
            {
                _combo = _comboTimer > 0f ? Mathf.Min(_combo + 1, 14) : 0;
                _comboTimer = _settings.comboWindow;
                Play(FeelEvent.Devour, victim.Position, power, color, 1f + _combo * _settings.comboPitchStep, victim.Radius * 1.3f);
                killer.Visual.Punch(0.32f + power * 0.18f);
                Drops(victim.Position, Vector2.zero, killer, color, 8, 0.32f);
                if (_combo >= 4) Number(killer.Position + Vector2.up * killer.Radius, "x" + (_combo + 1), Palette.Amber, 0.9f + _combo * 0.05f);
            }
            else Play(FeelEvent.Pop, victim.Position, power, color, 1f, victim.Radius * 1.3f);
        }

        public void PlayerHit(PlayerCell cell, Vector2 point, Vector2 dir, float lost)
        {
            float power = Mathf.Clamp(0.5f + Share(lost) * 3f, 0.5f, 1.5f);
            Color red = new Color(1f, 0.28f, 0.25f);
            cell.Visual.Flash(red, 0.18f);
            cell.Visual.Punch(-0.42f);
            Play(FeelEvent.PlayerHurt, point, power, red);
            CameraRig.Instance.Kick(dir, 2f * power);
            Number(cell.Position, "-" + Mathf.CeilToInt(lost), red, 0.9f + power * 0.25f);
            Splash(point, CellWorld.Instance.Player.CellColor, 6, 5f, 0.2f);
            Hurt(0.5f * power);
        }

        void Hurt(float amount) => _hurt = Mathf.Min(1f, Mathf.Max(_hurt, amount));

        public void PlayerCellDied(PlayerCell cell, Cell killer)
        {
            Color color = CellWorld.Instance.Player.CellColor;
            if (cell.Stats.Has(StatType.LastBurst) && CellWorld.Instance.Player.Cells.Count > 1) { SplitCellDied(cell, killer, color); return; }
            Play(FeelEvent.PlayerCellDied, cell.Position, 1f, color, 1f, cell.Radius * 1.3f);
            Chunks(cell.Position, color, 22, cell.Radius + 0.4f);
            if (killer != null) Drops(cell.Position, Vector2.zero, killer, color, 9, 0.3f);
            Hurt(1f);
        }

        /// <summary>나뉘어 있는 더 좀비의 세포 하나가 죽었다. 수십 개가 잇따라 죽으므로 화면은 건드리지 않고 그 자리에서만 작게 터진다.</summary>
        void SplitCellDied(PlayerCell cell, Cell killer, Color color)
        {
            float k = _settings.splitDeath;
            var s = _settings.Find(FeelEvent.PlayerCellDied);
            if (s != null)
            {
                sfx.Play(s.clip, s.volume * Mathf.Lerp(0.3f, 1f, k), s.pitch * Random.Range(1.15f, 1.35f), s.skip, s.length);
                if (s.effect != null) _vfx.Burst(s.effect, cell.Position, cell.Radius, color, false);
            }
            Chunks(cell.Position, color, Mathf.RoundToInt(22f * k), cell.Radius);
            if (killer != null) Drops(cell.Position, Vector2.zero, killer, color, Mathf.RoundToInt(9f * k), 0.2f);
            Hurt(k);
        }

        public void InfectTick(Cell cell, float lost)
        {
            Color green = new Color(0.6f, 1f, 0.25f);
            cell.Visual.Punch(-0.16f);
            Vector2 at = cell.Position + Random.insideUnitCircle * cell.Radius * 0.7f;
            Splash(at, green, 3, 2.5f, 0.2f);
            if (_settings.infectBubble != null) _vfx.Burst(_settings.infectBubble, at, 0f, green);
            Number(cell.Position, "-" + Mathf.CeilToInt(lost), green, 0.65f);
        }

        public void NodePoint(PlayerCell cell)
        {
            Play(FeelEvent.NodePoint, cell.Position, 1f, Palette.Amber);
            Number(cell.Position + Vector2.up * (cell.Radius + 0.4f), "+1", Palette.Amber, 1.15f);
            cell.Visual.Flash(Palette.Amber, 0.35f);
            cell.Visual.Punch(0.5f);
        }

        public void TicketPicked(Vector2 position)
        {
            Play(FeelEvent.Ticket, position, 1f, Palette.Amber);
            Number(position, "+1", Palette.Paper, 1.15f);
        }

        public void Denied(Cell cell)
        {
            Ui(FeelEvent.Denied);
            if (cell != null) cell.Visual.Punch(-0.22f);
        }

        public void BossAppear(Vector2 position, Color color)
        {
            Play(FeelEvent.BossAppear, position, 1f, color);
            sfx.Duck(0.1f);
            SlowMotion(0.3f, 1.5f);
            CameraRig.Instance.Focus(() => CellWorld.Instance.Boss.Leader != null ? CellWorld.Instance.Boss.Leader.Position : position, 1.5f, 0.85f);
        }

        public void BossPhase(BossCell leader)
        {
            if (leader == null) return;
            Play(FeelEvent.BossPhase, leader.Position, 1f, CellWorld.Instance.Boss.Data.glow);
            leader.Visual.Punch(0.9f);
            leader.Visual.Flash(Color.white, 0.4f);
            CellWorld.Instance.Bullets.TurnIntoPellets();
        }

        public void BossBodyDied(BossCell body, bool last)
        {
            Color color = CellWorld.Instance.Boss.Data.glow;
            Chunks(body.Position, color, last ? 60 : 18, body.Radius + 0.8f);
            if (!last) { Play(FeelEvent.Devour, body.Position, 1.3f, color); return; }
            Play(FeelEvent.BossDie, body.Position, 1f, color);
            Shockwave(body.Position, 16f, Palette.Amber, 0.9f);
            SlowMotion(0.22f, 0.9f);
            StartCoroutine(Aftershocks(body.Position, body.Radius + 2f, color, 9));
            sfx.Duck(0f);
        }

        /// <summary>죽은 줄 알았던 보스가 다시 일어나는 순간. 게임에서 가장 큰 연출이다.</summary>
        public void BossRisen(Vector2 position, Color color, float radius)
        {
            Play(FeelEvent.BossAppear, position, 1.3f, color, 0.8f);
            Play(FeelEvent.BossDie, position, 0.8f, color, 0.7f);
            Flash(color, 0.55f);
            for (int i = 0; i < 4; i++) Shockwave(position, (8f + i * 7f) * CellWorld.Instance.ViewScale, i % 2 == 0 ? color : Palette.Paper, 0.45f + i * 0.2f);
            Chunks(position, color, 60, radius);
            SlowMotion(0.25f, 1.6f);
            CameraRig.Instance.Focus(() => CellWorld.Instance.Boss.Leader != null ? CellWorld.Instance.Boss.Leader.Position : position, 1.9f, 0.78f);
        }

        /// <summary>큰 몸이 무너질 때 여기저기서 이어서 터진다.</summary>
        IEnumerator Aftershocks(Vector2 center, float radius, Color color, int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForSecondsRealtime(0.09f + 0.02f * i);
                Vector2 at = center + Random.insideUnitCircle * radius;
                Shockwave(at, radius * Random.Range(0.35f, 0.8f), i % 2 == 0 ? color : Palette.Paper, 0.35f);
                Chunks(at, color, 6, radius * 0.4f);
                Play(FeelEvent.Explode, at, 0.55f, color, 1f + i * 0.05f, radius * 0.4f);
            }
        }

        public void GiantAppear(EnemyCell giant)
        {
            Play(FeelEvent.GiantAppear, giant.Position, 1f, giant.Data.glow);
            sfx.Duck(0.35f);
            GameFlow.Instance.AnnounceGiant(giant);
        }

        public void GiantDied(EnemyCell giant)
        {
            Color color = giant.Data.glow;
            Play(FeelEvent.GiantDie, giant.Position, 1f, color);
            Chunks(giant.Position, color, 40, giant.Radius + 0.6f);
            Shockwave(giant.Position, giant.Radius * 3f + 4f, Palette.Amber, 0.7f);
            SlowMotion(0.3f, 0.45f);
            StartCoroutine(Aftershocks(giant.Position, giant.Radius + 1.5f, color, 5));
        }

        /// <summary>맞을 뻔한 것을 피했다. 몸이 옆으로 휙 늘어난다.</summary>
        public void Dodged(PlayerCell cell)
        {
            cell.Visual.Pull(Random.insideUnitCircle.normalized, 0.4f);
            cell.Visual.Flash(Palette.Paper, 0.18f);
            Shockwave(cell.Position, cell.Radius * 1.4f, Palette.Paper.WithAlpha(0.5f), 0.2f);
        }

        public void Revived(PlayerCell cell, float radius)
        {
            Play(FeelEvent.Revive, cell.Position, 1f, Palette.Amber);
            Shockwave(cell.Position, radius, Palette.Amber, 0.6f);
            Shockwave(cell.Position, radius * 0.6f, Palette.Paper, 0.4f);
            SlowMotion(0.2f, 0.5f);
            cell.Visual.Flash(Palette.Paper, 0.6f);
            cell.Visual.Punch(1f);
        }

        /// <summary>보스를 잡은 뒤 남은 적이 차례로 터질 때. order는 0에서 1로 올라간다.</summary>
        public void Pop(EnemyCell enemy, float order)
        {
            Play(FeelEvent.Pop, enemy.Position, enemy.Giant ? 1.4f : 0.6f, enemy.Data.glow, 1f + order * 0.6f, enemy.Radius * 1.5f);
            Chunks(enemy.Position, enemy.Data.glow, 7, enemy.Radius);
        }

        public void ZoneTick(Cell cell, float lost, Color color)
        {
            cell.Visual.Punch(-0.15f);
            cell.Visual.Flash(color, 0.15f);
            Splash(cell.Position + Random.insideUnitCircle * cell.Radius, color, 3, 2.5f, 0.2f);
            Number(cell.Position, "-" + Mathf.CeilToInt(lost), new Color(1f, 0.35f, 0.3f), 0.65f);
            Hurt(0.25f);
        }

        /// <summary>죽기 직전이면 화면 가장자리가 심장처럼 뛴다.</summary>
        void TickDanger(float dt)
        {
            var world = CellWorld.Instance;
            if (!world.Running || GameFlow.Instance.Run == null || world.Player.Cells.Count == 0 || world.Player.TotalSize > world.Config.deathSize * 3.2f) { _dangerBeat = 0f; return; }
            _dangerBeat -= dt;
            if (_dangerBeat > 0f) return;
            _dangerBeat = 0.75f;
            Hurt(0.7f);
            Play(FeelEvent.Heartbeat, world.Player.Center, 0.5f, Palette.Blood, 1.25f);
        }
        float _dangerBeat;

        static Color GlowOf(Cell cell)
        {
            if (cell is BossCell) return CellWorld.Instance.Boss.Data.glow;
            return cell is EnemyCell e && e.Data != null ? e.Data.glow : Color.white;
        }

        /// <summary>뜯긴 살점이 target에게 휘어져 빨려 들어간다. 도착할 때마다 target이 꿀꺽 부푼다.</summary>
        void Drops(Vector2 from, Vector2 burstDir, Cell target, Color color, int count, float size)
        {
            for (int i = 0; i < count && _droplets.Count < 220; i++)
            {
                Droplet d;
                if (_dropletPool.Count > 0) d = _dropletPool.Pop();
                else
                {
                    var r = Instantiate(dropletPrefab, transform);
                    d = new Droplet { transform = r.transform, renderer = r };
                }
                d.target = target;
                d.position = from + Random.insideUnitCircle * size;
                d.velocity = (burstDir * 0.8f + Random.insideUnitCircle).normalized * Random.Range(4f, 9f);
                d.age = -Random.value * 0.06f;
                d.size = size * Random.Range(0.6f, 1.2f);
                d.feeds = i % 3 == 0;
                d.renderer.color = Color.Lerp(color, Color.white, 0.25f);
                if (_settings.shreds != null) d.renderer.sprite = _settings.shreds.Any();
                d.transform.gameObject.SetActive(true);
                d.transform.position = d.position;
                _droplets.Add(d);
            }
        }

        public void ClearWorldEffects()
        {
            foreach (var d in _droplets) { d.transform.gameObject.SetActive(false); _dropletPool.Push(d); }
            _droplets.Clear();
            texts.Clear();
            splash.Clear();
            chunks.Clear();
            _vfx.Clear();
            StopAllCoroutines();
            _hurt = 0f;
        }

        // ───────────────────────── 매 프레임 ─────────────────────────

        void Update()
        {
            float now = Time.unscaledTime;
            if (GameFlow.Instance != null && !GameFlow.Instance.Paused)
                Time.timeScale = now < _stopUntil ? 0.04f : now < _slowUntil ? _slowScale : 1f;

            float real = Time.unscaledDeltaTime;
            float dt = Time.deltaTime;
            _comboTimer -= dt;
            _numberTimer -= dt;
            _pelletPitch = Mathf.MoveTowards(_pelletPitch, 0f, dt * 0.35f);

            _flash = Mathf.MoveTowards(_flash, 0f, real * 3.2f);
            flashImage.color = flashImage.color.WithAlpha(_flash);
            flashImage.enabled = _flash > 0.001f;

            _hurt = Mathf.MoveTowards(_hurt, 0f, real * 1.7f);
            hurtImage.color = hurtImage.color.WithAlpha(_hurt);
            hurtImage.enabled = _hurt > 0.001f;

            TickDroplets(dt);
            TickRings(dt);
            _vfx.Tick(dt);
            TickDanger(dt);
        }

        void TickDroplets(float dt)
        {
            for (int i = _droplets.Count - 1; i >= 0; i--)
            {
                var d = _droplets[i];
                d.age += dt;
                bool lost = d.target == null || !d.target.Alive;
                if (!lost && d.age > 0.07f)
                {
                    Vector2 to = d.target.Position - d.position;
                    float pull = 40f + d.age * 260f;
                    d.velocity = Vector2.Lerp(d.velocity, to.normalized * (10f + d.age * 40f), 1f - Mathf.Exp(-pull * 0.12f * dt * 2f));
                    if (to.magnitude < d.target.Radius * 0.55f || d.age > 0.8f)
                    {
                        if (d.feeds) d.target.Visual.Punch(0.08f);
                        lost = true;
                    }
                }
                if (lost || d.age > 0.9f)
                {
                    d.transform.gameObject.SetActive(false);
                    _dropletPool.Push(d);
                    _droplets.RemoveAt(i);
                    continue;
                }
                d.position += d.velocity * dt;
                d.transform.position = d.position;
                float stretch = Mathf.Clamp(d.velocity.magnitude * 0.05f, 0f, 1.1f);
                d.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.velocity.y, d.velocity.x) * Mathf.Rad2Deg);
                d.transform.localScale = new Vector3(d.size * (1f + stretch), d.size * (1f - stretch * 0.35f), 1f);
            }
        }

        void TickRings(float dt)
        {
            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                var r = _rings[i];
                r.age += dt;
                float t = r.age / r.life;
                if (t >= 1f)
                {
                    r.renderer.gameObject.SetActive(false);
                    _ringPool.Push(r);
                    _rings.RemoveAt(i);
                    continue;
                }
                float eased = 1f - (1f - t) * (1f - t) * (1f - t);
                float radius = Mathf.Lerp(r.from, r.to, eased);
                r.renderer.transform.localScale = Vector3.one * (radius * 2f / r.renderer.sprite.bounds.size.x);
                r.renderer.color = r.color.WithAlpha((1f - t) * 0.8f);
            }
        }
    }
}
