using System.Collections.Generic;
using Tactics.Runtime.Domain.ActionSlots;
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

        private readonly PositionalActionSlots<Item> abilityItemSlots = new PositionalActionSlots<Item>(MaxAbilityItems);
        private readonly List<Item> occupiedAbilityItems = new List<Item>();

        public IReadOnlyList<Item> AbilityItems => this.occupiedAbilityItems;

        public Item AbilityItemAt(int slotIndex)
        {
            return this.abilityItemSlots[slotIndex];
        }

        public void Clear()
        {
            this.abilityItemSlots.ClearAll();
            this.RebuildOccupiedAbilityItems();
        }

        public CompatibilityResult TryGrant(Item abilityItem)
        {
            return this.TryGrantAt(this.abilityItemSlots.FirstEmptyIndex(), abilityItem);
        }

        public CompatibilityResult TryGrantAt(int slotIndex, Item abilityItem)
        {
            CompatibilityResult granted = this.CanGrant(abilityItem);
            if (!granted.IsCompatible)
            {
                return granted;
            }

            if (!this.abilityItemSlots.IsValidSlot(slotIndex))
            {
                return CompatibilityResult.Incompatible("That Ability Orb Action Slot is not available.");
            }

            if (!this.abilityItemSlots.IsEmpty(slotIndex))
            {
                return CompatibilityResult.Incompatible("That Ability Orb Action Slot is occupied.");
            }

            if (this.abilityItemSlots.OccupiedCount >= MaxAbilityItems)
            {
                return CompatibilityResult.Incompatible("This character already has " + MaxAbilityItems + " ability items.");
            }

            this.abilityItemSlots.TryPlace(slotIndex, abilityItem);
            this.RebuildOccupiedAbilityItems();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnequip(IItemTemplate abilityItem, out Item removed)
        {
            removed = null;
            int slotIndex = this.IndexOf(abilityItem);
            if (slotIndex < 0)
            {
                return CompatibilityResult.Incompatible("That ability item is not granted.");
            }

            removed = this.abilityItemSlots.Clear(slotIndex);
            this.RebuildOccupiedAbilityItems();
            return CompatibilityResult.Compatible();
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

            for (int i = 0; i < this.occupiedAbilityItems.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(this.occupiedAbilityItems[i].Template, abilityItem.Template))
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

            this.abilityItemSlots.TrySwap(firstIndex, secondIndex);
            this.RebuildOccupiedAbilityItems();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryMove(IItemTemplate abilityItem, int toSlotIndex)
        {
            int fromSlotIndex = this.IndexOf(abilityItem);
            if (fromSlotIndex < 0)
            {
                return CompatibilityResult.Incompatible("That ability item is not granted.");
            }

            if (!this.abilityItemSlots.IsValidSlot(toSlotIndex))
            {
                return CompatibilityResult.Incompatible("That Ability Orb Action Slot is not available.");
            }

            if (!this.abilityItemSlots.IsEmpty(toSlotIndex) && fromSlotIndex != toSlotIndex)
            {
                return CompatibilityResult.Incompatible("That Ability Orb Action Slot is occupied.");
            }

            this.abilityItemSlots.TryMove(fromSlotIndex, toSlotIndex);
            this.RebuildOccupiedAbilityItems();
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

            removed = this.abilityItemSlots.Clear(occupantIndex);
            this.abilityItemSlots.TryPlace(occupantIndex, incoming);
            this.RebuildOccupiedAbilityItems();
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
            return index < 0 ? null : this.abilityItemSlots[index];
        }

        private int IndexOf(IItemTemplate abilityItem)
        {
            for (int i = 0; i < this.abilityItemSlots.SlotCount; i++)
            {
                Item granted = this.abilityItemSlots[i];
                if (granted != null && TemplateIdentity<IItemTemplate>.Same(granted.Template, abilityItem))
                {
                    return i;
                }
            }

            return -1;
        }

        private void RebuildOccupiedAbilityItems()
        {
            this.occupiedAbilityItems.Clear();
            List<Item> occupied = this.abilityItemSlots.OccupiedInSlotOrder();
            for (int i = 0; i < occupied.Count; i++)
            {
                this.occupiedAbilityItems.Add(occupied[i]);
            }
        }
    }
}
