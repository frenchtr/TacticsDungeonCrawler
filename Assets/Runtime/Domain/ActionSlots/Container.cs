using System;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Domain.ActionSlots
{
    /// <summary>
    /// Named group of Action Slots. A Container can lock or unlock on its own.
    /// Loadout Containers own Action Slots that hold Items. Inventory and Stash
    /// still use lock-only Containers until they own positional Action Slots.
    /// </summary>
    public sealed class Container
    {
        private readonly ActionSlot[] slots;

        public string Name { get; }

        public bool IsLocked { get; private set; }

        public int SlotCount => this.slots.Length;

        public Container(string name)
            : this(name, 0, null)
        {
        }

        public Container(string name, int slotCount, ActionButtonKind[] acceptedKinds)
        {
            if (slotCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(slotCount));
            }

            this.Name = name ?? string.Empty;
            this.slots = new ActionSlot[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                this.slots[i] = new ActionSlot(acceptedKinds, this);
            }
        }

        public void Lock()
        {
            this.IsLocked = true;
        }

        public void Unlock()
        {
            this.IsLocked = false;
        }

        public ActionSlot SlotAt(int slotIndex)
        {
            return this.IsValidSlot(slotIndex) ? this.slots[slotIndex] : null;
        }

        public Item ItemAt(int slotIndex)
        {
            ActionSlot slot = this.SlotAt(slotIndex);
            return slot != null ? slot.Item : null;
        }

        public bool IsValidSlot(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < this.slots.Length;
        }

        public bool IsEmpty(int slotIndex)
        {
            ActionSlot slot = this.SlotAt(slotIndex);
            return slot != null && slot.IsEmpty;
        }

        public int OccupiedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < this.slots.Length; i++)
                {
                    if (!this.slots[i].IsEmpty)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int FirstEmptyIndex()
        {
            return this.FirstEmptyIndex(this.slots.Length);
        }

        public int FirstEmptyIndex(int slotLimit)
        {
            int limit = slotLimit < this.slots.Length ? slotLimit : this.slots.Length;
            if (limit < 0)
            {
                return -1;
            }

            for (int i = 0; i < limit; i++)
            {
                if (this.slots[i].IsEmpty)
                {
                    return i;
                }
            }

            return -1;
        }

        public int FirstOccupiedIndex()
        {
            return this.FirstOccupiedIndex(this.slots.Length);
        }

        public int FirstOccupiedIndex(int slotLimit)
        {
            int limit = slotLimit < this.slots.Length ? slotLimit : this.slots.Length;
            if (limit < 0)
            {
                return -1;
            }

            for (int i = 0; i < limit; i++)
            {
                if (!this.slots[i].IsEmpty)
                {
                    return i;
                }
            }

            return -1;
        }

        public int SlotIndexOf(Item item)
        {
            if (item == null)
            {
                return -1;
            }

            for (int i = 0; i < this.slots.Length; i++)
            {
                if (this.slots[i].Item == item)
                {
                    return i;
                }
            }

            return -1;
        }

        public int SlotIndexOf(IItemTemplate template)
        {
            if (template == null)
            {
                return -1;
            }

            for (int i = 0; i < this.slots.Length; i++)
            {
                IItemTemplate held = this.slots[i].Template;
                if (held != null && TemplateIdentity<IItemTemplate>.Same(held, template))
                {
                    return i;
                }
            }

            return -1;
        }

        public bool TryPlace(int slotIndex, Item item)
        {
            if (item == null || !this.IsEmpty(slotIndex))
            {
                return false;
            }

            this.slots[slotIndex].Occupy(item);
            return true;
        }

        public Item Clear(int slotIndex)
        {
            ActionSlot slot = this.SlotAt(slotIndex);
            return slot != null ? slot.Vacate() : null;
        }

        public void ClearAll()
        {
            for (int i = 0; i < this.slots.Length; i++)
            {
                this.slots[i].Vacate();
            }
        }

        public bool TrySwap(int firstSlotIndex, int secondSlotIndex)
        {
            if (!this.IsValidSlot(firstSlotIndex) || !this.IsValidSlot(secondSlotIndex))
            {
                return false;
            }

            if (firstSlotIndex == secondSlotIndex)
            {
                return true;
            }

            ActionSlot first = this.slots[firstSlotIndex];
            ActionSlot second = this.slots[secondSlotIndex];
            Item firstItem = first.Item;
            first.Occupy(second.Item);
            second.Occupy(firstItem);
            return true;
        }

        public bool TryMove(int fromSlotIndex, int toSlotIndex)
        {
            if (!this.IsValidSlot(fromSlotIndex) || this.slots[fromSlotIndex].IsEmpty || !this.IsEmpty(toSlotIndex))
            {
                return false;
            }

            if (fromSlotIndex == toSlotIndex)
            {
                return true;
            }

            this.slots[toSlotIndex].Occupy(this.slots[fromSlotIndex].Vacate());
            return true;
        }

        public bool TryReplace(int slotIndex, Item item)
        {
            if (item == null || !this.IsValidSlot(slotIndex) || this.slots[slotIndex].IsEmpty)
            {
                return false;
            }

            this.slots[slotIndex].Vacate();
            this.slots[slotIndex].Occupy(item);
            return true;
        }

        /// <summary>
        /// Default Action destination: first empty legal Action Slot, otherwise
        /// the first occupied legal Action Slot. Empty beats swap.
        /// </summary>
        public int DefaultActionSlotIndex(ActionButtonKind kind)
        {
            for (int i = 0; i < this.slots.Length; i++)
            {
                if (this.slots[i].IsEmpty && this.slots[i].CanDrop(kind))
                {
                    return i;
                }
            }

            for (int i = 0; i < this.slots.Length; i++)
            {
                if (!this.slots[i].IsEmpty && this.slots[i].CanAutoPlace(kind))
                {
                    return i;
                }
            }

            return -1;
        }

        public bool CanDrop(ActionSlot source, int destinationSlotIndex)
        {
            return ActionSlot.CanDropHeldItem(source, this.SlotAt(destinationSlotIndex));
        }

        public bool TryDrop(ActionSlot source, int destinationSlotIndex)
        {
            ActionSlot destination = this.SlotAt(destinationSlotIndex);
            if (!ActionSlot.CanDropHeldItem(source, destination))
            {
                return false;
            }

            Item incoming = source.Item;
            Item occupant = destination.Item;
            source.Occupy(occupant);
            destination.Occupy(incoming);
            return true;
        }
    }
}
