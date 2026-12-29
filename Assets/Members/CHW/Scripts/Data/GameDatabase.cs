using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 모든 데이터 파일 목록. 에디터에서 파일을 만들거나 지우면 자동으로 갱신된다(GameDatabaseUpdater).
    /// </summary>
    [CreateAssetMenu(menuName = "세포게임/데이터 목록", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject
    {
        public GameConfig config;
        public FeelSettings feel;

        [Header("아래 목록은 자동으로 채워진다")]
        public List<TechTreeData> techs = new List<TechTreeData>();
        public List<DnaData> dnas = new List<DnaData>();
        public List<StageData> stages = new List<StageData>();
        public List<MetaUpgradeData> metaUpgrades = new List<MetaUpgradeData>();

        /// <summary>시작 노드들. 공용 변이 모음은 빠진다.</summary>
        public List<TechTreeData> StartNodes()
        {
            var list = new List<TechTreeData>();
            foreach (var t in techs) if (t != null && t.type != TechType.None) list.Add(t);
            list.Sort((a, b) => a.type.CompareTo(b.type));
            return list;
        }

        public TechTreeData Tech(TechType type)
        {
            for (int i = 0; i < techs.Count; i++)
                if (techs[i] != null && techs[i].type == type) return techs[i];
            return null;
        }

        /// <summary>등급을 먼저 정하고, 그 등급 안에서 하나를 뽑는다. 비어 있는 등급은 건너뛴다.</summary>
        /// <param name="atLeast">이 등급 이상만 나온다</param>
        /// <param name="owned">이미 가진 DNA. 같은 등급 안에서 훨씬 덜 나온다</param>
        /// <param name="luck">A급 이상의 가중치에 곱하는 값</param>
        public DnaData RollDna(DnaGrade atLeast = DnaGrade.C, HashSet<DnaData> owned = null, float luck = 1f)
        {
            float Chance(DnaGrade g) => config.WeightOf(g) * (g >= DnaGrade.A ? luck : 1f);
            float total = 0f;
            for (int g = (int)atLeast; g < 4; g++)
                if (GradeWeight((DnaGrade)g) > 0f) total += Chance((DnaGrade)g);
            if (total <= 0f) return null;

            float roll = Random.value * total;
            DnaGrade picked = atLeast;
            for (int g = (int)atLeast; g < 4; g++)
            {
                if (GradeWeight((DnaGrade)g) <= 0f) continue;
                picked = (DnaGrade)g;
                roll -= Chance(picked);
                if (roll <= 0f) break;
            }

            float Weight(DnaData d) => d.weight * (owned != null && owned.Contains(d) ? 0.12f : 1f);
            float sum = 0f;
            foreach (var dna in dnas) if (dna != null && dna.inGacha && dna.grade == picked) sum += Weight(dna);
            float inner = Random.value * sum;
            DnaData last = null;
            foreach (var dna in dnas)
            {
                if (dna == null || !dna.inGacha || dna.grade != picked || dna.weight <= 0f) continue;
                last = dna;
                inner -= Weight(dna);
                if (inner <= 0f) break;
            }
            return last;
        }

        float GradeWeight(DnaGrade grade)
        {
            float sum = 0f;
            foreach (var dna in dnas)
                if (dna != null && dna.inGacha && dna.grade == grade) sum += dna.weight;
            return sum;
        }
    }
}
