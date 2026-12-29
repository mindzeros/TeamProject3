using UnityEngine;

namespace CellGame
{
    /// <summary>한 판에 하나만 고를 수 있는 테크 종류.</summary>
    public enum TechType
    {
        [InspectorName("없음")] None,
        [InspectorName("백혈구")] White,
        [InspectorName("적혈구")] Red,
        [InspectorName("좀비")] Zombie,
        [InspectorName("서큐버스")] Succubus,
    }

    /// <summary>DNA와 성장 노드가 같이 쓰는 등급.</summary>
    public enum Grade
    {
        C, B, A, S
    }

    public enum Team { Player, Enemy }

    public enum ModifierMode
    {
        [InspectorName("더하기 (+)")] Add,
        [InspectorName("퍼센트 (%)")] Percent,
    }

    /// <summary>
    /// 테크 노드, DNA, 연구 노드, 적이 모두 같이 쓰는 능력치 목록.
    /// 새 능력치가 필요하면 맨 아래에 추가한다. 중간에 끼워 넣으면 기존 데이터 파일의 값이 밀린다.
    /// </summary>
    public enum StatType
    {
        [InspectorName("이동 속도")] MoveSpeed = 0,
        [InspectorName("성장량 (먹을 때 커지는 양)")] GrowthGain = 1,
        [InspectorName("흡수력 (한 번에 뜯어내는 양)")] AbsorbPower = 2,
        [InspectorName("피해 감소 (%)")] DamageResist = 3,
        [InspectorName("판정 크기 (크기 비교할 때만 적용)")] JudgeSize = 4,
        [InspectorName("부딪히는 힘")] BumpForce = 5,

        [InspectorName("최대 세포 수")] MaxCells = 10,
        [InspectorName("분열에 필요한 크기 (줄이려면 음수 %)")] SplitSize = 12,

        // 20과 25는 예전의 '큰 세포 흡수'였다. 번호를 다시 쓰지 않는다
        [InspectorName("바닥 먹이 못 먹음 (1 이상이면 켜짐)")] PelletBlock = 21,
        [InspectorName("크기 자연 회복 (초당 크기)")] SizeRegen = 22,
        [InspectorName("최대 크기 (넣으면 이 이상 커지지 않는다. 테크와 연구 노드에만)")] SizeLimit = 23,
        [InspectorName("흡수 회복량 (서큐버스)")] DrainHeal = 24,
        [InspectorName("가만히 있으면 잃는 크기 (초당 %)")] IdleDrain = 26,

        [InspectorName("감염 피해 (초당 상대 크기 %)")] InfectPower = 30,
        [InspectorName("감염 시간 (초)")] InfectDuration = 31,

        [InspectorName("던지기 피해 (1 이상이면 던지기 켜짐)")] ThrowPower = 40,
        [InspectorName("던지기 사거리")] ThrowRange = 41,
        [InspectorName("던질 수 있는 적 크기 (내 세포 대비 %)")] ThrowSizeLimit = 42,
        [InspectorName("한 번에 더 던지는 수")] ThrowCount = 43,
        [InspectorName("던진 것이 꿰뚫는 적 수")] ThrowPierce = 44,
        [InspectorName("힘 모아 던지기 피해")] ThrowCharge = 45,
        [InspectorName("던진 덩어리가 튕기는 횟수")] ThrowBounce = 46,
        [InspectorName("던진 덩어리가 되돌아옴 (1 이상이면 켜짐)")] ThrowReturn = 47,
        [InspectorName("거대 적 던지기 (1 이상이면 켜짐)")] ThrowGiant = 48,

        [InspectorName("먹이 끌어당김")] PickupRange = 50,
        [InspectorName("경험치 획득량")] XpGain = 51,

        [InspectorName("시작 크기")] StartSize = 60,
        [InspectorName("시작 노드 포인트")] StartNodePoints = 61,
        [InspectorName("시작 뽑기권")] StartTickets = 62,
        [InspectorName("A급 이상 DNA 확률 (연구에만)")] GachaLuck = 63,
        [InspectorName("첫 맵을 깰 때 더 받는 뽑기권 (연구에만)")] StageTickets = 64,
        [InspectorName("연구 데이터 획득량 (연구에만)")] RewardGain = 65,

