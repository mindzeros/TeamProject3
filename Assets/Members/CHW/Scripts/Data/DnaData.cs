using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>DNA 하나. 파일을 새로 만들기만 하면 뽑기에 자동으로 들어간다.</summary>
    [CreateAssetMenu(menuName = "세포게임/DNA", fileName = "DNA_")]
    public class DnaData : GameDataAsset
    {
        public string displayName = "DNA";
        public DnaGrade grade;
        [Tooltip("숫자로 안 되는 효과만 짧게 적는다. {s0}은 능력치 첫 줄의 값, {a0.percent}는 첫 특수 능력의 percent 값으로 바뀐다. 여기에 쓴 능력치는 아래 목록 설명에서 빠진다")] [TextArea(1, 3)] public string description;
        public Sprite icon;
        [Tooltip("이 DNA와 잘 맞는 시작 노드. 없으면 아무나 잘 맞는다")] public TechType recommended = TechType.None;
        [Tooltip("끄면 뽑기에서 나오지 않는다")] public bool inGacha = true;
        [Tooltip("같은 등급 안에서 나올 비율")] [Min(0f)] public float weight = 1f;

        public List<StatModifier> stats = new List<StatModifier>();
        public List<CellAbility> abilities = new List<CellAbility>();
    }
}
