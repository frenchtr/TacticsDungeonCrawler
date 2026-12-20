using System;
using System.Text;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Passives;

namespace Tactics.Runtime.Domain.Loadouts
{
    public static class LoadoutInspector
    {
        public static string Describe(GameCatalog catalog, EvaluatedLoadout build)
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
                sb.Append("\n- ").Append(item.Slot).Append(": ").Append(item.Name).Append(" — ").Append(item.Description);
            }

            sb.Append("\n\nPassive Orbs");
            if (build.Passives.Count == 0)
            {
                sb.Append("\n- none");
            }

            foreach (var passive in build.Passives)
            {
                sb.Append("\n- ").Append(passive.Name).Append(": ").Append(passive.Description);
            }

            sb.Append("\n\nAbilities");
            if (build.Abilities.Count == 0)
            {
                sb.Append("\n- none assigned");
            }

            foreach (var ability in build.Abilities)
            {
                sb.Append("\n- ").Append(ability.Runtime.Name);
                if (ability.LinkedSupportNames.Count > 0)
                {
                    sb.Append(" [").Append(string.Join(", ", ability.LinkedSupportNames)).Append("]");
                }

                if (ability.Runtime.PerkNames.Count > 0)
                {
                    sb.Append(" {").Append(string.Join(", ", ability.Runtime.PerkNames)).Append("}");
                }
            }

