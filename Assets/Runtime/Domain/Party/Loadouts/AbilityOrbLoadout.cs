using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Loadouts
{
    /// <summary>
    /// Prepared Ability Orb grants and Support Orb links. Slice 3 and Slice 4 still use PartyOrbLoadout.
    /// </summary>
    public sealed class AbilityOrbLoadout
    {
        public const int MaxAbilityItems = 4;
        public const int MaxSupportItems = 4;

        private readonly List<Item> abilityItems = new List<Item>();

        public IReadOnlyList<Item> AbilityItems => this.abilityItems;

        public void Clear()
        {
            this.abilityItems.Clear();
        }

        public CompatibilityResult TryGrant(Item abilityItem)
        {
            if (abilityItem == null)
            {
                return CompatibilityResult.Incompatible("No ability item is selected.");
            }

            if (abilityItem.Kind != ItemKind.AbilityOrb)
            {
                return CompatibilityResult.Incompatible(abilityItem.Name + " does not grant an ability.");
            }

            if (abilityItem.GrantedAbility == null)
            {
                return CompatibilityResult.Incompatible(abilityItem.Name + " has no granted ability.");
            }

            if (this.abilityItems.Count >= MaxAbilityItems)
            {
                return CompatibilityResult.Incompatible("This character already has " + MaxAbilityItems + " ability items.");
            }

            for (int i = 0; i < this.abilityItems.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(this.abilityItems[i].Template, abilityItem.Template))
                {
                    return CompatibilityResult.Incompatible(abilityItem.Name + " is already granted.");
                }
            }

            this.abilityItems.Add(abilityItem);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnequip(IItemTemplate abilityItem, out Item removed)
        {
            removed = null;
            for (int i = 0; i < this.abilityItems.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(this.abilityItems[i].Template, abilityItem))
                {
                    removed = this.abilityItems[i];
                    this.abilityItems.RemoveAt(i);
                    return CompatibilityResult.Compatible();
                }
            }

            return CompatibilityResult.Incompatible("That ability item is not granted.");
        }

        public CompatibilityResult TryLinkSupport(IItemTemplate abilityItem, Item supportItem)
        {
            Item granted = this.Find(abilityItem);
            if (granted == null)
            {
                return CompatibilityResult.Incompatible("That ability item is not granted.");
            }

            return granted.TryLinkSupport(supportItem);
        }

        public CompatibilityResult TryUnlinkSupport(IItemTemplate abilityItem, IItemTemplate supportItem, out Item removed)
        {
            removed = null;
            Item granted = this.Find(abilityItem);
            if (granted == null)
            {
                return CompatibilityResult.Incompatible("That ability item is not granted.");
            }

            return granted.TryUnlinkSupport(supportItem, out removed);
        }

        private Item Find(IItemTemplate abilityItem)
        {
            for (int i = 0; i < this.abilityItems.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(this.abilityItems[i].Template, abilityItem))
                {
                    return this.abilityItems[i];
                }
            }

            return null;
        }
    }
}
