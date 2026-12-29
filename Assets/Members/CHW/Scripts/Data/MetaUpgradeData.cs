using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>메인 화면에서 연구 데이터로 사는 연구 노드 하나. 산 효과는 영구히 남는다.</summary>
    [CreateAssetMenu(menuName = "세포게임/연구 노드", fileName = "Meta_")]
    public class MetaUpgradeData : GameDataAsset
    {
        [Tooltip("저장에 쓰는 이름. 출시 후에는 바꾸지 않는다")] public string id = "meta";
        public string displayName = "연구";
        public Sprite icon;

        [Header("연구 화면")]
        [Tooltip("놓이는 자리. x는 왼쪽부터 몇 번째 칸(1부터), y는 위에서 몇 번째 줄(0부터). 0.5도 된다")] public Vector2 place = new Vector2(1f, 0f);
        [Tooltip("이 중 하나를 1단계라도 연구해야 열린다. 비우면 처음부터 열려 있다")] public List<MetaUpgradeData> requires = new List<MetaUpgradeData>();
        public Color color = Color.white;

        [Header("비용과 효과")]
        [Min(1)] public int maxLevel = 5;
        public int firstCost = 30;
        [Tooltip("레벨마다 늘어나는 비용")] public int costIncrease = 25;

        [Tooltip("레벨 1마다 적용")] public List<StatModifier> stats = new List<StatModifier>();

        public int CostAt(int level) => firstCost + costIncrease * level;
    }
}
