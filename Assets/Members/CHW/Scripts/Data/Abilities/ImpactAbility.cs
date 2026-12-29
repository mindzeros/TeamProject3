using UnityEngine;

namespace CellGame
{
    /// <summary>부딪히는 순간의 빠르기만큼 피해가 커진다. 세포가 들이받을 때와 던진 것이 맞을 때 모두 적용된다.</summary>
    [CreateAssetMenu(menuName = "세포게임/특수 능력/빠를수록 아프게", fileName = "Ability_Impact")]
    public class ImpactAbility : CellAbility
    {
        [Tooltip("가장 빠를 때의 피해 (%). 100이면 그대로")] public float maxPercent = 150f;
        [Tooltip("이 빠르기 이상이면 최대가 된다")] public float fullSpeed = 24f;

        public override float ImpactMultiplier(float speed) => Mathf.Lerp(1f, maxPercent / 100f, speed / Mathf.Max(0.1f, fullSpeed));
    }
}
