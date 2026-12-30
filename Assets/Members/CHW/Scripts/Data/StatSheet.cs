using System;
using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>능력치 하나를 바꾸는 한 줄. 테크 노드, DNA, 연구 노드가 이 줄을 여러 개 가진다.</summary>
    [Serializable]
    public struct StatModifier
    {
        public StatType stat;
        public ModifierMode mode;
        public float value;

        public StatModifier(StatType stat, ModifierMode mode, float value)
        {
            this.stat = stat;
            this.mode = mode;
            this.value = value;
        }
    }

    /// <summary>
    /// 여러 StatModifier를 모아서 최종값을 계산한다.
    /// 최종값 = (기본값 + 더하기 합) x (1 + 퍼센트 합 / 100)
    /// </summary>
    public class StatSheet
    {
        /// <summary>StatType의 가장 큰 번호보다 커야 한다.</summary>
        const int Count = 128;
        readonly float[] _add = new float[Count];
        readonly float[] _percent = new float[Count];

        public void Clear()
        {
            Array.Clear(_add, 0, Count);
            Array.Clear(_percent, 0, Count);
        }

        public void Add(StatModifier m, int times = 1)
        {
            if (m.mode == ModifierMode.Add) _add[(int)m.stat] += m.value * times;
            else _percent[(int)m.stat] += m.value * times;
        }

        public void Add(IReadOnlyList<StatModifier> list, int times = 1)
        {
            if (list == null) return;
            for (int i = 0; i < list.Count; i++) Add(list[i], times);
        }

        public void Add(StatSheet other)
        {
            for (int i = 0; i < Count; i++)
            {
                _add[i] += other._add[i];
                _percent[i] += other._percent[i];
            }
        }

        public float Get(StatType stat, float baseValue = 0f)
        {
            return (baseValue + _add[(int)stat]) * (1f + _percent[(int)stat] / 100f);
        }

        /// <summary>기본값이 1인 배율 능력치(이동 속도, 흡수력 등)용.</summary>
        public float Multiplier(StatType stat) => Mathf.Max(0f, Get(stat, 1f));

        public bool Has(StatType stat) => Get(stat) > 0f;
    }
}
