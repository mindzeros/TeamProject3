using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>한 판 동안만 유지되는 상태. 죽으면 통째로 버린다.</summary>
    public class RunState
    {
        /// <summary>고른 시작 노드. 아직 안 골랐으면 null.</summary>
        public TechTreeData tech;
        /// <summary>지금까지 고른 노드. 고른 순서대로다.</summary>
        public readonly List<TechNode> picked = new List<TechNode>();
        /// <summary>지금 고를 수 있는 노드. 시작 노드를 고르기 전에는 비어 있다.</summary>
        public readonly List<TechNode> choices = new List<TechNode>();
        public readonly List<DnaData> storage = new List<DnaData>();
        public readonly List<StageData> cleared = new List<StageData>();
        /// <summary>지금 고를 수 있는 맵.</summary>
        public readonly List<StageData> stageChoices = new List<StageData>();

        public int nodePoints;
        public int pointsEarned;
        public float xp;
        public int tickets;
        /// <summary>지금까지 뽑은 횟수와, 그중 A급 이상이 나온 횟수.</summary>
        public int pulls, highPulls;
        public int kills;
        public int giants;
        public int bossKills;
        public float playTime;
        public float biggestSize;
        /// <summary>조작 안내는 처음 한 번 써 볼 때까지만 보여 준다.</summary>
        public bool hasSplit, hasMerged, hasDashed, hasThrown;

        // ───────────────────────── 노드 ─────────────────────────

        /// <summary>시작 노드를 고른다. 다른 시작 노드의 가지로는 더 이상 갈 수 없다.</summary>
        public bool TryStart(TechTreeData start, GameDatabase db)
        {
            if (tech != null || nodePoints < 1) return false;
            nodePoints--;
            tech = start;
            FillChoices(start.first, db);
            return true;
        }

        public bool TryPick(TechNode node, GameDatabase db)
        {
            if (nodePoints < 1 || !choices.Contains(node)) return false;
            nodePoints--;
            picked.Add(node);
            FillChoices(node.next, db);
            return true;
        }

        void FillChoices(List<string> ids, GameDatabase db)
        {
            choices.Clear();
            foreach (string id in ids)
            {
                var node = tech.Find(id);
                if (node != null) choices.Add(node);
            }
            if (choices.Count > 0) return;

            // 가지 끝: 공용 변이 중에서 무작위로 셋. 특수 능력이 있는 변이는 한 번만 나오고, 내 시작 노드 전용이 있으면 하나는 꼭 섞인다
            var common = db.Tech(TechType.None);
            if (common == null) return;
            var pool = new List<TechNode>();
            foreach (var node in common.nodes)
                if ((node.only == TechType.None || node.only == tech.type) && (node.abilities.Count == 0 || !picked.Contains(node))) pool.Add(node);
            var own = pool.FindAll(n => n.only != TechType.None);
            if (own.Count > 0)
            {
                choices.Add(own[Random.Range(0, own.Count)]);
                pool.Remove(choices[0]);
            }
            while (choices.Count < 3 && pool.Count > 0)
            {
                int i = Random.Range(0, pool.Count);
                choices.Add(pool[i]);
                pool.RemoveAt(i);
            }
            int place = Random.Range(0, choices.Count);
            (choices[0], choices[place]) = (choices[place], choices[0]);
        }

        // ───────────────────────── 뽑기 ─────────────────────────

        /// <summary>뽑기권 한 장으로 DNA를 뽑아 보관함에 넣는다. 시작 뽑기에는 A급 이상이 정해진 수만큼 꼭 섞인다.</summary>
        public DnaData Pull(GameDatabase db)
        {
            if (tickets <= 0) return null;
            int left = db.config.startPulls - pulls;
            bool must = left > 0 && db.config.startGuaranteedA - highPulls >= left;
            var owned = new HashSet<DnaData>(storage);
            foreach (var cell in CellWorld.Instance.Player.Cells) owned.UnionWith(cell.Dna);
            var dna = db.RollDna(must ? DnaGrade.A : DnaGrade.C, owned, CellWorld.Instance.Player.SharedStats.Multiplier(StatType.GachaLuck));
            if (dna == null) { Debug.LogWarning("뽑기에 넣을 DNA가 하나도 없습니다."); return null; }
            tickets--;
            pulls++;
            if (dna.grade >= DnaGrade.A) highPulls++;
            storage.Add(dna);
            return dna;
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

        /// <summary>노드와 연구를 합친, 모든 내 세포가 공유하는 능력치.</summary>
        public void BuildSharedStats(StatSheet sheet, GameDatabase db, SaveData save)
        {
            sheet.Clear();
            foreach (var meta in db.metaUpgrades)
                if (meta != null) sheet.Add(meta.stats, save.LevelOf(meta));

            if (tech == null) return;
            sheet.Add(tech.baseStats);
            foreach (var node in picked) sheet.Add(node.stats);
            sheet.Add(new StatModifier(StatType.SizeLimit, ModifierMode.Percent, db.config.sizeLimitPerStage), cleared.Count);
        }

        public void CollectAbilities(List<CellAbility> result)
        {
            result.Clear();
            if (tech == null) return;
            result.AddRange(tech.baseAbilities);
            foreach (var node in picked) result.AddRange(node.abilities);
        }
    }
}
