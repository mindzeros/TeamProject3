using System;
using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    [Serializable]
    public class TechNode
    {
        [Tooltip("다른 노드가 이 노드를 가리킬 때 쓰는 이름. 이 파일 안에서 겹치면 안 된다")] public string id = "node";
        public string displayName = "노드";
        [Tooltip("숫자로 안 되는 효과만 짧게 적는다. {s0}은 능력치 첫 줄의 값, {a0.percent}는 첫 특수 능력의 percent 값으로 바뀐다")] [TextArea(1, 3)] public string description;
        public Sprite icon;
        [Tooltip("공용 변이일 때만: 이 시작 노드를 고른 판에만 나온다. 없음이면 누구에게나 나온다")] public TechType only;
        [Tooltip("이 노드를 고르면 다음에 나오는 선택지의 id. 비어 있으면 공용 변이로 이어진다")] public List<string> next = new List<string>();

        public List<StatModifier> stats = new List<StatModifier>();
        [Tooltip("숫자로 안 되는 효과")] public List<CellAbility> abilities = new List<CellAbility>();
    }

    /// <summary>
    /// 시작 노드 하나와 거기서 뻗는 가지 전체. 첫 노드로 이것을 고르면 다른 시작 노드로는 갈 수 없다.
    /// 화면에는 바로 다음 선택지만 보인다. 종류가 '없음'인 파일은 가지 끝에 도달한 뒤 나오는 공용 변이 모음이다.
    /// </summary>
    [CreateAssetMenu(menuName = "세포게임/노드 가지", fileName = "Tech_")]
    public class TechTreeData : GameDataAsset
    {
        public TechType type;
        public string displayName;
        [Tooltip("시작 노드 카드에 적히는 짧은 말")] public string description;
        [Tooltip("이 노드를 골랐을 때 내 세포 모습")] public CellLook look;
        public Color color = Color.white;

        [Tooltip("시작 노드를 고르는 순간 적용되는 능력치")] public List<StatModifier> baseStats = new List<StatModifier>();
        public List<CellAbility> baseAbilities = new List<CellAbility>();

        [Tooltip("시작 노드 다음에 나오는 첫 갈림길")] public List<string> first = new List<string>();
        public List<TechNode> nodes = new List<TechNode>();

        public TechNode Find(string id)
        {
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i].id == id) return nodes[i];
            return null;
        }
    }
}
