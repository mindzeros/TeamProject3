using System;
using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>성장 노드. 평범한 수치 강화만 담는다. 특별한 능력은 A·S급 DNA에 있다.</summary>
    [Serializable]
    public class TechNode
    {
        [Tooltip("다른 노드가 이 노드를 가리킬 때 쓰는 이름. 이 파일 안에서 겹치면 안 된다")] public string id = "node";
        public string displayName = "노드";
        [Tooltip("숫자로 안 되는 효과만 짧게 적는다. {s0}은 능력치 첫 줄의 값, {a0.percent}는 첫 특수 능력의 percent 값으로 바뀐다")] [TextArea(1, 3)] public string description;
        public Sprite icon;
        [Tooltip("공용 변이일 때만: 이 시작 노드를 고른 판에만 나온다. 없음이면 누구에게나 나온다")] public TechType only;
        [Tooltip("후보로 나올 비중. 1이 보통이고, 2면 두 배로 잘 나온다. 0이면 거의 안 나온다")] public float weight = 1f;
        [Tooltip("한 판에 몇 번까지 고를 수 있나. 고를 때마다 같은 수치가 한 번 더 더해진다")] [Min(1)] public int maxPicks = 3;
        [Tooltip("먹이 속 그림의 이름표. 비우면 이 파일과 id로 찾는다. 예: Dna.Crit")] public string scene;

        public List<StatModifier> stats = new List<StatModifier>();
    }

    /// <summary>시작 노드 카드에 적는 핵심 수치 한 줄. 값은 baseStats에서 저절로 나온다.</summary>
    [Serializable]
    public class TechFigure
    {
        public string label = "능력";
        public StatType stat;
        [Tooltip("{0}이 값으로 바뀐다. 예: +{0}%, 초당 {0}%, {0}배")] public string format = "+{0}%";
        [Tooltip("이 세포의 약점이면 켠다. 빨갛게 적힌다")] public bool loss;
    }

    /// <summary>
    /// 시작 노드 하나와 거기에 딸린 노드 전체. 첫 노드로 이것을 고르면 여기 있는 모든 노드가 비중대로 섞여 후보로 나온다.
    /// 종류가 '없음'인 파일은 어느 시작 노드에나 함께 섞이는 공용 변이 모음이다.
    /// </summary>
    [CreateAssetMenu(menuName = "세포게임/노드 가지", fileName = "Tech_")]
    public class TechTreeData : GameDataAsset
    {
        public TechType type;
        public string displayName;
        [Tooltip("시작 노드 카드에 적히는 핵심 수치. 네 줄까지 들어간다")] public List<TechFigure> figures = new List<TechFigure>();
        [Tooltip("이 노드를 골랐을 때 내 세포 모습")] public CellLook look;
        public Color color = Color.white;

        [Tooltip("시작 노드를 고르는 순간 적용되는 능력치")] public List<StatModifier> baseStats = new List<StatModifier>();
        public List<CellAbility> baseAbilities = new List<CellAbility>();

        public List<TechNode> nodes = new List<TechNode>();

        /// <summary>이 세포로 시작했을 때의 값.</summary>
        /// <param name="size">던지기 피해처럼 몸 크기를 따라가는 값에 쓰는 크기</param>
        public string ValueOf(TechFigure figure, GameConfig config, float size)
        {
            float add = figure.stat == StatType.ThrowPower ? size * config.throwOwnPercent / 100f : figure.stat == StatType.ThrowSizeLimit ? config.throwSizeLimit : TendrilValue(figure.stat), percent = 0f;
            foreach (var m in baseStats)
            {
                if (m.stat != figure.stat) continue;
                if (m.mode == ModifierMode.Percent) percent += m.value; else add += m.value;
            }
            float value = add != 0f ? add * (1f + percent / 100f) : percent;
            return string.Format(figure.format, value >= 10f ? Mathf.RoundToInt(value).ToString() : StatText.Number(value));
        }

        /// <summary>처음부터 가진 촉수. 없으면 null.</summary>
        public TendrilAbility Tendrils => baseAbilities.Find(a => a is TendrilAbility) as TendrilAbility;

        float TendrilValue(StatType stat)
        {
            var arms = Tendrils;
            if (arms == null) return 0f;
            return stat == StatType.TendrilCount ? arms.count : stat == StatType.TendrilPower ? arms.ownPercent : stat == StatType.TendrilRange ? arms.range : 0f;
        }

        public TechNode Find(string id)
        {
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i].id == id) return nodes[i];
            return null;
        }
    }
}
