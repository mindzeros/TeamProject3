using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// DNA 하나. 파일을 새로 만들기만 하면 뽑기에 자동으로 들어간다.
    /// C·B급은 아주 작은 수치만, A급은 특별한 강화, S급은 판을 끝낼 만한 한 방을 준다. A·S급에는 꽝이 없어야 한다.
    /// </summary>
    [CreateAssetMenu(menuName = "세포게임/DNA", fileName = "DNA_")]
    public class DnaData : GameDataAsset
    {
        public string displayName = "DNA";
        public Grade grade;
        [Tooltip("숫자로 안 되는 효과만 짧게 적는다. {s0}은 능력치 첫 줄의 값, {a0.percent}는 첫 특수 능력의 percent 값으로 바뀐다. 여기에 쓴 능력치는 아래 목록 설명에서 빠진다")] [TextArea(1, 3)] public string description;
        public Sprite icon;
        [Tooltip("이 DNA와 잘 맞는 시작 노드. 없으면 아무나 잘 맞는다")] public TechType recommended = TechType.None;
        [Tooltip("이 시작 노드를 골랐을 때만 뽑기에서 나온다. 없음이면 누구에게나 나온다")] public TechType only = TechType.None;
        [Tooltip("이 시작 노드에게는 쓸모가 없어서 뽑기에서 빠진다")] public List<TechType> uselessFor = new List<TechType>();
        [Tooltip("끄면 뽑기에서 나오지 않는다")] public bool inGacha = true;
        [Tooltip("같은 등급 안에서 나올 비율")] [Min(0f)] public float weight = 1f;

        [Tooltip("먹이 속 그림의 이름표. 비우면 파일 이름으로 찾는다. 예: White.fortress")] public string scene;

        public List<StatModifier> stats = new List<StatModifier>();
        public List<CellAbility> abilities = new List<CellAbility>();
    }
}
