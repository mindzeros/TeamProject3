using UnityEngine;

namespace CellGame
{
    /// <summary>특수 능력에 알려 주는 "방금 일어난 일".</summary>
    public struct AbilityEvent
    {
        public AbilityTrigger trigger;
        public PlayerCell cell;
        /// <summary>상대. 뜯은 적, 나를 문 적, 분열한 새 세포 등. 없으면 null.</summary>
        public Cell other;
        public Vector2 at;
        /// <summary>그 일의 크기. 뜯은 양, 잃은 크기, 죽은 적의 원래 크기 등.</summary>
        public float amount;
    }

    /// <summary>
    /// 숫자(StatModifier)만으로 표현할 수 없는 특수 능력의 부모. DNA와 노드가 같이 쓴다.
    /// 대부분은 Data/Abilities 폴더의 것을 복제해서 "언제"와 숫자만 바꾸면 된다.
    /// 완전히 새로운 동작이 필요할 때만 이 클래스를 상속하고, 필요한 함수만 override 한다.
    /// </summary>
    public abstract class CellAbility : GameDataAsset
    {
        [Tooltip("몇 초마다 '일정 시간마다'를 부를지. 0이면 부르지 않는다")] public float interval;
        [Tooltip("켜면 내 세포 중 가장 큰 하나만 쓴다. 노드는 모든 세포에 적용되므로, 화면 전체에 한 번만 일어나야 하는 능력은 켠다")] public bool onlyBiggest;

        /// <summary>무슨 일이 일어날 때마다 불린다.</summary>
        public virtual void On(AbilityEvent e) { }
        /// <summary>전투 중 매 프레임.</summary>
        public virtual void Tick(PlayerCell cell, float dt) { }
        /// <summary>지금 더해 줄 이동 속도 (%).</summary>
        public virtual float SpeedPercent(PlayerCell cell) => 0f;
        /// <summary>이 상대에게 더해 줄 피해 (%).</summary>
        public virtual float PowerPercent(PlayerCell cell, EnemyCell victim) => 0f;
        /// <summary>부딪힌 빠르기에 따른 피해 배율.</summary>
        public virtual float ImpactMultiplier(float speed) => 1f;
        /// <summary>죽을 만큼 맞았을 때 살려 냈으면 true.</summary>
        public virtual bool PreventDeath(PlayerCell cell) => false;
    }

    /// <summary>정해진 순간에 한 번 터지는 능력. "언제, 몇 % 확률로, 몇 초 간격으로"가 공통이다.</summary>
    public abstract class TriggeredAbility : CellAbility
    {
        [Header("언제")]
        public AbilityTrigger trigger;
        [Tooltip("터질 확률 (%)")] [Range(0f, 100f)] public float chance = 100f;
        [Tooltip("한 번 터진 뒤 쉬는 시간. 세포마다 따로 잰다")] public float cooldown;

        [Header("무엇을")]
        [Tooltip("켜면 상대가 있는 곳, 끄면 내 세포에서 터진다")] public bool atTarget;

        public sealed override void On(AbilityEvent e)
        {
            if (e.trigger != trigger) return;
            if (chance < 100f && Random.value * 100f >= chance) return;
            if (cooldown > 0f && !e.cell.TryUse(this, cooldown)) return;
            Fire(e, atTarget ? e.at : e.cell.Position);
        }

        protected abstract void Fire(AbilityEvent e, Vector2 from);
    }
}
