using System.Collections.Generic;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Loadouts
{
    public sealed class CharacterLoadout
    {
        private readonly PositionalActionSlots<Item> passiveOrbSlots;
        private readonly List<Item> occupiedPassiveOrbs = new List<Item>();

        public ICharacterTemplate PartyMember { get; }
        public CharacterEquipment Equipment { get; }
        public IReadOnlyList<Item> PassiveOrbs => this.occupiedPassiveOrbs;
        public int PassiveOrbSlotCount => this.passiveOrbSlots.SlotCount;

        public CharacterLoadout(ICharacterTemplate partyMember)
        {
            this.PartyMember = partyMember;
            this.Equipment = new CharacterEquipment();
            this.passiveOrbSlots = new PositionalActionSlots<Item>(Party.MaxPassiveOrbsPerCharacter);
        }

        public Item PassiveOrbAt(int slotIndex)
        {
            return this.passiveOrbSlots[slotIndex];
        }

        public int OccupiedPassiveOrbCount => this.passiveOrbSlots.OccupiedCount;

        public int FirstEmptyPassiveOrbSlot()
        {
            return this.passiveOrbSlots.FirstEmptyIndex();
        }

        public int SlotIndexOfPassiveOrb(IItemTemplate passiveOrb)
        {
            for (int i = 0; i < this.passiveOrbSlots.SlotCount; i++)
            {
                Item equipped = this.passiveOrbSlots[i];
                if (equipped != null && TemplateIdentity<IItemTemplate>.Same(equipped.Template, passiveOrb))
                {
                    return i;
                }
            }

            return -1;
        }

        public bool TryPlacePassiveOrb(int slotIndex, Item passiveOrb)
        {
            if (!this.passiveOrbSlots.TryPlace(slotIndex, passiveOrb))
            {
                return false;
            }

            this.RebuildOccupiedPassiveOrbs();
            return true;
        }

        public Item ClearPassiveOrb(IItemTemplate passiveOrb)
        {
            int slotIndex = this.SlotIndexOfPassiveOrb(passiveOrb);
            if (slotIndex < 0)
            {
                return null;
            }

            Item removed = this.passiveOrbSlots.Clear(slotIndex);
            this.RebuildOccupiedPassiveOrbs();
            return removed;
        }

        public void ClearPassiveOrbs()
        {
            this.passiveOrbSlots.ClearAll();
            this.RebuildOccupiedPassiveOrbs();
        }

        public bool TryMovePassiveOrb(int fromSlotIndex, int toSlotIndex)
        {
            if (!this.passiveOrbSlots.TryMove(fromSlotIndex, toSlotIndex))
            {
                return false;
            }

            this.RebuildOccupiedPassiveOrbs();
            return true;
        }

        public bool TrySwapPassiveOrbs(int firstSlotIndex, int secondSlotIndex)
        {
            if (!this.passiveOrbSlots.TrySwap(firstSlotIndex, secondSlotIndex))
            {
                return false;
            }

            this.RebuildOccupiedPassiveOrbs();
            return true;
        }

        public bool TryReplacePassiveOrb(int slotIndex, Item passiveOrb)
        {
            if (passiveOrb == null || !this.passiveOrbSlots.IsValidSlot(slotIndex) || this.passiveOrbSlots[slotIndex] == null)
            {
                return false;
            }

            this.passiveOrbSlots.Clear(slotIndex);
            bool placed = this.passiveOrbSlots.TryPlace(slotIndex, passiveOrb);
            this.RebuildOccupiedPassiveOrbs();
            return placed;
        }

        private void RebuildOccupiedPassiveOrbs()
        {
            this.occupiedPassiveOrbs.Clear();
            List<Item> occupied = this.passiveOrbSlots.OccupiedInSlotOrder();
            for (int i = 0; i < occupied.Count; i++)
            {
                this.occupiedPassiveOrbs.Add(occupied[i]);
            }
        }
    }
}
