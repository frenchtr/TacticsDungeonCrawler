using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;

namespace Tactics.Runtime.Domain.Items
{
    /// <summary>
    /// Growable positional Item Action Slots. Empty slots stay empty.
    /// Consumables stack in one Action Slot. Equipment and Orbs take one Action Slot each.
    /// </summary>
    public sealed class PositionalItemContainer
    {
        private readonly List<Item> slots = new List<Item>();
        private readonly List<IItemTemplate> items = new List<IItemTemplate>();

        public IReadOnlyList<IItemTemplate> Items => this.items;

        public int SlotCount => this.slots.Count;

        public bool IsEmpty
        {
            get
            {
                for (int i = 0; i < this.slots.Count; i++)
                {
                    if (this.slots[i] != null)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public Item ItemAt(int slotIndex)
        {
            return this.IsValidSlot(slotIndex) ? this.slots[slotIndex] : null;
        }

        public IItemTemplate TemplateAt(int slotIndex)
        {
            Item item = this.ItemAt(slotIndex);
            return item != null ? item.Template : null;
        }

        public int StackCountAt(int slotIndex)
        {
            Item item = this.ItemAt(slotIndex);
            return item != null ? item.StackCount : 0;
        }

        public bool IsValidSlot(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < this.slots.Count;
        }

        public bool IsEmptySlot(int slotIndex)
        {
            return slotIndex >= 0 && this.ItemAt(slotIndex) == null;
        }

        public int Count(IItemTemplate item)
        {
            if (item == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < this.slots.Count; i++)
            {
                Item occupant = this.slots[i];
                if (occupant != null && TemplateIdentity<IItemTemplate>.Same(occupant.Template, item))
                {
                    count += occupant.StackCount;
                }
            }

            return count;
        }

        public bool Contains(IItemTemplate item)
        {
            return this.Count(item) > 0;
        }

        public int FirstMatchingSlot(IItemTemplate item)
        {
            if (item == null)
            {
                return -1;
            }

            for (int i = 0; i < this.slots.Count; i++)
            {
                Item occupant = this.slots[i];
                if (occupant != null && TemplateIdentity<IItemTemplate>.Same(occupant.Template, item))
                {
                    return i;
                }
            }

            return -1;
        }

        public void Add(IItemTemplate item)
        {
            if (item == null)
            {
                return;
            }

            this.Add(item.Create());
        }

        public void Add(Item item)
        {
            if (item == null || item.Template == null)
            {
                return;
            }

            if (this.TryMergeUnnamed(item))
            {
                this.RebuildItems();
                return;
            }

            int emptyIndex = this.FirstEmptyIndex();
            if (emptyIndex < 0)
            {
                this.slots.Add(item);
            }
            else
            {
                this.slots[emptyIndex] = item;
            }

            this.RebuildItems();
        }

        public bool TryPlaceAt(int slotIndex, Item item)
        {
            if (item == null || item.Template == null || slotIndex < 0)
            {
                return false;
            }

            this.EnsureSlot(slotIndex);
            Item occupant = this.slots[slotIndex];
            if (occupant == null)
            {
                this.slots[slotIndex] = item;
                this.RebuildItems();
                return true;
            }

            if (this.CanMerge(occupant, item))
            {
                occupant.SetStackCount(occupant.StackCount + item.StackCount);
                this.RebuildItems();
                return true;
            }

            return false;
        }

        public bool TryPlaceTemplateAt(int slotIndex, IItemTemplate item)
        {
            if (item == null)
            {
                return false;
            }

            return this.TryPlaceAt(slotIndex, item.Create());
        }

        public bool TryMove(int fromSlotIndex, int toSlotIndex)
        {
            if (fromSlotIndex == toSlotIndex)
            {
                return this.ItemAt(fromSlotIndex) != null;
            }

            Item moving = this.ItemAt(fromSlotIndex);
            if (moving == null || toSlotIndex < 0)
            {
                return false;
            }

            this.EnsureSlot(toSlotIndex);
            if (this.slots[toSlotIndex] != null)
            {
                return false;
            }

            this.slots[toSlotIndex] = moving;
            this.slots[fromSlotIndex] = null;
            this.RebuildItems();
            return true;
        }

        public bool TrySwap(int firstSlotIndex, int secondSlotIndex)
        {
            if (firstSlotIndex < 0 || secondSlotIndex < 0)
            {
                return false;
            }

            if (firstSlotIndex == secondSlotIndex)
            {
                return true;
            }

            this.EnsureSlot(firstSlotIndex);
            this.EnsureSlot(secondSlotIndex);
            Item first = this.slots[firstSlotIndex];
            this.slots[firstSlotIndex] = this.slots[secondSlotIndex];
            this.slots[secondSlotIndex] = first;
            this.RebuildItems();
            return true;
        }

        public bool TryMerge(int fromSlotIndex, int toSlotIndex)
        {
            Item source = this.ItemAt(fromSlotIndex);
            Item destination = this.ItemAt(toSlotIndex);
            if (!this.CanMerge(destination, source))
            {
                return false;
            }

            destination.SetStackCount(destination.StackCount + source.StackCount);
            this.slots[fromSlotIndex] = null;
            this.RebuildItems();
            return true;
        }

        public bool CanMergeSlots(int fromSlotIndex, int toSlotIndex)
        {
            return this.CanMerge(this.ItemAt(toSlotIndex), this.ItemAt(fromSlotIndex));
        }

        public Item TakeAt(int slotIndex)
        {
            if (!this.IsValidSlot(slotIndex))
            {
                return null;
            }

            Item item = this.slots[slotIndex];
            this.slots[slotIndex] = null;
            this.RebuildItems();
            return item;
        }

        public bool Remove(IItemTemplate item)
        {
            int slotIndex = this.FirstMatchingSlot(item);
            if (slotIndex < 0)
            {
                return false;
            }

            Item occupant = this.slots[slotIndex];
            if (CanStack(occupant) && occupant.StackCount > 1)
            {
                occupant.SetStackCount(occupant.StackCount - 1);
                this.RebuildItems();
                return true;
            }

            this.slots[slotIndex] = null;
            this.RebuildItems();
            return true;
        }

        public bool TryTakeAbilityOrb(IItemTemplate abilityOrb, out Item abilityItem)
        {
            abilityItem = null;
            int slotIndex = this.FirstMatchingSlot(abilityOrb);
            if (slotIndex < 0)
            {
                return false;
            }

            abilityItem = this.TakeAt(slotIndex);
            return abilityItem != null;
        }

        public bool TryTakeAbilityOrbAt(int slotIndex, out Item abilityItem)
        {
            abilityItem = this.ItemAt(slotIndex);
            if (abilityItem == null || abilityItem.Kind != ItemKind.AbilityOrb)
            {
                abilityItem = null;
                return false;
            }

            this.TakeAt(slotIndex);
            return true;
        }

        public List<Item> OccupiedAbilityOrbs()
        {
            var abilityOrbs = new List<Item>();
            for (int i = 0; i < this.slots.Count; i++)
            {
                Item occupant = this.slots[i];
                if (occupant != null && occupant.Kind == ItemKind.AbilityOrb)
                {
                    abilityOrbs.Add(occupant);
                }
            }

            return abilityOrbs;
        }

        public List<Item> OccupiedItems()
        {
            var occupied = new List<Item>();
            for (int i = 0; i < this.slots.Count; i++)
            {
                if (this.slots[i] != null)
                {
                    occupied.Add(this.slots[i]);
                }
            }

            return occupied;
        }

        public void Clear()
        {
            this.slots.Clear();
            this.items.Clear();
        }

        public static bool CanStack(Item item)
        {
            return item != null && item.IsConsumable;
        }

        private bool TryMergeUnnamed(Item item)
        {
            if (!CanStack(item))
            {
                return false;
            }

            for (int i = 0; i < this.slots.Count; i++)
            {
                Item occupant = this.slots[i];
                if (this.CanMerge(occupant, item))
                {
                    occupant.SetStackCount(occupant.StackCount + item.StackCount);
                    return true;
                }
            }

            return false;
        }

        private bool CanMerge(Item destination, Item source)
        {
            return CanStack(destination)
                && CanStack(source)
                && TemplateIdentity<IItemTemplate>.Same(destination.Template, source.Template);
        }

        private int FirstEmptyIndex()
        {
            for (int i = 0; i < this.slots.Count; i++)
            {
                if (this.slots[i] == null)
                {
                    return i;
                }
            }

            return -1;
        }

        private void EnsureSlot(int slotIndex)
        {
            while (this.slots.Count <= slotIndex)
            {
                this.slots.Add(null);
            }
        }

        private void RebuildItems()
        {
            this.items.Clear();
            for (int i = 0; i < this.slots.Count; i++)
            {
                Item occupant = this.slots[i];
                if (occupant == null || occupant.Template == null)
                {
                    continue;
                }

                if (!this.ContainsTemplate(occupant.Template))
                {
                    this.items.Add(occupant.Template);
                }
            }
        }

        private bool ContainsTemplate(IItemTemplate item)
        {
            for (int i = 0; i < this.items.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(this.items[i], item))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
