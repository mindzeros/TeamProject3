using System;
using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    [Serializable]
    public class SpawnEntry
    {
        public EnemyData enemy;
        [Tooltip("라운드 시작 후 몇 초부터 나오나")] public float from;
        [Tooltip("몇 초까지 나오나. 0이면 라운드 끝까지")] public float until;
        [Tooltip("몇 초마다 나오나")] public float interval = 1.5f;
        [Tooltip("한 번에 몇 마리 나오나")] public int count = 1;
        [Tooltip("이 종류가 동시에 있을 수 있는 수")] public int maxAlive = 25;
    }

    [Serializable]
    public class RoundData
    {
        [Tooltip("전투 시간 (초). 이 시간이 지나면 정비 시간이 된다")] public float duration = 40f;
        public List<SpawnEntry> spawns = new List<SpawnEntry>();
    }

    /// <summary>
    /// 맵 하나. 맵은 한 칸 나아갈 때마다 무작위로 셋이 제시되므로, 맵끼리 잇는 길은 따로 없다.
    /// 라운드 하나가 끝날 때마다 정비 시간이 오고, 마지막 라운드 뒤에 보스가 나온다.
    /// </summary>
    [CreateAssetMenu(menuName = "세포게임/맵", fileName = "Stage_")]
    public class StageData : GameDataAsset
    {
        public string displayName = "맵";

        [Header("인체 지도")]
        [Tooltip("인체 그림 위 위치. (0,0) 왼쪽 아래, (1,1) 오른쪽 위")] public Vector2 mapPosition = new Vector2(0.5f, 0.1f);
        [Tooltip("켜면 선택지에 섞이지 않고, 마지막에 혼자 나온다. 이 맵의 보스를 잡으면 엔딩으로 간다")] public bool isFinal;

        [Header("특징")]
        [Tooltip("맵 특징. 비워 두면 아무 일도 일어나지 않는다")] public StageTrait trait;

        [Header("맵 고르기에 적는 것")]
        [Tooltip("위험도. 이빨 다섯 개 중 몇 개가 차는지. 다른 맵과 견준 값이라 맵 순서에 따른 난이도는 넣지 않는다")] [Range(1, 5)] public int danger = 3;

        [Header("전투")]
        public List<RoundData> rounds = new List<RoundData>();
        public BossData boss;
        [Tooltip("보스전 동안에도 나오는 적")] public List<SpawnEntry> bossSpawns = new List<SpawnEntry>();

        [Header("맵 모양")]
        [Tooltip("맵 반지름. 0이면 벽 없이 끝없이 이어지는 무한맵")] public float arenaRadius = 0f;
        [Tooltip("한 번에 깔려 있는 먹이 수. 무한맵에서는 내 주변에만 깔린다")] public int pelletCount = 340;
        [Tooltip("적혈구가 던질 수 있는 덩어리 수")] public int debrisCount = 14;
        [Tooltip("맵에 놓이는 뽑기권 수")] public int ticketsOnMap = 1;
        [Tooltip("클리어 보상 뽑기권")] public int clearTickets = 1;

        [Header("배경 색")]
        public Color tissueDark = new Color(0.10f, 0.02f, 0.03f);
        public Color tissueMid = new Color(0.33f, 0.06f, 0.08f);
        public Color tissueLine = new Color(0.62f, 0.16f, 0.14f);
        public Color pelletColor = new Color(1f, 0.72f, 0.3f);
        [Tooltip("무늬 크기. 클수록 세포 칸이 커진다")] [Range(0.3f, 3f)] public float tissueScale = 1f;
        [Tooltip("무늬를 늘이는 방향과 정도. (0,0)이면 둥글다")] public Vector2 tissueStretch;
        [Tooltip("벽 두께")] [Range(0.3f, 3f)] public float tissueLineWidth = 1f;
    }
}
