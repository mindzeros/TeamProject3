using System.Collections.Generic;

namespace CellGame
{
    /// <summary>고를 수 있거나 이미 고른 성장 노드 한 장. 같은 노드를 여러 번 고르면 여러 장이 된다.</summary>
    public class NodePick
    {
        public readonly TechNode node;
        /// <summary>이번이 몇 번째인지. 1부터 센다.</summary>
        public readonly int times;
        public List<StatModifier> stats => node.stats;
        /// <summary>그림에서 먹이의 크기와 모양. 성장 노드에는 등급이 없으므로, 등급을 뜻하는 돌기가 없는 매끈한 막이다.</summary>
        public const Grade Look = Grade.C;
        public string Title => times > 1 ? node.displayName + " " + times : node.displayName;

        public NodePick(TechNode node, int times = 1)
        {
            this.node = node;
            this.times = times;
        }
    }
}
