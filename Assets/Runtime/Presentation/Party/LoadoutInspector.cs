using System;
using System.Text;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Presentation.Party
{
    public static class LoadoutInspector
    {
        public static string Describe(GameCatalog catalog, EvaluatedLoadout build)
        {
            var sb = new StringBuilder();
            sb.Append(build.DisplayName).Append("  ·  ").Append(build.PresetName).Append("  ·  ").Append(build.Roles);
            sb.Append("\nPower ").Append(build.Power)
                .Append("  Toughness ").Append(build.Toughness)
                .Append("  Speed ").Append(build.Speed);
            sb.Append("\nMax Health ").Append(build.MaxHealth)
                .Append("   Max Mana ").Append(build.MaxMana)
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
            if (build.GrantedConditions.Count == 0)
            {
                sb.Append("\n- none");
            }

            foreach (var granted in build.GrantedConditions)
            {
                sb.Append("\n- ").Append(granted.Name).Append(": ").Append(granted.Description);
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
            if (key == "Max Health")
            {
                sb.Append("\nBase 12");
                sb.Append("\nToughness ").Append(build.Toughness).Append(": +").Append(build.Toughness * 4);
            }
            else if (key == "Max Mana")
            {
                sb.Append("\nBase ").Append(build.PartyMember != null ? build.PartyMember.MaxMana : 0);
            }
            else if (key == "Crit")
            {
                sb.Append("\nSpeed ").Append(build.Speed);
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

            if (!any && key != "Max Health" && key != "Max Mana" && key != "Crit" && key != "Attack Range")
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
                AppendDelta(sb, "Power", item.Power - equipped.Power);
                AppendDelta(sb, "Toughness", item.Toughness - equipped.Toughness);
                AppendDelta(sb, "Speed", item.Speed - equipped.Speed);
                AppendDelta(sb, "Armor", item.Armor - equipped.Armor);
                AppendDelta(sb, "Max Health", item.MaxHealth - equipped.MaxHealth);
                AppendDelta(sb, "Max Mana", item.MaxMana - equipped.MaxMana);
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

        public static string DescribePassiveOrb(IItemTemplate passiveOrb)
        {
            if (passiveOrb == null)
            {
                return "";
            }

            var sb = new StringBuilder();
            sb.Append(passiveOrb.Name);
            if (!string.IsNullOrEmpty(passiveOrb.Description))
            {
                sb.Append("\n").Append(passiveOrb.Description);
            }

            IConditionTemplate granted = passiveOrb.GrantedCondition;
            if (granted != null)
            {
                sb.Append("\nTrigger: ").Append(granted.GrantTrigger);
                sb.Append("\nEffect: ").Append(granted.GrantKind);
                if (granted.Amount != 0)
                {
                    sb.Append(" ").Append(granted.Amount);
                }

                if (granted.Multiplier != 0f && granted.Multiplier != 1f)
                {
                    sb.Append(" x").Append(granted.Multiplier.ToString("0.##"));
                }
            }

            return sb.ToString();
        }

        public static string DescribeAbility(IAbilityTemplate ability)
        {
            return DescribeAbility(ability, null);
        }

        public static string DescribeAbilityPoolCost(IAbilityTemplate ability)
        {
            if (ability == null)
            {
                return "";
            }

            string readout = ability.Name + "  ·  " + ability.ActionPoints + " AP";
            if (ability.ManaCost > 0)
            {
                readout += "  ·  " + ability.ManaCost + " Mana";
            }

            return readout;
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
            if (ability.ManaCost > 0)
            {
                sb.Append("  ").Append(ability.ManaCost).Append(" Mana");
            }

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

            AppendSupportRequires(sb, support);

            if (support.SupportActionPoints != 0)
            {
                sb.Append("\nAP ").Append(support.SupportActionPoints > 0 ? "+" : "").Append(support.SupportActionPoints);
            }

            if (support.SupportManaCost != 0)
            {
                sb.Append("\nMana ").Append(support.SupportManaCost > 0 ? "+" : "").Append(support.SupportManaCost);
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
            AppendDelta(sb, "Power", candidate.Power - equipped.Power);
            AppendDelta(sb, "Toughness", candidate.Toughness - equipped.Toughness);
            AppendDelta(sb, "Speed", candidate.Speed - equipped.Speed);
            AppendDelta(sb, "Armor", candidate.Armor - equipped.Armor);
            AppendDelta(sb, "Max Health", candidate.MaxHealth - equipped.MaxHealth);
            AppendDelta(sb, "Max Mana", candidate.MaxMana - equipped.MaxMana);
            AppendDelta(sb, "Damage", candidate.Damage - equipped.Damage);
            AppendDelta(sb, "Crit", candidate.CritChance - equipped.CritChance);
            AppendDelta(sb, "Attack range", candidate.Range - equipped.Range);
            if (!string.IsNullOrEmpty(equipped.Description))
            {
                sb.Append("\nEquipped: ").Append(equipped.Description);
            }

            return sb.ToString();
        }

        private static void AppendSupportRequires(StringBuilder sb, IItemTemplate support)
        {
            if (support.SupportRequiresAllTags != null && support.SupportRequiresAllTags.Length > 0)
            {
                sb.Append("\nRequires ").Append(string.Join(", ", support.SupportRequiresAllTags));
            }

            if (support.SupportRequiresAnyTags != null && support.SupportRequiresAnyTags.Length > 0)
            {
                sb.Append("\nRequires one of: ").Append(string.Join(", ", support.SupportRequiresAnyTags));
            }
        }

        private static void AppendItemStats(StringBuilder sb, string label, IItemTemplate item)
        {
            sb.Append("\n").Append(label)
                .Append(": Power ").Append(item.Power)
                .Append(" Toughness ").Append(item.Toughness)
                .Append(" Speed ").Append(item.Speed)
                .Append(" Armor ").Append(item.Armor);
        }

        private static void AppendItemStatLine(StringBuilder sb, IItemTemplate item)
        {
            bool any = false;
            AppendNamedStat(sb, ref any, "Power", item.Power);
            AppendNamedStat(sb, ref any, "Toughness", item.Toughness);
            AppendNamedStat(sb, ref any, "Speed", item.Speed);
            AppendNamedStat(sb, ref any, "Armor", item.Armor);
            AppendNamedStat(sb, ref any, "Max Health", item.MaxHealth);
            AppendNamedStat(sb, ref any, "Max Mana", item.MaxMana);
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
            if (string.Equals(stat, "HP", StringComparison.OrdinalIgnoreCase) || string.Equals(stat, "Max HP", StringComparison.OrdinalIgnoreCase) || string.Equals(stat, "Health", StringComparison.OrdinalIgnoreCase) || string.Equals(stat, "Max Health", StringComparison.OrdinalIgnoreCase))
            {
                return "Max Health";
            }

            if (string.Equals(stat, "Mana", StringComparison.OrdinalIgnoreCase) || string.Equals(stat, "Max Mana", StringComparison.OrdinalIgnoreCase))
            {
                return "Max Mana";
            }

            if (string.Equals(stat, "Range", StringComparison.OrdinalIgnoreCase) || string.Equals(stat, "Attack Range", StringComparison.OrdinalIgnoreCase))
            {
                return "Attack Range";
            }

            return stat;
        }

        private static string DisplayStat(string stat)
        {
            if (stat == "Max Health")
            {
                return "Health";
            }

            if (stat == "Max Mana")
            {
                return "Mana";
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
            if (stat == "Max Health")
            {
                return build.MaxHealth.ToString();
            }

            if (stat == "Max Mana")
            {
                return build.MaxMana.ToString();
            }

            if (stat == "Armor")
            {
                return build.Armor.ToString();
            }

            if (stat == "Power")
            {
                return build.Power.ToString();
            }

            if (stat == "Toughness")
            {
                return build.Toughness.ToString();
            }

            if (stat == "Speed")
            {
                return build.Speed.ToString();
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
            if (key == "Max Health")
            {
                return contributionStat == "Max Health";
            }

            if (key == "Max Mana")
            {
                return contributionStat == "Max Mana";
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
