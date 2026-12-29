using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>기억. 이번 판에 내가 쓰러뜨린 보스의 모습으로 바뀌어 그 보스의 공격을 쓴다.</summary>
    [CreateAssetMenu(menuName = "세포게임/보스 패턴/기억 재생", fileName = "Pattern_Memory")]
    public class MemoryPattern : BossPattern
    {
        [Tooltip("몇 마리의 기억을 이어서 꺼내나")] public int memories = 1;
        [Tooltip("한 기억에서 쓰는 공격 수")] public int attacks = 2;
        public float morphTime = 0.55f;

        static readonly List<BossData> Pool = new List<BossData>();
        static readonly List<BossPattern> Moves = new List<BossPattern>();

        public override IEnumerator Run(BossController boss)
        {
            for (int n = 0; n < memories; n++)
            {
                var past = Recall(boss.Data);
                if (past == null || boss.Leader == null) yield break;
                yield return Morph(boss, past);
                Moves.Clear();
                // 몸을 나누는 공격은 되돌릴 수 없으므로 흉내 내지 않는다
                foreach (var phase in past.phases) foreach (var p in phase.patterns) if (p != null && !(p is SwarmSplitPattern) && !(p is SummonPattern) && !Moves.Contains(p)) Moves.Add(p);
                var use = new List<BossPattern>();
                while (use.Count < attacks && Moves.Count > 0) { int i = Random.Range(0, Moves.Count); use.Add(Moves[i]); Moves.RemoveAt(i); }
                foreach (var move in use)
                {
                    if (boss.Leader == null) yield break;
                    yield return move.Run(boss);
                    foreach (var b in boss.Bodies) { b.Scripted = b.Ghost = b.Rolling = false; b.Visual.SetAlpha(1f); }
                    boss.HideTelegraphs();
                    yield return new Pause(boss.Quick(0.35f));
                }
            }
            if (boss.Leader != null) yield return Morph(boss, null);
        }

        IEnumerator Morph(BossController boss, BossData into)
        {
            var body = boss.Leader;
            body.Scripted = true;
            body.ScriptedVelocity = Vector2.zero;
            Color color = into != null ? into.glow : boss.Data.glow;
            Feel.Instance.Play(FeelEvent.TeleportOut, body.Position, 1f, color);
            Feel.Instance.ShockwaveInward(body.Position, body.Radius * 2.4f, color, morphTime * 0.6f);
            yield return new Pause(morphTime * 0.6f);
            if (!body.Alive) yield break;
            boss.Mimic(into);
            Feel.Instance.Play(FeelEvent.TeleportIn, body.Position, 1.2f, color);
            yield return new Pause(morphTime * 0.4f);
            body.Scripted = false;
        }

        /// <summary>이번 판에 잡은 보스 중 하나. 아직 하나도 없으면 다른 맵의 보스를 쓴다.</summary>
        static BossData Recall(BossData me)
        {
            Pool.Clear();
            var run = GameFlow.Instance.Run;
            if (run != null) foreach (var s in run.cleared) if (s.boss != null && s.boss.bodyCount == 1) Pool.Add(s.boss);
            if (Pool.Count == 0) foreach (var s in GameFlow.Instance.Database.stages) if (!s.isFinal && s.boss != null && s.boss.bodyCount == 1) Pool.Add(s.boss);
            Pool.Remove(me);
            return Pool.Count > 0 ? Pool[Random.Range(0, Pool.Count)] : null;
        }
    }
}
