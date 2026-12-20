using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Entities;

namespace Tactics.Runtime.Domain.Items
{
    /// <summary>
    /// Prepared ability-grant and support sockets. Slice 3 and Slice 4 still use PartyOrbLoadout.
    /// </summary>
    public sealed class AbilityGrantLoadout
    {
        public const int MaxAbilityItems = 4;
        public const int MaxSupportItems = 4;

        private readonly List<Item> abilityItems = new List<Item>();

        public IReadOnlyList<Item> AbilityItems => this.abilityItems;

        public CompatibilityResult TryGrant(Item abilityItem)
        {
            if (abilityItem == null)
            {
                return CompatibilityResult.Incompatible("No ability item is selected.");
            }

            if (abilityItem.Kind != ItemKind.AbilityGrant)
            {
                return CompatibilityResult.Incompatible(abilityItem.Name + " does not grant an ability.");
            }

            if (string.IsNullOrEmpty(abilityItem.GrantedAbilityId))
            {
                return CompatibilityResult.Incompatible(abilityItem.Name + " has no granted ability.");
            }

            if (this.abilityItems.Count >= MaxAbilityItems)
            {
                return CompatibilityResult.Incompatible("This character already has " + MaxAbilityItems + " ability items.");
            }

            for (int i = 0; i < this.abilityItems.Count; i++)
            {
                if (string.Equals(this.abilityItems[i].TemplateId, abilityItem.TemplateId, StringComparison.Ordinal))
                {
                    return CompatibilityResult.Incompatible(abilityItem.Name + " is already granted.");
                }
            }

            this.abilityItems.Add(abilityItem);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnequip(string abilityItemId, out Item removed)
        {
            removed = null;
            for (int i = 0; i < this.abilityItems.Count; i++)
            {
                if (string.Equals(this.abilityItems[i].TemplateId, abilityItemId, StringComparison.Ordinal))
                {
                    removed = this.abilityItems[i];
                    this.abilityItems.RemoveAt(i);
                    return CompatibilityResult.Compatible();
                }
            }

            return CompatibilityResult.Incompatible("That ability item is not granted.");
        }

        public CompatibilityResult TryLinkSupport(string abilityItemId, Item supportItem)
        {
            Item abilityItem = this.Find(abilityItemId);
            if (abilityItem == null)
            {
                return CompatibilityResult.Incompatible("That ability item is not granted.");
            }

            return abilityItem.TryLinkSupport(supportItem);
        }

        public CompatibilityResult TryUnlinkSupport(string abilityItemId, string supportItemId, out Item removed)
        {
            removed = null;
            Item abilityItem = this.Find(abilityItemId);
            if (abilityItem == null)
            {
                return CompatibilityResult.Incompatible("That ability item is not granted.");
            }

            return abilityItem.TryUnlinkSupport(supportItemId, out removed);
        }

        private Item Find(string abilityItemId)
        {
            for (int i = 0; i < this.abilityItems.Count; i++)
            {
                if (string.Equals(this.abilityItems[i].TemplateId, abilityItemId, StringComparison.Ordinal))
                {
                    return this.abilityItems[i];
                }
            }

            return null;
        }
    }
}
