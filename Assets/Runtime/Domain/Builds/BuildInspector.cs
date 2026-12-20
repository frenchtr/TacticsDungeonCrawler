using System;
using System.Text;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Passives;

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

        public static string DescribeStat(CharacterBuild build, string stat)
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

        public static string DescribeItem(ItemDef item, ItemDef equipped)
        {
            if (item == null)
            {
                return "";
            }

            var sb = new StringBuilder();
            sb.Append(item.name);
            if (!string.IsNullOrEmpty(item.slot))
            {
                sb.Append(" (").Append(item.slot).Append(")");
            }

            if (!string.IsNullOrEmpty(item.desc))
            {
                sb.Append("\n").Append(item.desc);
            }

            AppendItemStatLine(sb, item);

            if (equipped != null && item.IsEquipment)
            {
                sb.Append("\n\nCompared with ").Append(equipped.name);
                AppendDelta(sb, "STR", item.str - equipped.str);
                AppendDelta(sb, "DEX", item.dex - equipped.dex);
                AppendDelta(sb, "INT", item.intl - equipped.intl);
                AppendDelta(sb, "CON", item.con - equipped.con);
                AppendDelta(sb, "WIS", item.wis - equipped.wis);
                AppendDelta(sb, "Armor", item.armor - equipped.armor);
                AppendDelta(sb, "Max HP", item.maxHp - equipped.maxHp);
                AppendDelta(sb, "Damage", item.damage - equipped.damage);
                AppendDelta(sb, "Crit", item.critChance - equipped.critChance);
                AppendDelta(sb, "Attack range", item.range - equipped.range);
                if (!string.IsNullOrEmpty(equipped.desc))
                {
                    sb.Append("\nEquipped: ").Append(equipped.desc);
                }
            }

            return sb.ToString();
        }

        public static string DescribePassive(PassiveDef passive)
        {
            if (passive == null)
            {
                return "";
            }

            var sb = new StringBuilder();
            sb.Append(passive.name);
            if (!string.IsNullOrEmpty(passive.desc))
            {
                sb.Append("\n").Append(passive.desc);
            }

            sb.Append("\nTrigger: ").Append(passive.trigger);
            sb.Append("\nEffect: ").Append(passive.effect);
            if (passive.amount != 0)
            {
                sb.Append(" ").Append(passive.amount);
            }

            if (passive.multiplier != 0f && passive.multiplier != 1f)
            {
                sb.Append(" x").Append(passive.multiplier.ToString("0.##"));
            }

            return sb.ToString();
        }

        public static string DescribeAbility(AbilityDef ability)
        {
            return DescribeAbility(ability, null);
        }

        public static string DescribeAbility(ModifiedAbility modified)
        {
            if (modified == null)
            {
                return "";
            }

            return DescribeAbility(modified.Ability, modified);
        }

        public static string DescribeAbility(AbilityDef ability, ModifiedAbility modified)
        {
            if (ability == null)
            {
                return "";
            }

            var sb = new StringBuilder();
            sb.Append(ability.name);
            if (!string.IsNullOrEmpty(ability.desc))
            {
                sb.Append("\n").Append(ability.desc);
            }

            sb.Append("\nAP ").Append(ability.ap);
            sb.Append("  Range ").Append(ability.range);
            if (ability.aoe > 0)
            {
                sb.Append("  AoE ").Append(ability.aoe);
            }

            if (ability.cooldown > 0)
            {
                sb.Append("  Cooldown ").Append(ability.cooldown);
            }

            if (modified != null && modified.LinkedSupportNames.Count > 0)
            {
                sb.Append("\nSupports: ").Append(string.Join(", ", modified.LinkedSupportNames));
            }

            if (ability.perkNames != null && ability.perkNames.Count > 0)
            {
                sb.Append("\nPerks: ").Append(string.Join(", ", ability.perkNames));
            }

            return sb.ToString();
        }

        public static string DescribeAbilityOrb(GameCatalog catalog, AbilityOrbDef orb)
        {
            if (orb == null)
            {
                return "";
            }

            var sb = new StringBuilder();
            sb.Append(orb.name);
            if (!string.IsNullOrEmpty(orb.desc))
            {
                sb.Append("\n").Append(orb.desc);
            }

            if (catalog != null && catalog.Abilities.TryGetValue(orb.abilityId, out var ability))
            {
                sb.Append("\n\n").Append(DescribeAbility(ability));
            }

            sb.Append("\nSupport sockets: ").Append(orb.maxSupports);
            return sb.ToString();
        }

        public static string DescribeSupportOrb(SupportOrbDef support)
        {
            if (support == null)
            {
                return "";
            }

            var sb = new StringBuilder();
            sb.Append(support.name);
            if (!string.IsNullOrEmpty(support.desc))
            {
                sb.Append("\n").Append(support.desc);
            }

            if (support.ap != 0)
            {
                sb.Append("\nAP ").Append(support.ap > 0 ? "+" : "").Append(support.ap);
            }

            if (support.range != 0)
            {
                sb.Append("\nRange ").Append(support.range > 0 ? "+" : "").Append(support.range);
            }

            if (support.aoe != 0)
            {
                sb.Append("\nAoE ").Append(support.aoe > 0 ? "+" : "").Append(support.aoe);
            }

            if (support.damageMult != 0f && support.damageMult != 1f)
            {
                sb.Append("\nDamage x").Append(support.damageMult.ToString("0.##"));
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

        private static void AppendItemStatLine(StringBuilder sb, ItemDef item)
        {
            bool any = false;
            AppendNamedStat(sb, ref any, "STR", item.str);
            AppendNamedStat(sb, ref any, "DEX", item.dex);
            AppendNamedStat(sb, ref any, "INT", item.intl);
            AppendNamedStat(sb, ref any, "CON", item.con);
            AppendNamedStat(sb, ref any, "WIS", item.wis);
            AppendNamedStat(sb, ref any, "Armor", item.armor);
            AppendNamedStat(sb, ref any, "Max HP", item.maxHp);
            AppendNamedStat(sb, ref any, "Damage", item.damage);
            AppendNamedStat(sb, ref any, "Crit", item.critChance);
            if (item.IsEquipment && item.SlotKind == EquipmentSlot.Weapon && item.range > 0)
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

                sb.Append("Range ").Append(item.range);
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

        private static string StatValue(CharacterBuild build, string stat)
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
