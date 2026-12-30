using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 능력치 목록을 "이동 속도 +10%" 같은 글로 바꾼다. 이름은 GameEnums에 적힌 한글을 그대로 쓴다.
    /// 설명에 {s0}이나 {a0.percent}라고 적으면 실제 값으로 바뀌므로, 숫자를 고쳐도 설명을 따로 고칠 필요가 없다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class StatText
    {
        static readonly Dictionary<StatType, string> Names = new Dictionary<StatType, string>();
        static readonly Regex Token = new Regex(@"\{(s|a)(\d)(?:\.(\w+))?\}");
        static readonly Regex Field = new Regex(@"\{(\w+)\}");
        static readonly Regex Figure = new Regex(@"[+\-]?\d+(?:\.\d+)?(?:~\d+)?(?:%|초|배|개|번|발|마리|줄)?");

        public static string NameOf(StatType stat)
        {
            if (Names.TryGetValue(stat, out string cached)) return cached;
            string name = stat.ToString();
            var attribute = typeof(StatType).GetField(name)?.GetCustomAttribute<InspectorNameAttribute>();
            if (attribute != null) name = attribute.displayName;
            int bracket = name.IndexOf(" (", System.StringComparison.Ordinal);
            if (bracket > 0) name = name.Substring(0, bracket);
            Names[stat] = name;
            return name;
        }

        /// <summary>글 속의 수치만 다른 색으로 칠한다. 글자 칸에 Rich Text가 켜져 있어야 한다.</summary>
        public static string Mark(string text, Color? color = null)
        {
            string hex = ColorUtility.ToHtmlStringRGB(color ?? Palette.Figure);
            return Figure.Replace(text, m => $"<color=#{hex}>{m.Value}</color>");
        }

        /// <summary>특수 효과 설명과 능력치를 한 줄씩 이어 붙인다. 수치에는 색이 들어간다.</summary>
        /// <param name="figure">수치 색. 비우면 늘 쓰는 밝은 호박색</param>
        public static string Describe(string special, IReadOnlyList<StatModifier> stats, IReadOnlyList<CellAbility> abilities = null, Color? figure = null)
        {
            var used = new HashSet<int>();
            if (!string.IsNullOrEmpty(special)) special = Token.Replace(special, m => ValueOf(m, stats, abilities, used));
            var sb = new StringBuilder(special);
            for (int i = 0; stats != null && i < stats.Count; i++)
            {
                // 설명에서 이미 말한 능력치와, 켜고 끄는 능력치는 되풀이하지 않는다
                if (used.Contains(i) || (IsSwitch(stats[i].stat) && !string.IsNullOrEmpty(special))) continue;
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(NameOf(stats[i].stat));
                if (!IsSwitch(stats[i].stat)) sb.Append(' ').Append(Signed(stats[i], 1));
            }
            return Mark(sb.ToString(), figure);
        }

        static string Signed(StatModifier m, int times)
        {
            float value = m.value * times;
            return (value >= 0f ? "+" : "") + Number(value) + (m.mode == ModifierMode.Percent || IsPercent(m.stat) ? "%" : "");
        }

        static string ValueOf(Match m, IReadOnlyList<StatModifier> stats, IReadOnlyList<CellAbility> abilities, HashSet<int> used)
        {
            int i = m.Groups[2].Value[0] - '0';
            if (m.Groups[1].Value == "s")
            {
                if (stats == null || i >= stats.Count) return "?";
                used.Add(i);
                return Number(Mathf.Abs(stats[i].value));
            }
            if (abilities == null || i >= abilities.Count || abilities[i] == null) return "?";
            var value = abilities[i].GetType().GetField(m.Groups[3].Value)?.GetValue(abilities[i]);
            return value is float f ? Number(f) : value != null ? value.ToString() : "?";
        }

        /// <summary>글 속의 {칸 이름}을 from에 적힌 값으로 바꾼다. 두 값짜리 칸은 "2~4"가 된다.</summary>
        /// <param name="tune">적기 전에 값을 고친다. 칸 이름과 원래 값이 들어온다</param>
        public static string Fill(string text, object from, System.Func<string, float, float> tune) => string.IsNullOrEmpty(text) ? "" : Field.Replace(text, m =>
        {
            string name = m.Groups[1].Value;
            var value = from.GetType().GetField(name)?.GetValue(from);
            return value is float f ? Number(tune(name, f)) : value is int n ? Number(tune(name, n)) : value is Vector2Int two ? two.x + "~" + two.y : "?";
        });

        public static string Number(float value) => value.ToString("0.##");

        public static bool IsSwitch(StatType s) => s == StatType.PelletBlock || s == StatType.ThrowReturn || s == StatType.ThrowGiant || s == StatType.TendrilPull;
        /// <summary>더하기로 적어도 단위가 %인 능력치.</summary>
        static bool IsPercent(StatType s) => s == StatType.DamageResist || s == StatType.BulletResist || s == StatType.SoloSize || s == StatType.Recover || s == StatType.ThrowSizeLimit || s == StatType.ThrowCharge || s == StatType.InfectPower || s == StatType.IdleDrain
            || s == StatType.Venom || s == StatType.FuryPower || s == StatType.CritChance || s == StatType.Dodge || s == StatType.KillHeal || s == StatType.Rot || s == StatType.LastBurst || s == StatType.TendrilSlow;
    }
}
