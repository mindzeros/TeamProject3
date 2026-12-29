using UnityEngine;

namespace CellGame
{
    /// <summary>부딪힌 상대를 죽은 덩어리로 복제해 옆에 떨어뜨린다. 적혈구는 다시 집어 던질 수 있다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/죽은 세포 복제", fileName = "Ability_Clone")]
    public class CloneAbility : CellAbility
    {
        [Tooltip("부딪힐 때마다 복제될 확률 (%)")] [Range(0f, 100f)] public float chance = 5f;
        [Tooltip("복제된 덩어리의 크기: 상대 크기의 %")] public float sizePercent = 70f;
        [Tooltip("맵에 이 수보다 많이 쌓이지 않는다")] public int maxDebris = 40;

        public override void On(AbilityEvent e)
        {
            if (e.trigger != AbilityTrigger.Bite && e.trigger != AbilityTrigger.DashHit && e.trigger != AbilityTrigger.ThrowHit) return;
            var field = CellWorld.Instance.Debris;
            if (field.Items.Count >= maxDebris || Random.value * 100f >= chance) return;
            var enemy = e.other as EnemyCell;
            float size = Mathf.Clamp((enemy != null ? enemy.BornSize : e.amount) * sizePercent / 100f, 12f, e.cell.Size * 1.2f);
            field.Drop(e.at + Random.insideUnitCircle.normalized * (e.cell.Radius + 0.6f), size, enemy != null && enemy.Data != null ? enemy.Data.look : null);
            Feel.Instance.Play(FeelEvent.Split, e.at, 0.7f, CellWorld.Instance.Player.CellColor);
        }
    }
}
