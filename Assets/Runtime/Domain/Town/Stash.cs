using System.Collections.Generic;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Domain.Town
{
    /// <summary>
    /// Items kept in Town rather than taken on an Adventure. Stash survives Defeat.
    /// Action Slots are positional. Empty slots stay empty.
    /// </summary>
    public sealed class Stash
    {
        private readonly PositionalItemContainer slots = new PositionalItemContainer();

        public IReadOnlyList<IItemTemplate> Items => this.slots.Items;

        public bool IsEmpty => this.slots.IsEmpty;

        public int SlotCount => this.slots.SlotCount;

        public Item ItemAt(int slotIndex)
        {
            return this.slots.ItemAt(slotIndex);
        }

        public IItemTemplate TemplateAt(int slotIndex)
        {
            return this.slots.TemplateAt(slotIndex);
        }

        public int StackCountAt(int slotIndex)
        {
            return this.slots.StackCountAt(slotIndex);
        }

        public int Count(IItemTemplate item)
        {
            return this.slots.Count(item);
        }

        public bool Contains(IItemTemplate item)
        {
            return this.slots.Contains(item);
        }

        public int FirstMatchingSlot(IItemTemplate item)
        {
            return this.slots.FirstMatchingSlot(item);
        }

        public void Add(IItemTemplate item)
        {
            this.slots.Add(item);
        }

        /// <summary>
        /// Stores an Item instance, including an Ability Orb and its Support Container.
        /// </summary>
        public void Add(Item item)
        {
            if (item == null || item.Template == null)
            {
                return;
            }

            this.slots.Add(item);
        }

        public bool TryPlaceAt(int slotIndex, Item item)
        {
            return this.slots.TryPlaceAt(slotIndex, item);
        }

        public bool TryMove(int fromSlotIndex, int toSlotIndex)
        {
            return this.slots.TryMove(fromSlotIndex, toSlotIndex);
        }

        public bool TrySwap(int firstSlotIndex, int secondSlotIndex)
        {
            return this.slots.TrySwap(firstSlotIndex, secondSlotIndex);
        }

        public bool TryMerge(int fromSlotIndex, int toSlotIndex)
        {
            return this.slots.TryMerge(fromSlotIndex, toSlotIndex);
        }

        public bool CanMergeSlots(int fromSlotIndex, int toSlotIndex)
        {
            return this.slots.CanMergeSlots(fromSlotIndex, toSlotIndex);
        }

        public Item TakeAt(int slotIndex)
        {
            return this.slots.TakeAt(slotIndex);
        }

        public bool TryTakeAbilityOrb(IItemTemplate abilityOrb, out Item abilityItem)
        {
            return this.slots.TryTakeAbilityOrb(abilityOrb, out abilityItem);
        }

        public bool TryTakeAbilityOrbAt(int slotIndex, out Item abilityItem)
        {
            return this.slots.TryTakeAbilityOrbAt(slotIndex, out abilityItem);
        }

        public bool Remove(IItemTemplate item)
        {
            return this.slots.Remove(item);
        }

        public List<Item> OccupiedAbilityOrbs()
        {
            return this.slots.OccupiedAbilityOrbs();
        }

        public List<Item> OccupiedItems()
        {
            return this.slots.OccupiedItems();
        }

        public void Clear()
        {
            this.slots.Clear();
        }
    }
}
