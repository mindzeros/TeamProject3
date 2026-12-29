using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>메인 화면에서 연구 데이터로 여는 연구 노드 하나. 한 번 사면 끝이고, 산 효과는 영구히 남는다.</summary>
    [CreateAssetMenu(menuName = "세포게임/연구 노드", fileName = "Meta_")]
    public class MetaUpgradeData : GameDataAsset
    {
        [Tooltip("저장에 쓰는 이름. 다른 노드와 겹치면 안 되고, 출시 후에는 바꾸지 않는다")] public string id = "meta";
        public string displayName = "연구";
        [Tooltip("세포 속 그림의 이름표. 예: Meta.Growth. 없는 이름표면 아래 아이콘이 나온다")] public string scene;
        public Sprite icon;

        [Header("연구 화면")]
        [Tooltip("뿌리 세포에서 잰 자리 (도트). 오른쪽이 +x, 아래가 +y. 세포는 이 자리에서 이웃과 맞닿을 때까지 자란다. 앞 노드 바로 옆에, 이웃과 45~60 떨어뜨려 둔다. 가로 ±240, 세로 -126~113 안에 둔다")] public Vector2 place;
        [Tooltip("이 중 하나를 연구해야 열린다. 비우면 처음부터 열려 있는 뿌리다")] public List<MetaUpgradeData> requires = new List<MetaUpgradeData>();

        [Header("비용과 효과")]
        public int cost = 50;
        [Tooltip("연구하면 이 세포로 시작할 수 있다. 노드 안에는 그림 대신 그 세포가 들어간다. 없음이면 아래 능력치만 오른다")] public TechType unlocks;
        public List<StatModifier> stats = new List<StatModifier>();
    }
}
