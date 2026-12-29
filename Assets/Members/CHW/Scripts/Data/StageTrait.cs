using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 맵마다 하나씩 있는 특징. 전투 중에만 흘러가고, 정비 시간에는 멈춘다.
    /// Run 안에서는 "yield return null"이 한 프레임이고, 시간은 world.Dt로 잰다.
    /// </summary>
    public abstract class StageTrait : GameDataAsset
    {
        [Tooltip("맵 선택 카드에 적히는 짧은 이름")] public string displayName = "특징";
        public Sprite icon;

        /// <summary>맵에 들어올 때 한 번.</summary>
        public virtual void Begin(CellWorld world) { }

        public virtual IEnumerator Run(CellWorld world) { yield break; }
    }
}
