using System;
using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>화면과 소리로 반응해야 하는 모든 순간. 새 항목은 맨 아래에 추가한다.</summary>
    public enum FeelEvent
    {
        [InspectorName("먹이 먹기")] Pellet = 0,
        [InspectorName("뜯기 (흡수)")] Bite = 1,
        [InspectorName("완전히 먹기")] Devour = 2,
        [InspectorName("비슷한 크기끼리 튕김")] Clash = 3,
        [InspectorName("내가 맞음")] PlayerHurt = 4,
        [InspectorName("내 세포 하나가 죽음")] PlayerCellDied = 5,
        [InspectorName("분열")] Split = 6,
        [InspectorName("합체")] Merge = 7,
        [InspectorName("좀비 감염")] Infect = 8,
        [InspectorName("붙잡기")] Grab = 9,
        [InspectorName("던지기")] Throw = 10,
        [InspectorName("던진 것이 명중")] ThrowHit = 11,
        [InspectorName("노드 포인트 획득")] NodePoint = 12,
        [InspectorName("뽑기권 획득")] Ticket = 13,
        [InspectorName("적이 한꺼번에 터짐")] Pop = 14,
        [InspectorName("할 수 없음")] Denied = 15,
        [InspectorName("대쉬: 모으기 시작")] DashCharge = 16,
        [InspectorName("대쉬: 다 모임")] DashReady = 17,
        [InspectorName("대쉬: 발사")] Dash = 18,
        [InspectorName("대쉬: 적과 충돌")] DashHit = 19,

        [InspectorName("보스 등장")] BossAppear = 20,
        [InspectorName("보스 탄 발사")] BossShoot = 21,
        [InspectorName("보스 돌진")] BossDash = 22,
        [InspectorName("보스 단계 변화")] BossPhase = 23,
        [InspectorName("보스 처치")] BossDie = 24,
        [InspectorName("순간이동: 사라짐")] TeleportOut = 25,
        [InspectorName("순간이동: 나타남")] TeleportIn = 26,

        [InspectorName("라운드 종료")] RoundEnd = 30,
        [InspectorName("맵 클리어")] StageClear = 31,
        [InspectorName("게임 오버")] GameOver = 32,

        [InspectorName("UI: 마우스 올림")] UiHover = 40,
        [InspectorName("UI: 클릭")] UiClick = 41,
        [InspectorName("UI: 노드 찍기")] NodeBuy = 42,
        [InspectorName("UI: DNA 붙이기")] DnaAttach = 43,
        [InspectorName("UI: 뽑기 돌리는 중")] GachaRoll = 44,
        [InspectorName("UI: 뽑기 결과")] GachaReveal = 45,
        [InspectorName("UI: 높은 등급 결과")] GachaJackpot = 46,
        [InspectorName("UI: 뽑기 등급이 오름")] GachaUp = 47,
        [InspectorName("UI: S급 직전의 정적")] GachaHush = 48,
        [InspectorName("UI: S급 결과")] GachaS = 49,

        [InspectorName("폭발")] Explode = 50,
        [InspectorName("탄 쏘기 (일반 적, 내 능력)")] EnemyShoot = 51,
        [InspectorName("번개")] Zap = 52,
        [InspectorName("발로 밟기")] Stomp = 53,
        [InspectorName("박동")] Heartbeat = 54,
        [InspectorName("위험 예고")] Warning = 55,
        [InspectorName("거대 적 등장")] GiantAppear = 56,
        [InspectorName("거대 적 처치")] GiantDie = 57,
        [InspectorName("되살아남")] Revive = 58,
        [InspectorName("덮치기")] Lunge = 59,
        [InspectorName("라운드가 곧 끝남 (1초마다)")] Countdown = 60,
    }

    [Serializable]
    public class FeelEntry
    {
        public FeelEvent when;

        [Header("소리")]
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.6f;
        [Tooltip("음높이")] [Range(0.3f, 3f)] public float pitch = 1f;
        [Tooltip("재생할 때마다 음높이가 흔들리는 정도")] [Range(0f, 0.5f)] public float pitchRandom = 0.06f;
        [Tooltip("소리 파일의 앞부분을 이만큼(초) 건너뛴다. 소리가 늦게 나는 것처럼 들릴 때 쓴다")] [Min(0f)] public float skip;
        [Tooltip("이만큼(초)만 내고 끊는다. 0이면 끝까지 낸다")] [Min(0f)] public float length;

        [Header("화면")]
        [Tooltip("화면 흔들림 (0~1)")] [Range(0f, 1f)] public float shake;
        [Tooltip("잠깐 멈추는 시간 (밀리초)")] [Range(0f, 400f)] public float hitStop;
        [Tooltip("화면이 훅 다가오는 정도")] [Range(-0.3f, 0.3f)] public float zoom;
        [Tooltip("화면 전체가 번쩍이는 정도")] [Range(0f, 1f)] public float flash;

        [Header("입자")]
        public int particles;
        public float particleSpeed = 6f;
        public float particleSize = 0.22f;
        [Tooltip("이 순간에 터지는 그림. 비워 두면 둘레로 퍼지는 물결이 나온다")] public VfxClip effect;
        [Tooltip("그림이나 물결의 반지름. 0이면 없음. 화면이 멀어지면 그만큼 커진다")] public float ring;
    }

    /// <summary>타격감 조절판. 소리, 흔들림, 멈칫, 입자를 순간마다 한 줄씩 정한다. 플레이 중에 바꿔도 바로 적용된다.</summary>
    [CreateAssetMenu(menuName = "세포게임/타격감 설정", fileName = "FeelSettings")]
    public class FeelSettings : GameDataAsset
    {
        [Header("전체 세기")]
        [Tooltip("화면 흔들림 전체 세기. 0이면 전혀 흔들리지 않는다")] [Range(0f, 2f)] public float shakeScale = 1f;
        [Tooltip("가장 세게 흔들릴 때(보스 처치) 움직이는 도트 수. 화면 세로는 360도트다")] [Range(0f, 30f)] public float shakeMaxDots = 9f;
        [Range(0f, 2f)] public float hitStopScale = 1f;
        [Tooltip("같은 일이 이 시간(초) 안에 또 일어나면 멈추지 않는다. 멈춤과 멈춤 사이에도 이만큼은 쉰다. 100밀리초 이상인 큰 멈춤은 예외")] [Range(0f, 2f)] public float hitStopRest = 0.7f;
        [Range(0f, 2f)] public float particleScale = 1f;
        [Tooltip("연속으로 먹을 때 음이 한 단계씩 올라가는 폭")] public float comboPitchStep = 0.06f;
        public float comboWindow = 1.1f;
        [Tooltip("나뉘어 있는 더 좀비의 세포 하나가 죽을 때 튀는 정도. 1이면 마지막 세포가 죽을 때와 같다. 수십 개가 잇따라 죽으므로 작게 둔다. 번쩍임, 흔들림, 멈춤은 나오지 않는다")] [Range(0f, 1f)] public float splitDeath = 0.2f;

        [Header("배경음")]
        public AudioClip menuMusic;
        public AudioClip battleMusic;
        public AudioClip bossMusic;
        [Tooltip("보스 음악이 이 시각(초)에서 처음으로 돌아간다. 곡 끝의 빈 구간을 건너뛴다. 0이면 끝까지 낸다")] [Min(0f)] public float bossLoopEnd;
        [Tooltip("뽑기 화면에서만 난다. 닫으면 원래 음악이 이어진다")] public AudioClip gachaMusic;

        [Header("여러 곳에서 함께 쓰는 이펙트")]
        [Tooltip("큰 물결의 둘레를 이루는 작은 그림")] public VfxClip wave;
        [Tooltip("작게 퍼지는 물결")] public VfxClip waveSmall;
        [Tooltip("작게 빨려 드는 물결")] public VfxClip pullSmall;
        [Tooltip("감염된 세포에서 떠오르는 방울")] public VfxClip infectBubble;
        [Tooltip("뜯겨서 빨려 가는 살점들. 한 칸이 한 조각이다")] public VfxClip shreds;

        [Header("순간별 반응")]
        public List<FeelEntry> entries = new List<FeelEntry>();

        public FeelEntry Find(FeelEvent e)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].when == e) return entries[i];
            return null;
        }
    }
}
