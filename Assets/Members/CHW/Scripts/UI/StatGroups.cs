namespace CellGame
{
    /// <summary>능력치의 갈래. 성장 도감은 이 차례대로 묶어서 보여 준다.</summary>
    public enum StatGroup { Throw, Tendril, Infect, Eat, Dash, Strike, Guard, Move }

    public static class StatGroups
    {
        public const int Count = 8;

        public static string NameOf(StatGroup group) => group switch
        {
            StatGroup.Throw => "던지기",
            StatGroup.Tendril => "촉수",
            StatGroup.Infect => "감염과 분열",
            StatGroup.Dash => "대쉬",
            StatGroup.Strike => "공격",
            StatGroup.Guard => "방어와 회복",
            StatGroup.Move => "이동",
            _ => "먹기",
        };

        /// <summary>노드의 갈래. 첫 줄에 적힌 능력치를 따른다.</summary>
        public static StatGroup Of(TechNode node) => node.stats.Count > 0 ? Of(node.stats[0].stat) : StatGroup.Strike;

        public static StatGroup Of(StatType stat)
        {
            switch (stat)
            {
                case StatType.ThrowPower:
                case StatType.ThrowRange:
                case StatType.ThrowSizeLimit:
                case StatType.ThrowCount:
                case StatType.ThrowPierce:
                case StatType.ThrowCharge:
                case StatType.ThrowBounce:
                case StatType.ThrowReturn:
                case StatType.ThrowGiant: return StatGroup.Throw;

                case StatType.TendrilCount:
                case StatType.TendrilPower:
                case StatType.TendrilRange:
                case StatType.TendrilSlow:
                case StatType.TendrilFork:
                case StatType.TendrilPull:
                case StatType.DrainHeal: return StatGroup.Tendril;

                case StatType.InfectPower:
                case StatType.InfectDuration:
                case StatType.FuryPower:
                case StatType.FuryTime:
                case StatType.Rot:
                case StatType.LastBurst:
                case StatType.Venom:
                case StatType.MaxCells:
                case StatType.SplitSize: return StatGroup.Infect;

                case StatType.DashPower:
                case StatType.DashDistance:
                case StatType.DashCooldown:
                case StatType.DashChargeSpeed:
                case StatType.DashCharges: return StatGroup.Dash;

                case StatType.CritChance:
                case StatType.CritPower:
                case StatType.BossPower:
                case StatType.AbilityPower: return StatGroup.Strike;

                case StatType.DamageResist:
                case StatType.BulletResist:
                case StatType.Dodge:
                case StatType.Recover:
                case StatType.SizeRegen:
                case StatType.KillHeal: return StatGroup.Guard;

                case StatType.MoveSpeed:
                case StatType.SizeSlow:
                case StatType.BumpForce: return StatGroup.Move;

                default: return StatGroup.Eat;
            }
        }
    }
}