        [InspectorName("대쉬 공격력")] DashPower = 70,
        [InspectorName("대쉬 거리")] DashDistance = 71,
        [InspectorName("대쉬 대기시간 (줄이려면 음수 %)")] DashCooldown = 72,
        [InspectorName("대쉬 차징 속도")] DashChargeSpeed = 73,
        [InspectorName("연속 대쉬 횟수")] DashCharges = 74,

        [InspectorName("커질 때 느려지는 정도 (줄이려면 음수 %)")] SizeSlow = 80,
        [InspectorName("혼자일 때 크기 (%)")] SoloSize = 81,
        [InspectorName("잃은 크기 회복 (초당 최대 크기의 %)")] Recover = 82,
        [InspectorName("보스·거대 적 피해")] BossPower = 83,
        [InspectorName("탄막 피해 감소 (%)")] BulletResist = 84,
        [InspectorName("삼킬 때 필요한 크기 차이 (줄이려면 음수 %)")] Swallow = 85,
        [InspectorName("먹이로 커지는 양")] PelletGain = 86,
        [InspectorName("상한 살 (나를 뜯은 적이 커지지 못하고 잃는 크기: 뜯은 양의 %)")] Venom = 87,
        [InspectorName("광란 피해 (갓 나뉘거나 태어난 세포)")] FuryPower = 88,
        [InspectorName("광란 시간 (초)")] FuryTime = 89,
        [InspectorName("급소 확률")] CritChance = 90,
        [InspectorName("급소 피해")] CritPower = 91,
        [InspectorName("회피 확률")] Dodge = 92,
        [InspectorName("끝장내면 되찾는 크기 (잃은 크기 중, 최대 크기의 %)")] KillHeal = 93,
        // 94는 예전의 '떼 방어'였다. 번호를 다시 쓰지 않는다
        [InspectorName("썩는 속도 (나뉘어 있을 때 초당 줄어드는 크기 %)")] Rot = 95,
        [InspectorName("죽을 때 터지는 피해 (그 세포 크기의 %)")] LastBurst = 96,
        [InspectorName("특수 능력 피해")] AbilityPower = 97,

        [InspectorName("촉수 수 (서큐버스)")] TendrilCount = 98,
        [InspectorName("촉수 피해")] TendrilPower = 99,
        [InspectorName("촉수 길이")] TendrilRange = 100,
        [InspectorName("촉수에 잡힌 적 속도 감소 (%)")] TendrilSlow = 101,
        [InspectorName("촉수 갈래 (잡힌 적 옆의 적까지 더 뻗는 수)")] TendrilFork = 102,
        [InspectorName("촉수가 작은 적을 끌어옴 (1 이상이면 켜짐)")] TendrilPull = 103,
        [InspectorName("광란 중 큰 적 선공 (1 이상이면 켜짐)")] FuryGnaw = 104,
    }

    /// <summary>특수 능력이 언제 터지는지. 새 항목은 맨 아래에 추가한다.</summary>
    public enum AbilityTrigger
    {
        [InspectorName("일정 시간마다")] Interval = 0,
        [InspectorName("적을 뜯을 때")] Bite = 1,
        [InspectorName("적을 끝장냈을 때")] Kill = 2,
        [InspectorName("적에게 뜯길 때")] Bitten = 3,
        [InspectorName("탄에 맞을 때")] BulletHit = 4,
        [InspectorName("크기를 잃을 때 (이유 상관없이)")] Damaged = 5,
        [InspectorName("이 세포가 죽을 때")] Death = 6,
        [InspectorName("분열할 때")] Split = 7,
        [InspectorName("합쳐질 때")] Merge = 8,
        [InspectorName("대쉬를 시작할 때")] DashStart = 9,
        [InspectorName("대쉬가 적에게 맞을 때")] DashHit = 10,
        [InspectorName("던진 것이 맞을 때")] ThrowHit = 11,
        [InspectorName("감염된 적이 죽을 때")] InfectedDeath = 12,
        [InspectorName("붙잡은 것을 던질 때")] Throw = 13,
    }
}
