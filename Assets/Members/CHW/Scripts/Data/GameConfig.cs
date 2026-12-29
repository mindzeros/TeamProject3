using System;
using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 난이도 한 단계. 몇 번째로 들어간 맵인지에 따라 한 줄씩 쓴다. 맵은 무작위로 제시되므로, 어려워지는 정도는 맵 파일이 아니라 여기에 적는다.
    /// </summary>
    [Serializable]
    public class StageLevel
    {
        [Header("적")]
        [Tooltip("위협적인 적이 더 커지는 정도 (%). 잔챙이 같은 먹잇감은 그대로다")] public float enemySize;
        [Tooltip("위협적인 적이 더 자주, 더 많이 나오는 정도 (%). 잔챙이 같은 먹잇감은 그대로다")] public float enemyCount;
        [Tooltip("적이 더 빨라지는 정도 (%)")] public float enemySpeed;
        [Tooltip("적이 특기(사격, 덮치기…)를 더 자주 쓰는 정도 (%). 쓰기 전에 보여 주는 예고는 그대로다")] public float enemyAttack;
        [Tooltip("화면에 함께 있을 수 있는 거대 적 수")] public int giants = 1;
        [Tooltip("맵에 원래 나오는 적에 더해서 라운드마다 나오는 적")] public List<SpawnEntry> extra = new List<SpawnEntry>();

        [Header("나")]
        [Tooltip("필드에서 내가 받는 피해가 커지는 정도 (%)")] public float damage;
        [Tooltip("보스전에서 내가 받는 피해가 커지는 정도 (%)")] public float bossDamage;
        [Tooltip("위에서 커진 피해가 한 방에 깎을 수 있는 최대치: 지금 크기의 %. 100보다 작으면 아무리 뒤쪽 맵이라도 한 방에 죽지는 않는다")] public float hitMaxPercent = 50f;
        [Tooltip("먹어서 커지거나 되찾는 양 (%). 100이면 그대로")] public float growth = 100f;

        /// <summary>필드에서 이만큼(%) 다치게 하는 것에 맞았을 때 실제로 잃는 양 (%). 피해 감소는 넣지 않은 값이다.</summary>
        public float HurtOf(float percent) => Mathf.Max(percent, Mathf.Min(percent * (1f + damage / 100f), hitMaxPercent));

        [Header("탄")]
        [Tooltip("적과 보스의 탄이 빨라지는 정도 (%)")] public float bulletSpeed;
        [Tooltip("보스가 한 번에 쏘는 탄이 많아지는 정도 (%)")] public float bossBullets;

        [Header("보스")]
        [Tooltip("이번 순서의 보스가 등장할 때의 총 크기. 보스별 덩치와 최소 크기도 적용된다")] [Min(1f)] public float bossSize = 600f;
        [Tooltip("보스가 한 방에 온전히 잃는 양의 배율. 낮출수록 보스전이 길어진다")] public float bossEase = 1f;
        [Tooltip("보스가 1초에 이만큼까지는 그대로 깎인다 (처음 크기의 %). 아무리 세도 보스가 순식간에 녹지 않게 한다. 0이면 한도가 없다")] public float bossLossPerSecond = 3f;
        [Tooltip("보스가 패턴 사이에 쉬는 시간이 짧아지는 정도 (%). 예고는 그 절반만 짧아지고, 0.45초보다 짧아지지는 않는다")] public float bossTempo;
        [Tooltip("탄을 쏠 때 보스가 스스로 작아지는 정도의 배율. 0이면 쏴도 안 작아진다")] public float bossShotCost = 1f;
        [Tooltip("보스전이 이만큼 길어지면 보스가 지쳐서 스스로 작아지기 시작한다 (초)")] public float bossTireAfter = 40f;
    }

    /// <summary>게임 전체에 공통으로 쓰는 규칙 숫자. 개별 테크나 DNA가 아닌 값은 전부 여기에 있다.</summary>
    [CreateAssetMenu(menuName = "세포게임/게임 규칙", fileName = "GameConfig")]
    public class GameConfig : GameDataAsset
    {
        [Header("세포 기본")]
        [Tooltip("새 게임을 시작할 때 세포 크기")] public float startSize = 60f;
        [Tooltip("이 크기보다 작아지면 죽는다")] public float deathSize = 8f;
        [Tooltip("화면 반지름 = 이 값 x 크기의 제곱근")] public float radiusScale = 0.1f;
        [Tooltip("기준 크기일 때 이동 속도")] public float baseMoveSpeed = 6.2f;
        [Tooltip("이동 속도의 기준이 되는 크기")] public float moveReferenceSize = 60f;
        [Tooltip("커질수록 느려지는 정도. 0이면 안 느려진다")] [Range(0f, 0.6f)] public float sizeSlowdown = 0.17f;
        [Tooltip("방향을 바꿀 때 반응 속도. 클수록 즉각적")] public float moveResponse = 7f;

        [Header("성장 둔화 (내 세포에만 적용)")]
        [Tooltip("세포 하나가 이 크기를 넘으면 먹어도 덜 커진다")] public float growthSoftSize = 120f;
        [Tooltip("덜 커지는 정도. 0이면 끝없이 불어나고, 1에 가까울수록 천천히 큰다")] [Range(0f, 1.2f)] public float growthFalloff = 0.95f;
        [Tooltip("적이 죽은 자리에서 태어나는 내 세포가 커질수록 작게 태어나는 것을 줄여 주는 배율. 클수록 크게 태어난다")] public float hatchGrowth = 3f;

        [Header("흡수 전투")]
        [Tooltip("닿은 채로 몇 초마다 한 번씩 뜯어내는가")] public float biteInterval = 0.24f;
        [Tooltip("한 번에 뜯어내는 양: 고정값")] public float biteFlat = 4f;
        [Tooltip("한 번에 뜯어내는 양: 당하는 쪽 크기의 %")] public float biteVictimPercent = 12f;
        [Tooltip("한 번에 뜯어내는 양: 뜯는 쪽 크기의 %")] public float biteAttackerPercent = 3f;
        [Tooltip("한 번에 최대 몇 %까지 뜯을 수 있나. 비슷한 크기일 때 적용된다")] [Range(5f, 100f)] public float biteMaxPercent = 30f;
        [Tooltip("크기 차이가 이 배수 이상이면 거의 한입에 먹는다")] public float swallowRatio = 4.5f;
        [Tooltip("이 배수 안쪽이면 비긴 것으로 보고 서로 튕기기만 한다")] public float evenRatio = 1.04f;
        [Tooltip("뜯어낸 양 중 내 크기가 되는 비율")] [Range(0f, 1f)] public float absorbEfficiency = 0.55f;
        [Tooltip("좀비 감염이 보스에게 통하는 정도. 1이면 일반 적과 같다")] [Range(0f, 1f)] public float infectBossMultiplier = 0.35f;
        [Tooltip("뜯길 때 밀려나는 힘")] public float bumpVictim = 3.4f;
        [Tooltip("뜯긴 직후 움직임이 둔해지는 시간 (초). 길수록 한번 문 적을 놓치지 않는다")] public float biteStagger = 0.35f;
        [Tooltip("뜯는 쪽이 반동으로 밀리는 힘")] public float bumpAttacker = 1.2f;
        [Tooltip("거대 적이 한 번에 뜯어가는 최대 양: 내 세포 크기의 %")] [Range(0f, 100f)] public float giantBitePercent = 18f;
        [Tooltip("난이도 보정 전 보스에게 한 번 물릴 때 잃는 최대 비율 (%)")] [Range(0f, 100f)] public float bossBitePercent = 12f;
        [Tooltip("난이도 보정 전 보스가 쏜 탄 하나에 잃는 최대 비율 (%)")] [Range(0f, 100f)] public float bossBulletMaxPercent = 13f;
        [Tooltip("거대 적을 먹을 때 커지는 양의 배율. 너무 크면 한 마리로 두 배가 된다")] public float giantGrowth = 0.3f;
        [Tooltip("거대 적 반지름의 최대치: 화면 세로 절반의 배수")] public float giantMaxScreen = 0.7f;
        [Tooltip("한 번 뜯을 때 보스가 온전히 잃는 크기: 처음 크기의 %. 넘친 피해는 아래 bossSoftness만큼 덜 들어간다")] public float biteBossMaxPercent = 1.2f;
        [Tooltip("보스에게 넘친 피해가 줄어드는 정도. 0이면 딱 잘라 막히고, 1이면 전부 들어간다. 0.5면 네 배로 넘친 피해가 두 배만 들어간다")] [Range(0f, 1f)] public float bossSoftness = 0.55f;
        [Tooltip("보스 하나에서 떨어지는 살점 수")] public float fleshPieces = 100f;
        [Tooltip("보스의 살점을 전부 주워 먹었을 때 되찾는 크기: 보스전을 시작할 때 내 크기의 %")] public float fleshPercent = 95f;
        [Tooltip("살점으로는 보스전을 시작할 때보다 이만큼까지만 더 커진다 (%). 성장량 능력치가 곱해진다")] public float fleshOvergrow = 35f;
        [Tooltip("지친 보스가 초당 작아지는 양: 처음 크기의 %")] public float bossTirePercent = 3f;
        [Tooltip("지쳐도 이보다는 작아지지 않는다: 처음 크기의 %. 마지막은 직접 먹어야 한다")] public float bossTireFloor = 12f;
        [Tooltip("바닥까지 작아진 채로 버티면 이 시간에 걸쳐 바닥이 2%까지 더 내려간다 (초). 비슷한 크기끼리 끝없이 비기는 일을 막는다")] public float bossTireFade = 40f;
        [Tooltip("보스가 1초에 잃을 수 있는 한도(아래 난이도 표의 bossLossPerSecond)를 넘긴 피해 중 들어가는 비율 (%)")] [Range(0f, 100f)] public float bossLossLeak = 10f;
        [Tooltip("보스전에서 부하가 이 수만큼 있으면 더 불러내지 않는다")] public int bossMinionLimit = 14;
        [Tooltip("탄 하나가 깎는 최대 양: 맞은 세포 크기의 %")] [Range(0f, 100f)] public float bulletMaxPercent = 13f;
        [Tooltip("내가 커질 때 적의 탄 피해가 따라 커지는 정도. 1이면 크기에 비례, 0이면 그대로")] [Range(0f, 1.2f)] public float bulletGrowth = 0.8f;
        [Tooltip("피해 감소의 최대치 (%)")] [Range(0f, 100f)] public float maxDamageResist = 85f;

        [Header("서큐버스 (촉수로 싸운다. 촉수의 기본 수치는 Ability_Succubus_Tendrils에 있다)")]
        [Tooltip("흡수한 양 중 잃은 크기로 되돌아오는 비율 (%). 최대 크기를 넘지는 못한다. 최대 크기는 Tech_Succubus에 있다")] public float drainHealPercent = 70f;
        [Tooltip("맵을 하나 깰 때마다 최대 크기가 오르는 양 (%)")] public float sizeLimitPerStage = 15f;
        [Tooltip("멈춰 선 뒤 굶기 시작할 때까지의 시간 (초). 굶는 양은 Tech_Succubus의 '가만히 있으면 잃는 크기'에 있다")] public float idleGrace = 1f;
        [Tooltip("원래 속도의 이 % 아래로 움직이면 멈춘 것으로 친다")] [Range(0f, 100f)] public float idleSpeed = 25f;
        [Tooltip("계속 멈춰 있으면 굶는 양이 이 배수까지 커진다")] public float idleWorst = 2.5f;
        [Tooltip("굶는 양이 끝까지 커지는 데 걸리는 시간 (초)")] public float idleWorstAfter = 4f;

        [Header("분열")]
        [Tooltip("이 크기 이상이어야 분열할 수 있다")] public float splitMinSize = 32f;
        [Tooltip("분열 후 다시 분열하기까지 걸리는 시간")] public float splitCooldown = 0.35f;
        [Tooltip("분열할 때 튀어 나가는 힘")] public float splitForce = 17f;
        [Tooltip("기본 최대 세포 수. 0이면 제한 없이 나뉜다")] public int baseMaxCells = 0;
        [Tooltip("컴퓨터가 버티도록 막아 두는 절대 상한. 제한이 없어도 이 수는 넘지 못한다")] public int hardCellLimit = 160;

        [Header("차징 대쉬 (왼쪽 버튼을 꾹 눌렀다 떼기)")]
        [Tooltip("이 시간보다 짧게 누르면 대쉬하지 않는다 (초)")] public float dashMinHold = 0.1f;
        [Tooltip("힘이 끝까지 모이는 데 걸리는 시간 (초)")] public float dashChargeTime = 0.8f;
        [Tooltip("힘을 모으는 동안의 이동 속도 배율. 1이면 안 느려진다")] [Range(0f, 1f)] public float dashChargeSlow = 0.55f;
        [Tooltip("대쉬한 뒤 다시 모을 수 있을 때까지 (초)")] public float dashCooldown = 1.2f;
        [Tooltip("대기시간을 아무리 줄여도 이보다 짧아지지 않는다 (초)")] public float dashCooldownMin = 0.4f;
        [Tooltip("조금만 모았을 때 날아가는 거리")] public float dashDistanceMin = 2.5f;
        [Tooltip("끝까지 모았을 때 날아가는 거리")] public float dashDistanceMax = 6.5f;
        [Tooltip("세포가 크면 더 멀리 간다. 반지름 1당 추가 거리")] public float dashDistancePerRadius = 1f;
        [Tooltip("대쉬가 지속되는 시간 (초). 짧을수록 빠르다")] public float dashDuration = 0.26f;
        [Tooltip("조금만 모았을 때 뜯는 양 배율")] public float dashAttackMin = 1.5f;
        [Tooltip("끝까지 모았을 때 뜯는 양 배율")] public float dashAttackMax = 3f;
        [Tooltip("대쉬 중에는 크기를 비교할 때 이만큼 더 큰 것으로 친다 (%). 비슷한 크기의 적을 뚫을 수 있다")] public float dashJudgeBonus = 25f;
        [Tooltip("먹을 수 없을 만큼 큰 적을 들이받았을 때 깎는 양: 내 크기의 %. 공격 배율이 곱해진다. 0이면 안 깎인다")] public float dashRamPercent = 5f;
        [Tooltip("대쉬 한 방에 보스가 온전히 잃는 크기: 보스 처음 크기의 %. 넘친 피해는 덜 들어간다. 세포마다 따로 적용된다")] public float dashBossMaxPercent = 3f;
        [Tooltip("끝까지 모은 대쉬가 내 크기와 상관없이 보스를 깎는 최소 크기: 보스 처음 크기의 %. 작아졌을 때도 역전할 수 있게 한다")] public float dashBossMinPercent = 1.6f;
        [Tooltip("큰 적을 들이받고 튕겨 나오는 힘")] public float dashRebound = 13f;
        [Tooltip("대쉬에 맞은 적이 밀려나는 힘")] public float dashKnock = 5f;

        [Header("특수 능력 (DNA, 노드)")]
        [Tooltip("보스와 거대 적에게 특수 능력이 통하는 정도")] public float abilityBossMultiplier = 0.6f;
        [Tooltip("특수 능력 한 방에 보스와 거대 적이 온전히 잃는 크기: 처음 크기의 %. 넘친 피해는 덜 들어간다")] public float abilityBossMaxPercent = 0.6f;

        [Header("합체 (E키)")]
        [Tooltip("키를 누르면 이 시간 동안 가장 큰 세포로 모여들며 합쳐진다. 그사이에 분열하면 멈춘다 (초)")] public float gatherTime = 2.5f;
        [Tooltip("모여드는 속도")] public float gatherSpeed = 13f;
        [Tooltip("하나씩 빨려 들어가는 간격 (초). 짧을수록 빨리 합쳐진다")] public float gatherBeat = 0.06f;

        [Header("광란 (갓 나뉘거나 태어난 세포. 광란 피해 능력치가 있을 때만)")]
        [Tooltip("광란하는 동안 더해지는 이동 속도 (%)")] public float furySpeed = 35f;
        [Tooltip("광란하는 세포가 자기보다 큰 적을 한 번 물어뜯는 양: 내 크기의 %")] public float furyBitePercent = 12f;
        [Tooltip("상한 살을 먹은 적이 속이 뒤집혀 아무것도 물지 못하는 시간 (초)")] public float venomSickSeconds = 0.7f;
        [Tooltip("상한 살 한 입에 보스와 거대 적이 잃는 최대 크기: 처음 크기의 %")] public float venomBossMaxPercent = 4f;

        [Header("더 좀비의 썩는 몸 (썩는 속도 능력치가 있을 때만)")]
        [Tooltip("적을 뜯어 먹으면 이 시간 동안 썩지 않는다 (초)")] public float rotFresh = 1.6f;
        [Tooltip("세포가 둘보다 하나 늘어날 때마다 썩는 속도가 빨라지는 정도 (%)")] public float rotPerCell = 7f;
        [Tooltip("아무리 많이 나뉘어도 이 배수보다 빨리 썩지는 않는다")] public float rotWorst = 3f;
        [Tooltip("죽으면서 터질 때 닿는 거리")] public float lastBurstRadius = 2.4f;
        [Tooltip("보스전을 시작할 때의 몸 전체가 터졌을 때 보스가 잃는 크기: 보스 처음 크기의 %. 여기에 '죽을 때 터지는 피해'가 곱해진다")] public float lastBurstBossPercent = 20f;

        [Header("최종 보스의 전기 벽")]
        [Tooltip("벽 밖으로 나간 세포가 0.6초마다 잃는 크기 (%)")] public float bossWallPercent = 5f;

        [Header("급소와 회피")]
        [Tooltip("급소를 맞혔을 때의 피해 배율. 급소 피해 능력치가 여기에 곱해진다")] public float critPower = 2.2f;
        [Tooltip("회피 확률이 넘을 수 없는 값 (%)")] public float maxDodge = 60f;

        [Header("무한맵 (맵의 반지름이 0일 때)")]
        [Tooltip("먹이와 덩어리가 깔리는 최소 반지름. 화면이 멀어지면 저절로 넓어진다")] public float fieldRadius = 26f;
        [Tooltip("화면 밖으로 이만큼 더 멀어진 적은 내가 가는 쪽 앞으로 다시 나온다")] public float leaveMargin = 9f;
        [Tooltip("보스가 화면 밖으로 밀려났을 때 따라붙는 속도: 1초에 화면의 몇 배를 움직이나")] public float bossCatchUp = 0.8f;

        [Header("DNA")]
        [Tooltip("뽑기 가중치. 네 등급의 비율대로 뽑힌다")] public float weightC = 56f;
        public float weightB = 33f;
        public float weightA = 9f;
        public float weightS = 2f;
        [Tooltip("시작할 때 뽑는 횟수")] public int startPulls = 5;
        [Tooltip("라운드 하나를 버틸 때마다 받는 뽑기권. 보스전은 맵의 클리어 뽑기권을 따로 받는다")] public int ticketsPerRound = 1;

        [Header("합성 (같은 등급의 DNA를 녹여 뽑기권 만들기)")]
        [Tooltip("녹인 등급마다 나오는 뽑기권. 위에서부터 C, B, A를 녹였을 때다. 적힌 등급 이상만 나오는 뽑기권이 된다. 줄이 없는 등급은 녹일 수 없다")] public Grade[] fuseTickets = { Grade.C, Grade.B, Grade.S };
        [Tooltip("뽑기권 한 장에 들어가는 DNA 수. 화면의 칸이 둘이라서 1이나 2만 된다")] [Range(1, 2)] public int fuseCost = 2;

        [Header("성장 노드의 선택지")]
        [Tooltip("한 번에 보여 주는 선택지 수")] public int nodeChoices = 3;
        [Tooltip("공용 변이가 나올 비중의 배율")] public float commonNodeWeight = 0.55f;
        [Header("한 판의 길이")]
        [Tooltip("엔딩까지 거치는 맵 수. 마지막 하나는 항상 '마지막 맵'이다")] public int stagesPerRun = 5;
        [Tooltip("한 번에 제시되는 맵 수")] public int stageChoices = 3;

        [Header("난이도 (몇 번째 맵인지에 따라 한 줄씩)")]
        [Tooltip("첫 줄이 첫 번째 맵이다. 맵 수보다 줄이 적으면 마지막 줄을 계속 쓴다")] public List<StageLevel> levels = new List<StageLevel>();

        [Header("경험치와 노드 포인트")]
        [Tooltip("시작할 때 가진 노드 포인트. 하나는 시작 노드(백혈구, 적혈구, 좀비, 서큐버스)에 쓴다")] public int startNodePoints = 2;
        [Tooltip("맵을 하나 깰 때마다 받는 노드 포인트")] public int pointsPerStage = 1;
        [Tooltip("첫 노드 포인트까지 필요한 경험치")] public float firstPointXp = 30f;
        [Tooltip("포인트를 하나 얻을 때마다 늘어나는 필요 경험치")] public float xpIncreasePerPoint = 14f;

        [Header("먹이 (미세 세포)")]
        public float pelletSize = 1.6f;
        public float pelletXp = 0.3f;
        [Tooltip("먹이를 끌어당기는 기본 거리")] public float pickupRange = 0.7f;

        [Header("적 등장")]
        [Tooltip("화면 밖 몇 칸 떨어진 곳에서 나오나")] public float spawnMargin = 2.5f;
        [Tooltip("동시에 있을 수 있는 최대 적 수")] public int maxEnemies = 26;

        [Header("맵 물체 (적혈구가 던지는 덩어리)")]
        public float debrisThrowSpeed = 26f;
        [Tooltip("덩어리 크기 1당 추가 피해")] public float debrisSizeDamage = 0.25f;
        [Tooltip("내 세포 크기의 몇 %까지 되는 적을 붙잡아 던질 수 있나")] public float throwSizeLimit = 60f;
        [Tooltip("던지는 세포 크기의 몇 %가 피해에 더해지나")] public float throwOwnPercent = 14f;
        [Tooltip("던진 것 하나에 보스가 온전히 잃는 크기: 처음 크기의 %. 넘친 피해는 덜 들어간다")] public float throwBossMaxPercent = 3f;
        [Tooltip("고기 방패로 탄 하나를 막을 때 붙잡은 것이 깎이는 크기. 내가 커지면 조금씩 같이 커진다")] public float guardWear = 3f;
        [Tooltip("부메랑 덩어리가 한 번 되돌아올 때마다 닳는 크기: 처음 크기의 %")] public float returnWear = 20f;
        [Tooltip("부메랑 덩어리는 이만큼 되돌아오면 부서진다")] public int returnTimes = 3;
        [Tooltip("적을 던졌을 때, 던져진 적이 입는 피해 비율")] [Range(0f, 1f)] public float thrownEnemySelfDamage = 0.6f;

        [Header("카메라")]
        public float cameraBaseSize = 6.4f;
        [Tooltip("내 세포가 커질수록 화면이 멀어지는 정도")] public float cameraPerRadius = 1.55f;
        [Tooltip("보스와 싸울 때 보스 반지름만큼 더 물러나는 정도")] public float cameraPerBossRadius = 0.5f;
        public float cameraMaxSize = 24f;

        [Header("로그라이트 보상 (연구 데이터)")]
        public int rewardPerStage = 30;
        public int rewardPerBoss = 20;
        public int rewardPerGiant = 12;
        [Tooltip("처치 1마리당 보상")] public float rewardPerKill = 0.8f;
        public int rewardForClear = 150;

        [Header("연구 데이터로 사는 뽑기권 (다음 판에 들고 들어간다)")]
        [Tooltip("첫 장 값")] public int ticketCost = 40;
        [Tooltip("미리 사 둔 장수마다 늘어나는 값")] public int ticketCostIncrease = 20;
        [Tooltip("한 판을 위해 미리 사 둘 수 있는 장수")] public int ticketStock = 5;

        public int TicketCostAt(int owned) => ticketCost + ticketCostIncrease * owned;

        public bool CanFuse(Grade grade) => (int)grade < fuseTickets.Length;
        /// <summary>이 등급을 녹이면 나오는 뽑기권이 보장하는 가장 낮은 등급.</summary>
        public Grade TicketFrom(Grade grade) => fuseTickets[(int)grade];

        public float SizeOf(float radius) => radius * radius / (radiusScale * radiusScale);
        public float RadiusOf(float size) => radiusScale * Mathf.Sqrt(Mathf.Max(0f, size));

        public float GrowthAt(float size) => size <= growthSoftSize ? 1f : Mathf.Pow(growthSoftSize / size, growthFalloff);

        /// <param name="slowScale">커질 때 느려지는 정도의 배율. 0.7이면 느려지는 양이 30% 줄어든다</param>
        public float SpeedOf(float size, float slowScale = 1f)
        {
            float factor = Mathf.Pow(Mathf.Max(1f, size) / Mathf.Max(1f, moveReferenceSize), -sizeSlowdown);
            if (factor < 1f) factor = 1f - (1f - factor) * slowScale;
            return baseMoveSpeed * factor;
        }

        public float WeightOf(Grade grade)
        {
            switch (grade)
            {
                case Grade.S: return weightS;
                case Grade.A: return weightA;
                case Grade.B: return weightB;
                default: return weightC;
            }
        }

        /// <param name="floor">이보다 낮은 등급은 나오지 않는다. 남은 등급끼리의 비율은 그대로다</param>
        public Grade RollGrade(float luck, Grade floor) =>
            Roll(floor > Grade.C ? 0f : weightC, floor > Grade.B ? 0f : weightB, floor > Grade.A ? 0f : weightA * luck, weightS * luck);
        static Grade Roll(float c, float b, float a, float s)
        {
            float roll = UnityEngine.Random.value * (c + b + a + s);
            return roll < s ? Grade.S : roll < s + a ? Grade.A : roll < s + a + b ? Grade.B : Grade.C;
        }

        static readonly StageLevel Plain = new StageLevel();
        /// <param name="cleared">지금까지 깬 맵 수</param>
        public StageLevel LevelAt(int cleared) => levels.Count > 0 ? levels[Mathf.Clamp(cleared, 0, levels.Count - 1)] : Plain;

        public float XpForPoint(int pointsEarned) => firstPointXp + xpIncreasePerPoint * pointsEarned;
    }
}
