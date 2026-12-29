using UnityEngine;

namespace CellGame
{
    /// <summary>골반: 뼈 기둥이 길과 탄을 막는다. 대쉬로 부수면 먹이가 쏟아진다.</summary>
    [CreateAssetMenu(menuName = "세포게임/맵 특징/기둥", fileName = "Field_Pillar")]
    public class PillarTrait : StageTrait
    {
        public Sprite sprite;
        public int count = 16;
        public Vector2 radius = new Vector2(0.9f, 1.9f);
        [Tooltip("부쉈을 때 나오는 먹이 수")] public int pellets = 14;
        [Tooltip("부쉈을 때 나오는 덩어리 수")] public int debris = 1;
        public Color color = new Color(0.95f, 0.9f, 0.78f);

        public override void Begin(CellWorld world) => world.Obstacles.Setup(this);
    }
}
