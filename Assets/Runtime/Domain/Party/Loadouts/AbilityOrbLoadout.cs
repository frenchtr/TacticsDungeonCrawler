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
            CompatibilityResult granted = this.CanGrant(abilityItem);
            if (!granted.IsCompatible)
            {
                return granted;
            }

            if (this.abilityItems.Count >= MaxAbilityItems)
            {
                return CompatibilityResult.Incompatible("This character already has " + MaxAbilityItems + " ability items.");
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

        public CompatibilityResult CanGrant(Item abilityItem)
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

            for (int i = 0; i < this.abilityItems.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(this.abilityItems[i].Template, abilityItem.Template))
                {
                    return CompatibilityResult.Incompatible(abilityItem.Name + " is already granted.");
                }
            }

            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TrySwap(IItemTemplate firstAbilityItem, IItemTemplate secondAbilityItem)
        {
            int firstIndex = this.IndexOf(firstAbilityItem);
            int secondIndex = this.IndexOf(secondAbilityItem);
            if (firstIndex < 0 || secondIndex < 0)
            {
                return CompatibilityResult.Incompatible("That ability item is not granted.");
            }

            if (firstIndex == secondIndex)
            {
                return CompatibilityResult.Compatible();
            }

            Item first = this.abilityItems[firstIndex];
            this.abilityItems[firstIndex] = this.abilityItems[secondIndex];
            this.abilityItems[secondIndex] = first;
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryReplace(IItemTemplate occupant, Item incoming, out Item removed)
        {
            removed = null;
            int occupantIndex = this.IndexOf(occupant);
            if (occupantIndex < 0)
            {
                return CompatibilityResult.Incompatible("That ability item is not granted.");
            }

            CompatibilityResult granted = this.CanGrant(incoming);
            if (!granted.IsCompatible)
            {
                return granted;
            }

            removed = this.abilityItems[occupantIndex];
            this.abilityItems[occupantIndex] = incoming;
            return CompatibilityResult.Compatible();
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
            int index = this.IndexOf(abilityItem);
            return index < 0 ? null : this.abilityItems[index];
        }

        private int IndexOf(IItemTemplate abilityItem)
        {
            for (int i = 0; i < this.abilityItems.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(this.abilityItems[i].Template, abilityItem))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
