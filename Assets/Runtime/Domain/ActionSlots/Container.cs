using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Domain.ActionSlots
{
    /// <summary>
    /// Named group of Action Slots. A Container can lock or unlock on its own.
    /// Loadout Containers own a fixed set of Action Slots. Inventory and Stash
    /// own growable positional Action Slots that hold Item instances.
    /// </summary>
    public sealed class Container
    {
        private readonly List<ActionSlot> slots = new List<ActionSlot>();
        private readonly ActionButtonKind[] acceptedKinds;
        private readonly bool canGrow;

        public string Name { get; }

        public bool IsLocked { get; private set; }

        public bool CanGrow => this.canGrow;

        public int SlotCount => this.slots.Count;

        public Container(string name)
            : this(name, 0, null, false)
        {
        }

        public Container(string name, int slotCount, ActionButtonKind[] acceptedKinds)
            : this(name, slotCount, acceptedKinds, false)
        {
        }

        /// <summary>
        /// Inventory and Stash Containers grow as Items are placed past the last Action Slot.
        /// </summary>
        public static Container CreateGrowable(string name, ActionButtonKind[] acceptedKinds)
        {
            return new Container(name, 0, acceptedKinds, true);
        }

        private Container(string name, int slotCount, ActionButtonKind[] acceptedKinds, bool canGrow)
        {
            if (slotCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(slotCount));
            }

            this.Name = name ?? string.Empty;
            this.acceptedKinds = acceptedKinds;
            this.canGrow = canGrow;
            this.EnsureSlotCount(slotCount);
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
            return slotIndex >= 0 && slotIndex < this.slots.Count;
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
                for (int i = 0; i < this.slots.Count; i++)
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
            return this.FirstEmptyIndex(this.slots.Count);
        }

        public int FirstEmptyIndex(int slotLimit)
        {
            int limit = slotLimit < this.slots.Count ? slotLimit : this.slots.Count;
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
            return this.FirstOccupiedIndex(this.slots.Count);
        }

        public int FirstOccupiedIndex(int slotLimit)
        {
            int limit = slotLimit < this.slots.Count ? slotLimit : this.slots.Count;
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

            for (int i = 0; i < this.slots.Count; i++)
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

            for (int i = 0; i < this.slots.Count; i++)
            {
                IItemTemplate held = this.slots[i].Template;
                if (held != null && TemplateIdentity<IItemTemplate>.Same(held, template))
                {
                    return i;
                }
            }

            return -1;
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
                Item occupant = this.slots[i].Item;
                if (occupant != null && TemplateIdentity<IItemTemplate>.Same(occupant.Template, item))
                {
                    count += occupant.StackCount;
                }
            }

            return count;
        }

        public List<Item> OccupiedItems()
        {
            var occupied = new List<Item>();
            for (int i = 0; i < this.slots.Count; i++)
            {
                if (!this.slots[i].IsEmpty)
                {
                    occupied.Add(this.slots[i].Item);
                }
            }

            return occupied;
        }

        public List<Item> OccupiedAbilityOrbs()
        {
            var abilityOrbs = new List<Item>();
            for (int i = 0; i < this.slots.Count; i++)
            {
                Item occupant = this.slots[i].Item;
                if (occupant != null && occupant.Kind == ItemKind.AbilityOrb)
                {
                    abilityOrbs.Add(occupant);
                }
            }

            return abilityOrbs;
        }

        public List<IItemTemplate> UniqueTemplates()
        {
            var templates = new List<IItemTemplate>();
            for (int i = 0; i < this.slots.Count; i++)
            {
                IItemTemplate template = this.slots[i].Template;
                if (template == null || this.ContainsTemplate(templates, template))
                {
                    continue;
                }

                templates.Add(template);
            }

            return templates;
        }

        public void EnsureSlotCount(int slotCount)
        {
            if (slotCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(slotCount));
            }

            if (slotCount <= this.slots.Count)
            {
                return;
            }

            if (!this.canGrow && this.slots.Count > 0)
            {
                throw new InvalidOperationException(this.Name + " Action Slots cannot grow.");
            }

            while (this.slots.Count < slotCount)
            {
                this.slots.Add(new ActionSlot(this.acceptedKinds, this));
            }
        }

        public bool TryPlace(int slotIndex, Item item)
        {
            if (item == null)
            {
                return false;
            }

            if (this.canGrow)
            {
                this.EnsureSlotCount(slotIndex + 1);
            }

            if (!this.IsEmpty(slotIndex))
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
            for (int i = 0; i < this.slots.Count; i++)
            {
                this.slots[i].Vacate();
            }
        }

        public void ResetSlots()
        {
            this.ClearAll();
            if (this.canGrow)
            {
                this.slots.Clear();
            }
        }

        public bool TrySwap(int firstSlotIndex, int secondSlotIndex)
        {
            if (this.canGrow)
            {
                this.EnsureSlotCount(Math.Max(firstSlotIndex, secondSlotIndex) + 1);
            }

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
            if (this.canGrow && toSlotIndex >= 0)
            {
                this.EnsureSlotCount(toSlotIndex + 1);
            }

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
            for (int i = 0; i < this.slots.Count; i++)
            {
                if (this.slots[i].IsEmpty && this.slots[i].CanDrop(kind))
                {
                    return i;
                }
            }

            for (int i = 0; i < this.slots.Count; i++)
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

        private bool ContainsTemplate(List<IItemTemplate> templates, IItemTemplate item)
        {
            for (int i = 0; i < templates.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(templates[i], item))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
