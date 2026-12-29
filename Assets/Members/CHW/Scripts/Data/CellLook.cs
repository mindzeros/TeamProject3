using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 세포 겉모습. 원본 그림을 그대로 쓰지 않고 반투명한 몸, 세포핵 무늬, 돌기로 나눠 둔 것이다.
    /// 셋이 따로 움직이고, 진짜 공처럼 굴러간다. 색과 돌기 수만 바꿔도 새 세포가 된다.
    /// 그림에서 새로 만들기: 그림 선택 → 메뉴 [세포게임/선택한 그림으로 세포 모양 만들기]
    /// </summary>
    [CreateAssetMenu(menuName = "세포게임/세포 모양", fileName = "Look_")]
    public class CellLook : ScriptableObject
    {
        [Tooltip("세포핵 무늬. 투명한 곳으로 몸 색이 비친다")] public Texture2D core;
        [Tooltip("몸 가운데 색")] public Color inner = new Color(0.5f, 0.9f, 1f);
        [Tooltip("몸 가장자리 색")] public Color outer = new Color(0.8f, 0.25f, 0.3f);

        [Tooltip("켜면 눈처럼 구르지 않고 늘 상대를 바라본다. 세포핵 무늬의 한가운데가 눈동자다")] public bool gazes;

        [Header("돌기")]
        public Color spike = Color.red;
        [Range(0, 40)] public int spikeCount;
        [Tooltip("전체 반지름 중 돌기가 차지하는 비율")] [Range(0f, 0.6f)] public float spikeLength = 0.3f;
        [Range(0.02f, 0.3f)] public float spikeWidth = 0.08f;
        [Tooltip("돌기 끝 굵기. 1보다 크면 끝이 뭉툭하다")] [Range(0.2f, 2.5f)] public float spikeTip = 1.2f;
    }
}
