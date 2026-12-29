using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 설정창 왼쪽의 능력치 표. 세포마다 DNA가 달라 값이 다르므로 가장 큰 세포를 기준으로 적는다.
    /// 늘 보이는 줄 아래로는 지금 값이 달라진 능력치만 나온다.
    /// </summary>
    public class StatsPanel : MonoBehaviour
    {
        [SerializeField] CellPortrait portrait;
        [SerializeField] Text titleText;
        [SerializeField] Text nameColumn;
        [SerializeField] Text valueColumn;
        [Tooltip("화면에 들어가는 최대 줄 수")] [SerializeField] int maxRows = 16;

        readonly StringBuilder _names = new StringBuilder(), _values = new StringBuilder(), _sideNames = new StringBuilder(), _sideValues = new StringBuilder();
        Text _sideNameColumn, _sideValueColumn;
        StatSheet _stats;
        int _rows;

        /// <summary>기본값이 1인 배율 능력치. 앞에 있을수록 먼저 보인다.</summary>
        static readonly StatType[] Multipliers =
        {
            StatType.JudgeSize, StatType.DrainHeal, StatType.DrainReach, StatType.DashDistance, StatType.DashChargeSpeed,
            StatType.ThrowRange, StatType.XpGain, StatType.PickupRange, StatType.PelletGain, StatType.BumpForce, StatType.Swallow, StatType.SizeSlow,
        };

        public void Refresh()
        {
            var player = CellWorld.Instance.Player;
            var config = CellWorld.Instance.Config;
            var tech = GameFlow.Instance.Run.tech;
            var cell = player.Biggest;
            _names.Clear();
            _values.Clear();
            _sideNames.Clear();
            _sideValues.Clear();
            _rows = 0;
            portrait.Show(player.Look);
            portrait.Rim(Palette.Dots[23]);
            titleText.text = tech != null ? tech.displayName : "세포";
            if (cell != null) Fill(player, config, cell);
            nameColumn.text = _names.ToString();
            valueColumn.text = _values.ToString();
            if (_sideNameColumn == null)
            {
                _sideNameColumn = Beside(nameColumn, 232f);
                _sideValueColumn = Beside(valueColumn, 114f);
            }
            _sideNameColumn.text = _sideNames.ToString();
            _sideValueColumn.text = _sideValues.ToString();
        }

        /// <summary>본과 똑같은 글자 칸을 오른쪽에 하나 더 둔다. 싸움에 바로 쓰이는 짧은 수치를 적는다.</summary>
        static Text Beside(Text source, float right)
        {
            var text = Instantiate(source, source.transform.parent);
            text.rectTransform.anchoredPosition += new Vector2(right, 0f);
            return text;
        }

        void Fill(PlayerController player, GameConfig config, PlayerCell cell)
        {
            _stats = cell.Stats;
            string size = Mathf.RoundToInt(player.TotalSize).ToString();
            Row("크기", player.SizeLimit > 0f ? size + "/" + Mathf.RoundToInt(player.SizeLimit) : size);
            Row("세포 수", player.Cells.Count.ToString());
            Row(StatText.NameOf(StatType.MoveSpeed), cell.MoveSpeed.ToString("0.0"));
            Percent(StatType.AbsorbPower, true);
            Percent(StatType.GrowthGain, true);
            Amount(StatType.DamageResist, "%", config.maxDamageResist, true);
            Percent(StatType.DashPower, true);
            Row(StatText.NameOf(StatType.DashCooldown), player.Dash.CooldownNow.ToString("0.0") + "초");

            // 시작 노드마다의 고유 능력
            if (player.Thrower.Unlocked)
            {
                Row("던지기 피해", Mathf.RoundToInt(_stats.Get(StatType.ThrowPower, cell.Size * config.throwOwnPercent / 100f)).ToString());
                Amount(StatType.ThrowCount, "개");
                Amount(StatType.ThrowPierce, "마리");
                Amount(StatType.ThrowBounce, "번");
                Amount(StatType.ThrowCharge, "%");
            }
            if (_stats.Has(StatType.InfectPower))
            {
                Row(StatText.NameOf(StatType.InfectPower), "초당 " + StatText.Number(_stats.Get(StatType.InfectPower)) + "%");
                Row(StatText.NameOf(StatType.InfectDuration), StatText.Number(_stats.Get(StatType.InfectDuration)) + "초");
            }
            if (_stats.Has(StatType.DrainBigger)) Row(StatText.NameOf(StatType.DrainBigger), "x" + StatText.Number(_stats.Get(StatType.DrainBigger)));

            // 옆 칸: 급소, 회피, 회복처럼 싸우면서 바로 느끼는 것
            Side("급소 확률", _stats.Get(StatType.CritChance), "%");
            Side("급소 피해", config.critPower * _stats.Multiplier(StatType.CritPower) * 100f, "%", _stats.Has(StatType.CritChance));
            Side("회피 확률", Mathf.Min(config.maxDodge, _stats.Get(StatType.Dodge)), "%");
            Side("보스 피해", (_stats.Multiplier(StatType.BossPower) - 1f) * 100f, "%", null, true);
            Side("특수 능력", (_stats.Multiplier(StatType.AbilityPower) - 1f) * 100f, "%", null, true);
            Side("탄막 방어", Mathf.Min(90f, _stats.Get(StatType.BulletResist)), "%");
            Side("초당 회복", _stats.Get(StatType.Recover), "%");
            Side("끝장 회복", _stats.Get(StatType.KillHeal), "%");
            Side("광란 피해", _stats.Get(StatType.FuryPower), "%", null, true);
            Side("광란 시간", _stats.Get(StatType.FuryTime), "초");
            Side("상한 살", _stats.Get(StatType.Venom), "%");
            Side("썩는 속도", _stats.Get(StatType.Rot), "%");
            Side("죽음 폭발", _stats.Get(StatType.LastBurst), "%");

            Amount(StatType.DashCharges, "번");
            Amount(StatType.SizeRegen, "");
            Amount(StatType.SoloSize, "%");
            foreach (var stat in Multipliers) Percent(stat);
        }

        void Row(string label, string value)
        {
            if (_rows >= maxRows) return;
            if (_rows++ > 0) { _names.Append('\n'); _values.Append('\n'); }
            _names.Append(label);
            _values.Append(value);
        }

        /// <param name="show">비우면 0이 아닐 때만 적는다</param>
        void Side(string label, float value, string unit, bool? show = null, bool plus = false)
        {
            if (!(show ?? Mathf.Abs(value) > 0.001f)) return;
            if (_sideNames.Length > 0) { _sideNames.Append('\n'); _sideValues.Append('\n'); }
            _sideNames.Append(label);
            _sideValues.Append(plus && value > 0f ? "+" : "").Append(StatText.Number(value)).Append(unit);
        }

        /// <summary>배율 능력치를 기본보다 얼마나 달라졌는지로 적는다.</summary>
        void Percent(StatType stat, bool always = false)
        {
            int value = Mathf.RoundToInt((_stats.Multiplier(stat) - 1f) * 100f);
            if (value != 0 || always) Row(StatText.NameOf(stat), (value > 0 ? "+" : "") + value + "%");
        }

        /// <summary>더해지는 능력치를 값 그대로 적는다.</summary>
        void Amount(StatType stat, string unit, float cap = float.MaxValue, bool always = false)
        {
            float value = Mathf.Min(cap, _stats.Get(stat));
            if (Mathf.Abs(value) > 0.001f || always) Row(StatText.NameOf(stat), StatText.Number(value) + unit);
        }
    }
}
