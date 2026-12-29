using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Presentation.Party
{
    /// <summary>
    /// Matches a browse query against the displayed tooltip properties of one Item.
    /// Stat values, Action Point costs, Mana costs, Support Orb link count, and comparison text stay out.
    /// </summary>
    public static class ItemDisplayedSearch
    {
        public static bool IsEmptyQuery(string query)
        {
            return string.IsNullOrWhiteSpace(query);
        }

        public static bool Matches(IItemTemplate item, string query)
        {
            if (item == null)
            {
                return false;
            }

            if (ItemDisplayedSearch.IsEmptyQuery(query))
            {
                return true;
            }

            string normalized = query.Trim();
            IReadOnlyList<string> properties = ItemDisplayedSearch.SearchableProperties(item);
            for (int i = 0; i < properties.Count; i++)
            {
                if (properties[i].IndexOf(normalized, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        public static IReadOnlyList<string> SearchableProperties(IItemTemplate item)
        {
            var properties = new List<string>();
            if (item == null)
            {
                return properties;
            }

            ItemDisplayedSearch.AddIfPresent(properties, item.Name);
            if (item.Kind == ItemKind.Equipment || item.Kind == ItemKind.Consumable)
            {
                ItemDisplayedSearch.AddIfPresent(properties, item.Slot);
            }

            ItemDisplayedSearch.AddIfPresent(properties, item.Description);

            if (item.Kind == ItemKind.AbilityOrb)
            {
                ItemDisplayedSearch.AddAbilityOrbProperties(properties, item);
                return properties;
            }

            if (item.Kind == ItemKind.SupportOrb)
            {
                ItemDisplayedSearch.AddSupportOrbProperties(properties, item);
                return properties;
            }

            if (item.Kind == ItemKind.PassiveOrb)
            {
                ItemDisplayedSearch.AddPassiveOrbProperties(properties, item);
                return properties;
            }

            ItemDisplayedSearch.AddShownStatNames(properties, item);
            return properties;
        }

        private static void AddAbilityOrbProperties(List<string> properties, IItemTemplate orb)
        {
            IAbilityTemplate ability = orb.GrantedAbility;
            if (ability == null)
            {
                return;
            }

            ItemDisplayedSearch.AddIfPresent(properties, ability.Name);
            ItemDisplayedSearch.AddIfPresent(properties, ability.Description);
            properties.Add("Range");
            if (ability.AreaRadius > 0)
            {
                properties.Add("AoE");
            }

            if (ability.Cooldown > 0)
            {
                properties.Add("Cooldown");
            }
        }

        private static void AddSupportOrbProperties(List<string> properties, IItemTemplate support)
        {
            if (support.SupportRange != 0)
            {
                properties.Add("Range");
            }

            if (support.SupportAreaRadius != 0)
            {
                properties.Add("AoE");
            }

            if (support.SupportDamageMultiplier != 0f && support.SupportDamageMultiplier != 1f)
            {
                properties.Add("Damage");
            }

            if (support.SupportManaCost != 0)
            {
                properties.Add("Mana");
            }

            ItemDisplayedSearch.AddTags(properties, support.SupportRequiresAllTags);
            ItemDisplayedSearch.AddTags(properties, support.SupportRequiresAnyTags);
            ItemDisplayedSearch.AddTags(properties, support.SupportForbidsTags);
        }

        private static void AddTags(List<string> properties, string[] tags)
        {
            if (tags == null)
            {
                return;
            }

            for (int i = 0; i < tags.Length; i++)
            {
                ItemDisplayedSearch.AddIfPresent(properties, tags[i]);
            }
        }

        private static void AddPassiveOrbProperties(List<string> properties, IItemTemplate passiveOrb)
        {
            IConditionTemplate granted = passiveOrb.GrantedCondition;
            if (granted == null)
            {
                return;
            }

            properties.Add(granted.GrantTrigger.ToString());
            properties.Add(granted.GrantKind.ToString());
        }

        private static void AddShownStatNames(List<string> properties, IItemTemplate item)
        {
            ItemDisplayedSearch.AddStatNameIfShown(properties, "Power", item.Power);
            ItemDisplayedSearch.AddStatNameIfShown(properties, "Toughness", item.Toughness);
            ItemDisplayedSearch.AddStatNameIfShown(properties, "Speed", item.Speed);
            ItemDisplayedSearch.AddStatNameIfShown(properties, "Armor", item.Armor);
            ItemDisplayedSearch.AddStatNameIfShown(properties, "Max Health", item.MaxHealth);
            ItemDisplayedSearch.AddStatNameIfShown(properties, "Max Mana", item.MaxMana);
            ItemDisplayedSearch.AddStatNameIfShown(properties, "Damage", item.Damage);
            ItemDisplayedSearch.AddStatNameIfShown(properties, "Crit", item.CritChance);
            if (item.Kind == ItemKind.Equipment && item.SlotKind == EquipmentSlot.Weapon && item.Range > 0)
            {
                properties.Add("Range");
            }
        }

        private static void AddStatNameIfShown(List<string> properties, string name, int amount)
        {
            if (amount != 0)
            {
                properties.Add(name);
            }
        }

        private static void AddIfPresent(List<string> properties, string value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                properties.Add(value);
            }
        }
    }
}
