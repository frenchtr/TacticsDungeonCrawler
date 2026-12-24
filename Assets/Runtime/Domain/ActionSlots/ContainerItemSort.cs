using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Domain.ActionSlots
{
    /// <summary>
    /// Rearranges occupied Inventory or Stash Action Slots into a chosen Name or Kind order.
    /// Occupied slots pack to the front. Empty slots follow.
    /// </summary>
    public static class ContainerItemSort
    {
        public static void Rearrange(Container container, ContainerSortKey key, ContainerSortDirection direction)
        {
            if (container == null)
            {
                throw new ArgumentNullException(nameof(container));
            }

            List<OccupiedSlot> occupied = CollectOccupied(container);
            occupied.Sort((left, right) => Compare(left, right, key));
            if (direction == ContainerSortDirection.Descending)
            {
                occupied.Reverse();
            }

            WritePacked(container, occupied);
        }

        private static List<OccupiedSlot> CollectOccupied(Container container)
        {
            var occupied = new List<OccupiedSlot>();
            for (int i = 0; i < container.SlotCount; i++)
            {
                Item item = container.ItemAt(i);
                if (item != null)
                {
                    occupied.Add(new OccupiedSlot(item, i));
                }
            }

            return occupied;
        }

        private static int Compare(OccupiedSlot left, OccupiedSlot right, ContainerSortKey key)
        {
            int comparison;
            if (key == ContainerSortKey.Kind)
            {
                comparison = left.Item.Kind.CompareTo(right.Item.Kind);
                if (comparison != 0)
                {
                    return comparison;
                }
            }

            comparison = string.Compare(left.Item.Name, right.Item.Name, StringComparison.OrdinalIgnoreCase);
            if (comparison != 0)
            {
                return comparison;
            }

            comparison = string.Compare(left.Item.TemplateId, right.Item.TemplateId, StringComparison.Ordinal);
            if (comparison != 0)
            {
                return comparison;
            }

            return left.SlotIndex.CompareTo(right.SlotIndex);
        }

        private static void WritePacked(Container container, List<OccupiedSlot> occupied)
        {
            int slotCount = container.SlotCount;
            for (int i = 0; i < slotCount; i++)
            {
                container.Clear(i);
            }

            for (int i = 0; i < occupied.Count; i++)
            {
                if (!container.TryPlace(i, occupied[i].Item))
                {
                    throw new InvalidOperationException(container.Name + " could not pack a sorted Item into Action Slot " + i + ".");
                }
            }
        }

        private readonly struct OccupiedSlot
        {
            public OccupiedSlot(Item item, int slotIndex)
            {
                this.Item = item;
                this.SlotIndex = slotIndex;
            }

            public Item Item { get; }

            public int SlotIndex { get; }
        }
    }
}
