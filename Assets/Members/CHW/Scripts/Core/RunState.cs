using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    public enum ControlHint { Move, Dash, Throw, Split, Merge, Done }

    /// <summary>한 판 동안만 유지되는 상태. 죽으면 통째로 버린다.</summary>
    public class RunState
    {
        /// <summary>고른 시작 노드. 아직 안 골랐으면 null.</summary>
        public TechTreeData tech;
        /// <summary>지금까지 고른 노드. 고른 순서대로다.</summary>
        public readonly List<NodePick> picked = new List<NodePick>();
        /// <summary>지금 고를 수 있는 노드. 시작 노드를 고르기 전에는 비어 있다.</summary>
        public readonly List<NodePick> choices = new List<NodePick>();
        /// <summary>뽑은 DNA. 뽑는 순간부터 이번 판이 끝날 때까지 모든 세포에 늘 적용된다.</summary>
        public readonly List<DnaData> dna = new List<DnaData>();
        public readonly List<StageData> cleared = new List<StageData>();
        /// <summary>지금 고를 수 있는 맵.</summary>
        public readonly List<StageData> stageChoices = new List<StageData>();

        public int nodePoints;
        public int pointsEarned;
        public float xp;
        /// <summary>가진 뽑기권. 보장하는 가장 낮은 등급마다 따로 센다. 보통 뽑기권은 C 칸이다.</summary>
        readonly int[] _tickets = new int[4];
        /// <summary>지금까지 뽑은 횟수.</summary>
        public int pulls;
        public int kills;
        public int giants;
        public int bossKills;
        public float playTime;
        public float biggestSize;
        // 안내 전에 성공한 동작도 기억한다. 라운드가 바뀌어도 이어서 안내한다.
        public bool hasSplit, hasMerged, hasDashed, hasThrown;
        public ControlHint Hint { get; private set; } = ControlHint.Move;
        float _hintTime;

        public void UpdateHint(float dt, bool moved, int cellCount)
        {
            if (Hint == ControlHint.Done) return;
            _hintTime += dt;
            // 이미 해 본 조작도 순서대로 잠깐 보여 준다.
            if (_hintTime < (Hint == ControlHint.Move ? 2f : 0.9f)) return;
            switch (Hint)
            {
                case ControlHint.Move when moved:
                    Hint = ControlHint.Dash;
                    break;
                case ControlHint.Dash when hasDashed:
                    Hint = tech != null && tech.type == TechType.Red ? ControlHint.Throw : ControlHint.Split;
                    break;
                case ControlHint.Throw when hasThrown:
                    Hint = ControlHint.Split;
                    break;
                case ControlHint.Split when hasSplit && (cellCount > 1 || hasMerged):
                    Hint = ControlHint.Merge;
                    break;
                case ControlHint.Merge when hasMerged:
                    Hint = ControlHint.Done;
                    break;
                case ControlHint.Merge when cellCount == 1:
                    // 분열한 세포가 잡아먹혔다면 다시 나눌 수 있게 안내한다.
                    Hint = ControlHint.Split;
                    hasSplit = false;
                    break;
                default: return;
            }
            _hintTime = 0f;
        }

        // ───────────────────────── 노드 ─────────────────────────

        /// <summary>시작 노드를 고른다. 그 뒤로는 이 시작 노드의 모든 노드와 공용 변이가 후보로 나온다.</summary>
        public bool TryStart(TechTreeData start, GameDatabase db)
        {
            if (tech != null || nodePoints < 1) return false;
            nodePoints--;
            tech = start;
            FillChoices(db);
            return true;
        }

        public bool TryPick(NodePick pick, GameDatabase db)
        {
            if (nodePoints < 1 || !choices.Contains(pick)) return false;
            nodePoints--;
            picked.Add(pick);
            FillChoices(db);
            return true;
        }

        /// <summary>
        /// 고른 횟수가 다 차지 않은 노드는 언제든 다시 나온다. 공용 변이가 얼마나 섞이는지는 GameConfig의 commonNodeWeight에 있다.
        /// </summary>
        void FillChoices(GameDatabase db)
        {
            choices.Clear();
            var pool = new List<(TechNode node, float weight)>();
            foreach (var node in tech.nodes)
                if (IsUseful(node)) pool.Add((node, node.weight));
            var common = db.Tech(TechType.None);
            if (common != null)
                foreach (var node in common.nodes)
                    if ((node.only == TechType.None || node.only == tech.type) && IsUseful(node)) pool.Add((node, node.weight * db.config.commonNodeWeight));

            while (choices.Count < db.config.nodeChoices && pool.Count > 0)
            {
                float total = 0f;
                foreach (var p in pool) total += Mathf.Max(0.0001f, p.weight);
                float roll = Random.value * total;
                int at = 0;
                while (at < pool.Count - 1 && (roll -= Mathf.Max(0.0001f, pool[at].weight)) > 0f) at++;
                choices.Add(new NodePick(pool[at].node, TimesPicked(pool[at].node) + 1));
                pool.RemoveAt(at);
            }
        }

        int TimesPicked(TechNode node)
        {
            int n = 0;
            foreach (var p in picked) if (p.node == node) n++;
            return n;
        }

        /// <summary>아직 더 고를 수 있고, 지금 가진 것으로 효과를 볼 수 있는 노드인지.</summary>
        bool IsUseful(TechNode node)
        {
            if (TimesPicked(node) >= node.maxPicks) return false;
            // 특수 능력 피해는 특수 능력이 있는 DNA를 뽑은 뒤에만 나온다. 안 그러면 꽝이다. 서큐버스의 촉수도 특수 능력이다
            bool forAbility = node.stats.Exists(m => m.stat == StatType.AbilityPower);
            return !forAbility || tech.Tendrils != null || dna.Exists(d => d.abilities.Count > 0);
        }

        // ───────────────────────── 뽑기 ─────────────────────────

        /// <summary>모든 뽑기권을 합친 수.</summary>
        public int Tickets { get { int n = 0; foreach (int count in _tickets) n += count; return n; } }

        /// <summary>다음에 쓸 뽑기권이 보장하는 등급. 늘 높은 것부터 쓴다.</summary>
        public Grade NextTicket
        {
            get
            {
                for (int g = _tickets.Length - 1; g > 0; g--) if (_tickets[g] > 0) return (Grade)g;
                return Grade.C;
            }
        }

        /// <param name="floor">이 등급 이상만 나오는 뽑기권. 비우면 보통 뽑기권이다</param>
        public void AddTickets(int count, Grade floor = Grade.C) => _tickets[(int)floor] += count;

        /// <summary>가장 높은 뽑기권 한 장으로 DNA를 뽑는다. 뽑자마자 모든 세포에 적용된다.</summary>
        public DnaData Pull(GameDatabase db)
        {
            if (Tickets <= 0) return null;
            var ticket = NextTicket;
            var player = CellWorld.Instance.Player;
            var got = db.RollDna(dna, tech != null ? tech.type : TechType.None, player.SharedStats.Multiplier(StatType.GachaLuck), ticket);
            if (got == null) { Debug.LogWarning("뽑기에 넣을 DNA가 하나도 없습니다."); return null; }
            _tickets[(int)ticket]--;
            pulls++;
            dna.Add(got);
            player.RebuildStats();
            return got;
        }

        // ───────────────────────── 합성 ─────────────────────────

        /// <summary>이 등급을 전부 녹이면 나오는 뽑기권 수.</summary>
        public int Pairs(Grade grade, GameConfig config) => config.CanFuse(grade) ? dna.FindAll(d => d.grade == grade).Count / config.fuseCost : 0;

        /// <summary>합성에 넣을 수 있는 DNA. 같은 등급끼리만 녹으므로 짝이 없는 등급은 빠진다. 지금 가진 순서대로다.</summary>
        public List<DnaData> Fusable(GameConfig config) => dna.FindAll(d => Pairs(d.grade, config) > 0);

        /// <summary>같은 등급의 DNA를 녹여 뽑기권 한 장을 만든다. 높은 등급을 녹일수록 좋은 뽑기권이 나온다. 녹인 DNA의 효과는 바로 사라진다.</summary>
        public bool Fuse(List<DnaData> given, GameConfig config)
        {
            if (given.Count != config.fuseCost || !config.CanFuse(given[0].grade) || given.Exists(d => d.grade != given[0].grade)) return false;
            foreach (var d in given) dna.Remove(d);
            AddTickets(1, config.TicketFrom(given[0].grade));
            CellWorld.Instance.Player.RebuildStats();
            return true;
        }

        // ───────────────────────── 맵 ─────────────────────────

        /// <summary>다음에 갈 수 있는 맵을 무작위로 정한다. 마지막 차례에는 마지막 맵만 나온다.</summary>
        public void RollStages(GameDatabase db)
        {
            stageChoices.Clear();
            var pool = new List<StageData>();
            bool last = cleared.Count >= db.config.stagesPerRun - 1;
            foreach (var s in db.stages) if (s != null && s.isFinal == last && !cleared.Contains(s)) pool.Add(s);
            while (stageChoices.Count < db.config.stageChoices && pool.Count > 0)
            {
                int i = Random.Range(0, pool.Count);
                stageChoices.Add(pool[i]);
                pool.RemoveAt(i);
            }
            // 카드가 인체 그림의 아래쪽 맵부터 놓이게 한다
            stageChoices.Sort((a, b) => a.mapPosition.y.CompareTo(b.mapPosition.y));
        }

        // ───────────────────────── 능력치 ─────────────────────────

        /// <summary>연구, DNA, 노드를 합친 능력치. 모든 내 세포가 똑같이 쓴다.</summary>
        public void BuildSharedStats(StatSheet sheet, GameDatabase db, SaveData save)
        {
            sheet.Clear();
            foreach (var meta in db.metaUpgrades)
                if (meta != null && save.Has(meta)) sheet.Add(meta.stats);
            foreach (var d in dna) sheet.Add(d.stats);

            if (tech == null) return;
            sheet.Add(tech.baseStats);
            foreach (var pick in picked) sheet.Add(pick.stats);
            sheet.Add(new StatModifier(StatType.SizeLimit, ModifierMode.Percent, db.config.sizeLimitPerStage), cleared.Count);
        }

        public void CollectAbilities(List<CellAbility> result)
        {
            result.Clear();
            // DNA가 바닥나서 같은 것을 또 뽑았을 때, 능력까지 두 번 터지지는 않게 한다
            foreach (var d in dna) foreach (var ability in d.abilities) if (!result.Contains(ability)) result.Add(ability);
            if (tech == null) return;
            result.AddRange(tech.baseAbilities);
        }
    }
}
