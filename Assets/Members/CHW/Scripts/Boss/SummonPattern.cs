using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>부하 세포를 토해 낸다. 내가 먹고 클 수 있는 기회이기도 하다.</summary>
    [CreateAssetMenu(menuName = "세포게임/보스 패턴/부하 소환", fileName = "Pattern_Summon")]
    public class SummonPattern : BossPattern
    {
        public EnemyData enemy;
        public int count = 6;
        public float interval = 0.1f;
        public float launchForce = 12f;

        public override IEnumerator Run(BossController boss)
        {
            if (enemy == null) yield break;
            for (int i = 0; i < count; i++)
            {
                var from = boss.Leader;
                var world = CellWorld.Instance;
                // 보스전이 길어져도 화면이 부하로 뒤덮이지 않게 한다
                if (from == null || world.Enemies.Count >= world.Config.bossMinionLimit) yield break;
                Vector2 dir = Random.insideUnitCircle.normalized;
                var minion = world.SpawnEnemy(enemy, from.Position + dir * from.Radius, world.Spawner.RollSize(enemy));
                minion.Knock = dir * launchForce;
                boss.Muzzle(from, 0.5f);
                yield return new WaitForSeconds(interval);
            }
        }
    }
}