            return sb.ToString();
        }

        public static string DescribeStat(EvaluatedLoadout build, string stat)
        {
            if (build == null || string.IsNullOrEmpty(stat))
            {
                return "";
            }

            string key = NormalizeStat(stat);
            var sb = new StringBuilder();
            sb.Append(DisplayStat(key)).Append(" ").Append(StatValue(build, key));
            if (key == "Max HP")
            {
                sb.Append("\nBase 12");
                sb.Append("\nCON ").Append(build.Con).Append(": +").Append(build.Con * 4);
            }
            else if (key == "Crit")
            {
                sb.Append("\nDEX ").Append(build.Dex);
            }
            else if (key == "Attack Range")
            {
                sb.Append("\nUnarmed 1");
            }

            bool any = false;
            foreach (var contribution in build.Contributions)
            {
                if (contribution.Amount == 0 || !MatchesStat(contribution.Stat, key))
                {
                    continue;
                }

                if (!any)
                {
                    sb.Append("\n\nContributions");
                    any = true;
                }

                sb.Append("\n- ").Append(contribution.Source).Append(": ")
                    .Append(contribution.Amount > 0 ? "+" : "")
                    .Append(contribution.Amount);
            }

            if (!any && key != "Max HP" && key != "Crit" && key != "Attack Range")
            {
                sb.Append("\n\nNo additional contributions.");
            }

            return sb.ToString();
        }

        public static string DescribeItem(IItemTemplate item, IItemTemplate equipped)
        {
            if (item == null)
            {
                return "";
            }

            var sb = new StringBuilder();
            sb.Append(item.Name);
            if (!string.IsNullOrEmpty(item.Slot))
            {
                sb.Append(" (").Append(item.Slot).Append(")");
            }

            if (!string.IsNullOrEmpty(item.Description))
            {
                sb.Append("\n").Append(item.Description);
            }

            if (item.IsConsumable)
            {
                sb.Append("\n").Append(item.UseActionPoints).Append(" Action Point");
                if (item.UseActionPoints != 1)
                {
                    sb.Append("s");
                }

                sb.Append(" in Combat");
            }

            AppendItemStatLine(sb, item);

            if (equipped != null && item.Kind == ItemKind.Equipment)
            {
                sb.Append("\n\nCompared with ").Append(equipped.Name);
                AppendDelta(sb, "STR", item.Str - equipped.Str);
                AppendDelta(sb, "DEX", item.Dex - equipped.Dex);
                AppendDelta(sb, "INT", item.Int - equipped.Int);
                AppendDelta(sb, "CON", item.Con - equipped.Con);
                AppendDelta(sb, "WIS", item.Wis - equipped.Wis);
                AppendDelta(sb, "Armor", item.Armor - equipped.Armor);
                AppendDelta(sb, "Max HP", item.MaxHp - equipped.MaxHp);
                AppendDelta(sb, "Damage", item.Damage - equipped.Damage);
                AppendDelta(sb, "Crit", item.CritChance - equipped.CritChance);
                AppendDelta(sb, "Attack range", item.Range - equipped.Range);
                if (!string.IsNullOrEmpty(equipped.Description))
                {
                    sb.Append("\nEquipped: ").Append(equipped.Description);
                }
            }

            return sb.ToString();
        }

        public static string DescribePassive(IPassiveTemplate passive)
        {
            if (passive == null)
            {
                return "";
            }

            var sb = new StringBuilder();
            sb.Append(passive.Name);
            if (!string.IsNullOrEmpty(passive.Description))
            {
                sb.Append("\n").Append(passive.Description);
            }

            sb.Append("\nTrigger: ").Append(passive.Trigger);
            sb.Append("\nEffect: ").Append(passive.Effect);
            if (passive.Amount != 0)
            {
                sb.Append(" ").Append(passive.Amount);
            }

            if (passive.Multiplier != 0f && passive.Multiplier != 1f)
            {
                sb.Append(" x").Append(passive.Multiplier.ToString("0.##"));
            }

            return sb.ToString();
        }

        public static string DescribeAbility(IAbilityTemplate ability)
        {
            return DescribeAbility(ability, null);
        }

        public static string DescribeAbility(ModifiedAbility modified)
        {
            if (modified == null)
            {
                return "";
            }

            return DescribeAbility(modified.Runtime, modified);
        }

        public static string DescribeAbility(Ability ability, ModifiedAbility modified)
        {
            if (ability == null)
            {
                return "";
            }

            var sb = new StringBuilder();
            sb.Append(ability.Name);
            if (!string.IsNullOrEmpty(ability.Description))
            {
                sb.Append("\n").Append(ability.Description);
            }

            sb.Append("\nAP ").Append(ability.ActionPoints);
            sb.Append("  Range ").Append(ability.Range);
            if (ability.AreaRadius > 0)
            {
                sb.Append("  AoE ").Append(ability.AreaRadius);
            }

            if (ability.Cooldown > 0)
            {
                sb.Append("  Cooldown ").Append(ability.Cooldown);
            }

            if (modified != null && modified.LinkedSupportNames.Count > 0)
            {
                sb.Append("\nSupports: ").Append(string.Join(", ", modified.LinkedSupportNames));
            }

            if (ability.PerkNames != null && ability.PerkNames.Count > 0)
            {
                sb.Append("\nPerks: ").Append(string.Join(", ", ability.PerkNames));
            }

            return sb.ToString();
        }

        public static string DescribeAbility(IAbilityTemplate ability, ModifiedAbility modified)
        {
            if (ability == null)
            {
                return "";
            }

            return DescribeAbility(ability.Create(), modified);
        }

        public static string DescribeAbilityOrb(GameCatalog catalog, IItemTemplate orb)
        {
            if (orb == null)
            {
                return "";
            }

            var sb = new StringBuilder();
            sb.Append(orb.Name);
            if (!string.IsNullOrEmpty(orb.Description))
            {
                sb.Append("\n").Append(orb.Description);
            }

            if (orb.GrantedAbility != null)
            {
                sb.Append("\n\n").Append(DescribeAbility(orb.GrantedAbility));
            }

            sb.Append("\nSupport Orb links: ").Append(orb.MaxLinkedSupportOrbs);
            return sb.ToString();
        }

        public static string DescribeSupportOrb(IItemTemplate support)
        {
            if (support == null)
            {
                return "";
            }

            var sb = new StringBuilder();
            sb.Append(support.Name);
            if (!string.IsNullOrEmpty(support.Description))
            {
                sb.Append("\n").Append(support.Description);
            }

            if (support.SupportActionPoints != 0)
            {
                sb.Append("\nAP ").Append(support.SupportActionPoints > 0 ? "+" : "").Append(support.SupportActionPoints);
            }

            if (support.SupportRange != 0)
            {
                sb.Append("\nRange ").Append(support.SupportRange > 0 ? "+" : "").Append(support.SupportRange);
            }

            if (support.SupportAreaRadius != 0)
            {
                sb.Append("\nAoE ").Append(support.SupportAreaRadius > 0 ? "+" : "").Append(support.SupportAreaRadius);
            }

            if (support.SupportDamageMultiplier != 0f && support.SupportDamageMultiplier != 1f)
            {
                sb.Append("\nDamage x").Append(support.SupportDamageMultiplier.ToString("0.##"));
            }

            return sb.ToString();
        }

        public static string Compare(GameCatalog catalog, IItemTemplate candidate, IItemTemplate equipped)
        {
            if (candidate == null)
            {
                return "Select an item to compare.";
            }

            var sb = new StringBuilder();
            sb.Append(candidate.Name).Append(" (").Append(candidate.Slot).Append(")\n").Append(candidate.Description);
            if (equipped == null)
            {
                sb.Append("\n\nNothing equipped in this slot.");
                AppendItemStats(sb, "Candidate", candidate);
                return sb.ToString();
            }

            sb.Append("\n\nCompared with ").Append(equipped.Name);
            AppendDelta(sb, "STR", candidate.Str - equipped.Str);
            AppendDelta(sb, "DEX", candidate.Dex - equipped.Dex);
            AppendDelta(sb, "INT", candidate.Int - equipped.Int);
            AppendDelta(sb, "CON", candidate.Con - equipped.Con);
            AppendDelta(sb, "WIS", candidate.Wis - equipped.Wis);
            AppendDelta(sb, "Armor", candidate.Armor - equipped.Armor);
            AppendDelta(sb, "Max HP", candidate.MaxHp - equipped.MaxHp);
            AppendDelta(sb, "Damage", candidate.Damage - equipped.Damage);
            AppendDelta(sb, "Crit", candidate.CritChance - equipped.CritChance);
            AppendDelta(sb, "Attack range", candidate.Range - equipped.Range);
            if (!string.IsNullOrEmpty(equipped.Description))
            {
                sb.Append("\nEquipped: ").Append(equipped.Description);
            }

            return sb.ToString();
        }

        private static void AppendItemStats(StringBuilder sb, string label, IItemTemplate item)
        {
            sb.Append("\n").Append(label)
                .Append(": STR ").Append(item.Str)
                .Append(" DEX ").Append(item.Dex)
                .Append(" INT ").Append(item.Int)
                .Append(" CON ").Append(item.Con)
                .Append(" WIS ").Append(item.Wis)
                .Append(" Armor ").Append(item.Armor);
        }

        private static void AppendItemStatLine(StringBuilder sb, IItemTemplate item)
        {
            bool any = false;
            AppendNamedStat(sb, ref any, "STR", item.Str);
            AppendNamedStat(sb, ref any, "DEX", item.Dex);
            AppendNamedStat(sb, ref any, "INT", item.Int);
            AppendNamedStat(sb, ref any, "CON", item.Con);
            AppendNamedStat(sb, ref any, "WIS", item.Wis);
            AppendNamedStat(sb, ref any, "Armor", item.Armor);
            AppendNamedStat(sb, ref any, "Max HP", item.MaxHp);
            AppendNamedStat(sb, ref any, "Damage", item.Damage);
            AppendNamedStat(sb, ref any, "Crit", item.CritChance);
            if (item.Kind == ItemKind.Equipment && item.SlotKind == EquipmentSlot.Weapon && item.Range > 0)
            {
                if (!any)
                {
                    sb.Append("\n");
                    any = true;
                }
                else
                {
                    sb.Append("  ");
                }

                sb.Append("Range ").Append(item.Range);
            }
        }

        private static void AppendNamedStat(StringBuilder sb, ref bool any, string label, int amount)
        {
            if (amount == 0)
            {
                return;
            }

            if (!any)
            {
                sb.Append("\n");
                any = true;
            }
            else
            {
                sb.Append("  ");
            }

            sb.Append(label).Append(" ").Append(amount > 0 ? "+" : "").Append(amount);
        }

        private static void AppendDelta(StringBuilder sb, string stat, int delta)
        {
            if (delta == 0)
            {
                return;
            }

            sb.Append("\n").Append(stat).Append(" ").Append(delta > 0 ? "+" : "").Append(delta);
        }

        private static string NormalizeStat(string stat)
        {
            if (string.Equals(stat, "HP", StringComparison.OrdinalIgnoreCase) || string.Equals(stat, "Max HP", StringComparison.OrdinalIgnoreCase))
            {
                return "Max HP";
            }

            if (string.Equals(stat, "Range", StringComparison.OrdinalIgnoreCase) || string.Equals(stat, "Attack Range", StringComparison.OrdinalIgnoreCase))
            {
                return "Attack Range";
            }

            return stat;
        }

        private static string DisplayStat(string stat)
        {
            if (stat == "Max HP")
            {
                return "HP";
            }

            if (stat == "Attack Range")
            {
                return "Range";
            }

            if (stat == "Crit")
            {
                return "Crit";
            }

            return stat;
        }

        private static string StatValue(EvaluatedLoadout build, string stat)
        {
            if (stat == "Max HP")
            {
                return build.MaxHp.ToString();
            }

            if (stat == "Armor")
            {
                return build.Armor.ToString();
            }

            if (stat == "STR")
            {
                return build.Str.ToString();
            }

            if (stat == "DEX")
            {
                return build.Dex.ToString();
            }

            if (stat == "INT")
            {
                return build.Int.ToString();
            }

            if (stat == "CON")
            {
                return build.Con.ToString();
            }

            if (stat == "WIS")
            {
                return build.Wis.ToString();
            }

            if (stat == "Crit")
            {
                return build.CritChance + "%";
            }

            if (stat == "Attack Range")
            {
                return build.AttackRange.ToString();
            }

            return "";
        }

        private static bool MatchesStat(string contributionStat, string key)
        {
            if (key == "Max HP")
            {
                return contributionStat == "Max HP";
            }

            if (key == "Crit")
            {
                return contributionStat == "Crit";
            }

            if (key == "Attack Range")
            {
                return contributionStat == "Attack Range";
            }

            return contributionStat == key;
        }
    }
}
