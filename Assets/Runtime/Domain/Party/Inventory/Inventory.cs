using System.Collections.Generic;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Domain.Party.Inventory
{
    /// <summary>
    /// Unequipped Items the Party is carrying on an Adventure.
    /// Equipped Items live in Loadout Containers, not here.
    /// Action Slots are positional. Empty slots stay empty.
    /// </summary>
    public sealed class Inventory
    {
        private static readonly ActionButtonKind[] ItemKinds =
        {
            ActionButtonKind.Equipment,
            ActionButtonKind.Consumable,
            ActionButtonKind.AbilityOrb,
            ActionButtonKind.SupportOrb,
            ActionButtonKind.PassiveOrb
        };

        private readonly Container slots = Container.CreateGrowable("Inventory", ItemKinds);

        public Container Container => this.slots;

        public IReadOnlyList<IItemTemplate> Items => this.slots.UniqueTemplates();

        public bool IsEmpty => this.slots.OccupiedCount == 0;

        public int SlotCount => this.slots.SlotCount;

        public Item ItemAt(int slotIndex)
        {
            return this.slots.ItemAt(slotIndex);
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

        public int Count(IItemTemplate item)
        {
            return this.slots.Count(item);
        }

        public bool Contains(IItemTemplate item)
        {
            return this.Count(item) > 0;
        }

        public int FirstMatchingSlot(IItemTemplate item)
        {
            return this.slots.SlotIndexOf(item);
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
                return;
            }

            int emptyIndex = this.slots.FirstEmptyIndex();
            if (emptyIndex < 0)
            {
                emptyIndex = this.slots.SlotCount;
            }

            this.slots.TryPlace(emptyIndex, item);
        }

        public bool TryPlaceAt(int slotIndex, Item item)
        {
            if (item == null || item.Template == null || slotIndex < 0)
            {
                return false;
            }

            this.slots.EnsureSlotCount(slotIndex + 1);
            Item occupant = this.slots.ItemAt(slotIndex);
            if (occupant == null)
            {
                return this.slots.TryPlace(slotIndex, item);
            }

            if (this.CanMerge(occupant, item))
            {
                occupant.SetStackCount(occupant.StackCount + item.StackCount);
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

            return this.slots.TryMove(fromSlotIndex, toSlotIndex);
        }

        public bool TrySwap(int firstSlotIndex, int secondSlotIndex)
        {
            if (firstSlotIndex < 0 || secondSlotIndex < 0)
            {
                return false;
            }

            return this.slots.TrySwap(firstSlotIndex, secondSlotIndex);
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
            this.slots.Clear(fromSlotIndex);
            return true;
        }

        public bool CanMergeSlots(int fromSlotIndex, int toSlotIndex)
        {
            return this.CanMerge(this.ItemAt(toSlotIndex), this.ItemAt(fromSlotIndex));
        }

        public Item TakeAt(int slotIndex)
        {
            return this.slots.Clear(slotIndex);
        }

        public bool Remove(IItemTemplate item)
        {
            int slotIndex = this.FirstMatchingSlot(item);
            if (slotIndex < 0)
            {
                return false;
            }

            Item occupant = this.ItemAt(slotIndex);
            if (CanStack(occupant) && occupant.StackCount > 1)
            {
                occupant.SetStackCount(occupant.StackCount - 1);
                return true;
            }

            this.slots.Clear(slotIndex);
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
            return this.slots.OccupiedAbilityOrbs();
        }

        public List<Item> OccupiedItems()
        {
            return this.slots.OccupiedItems();
        }

        public void Sort(ContainerSortKey key, ContainerSortDirection direction)
        {
            ContainerItemSort.Rearrange(this.slots, key, direction);
        }

        public void Clear()
        {
            this.slots.ResetSlots();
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

            for (int i = 0; i < this.slots.SlotCount; i++)
            {
                Item occupant = this.ItemAt(i);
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
    }
}
