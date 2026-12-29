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
        [Tooltip("맵 고르기 화면에 적히는 글. {interval}처럼 아래 칸의 이름을 적으면 값으로 바뀐다. {hurtPercent}에는 이번 맵 순서의 난이도까지 들어간다")] [TextArea(1, 3)] public string description;

        /// <summary>맵 고르기 화면에 적는 글. 수치에는 색이 들어간다.</summary>
        public string Detail(StageLevel level) => StatText.Mark(StatText.Fill(description, this, (name, value) => name == "hurtPercent" ? Mathf.Round(HurtAt(level, value)) : value));

        /// <summary>이 순서의 맵에서 내가 실제로 잃는 양 (%).</summary>
        protected virtual float HurtAt(StageLevel level, float percent) => level.HurtOf(percent);

        /// <summary>맵에 들어올 때 한 번.</summary>
        public virtual void Begin(CellWorld world) { }

        public virtual IEnumerator Run(CellWorld world) { yield break; }
    }
}
