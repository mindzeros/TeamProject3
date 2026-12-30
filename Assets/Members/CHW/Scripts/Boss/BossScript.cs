using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>보스 패턴 안에서 잠깐 기다린다. 시간이 멈춘 동안은 줄어들지 않는다.</summary>
    public class Pause
    {
        public float left;
        public Pause(float seconds) => left = seconds;
    }

    /// <summary>
    /// 보스 패턴 한 줄기를 직접 한 걸음씩 돌린다. 유니티 코루틴과 달리 '시간 정지'가 걸리면 그대로 멈춘다.
    /// 패턴에서는 yield return null, new Pause(초), 다른 IEnumerator만 쓴다.
    /// </summary>
    public class BossScript
    {
        readonly Stack<IEnumerator> _stack = new Stack<IEnumerator>();
        Pause _pause;
        public bool Done => _stack.Count == 0;

        public BossScript(IEnumerator start) => _stack.Push(start);
        public void Stop() => _stack.Clear();

        public void Step(float dt)
        {
            if (_pause != null)
            {
                if ((_pause.left -= dt) > 0f) return;
                _pause = null;
            }
            while (_stack.Count > 0)
            {
                var now = _stack.Peek();
                if (!now.MoveNext())
                {
                    // 도는 도중에 보스가 죽으면 이미 비워져 있다
                    if (_stack.Count > 0 && _stack.Peek() == now) _stack.Pop();
                    continue;
                }
                if (_stack.Count == 0) return;
                if (now.Current is IEnumerator inner) { _stack.Push(inner); continue; }
                _pause = now.Current as Pause;
                return;
            }
        }
    }
}
