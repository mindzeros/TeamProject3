using UnityEngine;

namespace CellGame
{
    /// <summary>둥글게 퍼지며 적을 깎고 밀어낸다. 지진, 시체 폭발, 자폭, 대쉬 폭발이 모두 이 능력이다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/충격파", fileName = "Ability_Burst")]
    public class BurstAbility : TriggeredAbility
    {
        [Tooltip("반지름")] public float radius = 2.5f;
        [Tooltip("켜면 내 세포 반지름만큼 더 넓어진다")] public bool addCellRadius = true;

        [Header("피해 (셋을 더한다)")]
        public float damage = 4f;
        [Tooltip("내 세포 크기의 %")] public float ownPercent = 6f;
        [Tooltip("그 일의 크기의 %. 적을 끝장냈을 때는 그 적의 원래 크기, 죽을 때는 내 원래 크기")] public float amountPercent;

        [Header("덤")]
        public float push = 5f;
        [Tooltip("맞은 적이 느려지는 정도 (%)")] [Range(0f, 100f)] public float slowPercent;
        public float slowSeconds = 1f;
        [Tooltip("맞은 적을 감염시킨다")] public bool infect;
        public Color color = new Color(1f, 0.75f, 0.2f);
        [Tooltip("터지는 연출의 세기")] [Range(0f, 2f)] public float feel = 0.7f;

        protected override void Fire(AbilityEvent e, Vector2 from)
        {
            float r = radius + (addCellRadius ? e.cell.Radius : 0f);
            float amount = damage + e.cell.Size * ownPercent / 100f + e.amount * amountPercent / 100f;
            CellWorld.Instance.Burst(e.cell, from, r, amount, push, slowPercent, slowSeconds, color, infect);
            Feel.Instance.Shockwave(from, r, color, 0.4f);
            if (feel > 0f) Feel.Instance.Play(FeelEvent.Explode, from, feel, color);
        }
    }
}
