using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>라운드 데이터에 적힌 대로 화면 밖에서 적을 내보낸다.</summary>
    public class EnemySpawner : MonoBehaviour
    {
        /// <summary>내 세포의 이 배수보다 커질 수 있는 적부터 난이도에 따라 더 커진다. 그보다 작은 적은 먹잇감이다.</summary>
        const float ThreatRatio = 0.45f;

        readonly List<SpawnEntry> _entries = new List<SpawnEntry>();
        readonly List<float> _timers = new List<float>();
        float _elapsed;

        CellWorld World => CellWorld.Instance;

        /// <param name="extra">난이도 때문에 더 나오는 적</param>
        public void Begin(List<SpawnEntry> entries, List<SpawnEntry> extra = null)
        {
            Stop();
            _entries.AddRange(entries);
            if (extra != null) _entries.AddRange(extra);
            _elapsed = 0f;
            _timers.Clear();
            for (int i = 0; i < _entries.Count; i++) _timers.Add(Random.Range(0f, 0.6f));
        }

        public void Stop() => _entries.Clear();

        public void Tick(float dt)
        {
            if (_entries.Count == 0) return;
            _elapsed += dt;
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.enemy == null || _elapsed < e.from || (e.until > 0f && _elapsed > e.until)) continue;
                _timers[i] -= dt;
                if (_timers[i] > 0f) continue;
                // 뒤쪽 맵일수록 위협적인 적만 더 자주, 더 많이 나온다
                float more = IsThreat(e.enemy) && !e.enemy.giant ? 1f + World.Level.enemyCount / 100f : 1f;
                _timers[i] += Mathf.Max(0.05f, e.interval / more);

                int room = Mathf.Min(Mathf.RoundToInt(e.maxAlive * more) - World.CountAlive(e.enemy), World.Config.maxEnemies - World.Enemies.Count);
                if (e.enemy.giant) room = Mathf.Min(1, World.Level.giants - World.CountGiants());
                for (int n = 0; n < e.count && n < room; n++)
                {
                    float size = RollSize(e.enemy);
                    var enemy = World.SpawnEnemy(e.enemy, OutsideScreen(World.Config.RadiusOf(size)), size);
                    if (e.enemy.giant) Feel.Instance.GiantAppear(enemy);
                }
            }
        }

        static bool IsThreat(EnemyData data) => data.playerSizeRatio.y >= ThreatRatio;

        /// <summary>정해진 크기와 "내 세포 대비 크기"를 데이터에 적힌 비율로 섞는다.</summary>
        public float RollSize(EnemyData data)
        {
            float fixedSize = Random.Range(data.sizeRange.x, data.sizeRange.y);
            var biggest = World.Player.Biggest;
            if (biggest == null) return fixedSize;
            // 거대 적은 내가 잘게 나뉘어 있어도 작아지지 않는다
            float mine = data.giant ? Mathf.Max(biggest.Size, World.Player.TotalSize * 0.6f) : biggest.Size;
            float relative = mine * Random.Range(data.playerSizeRatio.x, data.playerSizeRatio.y);
            if (IsThreat(data)) relative *= 1f + World.Level.enemySize / 100f;
            float size = Mathf.Max(World.Config.deathSize * 1.3f, Mathf.Lerp(fixedSize, relative, data.followPlayerSize));
            return data.giant ? Mathf.Min(size, World.Config.SizeOf(CameraRig.Instance.HalfHeight * World.Config.giantMaxScreen)) : size;
        }

        /// <summary>반지름이 radius인 적이 보이지 않는, 화면 바로 밖 자리를 찾는다.</summary>
        public Vector2 OutsideScreen(float radius)
        {
            var cam = CameraRig.Instance;
            Vector2 center = cam.Position;
            float reach = cam.HalfDiagonal + World.Config.spawnMargin + radius;
            if (World.Endless)
            {
                // 달리고 있으면 앞쪽에서 더 많이 나온다. 그래야 어디로 가든 적을 만난다
                Vector2 ahead = World.Player.Biggest != null ? World.Player.Biggest.Velocity : Vector2.zero;
                return center + (Random.insideUnitCircle.normalized + Vector2.ClampMagnitude(ahead * 0.2f, 0.7f)).normalized * reach;
            }
            for (int i = 0; i < 14; i++)
            {
                Vector2 p = center + Random.insideUnitCircle.normalized * reach;
                if (p.magnitude < World.ArenaRadius * 0.96f) return p;
            }
            // 맵 가장자리에 붙어 있으면 반대편 벽 근처에서 나온다
            Vector2 away = center.sqrMagnitude > 0.1f ? -center.normalized : Random.insideUnitCircle.normalized;
            return Quaternion.Euler(0f, 0f, Random.Range(-70f, 70f)) * away * (World.ArenaRadius * 0.9f);
        }
    }
}
