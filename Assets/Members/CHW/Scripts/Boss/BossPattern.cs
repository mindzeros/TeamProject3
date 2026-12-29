using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 보스 패턴의 부모. 새 패턴은 이 클래스를 상속하고 Run만 채우면 된다.
    /// </summary>
    public abstract class BossPattern : GameDataAsset
    {
        [Tooltip("켜면 군체의 모든 세포가 쓰고, 끄면 가장 큰 한 마리만 쓴다")] public bool allBodies;

        public abstract IEnumerator Run(BossController boss);
    }
}
