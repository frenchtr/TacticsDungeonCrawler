using System;
using System.Collections.Generic;

namespace Tactics.Runtime.Domain.ActionSlots
{
    /// <summary>
    /// Fixed Action Slot positions. Empty slots stay empty.
    /// </summary>
    public sealed class PositionalActionSlots<T>
        where T : class
    {
        private readonly T[] slots;

        public PositionalActionSlots(int slotCount)
        {
            if (slotCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(slotCount));
            }

            this.slots = new T[slotCount];
        }

        public int SlotCount => this.slots.Length;

        public int OccupiedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < this.slots.Length; i++)
                {
                    if (this.slots[i] != null)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public T this[int slotIndex] => this.IsValidSlot(slotIndex) ? this.slots[slotIndex] : null;

        public bool IsValidSlot(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < this.slots.Length;
        }

        public bool IsEmpty(int slotIndex)
        {
            return this.IsValidSlot(slotIndex) && this.slots[slotIndex] == null;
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
                if (this.slots[i] == null)
                {
                    return i;
                }
            }

            return -1;
        }

        public bool TryPlace(int slotIndex, T item)
        {
            if (item == null || !this.IsEmpty(slotIndex))
            {
                return false;
            }

            this.slots[slotIndex] = item;
            return true;
        }

        public T Clear(int slotIndex)
        {
            if (!this.IsValidSlot(slotIndex))
            {
                return null;
            }

            T item = this.slots[slotIndex];
            this.slots[slotIndex] = null;
            return item;
        }

        public void ClearAll()
        {
            for (int i = 0; i < this.slots.Length; i++)
            {
                this.slots[i] = null;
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

            T first = this.slots[firstSlotIndex];
            this.slots[firstSlotIndex] = this.slots[secondSlotIndex];
            this.slots[secondSlotIndex] = first;
            return true;
        }

        public bool TryMove(int fromSlotIndex, int toSlotIndex)
        {
            if (!this.IsValidSlot(fromSlotIndex) || this.slots[fromSlotIndex] == null || !this.IsEmpty(toSlotIndex))
            {
                return false;
            }

            if (fromSlotIndex == toSlotIndex)
            {
                return true;
            }

            this.slots[toSlotIndex] = this.slots[fromSlotIndex];
            this.slots[fromSlotIndex] = null;
            return true;
        }

        public List<T> OccupiedInSlotOrder()
        {
            var occupied = new List<T>();
            for (int i = 0; i < this.slots.Length; i++)
            {
                if (this.slots[i] != null)
                {
                    occupied.Add(this.slots[i]);
                }
            }

            return occupied;
        }
    }
}
