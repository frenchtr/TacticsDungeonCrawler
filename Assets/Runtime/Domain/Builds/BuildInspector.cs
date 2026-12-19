using System.Text;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Orbs;

namespace Tactics.Runtime.Domain.Builds
{
    public static class BuildInspector
    {
        public static string Describe(GameCatalog catalog, CharacterBuild build)
        {
            var sb = new StringBuilder();
            sb.Append(build.DisplayName).Append("  ·  ").Append(build.ClassName).Append("  ·  ").Append(build.Roles);
            sb.Append("\nSTR ").Append(build.Str)
                .Append("  DEX ").Append(build.Dex)
                .Append("  INT ").Append(build.Int)
                .Append("  CON ").Append(build.Con)
                .Append("  WIS ").Append(build.Wis);
            sb.Append("\nMax HP ").Append(build.MaxHp)
                .Append("   Armor ").Append(build.Armor)
                .Append("   Crit ").Append(build.CritChance).Append("%")
                .Append("   Damage +").Append(build.DamageBonus)
                .Append("   Move ").Append(build.MoveRange)
                .Append("   Attack range ").Append(build.AttackRange);

            sb.Append("\n\nContributions");
            foreach (var contribution in build.Contributions)
            {
                if (contribution.Amount == 0)
                {
                    continue;
                }

                sb.Append("\n- ").Append(contribution.Source).Append(": ")
                    .Append(contribution.Stat).Append(" ")
                    .Append(contribution.Amount > 0 ? "+" : "")
                    .Append(contribution.Amount);
            }

            sb.Append("\n\nEquipment");
            if (build.EquippedItems.Count == 0)
            {
                sb.Append("\n- none");
            }

            foreach (var item in build.EquippedItems)
            {
                sb.Append("\n- ").Append(item.slot).Append(": ").Append(item.name).Append(" — ").Append(item.desc);
            }

            sb.Append("\n\nPassive Orbs");
            if (build.Passives.Count == 0)
            {
                sb.Append("\n- none");
            }

            foreach (var passive in build.Passives)
            {
                sb.Append("\n- ").Append(passive.name).Append(": ").Append(passive.desc);
            }

            sb.Append("\n\nAbilities");
            if (build.Abilities.Count == 0)
            {
                sb.Append("\n- none assigned");
            }

            foreach (var ability in build.Abilities)
            {
                sb.Append("\n- ").Append(ability.Ability.name);
                if (ability.LinkedSupportNames.Count > 0)
                {
                    sb.Append(" [").Append(string.Join(", ", ability.LinkedSupportNames)).Append("]");
                }

                if (ability.Ability.perkNames.Count > 0)
                {
                    sb.Append(" {").Append(string.Join(", ", ability.Ability.perkNames)).Append("}");
                }
            }

            return sb.ToString();
        }

        public static string Compare(GameCatalog catalog, ItemDef candidate, ItemDef equipped)
        {
            if (candidate == null)
            {
                return "Select an item to compare.";
            }

            var sb = new StringBuilder();
            sb.Append(candidate.name).Append(" (").Append(candidate.slot).Append(")\n").Append(candidate.desc);
            if (equipped == null)
            {
                sb.Append("\n\nNothing equipped in this slot.");
                AppendItemStats(sb, "Candidate", candidate);
                return sb.ToString();
            }

            sb.Append("\n\nCompared with ").Append(equipped.name);
            AppendDelta(sb, "STR", candidate.str - equipped.str);
            AppendDelta(sb, "DEX", candidate.dex - equipped.dex);
            AppendDelta(sb, "INT", candidate.intl - equipped.intl);
            AppendDelta(sb, "CON", candidate.con - equipped.con);
            AppendDelta(sb, "WIS", candidate.wis - equipped.wis);
            AppendDelta(sb, "Armor", candidate.armor - equipped.armor);
            AppendDelta(sb, "Max HP", candidate.maxHp - equipped.maxHp);
            AppendDelta(sb, "Damage", candidate.damage - equipped.damage);
            AppendDelta(sb, "Crit", candidate.critChance - equipped.critChance);
            AppendDelta(sb, "Attack range", candidate.range - equipped.range);
            if (!string.IsNullOrEmpty(equipped.desc))
            {
                sb.Append("\nEquipped: ").Append(equipped.desc);
            }

            return sb.ToString();
        }

        private static void AppendItemStats(StringBuilder sb, string label, ItemDef item)
        {
            sb.Append("\n").Append(label)
                .Append(": STR ").Append(item.str)
                .Append(" DEX ").Append(item.dex)
                .Append(" INT ").Append(item.intl)
                .Append(" CON ").Append(item.con)
                .Append(" WIS ").Append(item.wis)
                .Append(" Armor ").Append(item.armor);
        }

        private static void AppendDelta(StringBuilder sb, string stat, int delta)
        {
            if (delta == 0)
            {
                return;
            }

            sb.Append("\n").Append(stat).Append(" ").Append(delta > 0 ? "+" : "").Append(delta);
        }
    }
}
