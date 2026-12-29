using UnityEngine;

namespace CellGame
{
    /// <summary>능력 장면에 나오는 배우들. 적과 덩어리는 전투에 나오는 것과 같은 모습이다.</summary>
    [CreateAssetMenu(menuName = "세포게임/장면 배우", fileName = "SceneCast")]
    public class SceneCast : ScriptableObject
    {
        [Tooltip("장면마다 앞에서부터 나온다")] public CellLook[] foes;
        [Tooltip("크고 위험한 적")] public CellLook giant;
        [Tooltip("던지는 덩어리 = 죽은 세포")] public CellLook[] chunks;
        [Tooltip("시작 노드를 고르기 전의 내 모습")] public CellLook me;
        [Tooltip("장면에 나오는 백혈구")] public CellLook white;

        [Header("맵 특징 장면")]
        [Tooltip("Read/Write가 켜져 있어야 한다")] public Texture2D foot;
        public Texture2D bone;
    }
}
