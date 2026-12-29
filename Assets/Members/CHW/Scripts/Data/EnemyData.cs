using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>일반 적 한 종류.</summary>
    [CreateAssetMenu(menuName = "세포게임/적", fileName = "Enemy_")]
    public class EnemyData : GameDataAsset
    {
        public string displayName = "적";
        public CellLook look;
        [Tooltip("그림만 키우거나 줄인다. 판정에는 영향 없음")] public float visualScale = 1.25f;
        public Color glow = new Color(1f, 0.3f, 0.3f);

        [Header("크기")]
        public Vector2 sizeRange = new Vector2(15f, 30f);
        [Tooltip("켜면 위 크기 대신, 내 가장 큰 세포의 몇 배로 나올지를 섞는다")] [Range(0f, 1f)] public float followPlayerSize = 0.6f;
        [Tooltip("내 가장 큰 세포 대비 배수")] public Vector2 playerSizeRatio = new Vector2(0.3f, 0.6f);
        [Tooltip("거대 적. 등장을 크게 알리고, 던지거나 끌어당길 수 없고, 대쉬로 들이받아 깎아야 한다")] public bool giant;
        [Tooltip("거대 적을 끝까지 모은 대쉬로 들이받을 때 떨어져 나가는 크기: 처음 크기의 %")] public float ramPercent = 8f;

        [Header("움직임")]
        [Tooltip("이동 속도 배율")] public float speed = 0.6f;
        [Tooltip("켜면 커도 느려지지 않고 '기준 이동 속도 x 배율'로 움직인다")] public bool ignoreSizeSlow;
        [Tooltip("이 거리 안에 내 세포가 있으면 반응한다")] public float sight = 11f;
        [Tooltip("나보다 큰 세포를 보면 도망간다")] public bool flee = true;
        [Tooltip("나보다 작은 세포를 보면 쫓아간다")] public bool chase = true;
        [Tooltip("0보다 크면 이 거리를 유지하며 빙 돈다. 탄을 쏘는 적에 쓴다")] public float keepDistance;
        [Tooltip("켜면 주변을 보지 않고 한 방향으로 화면을 가로지른다")] public bool drift;

        [Header("특기")]
        public List<EnemyTrait> traits = new List<EnemyTrait>();

        [Header("보상")]
        [Tooltip("통째로 다 먹었을 때 얻는 경험치. 조금 뜯으면 뜯은 만큼만 얻는다")] public float xp = 5f;
        [Tooltip("죽을 때 떨어뜨리는 먹이 수")] public int pelletDrop = 3;
        [Tooltip("죽을 때 뽑기권이 나올 확률 (%)")] [Range(0f, 100f)] public float ticketChance = 1f;

        public List<StatModifier> stats = new List<StatModifier>();
    }
}
