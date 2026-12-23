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
        private static readonly ActionButtonKind[] SupportOrbKinds = { ActionButtonKind.SupportOrb };

        private readonly Container supportOrbSlots;
        private readonly List<IItemTemplate> occupiedSupportOrbs = new List<IItemTemplate>();

        public Item AbilityItem { get; }
        public IItemTemplate AbilityOrb => this.AbilityItem != null ? this.AbilityItem.Template : null;
        public Container SupportContainer => this.supportOrbSlots;
        public IReadOnlyList<IItemTemplate> SupportOrbs => this.occupiedSupportOrbs;
        public int SupportOrbSlotCount => this.supportOrbSlots.SlotCount;

        public EquippedAbilityOrb(Item abilityItem)
        {
            this.AbilityItem = abilityItem ?? throw new ArgumentNullException(nameof(abilityItem));
            if (abilityItem.Template == null)
            {
                throw new ArgumentException("Ability Orb Item must have a template.", nameof(abilityItem));
            }

            this.supportOrbSlots = new Container("Support Orbs", PartyOrbLoadout.MaxSupportOrbsPerAbility, SupportOrbKinds);
        }

        public IItemTemplate SupportOrbAt(int slotIndex)
        {
            Item supportItem = this.supportOrbSlots.ItemAt(slotIndex);
            return supportItem != null ? supportItem.Template : null;
        }

        public Item SupportItemAt(int slotIndex)
        {
            return this.supportOrbSlots.ItemAt(slotIndex);
        }

        public ActionSlot SupportActionSlot(int slotIndex)
        {
            return this.supportOrbSlots.SlotAt(slotIndex);
        }

        public int OccupiedSupportOrbCount => this.supportOrbSlots.OccupiedCount;

        public int FirstEmptySupportOrbSlot(int slotLimit)
        {
            return this.supportOrbSlots.FirstEmptyIndex(slotLimit);
        }

        public int SlotIndexOfSupport(IItemTemplate supportOrb)
        {
            return this.supportOrbSlots.SlotIndexOf(supportOrb);
        }

        public bool TryPlaceSupportOrb(int slotIndex, IItemTemplate supportOrb)
        {
            Item supportItem = this.FindLinkedSupportItem(supportOrb);
            if (supportItem == null)
            {
                supportItem = supportOrb != null ? supportOrb.Create() : null;
            }

            if (supportItem == null || !this.supportOrbSlots.TryPlace(slotIndex, supportItem))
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
            if (supportOrb == null || !this.supportOrbSlots.IsValidSlot(slotIndex) || this.supportOrbSlots.ItemAt(slotIndex) == null)
            {
                return false;
            }

            Item supportItem = this.FindLinkedSupportItem(supportOrb) ?? supportOrb.Create();
            this.supportOrbSlots.Clear(slotIndex);
            bool placed = this.supportOrbSlots.TryPlace(slotIndex, supportItem);
            this.RebuildOccupiedSupportOrbs();
            return placed;
        }

        private Item FindLinkedSupportItem(IItemTemplate supportOrb)
        {
            if (supportOrb == null || this.AbilityItem == null)
            {
                return null;
            }

            for (int i = 0; i < this.AbilityItem.LinkedSupports.Count; i++)
            {
                Item linked = this.AbilityItem.LinkedSupports[i];
                if (linked != null && TemplateIdentity<IItemTemplate>.Same(linked.Template, supportOrb))
                {
                    if (this.supportOrbSlots.SlotIndexOf(linked) < 0)
                    {
                        return linked;
                    }
                }
            }

            return null;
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
    }
}
