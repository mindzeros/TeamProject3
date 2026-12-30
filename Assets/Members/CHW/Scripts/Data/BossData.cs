using System;
using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    [Serializable]
    public class BossPhase
    {
        [Tooltip("남은 크기가 이 % 이하가 되면 이 단계로 넘어간다. 첫 단계는 100")] [Range(0f, 100f)] public float startsAtPercent = 100f;
        [Tooltip("위에서부터 차례로 쓰고, 끝나면 처음으로 돌아간다")] public List<BossPattern> patterns = new List<BossPattern>();
        [Tooltip("패턴 사이에 쉬는 시간")] public float restTime = 1.2f;
        [Tooltip("이 단계의 이동 속도 배율")] public float speed = 0.5f;
        [Tooltip("위 패턴을 쓰는 동안 함께 쏘는 탄막. 원이나 나선 패턴만 넣는다. 비워 두면 없음")] public BossPattern cover;
        [Tooltip("함께 쏘는 탄막이 한 번 끝나고 다시 나올 때까지")] public float coverRest = 2f;
        [Tooltip("보스를 가운데 두고 둘러싸는 전기 벽의 반지름. 화면이 멀어지면 같이 커진다. 나가면 다친다. 0이면 없음")] public float wallRadius;
    }

    /// <summary>
    /// 중간보스 하나. 패턴 파일을 골라 끼우는 방식이라, 같은 패턴도 숫자만 다르게 해서 여러 보스에 쓸 수 있다.
    /// </summary>
    [CreateAssetMenu(menuName = "세포게임/보스", fileName = "Boss_")]
    public class BossData : GameDataAsset
    {
        public string displayName = "보스";
        public CellLook look;
        public float visualScale = 1.12f;
        public Color glow = new Color(1f, 0.25f, 0.3f);
        public Color bulletColor = new Color(1f, 0.25f, 0.35f);

        [Header("크기")]
        [Tooltip("최소 크기")] public float size = 300f;
        [Tooltip("난이도 표의 고정 크기에 적용하는 너비 배율. 1.2면 너비가 20% 늘고 크기는 1.44배가 된다")] [Min(0.01f)] public float bulk = 1f;
        [Tooltip("몇 마리로 나뉘어 나오나. 2 이상이면 군체 보스. 전부 없애야 이긴다")] [Min(1)] public int bodyCount = 1;

        /// <summary>군체는 모든 몸의 합계. 내 세포의 크기나 개수는 영향을 주지 않는다.</summary>
        public float StartSizeAt(StageLevel level) => Mathf.Max(size, level.bossSize * bulk * bulk);

        [Header("공격 대가")]
        [Tooltip("탄 하나를 쏠 때마다 보스가 잃는 크기 (전체의 %). 쏠수록 작아져서 언젠가 먹을 수 있게 된다")] public float sizeCostPerBullet = 0.08f;
        [Tooltip("탄막 때문에 이 % 아래로는 줄어들지 않는다")] [Range(0f, 100f)] public float minPercentFromBullets = 35f;

        [Header("단계")]
        public List<BossPhase> phases = new List<BossPhase>();

        [Header("부활")]
        [Tooltip("쓰러지면 이 모습으로 되살아나 다시 싸운다. 비워 두면 그대로 끝")] public BossData nextForm;
        [Tooltip("쓰러진 뒤 다시 일어날 때까지 (초)")] public float reviveSeconds = 4.4f;
        [Tooltip("보스가 쓰러져 있는 동안 내가 살점을 빨아먹고 되찾는 크기: 이 보스전에 들어올 때 크기의 %까지. 이미 그보다 크면 그대로")] public float recoverPercent = 45f;

        [Header("보상")]
        [Tooltip("통째로 다 먹었을 때 얻는 경험치. 군체 보스는 모두 합한 값")] public float xp = 80f;
        public int pelletDrop = 40;
        public List<StatModifier> stats = new List<StatModifier>();
    }
}
