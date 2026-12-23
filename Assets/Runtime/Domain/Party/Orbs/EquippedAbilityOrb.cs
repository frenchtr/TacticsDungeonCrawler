using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Orbs
{
    public sealed class EquippedAbilityOrb
    {
        private readonly PositionalActionSlots<SupportOrbSlot> supportOrbSlots;
        private readonly List<IItemTemplate> occupiedSupportOrbs = new List<IItemTemplate>();

        public Item AbilityItem { get; }
        public IItemTemplate AbilityOrb => this.AbilityItem != null ? this.AbilityItem.Template : null;
        public IReadOnlyList<IItemTemplate> SupportOrbs => this.occupiedSupportOrbs;
        public int SupportOrbSlotCount => this.supportOrbSlots.SlotCount;

        public EquippedAbilityOrb(Item abilityItem)
        {
            this.AbilityItem = abilityItem ?? throw new ArgumentNullException(nameof(abilityItem));
            if (abilityItem.Template == null)
            {
                throw new ArgumentException("Ability Orb Item must have a template.", nameof(abilityItem));
            }

            this.supportOrbSlots = new PositionalActionSlots<SupportOrbSlot>(PartyOrbLoadout.MaxSupportOrbsPerAbility);
        }

        public IItemTemplate SupportOrbAt(int slotIndex)
        {
            SupportOrbSlot slot = this.supportOrbSlots[slotIndex];
            return slot != null ? slot.SupportOrb : null;
        }

        public int OccupiedSupportOrbCount => this.supportOrbSlots.OccupiedCount;

        public int FirstEmptySupportOrbSlot(int slotLimit)
        {
            return this.supportOrbSlots.FirstEmptyIndex(slotLimit);
        }

        public int SlotIndexOfSupport(IItemTemplate supportOrb)
        {
            for (int i = 0; i < this.supportOrbSlots.SlotCount; i++)
            {
                IItemTemplate linked = this.SupportOrbAt(i);
                if (linked != null && TemplateIdentity<IItemTemplate>.Same(linked, supportOrb))
                {
                    return i;
                }
            }

            return -1;
        }

        public bool TryPlaceSupportOrb(int slotIndex, IItemTemplate supportOrb)
        {
            if (supportOrb == null || !this.supportOrbSlots.TryPlace(slotIndex, new SupportOrbSlot(supportOrb)))
            {
                return false;
            }

            this.RebuildOccupiedSupportOrbs();
            return true;
        }

        public IItemTemplate ClearSupportOrb(IItemTemplate supportOrb)
        {
            int slotIndex = this.SlotIndexOfSupport(supportOrb);
            if (slotIndex < 0)
            {
                return null;
            }

            this.supportOrbSlots.Clear(slotIndex);
            this.RebuildOccupiedSupportOrbs();
            return supportOrb;
        }

        public bool TryMoveSupportOrb(int fromSlotIndex, int toSlotIndex)
        {
            if (!this.supportOrbSlots.TryMove(fromSlotIndex, toSlotIndex))
            {
                return false;
            }

            this.RebuildOccupiedSupportOrbs();
            return true;
        }

        public bool TrySwapSupportOrbs(int firstSlotIndex, int secondSlotIndex)
        {
            if (!this.supportOrbSlots.TrySwap(firstSlotIndex, secondSlotIndex))
            {
                return false;
            }

            this.RebuildOccupiedSupportOrbs();
            return true;
        }

        public bool TryReplaceSupportOrb(int slotIndex, IItemTemplate supportOrb)
        {
            if (supportOrb == null || !this.supportOrbSlots.IsValidSlot(slotIndex) || this.supportOrbSlots[slotIndex] == null)
            {
                return false;
            }

            this.supportOrbSlots.Clear(slotIndex);
            bool placed = this.supportOrbSlots.TryPlace(slotIndex, new SupportOrbSlot(supportOrb));
            this.RebuildOccupiedSupportOrbs();
            return placed;
        }

        private void RebuildOccupiedSupportOrbs()
        {
            this.occupiedSupportOrbs.Clear();
            for (int i = 0; i < this.supportOrbSlots.SlotCount; i++)
            {
                IItemTemplate supportOrb = this.SupportOrbAt(i);
                if (supportOrb != null)
                {
                    this.occupiedSupportOrbs.Add(supportOrb);
                }
            }
        }

        private sealed class SupportOrbSlot
        {
            public IItemTemplate SupportOrb { get; }

            public SupportOrbSlot(IItemTemplate supportOrb)
            {
                this.SupportOrb = supportOrb;
            }
        }
    }
}
