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
        [Tooltip("능력 장면에 나오는 세포들")] public SceneCast sceneCast;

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

        /// <summary>이 세포로 시작할 수 있는지. 이 세포를 여는 연구 노드가 하나도 없으면 처음부터 열려 있다.</summary>
        public bool IsUnlocked(TechType type, SaveData save)
        {
            bool locked = false;
            foreach (var meta in metaUpgrades)
            {
                if (meta == null || meta.unlocks == TechType.None || meta.unlocks != type) continue;
                if (save.Has(meta)) return true;
                locked = true;
            }
            return !locked;
        }

        public TechTreeData Tech(TechType type)
        {
            for (int i = 0; i < techs.Count; i++)
                if (techs[i] != null && techs[i].type == type) return techs[i];
            return null;
        }

        /// <summary>
        /// 등급을 먼저 정하고, 그 등급 안에서 아직 없는 것 하나를 뽑는다.
        /// A·S급을 전부 가졌으면 바로 아래 등급에서 뽑고, C·B급을 전부 가졌으면 같은 것이 또 나온다. 숫자뿐이라 겹쳐도 그대로 더해진다.
        /// 뽑기권이 보장하는 등급 아래로는 내려가지 않는다. 그 등급마저 전부 가졌으면 같은 것이 또 나온다.
        /// </summary>
        /// <param name="owned">이미 가진 DNA</param>
        /// <param name="tech">고른 시작 노드. 이 세포에게 쓸모없는 DNA는 빠진다. 아직 안 골랐으면 없음</param>
        /// <param name="luck">A급 이상의 가중치에 곱하는 값</param>
        /// <param name="floor">뽑기권이 보장하는 가장 낮은 등급</param>
        public DnaData RollDna(List<DnaData> owned, TechType tech, float luck = 1f, Grade floor = Grade.C)
        {
            var grade = config.RollGrade(luck, floor);
            for (int g = (int)grade; g >= (int)floor; g--)
            {
                var found = PickFrom((Grade)g, owned, tech);
                if (found == null && (g <= (int)Grade.B || g == (int)floor)) found = PickFrom((Grade)g, null, tech);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>시작 노드를 고르기 전에는 누구에게나 쓸모 있는 것만 나온다.</summary>
        static bool Suits(DnaData d, TechType tech) =>
            tech == TechType.None ? d.only == TechType.None && d.uselessFor.Count == 0 : (d.only == TechType.None || d.only == tech) && !d.uselessFor.Contains(tech);

        DnaData PickFrom(Grade grade, List<DnaData> owned, TechType tech)
        {
            bool Fits(DnaData d) => d != null && d.inGacha && d.weight > 0f && d.grade == grade && Suits(d, tech) && (owned == null || !owned.Contains(d));
            float sum = 0f;
            foreach (var d in dnas) if (Fits(d)) sum += d.weight;
            float roll = Random.value * sum;
            DnaData last = null;
            foreach (var d in dnas)
            {
                if (!Fits(d)) continue;
                last = d;
                roll -= d.weight;
                if (roll <= 0f) break;
            }
            return last;
        }
    }
}
