using UnityEngine;

namespace CellGame
{
    /// <summary>적 하나가 특성마다 따로 기억하는 값.</summary>
    public class TraitMemory
    {
        public float timer;
        public int step;
        public Vector2 dir;
        public float angle;
    }

    /// <summary>
    /// 적의 특기. EnemyData의 특기 칸에 여러 개 끼울 수 있다.
    /// Data/EnemyTraits 폴더의 것을 복제해서 숫자만 바꾸면 새 특기가 된다.
    /// </summary>
    public abstract class EnemyTrait : GameDataAsset
    {
        public virtual void Begin(EnemyCell enemy, TraitMemory memory) { }
        public virtual void Tick(EnemyCell enemy, TraitMemory memory, float dt) { }
        public virtual void OnDeath(EnemyCell enemy, Cell killer) { }

        /// <summary>난이도가 오를수록 짧아지는, 다음에 쓸 때까지 쉬는 시간. 예고 시간에는 쓰지 않는다.</summary>
        protected static float Rest(float seconds) => seconds / (1f + CellWorld.Instance.Level.enemyAttack / 100f);
    }
}
