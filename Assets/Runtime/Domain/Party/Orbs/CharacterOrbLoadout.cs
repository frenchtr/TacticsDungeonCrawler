using System.Collections.Generic;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Orbs
{
    public sealed class CharacterOrbLoadout
    {
        private readonly PositionalActionSlots<EquippedAbilityOrb> abilityOrbSlots;
        private readonly List<EquippedAbilityOrb> occupiedAbilityOrbs = new List<EquippedAbilityOrb>();

        public ICharacterTemplate PartyMember { get; }
        public IReadOnlyList<EquippedAbilityOrb> AbilityOrbs => this.occupiedAbilityOrbs;
        public int AbilityOrbSlotCount => this.abilityOrbSlots.SlotCount;

        public CharacterOrbLoadout(ICharacterTemplate partyMember)
        {
            this.PartyMember = partyMember;
            this.abilityOrbSlots = new PositionalActionSlots<EquippedAbilityOrb>(PartyOrbLoadout.MaxAbilityOrbsPerCharacter);
        }

        public EquippedAbilityOrb AbilityOrbAt(int slotIndex)
        {
            return this.abilityOrbSlots[slotIndex];
        }

        public int OccupiedAbilityOrbCount => this.abilityOrbSlots.OccupiedCount;

        public int FirstEmptyAbilityOrbSlot()
        {
            return this.abilityOrbSlots.FirstEmptyIndex();
        }

        public EquippedAbilityOrb FindAbility(IItemTemplate abilityOrb)
        {
            int slotIndex = this.SlotIndexOfAbility(abilityOrb);
            return slotIndex < 0 ? null : this.abilityOrbSlots[slotIndex];
        }

        public int IndexOfAbility(IItemTemplate abilityOrb)
        {
            return this.SlotIndexOfAbility(abilityOrb);
        }

        public int SlotIndexOfAbility(IItemTemplate abilityOrb)
        {
            for (int i = 0; i < this.abilityOrbSlots.SlotCount; i++)
            {
                EquippedAbilityOrb equipped = this.abilityOrbSlots[i];
                if (equipped != null && TemplateIdentity<IItemTemplate>.Same(equipped.AbilityOrb, abilityOrb))
                {
                    return i;
                }
            }

            return -1;
        }

        public bool TryPlaceAbilityOrb(int slotIndex, EquippedAbilityOrb equipped)
        {
            if (!this.abilityOrbSlots.TryPlace(slotIndex, equipped))
            {
                return false;
            }

            this.RebuildOccupiedAbilityOrbs();
            return true;
        }

        public EquippedAbilityOrb ClearAbilityOrb(IItemTemplate abilityOrb)
        {
            int slotIndex = this.SlotIndexOfAbility(abilityOrb);
            if (slotIndex < 0)
            {
                return null;
            }

            EquippedAbilityOrb equipped = this.abilityOrbSlots.Clear(slotIndex);
            this.RebuildOccupiedAbilityOrbs();
            return equipped;
        }

        public void ClearAbilityOrbs()
        {
            this.abilityOrbSlots.ClearAll();
            this.RebuildOccupiedAbilityOrbs();
        }

        public bool TrySwapAbilityOrbs(int firstSlotIndex, int secondSlotIndex)
        {
            if (!this.abilityOrbSlots.TrySwap(firstSlotIndex, secondSlotIndex))
            {
                return false;
            }

            this.RebuildOccupiedAbilityOrbs();
            return true;
        }

        public bool TryMoveAbilityOrb(int fromSlotIndex, int toSlotIndex)
        {
            if (!this.abilityOrbSlots.TryMove(fromSlotIndex, toSlotIndex))
            {
                return false;
            }

            this.RebuildOccupiedAbilityOrbs();
            return true;
        }

        public bool TryReplaceAbilityOrb(int slotIndex, EquippedAbilityOrb equipped)
        {
            if (equipped == null || !this.abilityOrbSlots.IsValidSlot(slotIndex) || this.abilityOrbSlots[slotIndex] == null)
            {
                return false;
            }

            this.abilityOrbSlots.Clear(slotIndex);
            bool placed = this.abilityOrbSlots.TryPlace(slotIndex, equipped);
            this.RebuildOccupiedAbilityOrbs();
            return placed;
        }

        private void RebuildOccupiedAbilityOrbs()
        {
            this.occupiedAbilityOrbs.Clear();
            List<EquippedAbilityOrb> occupied = this.abilityOrbSlots.OccupiedInSlotOrder();
            for (int i = 0; i < occupied.Count; i++)
            {
                this.occupiedAbilityOrbs.Add(occupied[i]);
            }
        }
    }
}
