using System.Collections.Generic;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Loadouts
{
    /// <summary>
    /// Prepared Passive Orb item slots. Party equips Passive Orb templates.
    /// </summary>
    public sealed class PassiveItemLoadout
    {
        public const int MaxPassiveItems = 4;

        private readonly PositionalActionSlots<Item> passiveItemSlots = new PositionalActionSlots<Item>(MaxPassiveItems);
        private readonly List<Item> occupiedPassiveItems = new List<Item>();

        public IReadOnlyList<Item> PassiveItems => this.occupiedPassiveItems;

        public Item PassiveItemAt(int slotIndex)
        {
            return this.passiveItemSlots[slotIndex];
        }

        public CompatibilityResult TryEquip(Item passiveItem)
        {
            return this.TryEquipAt(this.passiveItemSlots.FirstEmptyIndex(), passiveItem);
        }

        public CompatibilityResult TryEquipAt(int slotIndex, Item passiveItem)
        {
            if (passiveItem == null)
            {
                return CompatibilityResult.Incompatible("No Passive Orb item is selected.");
            }

            if (passiveItem.Kind != ItemKind.PassiveOrb)
            {
                return CompatibilityResult.Incompatible(passiveItem.Name + " is not a Passive Orb item.");
            }

            if (!this.passiveItemSlots.IsValidSlot(slotIndex))
            {
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is not available.");
            }

            if (!this.passiveItemSlots.IsEmpty(slotIndex))
            {
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is occupied.");
            }

            if (this.passiveItemSlots.OccupiedCount >= MaxPassiveItems)
            {
                return CompatibilityResult.Incompatible("This character already has " + MaxPassiveItems + " Passive Orbs.");
            }

            for (int i = 0; i < this.occupiedPassiveItems.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(this.occupiedPassiveItems[i].Template, passiveItem.Template))
                {
                    return CompatibilityResult.Incompatible(passiveItem.Name + " is already equipped.");
                }
            }

            this.passiveItemSlots.TryPlace(slotIndex, passiveItem);
            this.RebuildOccupiedPassiveItems();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnequip(IItemTemplate passiveItem, out Item removed)
        {
            removed = null;
            int slotIndex = this.IndexOf(passiveItem);
            if (slotIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Passive Orb item is not assigned.");
            }

            removed = this.passiveItemSlots.Clear(slotIndex);
            this.RebuildOccupiedPassiveItems();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryMove(IItemTemplate passiveItem, int toSlotIndex)
        {
            int fromSlotIndex = this.IndexOf(passiveItem);
            if (fromSlotIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Passive Orb item is not assigned.");
            }

            if (!this.passiveItemSlots.IsValidSlot(toSlotIndex))
            {
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is not available.");
            }

            if (!this.passiveItemSlots.IsEmpty(toSlotIndex) && fromSlotIndex != toSlotIndex)
            {
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is occupied.");
            }

            this.passiveItemSlots.TryMove(fromSlotIndex, toSlotIndex);
            this.RebuildOccupiedPassiveItems();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TrySwap(IItemTemplate firstPassiveItem, IItemTemplate secondPassiveItem)
        {
            int firstIndex = this.IndexOf(firstPassiveItem);
            int secondIndex = this.IndexOf(secondPassiveItem);
            if (firstIndex < 0 || secondIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Passive Orb item is not assigned.");
            }

            if (firstIndex == secondIndex)
            {
                return CompatibilityResult.Compatible();
            }

            this.passiveItemSlots.TrySwap(firstIndex, secondIndex);
            this.RebuildOccupiedPassiveItems();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryReplace(IItemTemplate occupant, Item incoming, out Item removed)
        {
            removed = null;
            int occupantIndex = this.IndexOf(occupant);
            if (occupantIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Passive Orb item is not assigned.");
            }

            if (incoming == null || incoming.Kind != ItemKind.PassiveOrb)
            {
                return CompatibilityResult.Incompatible("No Passive Orb item is selected.");
            }

            for (int i = 0; i < this.occupiedPassiveItems.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(this.occupiedPassiveItems[i].Template, incoming.Template)
                    && !TemplateIdentity<IItemTemplate>.Same(this.occupiedPassiveItems[i].Template, occupant))
                {
                    return CompatibilityResult.Incompatible(incoming.Name + " is already equipped.");
                }
            }

            removed = this.passiveItemSlots.Clear(occupantIndex);
            this.passiveItemSlots.TryPlace(occupantIndex, incoming);
            this.RebuildOccupiedPassiveItems();
            return CompatibilityResult.Compatible();
        }

        private int IndexOf(IItemTemplate passiveItem)
        {
            for (int i = 0; i < this.passiveItemSlots.SlotCount; i++)
            {
                Item equipped = this.passiveItemSlots[i];
                if (equipped != null && TemplateIdentity<IItemTemplate>.Same(equipped.Template, passiveItem))
                {
                    return i;
                }
            }

            return -1;
        }

        private void RebuildOccupiedPassiveItems()
        {
            this.occupiedPassiveItems.Clear();
            List<Item> occupied = this.passiveItemSlots.OccupiedInSlotOrder();
            for (int i = 0; i < occupied.Count; i++)
            {
                this.occupiedPassiveItems.Add(occupied[i]);
            }
        }
    }
}
