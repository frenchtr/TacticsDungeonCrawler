using System.Collections.Generic;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Domain.Party.Orbs;

namespace Tactics.Runtime.Domain.Party.Loadouts
{
    /// <summary>
    /// Occupancy for one Character Loadout: Equipment, Passive Orbs, Ability Orbs, and Support links.
    /// </summary>
    public sealed class CharacterLoadout
    {
        private readonly PositionalActionSlots<Item> passiveOrbSlots;
        private readonly List<Item> occupiedPassiveOrbs = new List<Item>();
        private readonly PositionalActionSlots<EquippedAbilityOrb> abilityOrbSlots;
        private readonly List<EquippedAbilityOrb> occupiedAbilityOrbs = new List<EquippedAbilityOrb>();
        private readonly List<Item> occupiedAbilityItems = new List<Item>();

        public ICharacterTemplate PartyMember { get; }
        public CharacterEquipment Equipment { get; }
        public IReadOnlyList<Item> PassiveOrbs => this.occupiedPassiveOrbs;
        public int PassiveOrbSlotCount => this.passiveOrbSlots.SlotCount;
        public IReadOnlyList<EquippedAbilityOrb> AbilityOrbs => this.occupiedAbilityOrbs;
        public IReadOnlyList<Item> AbilityItems => this.occupiedAbilityItems;
        public int AbilityOrbSlotCount => this.abilityOrbSlots.SlotCount;

        public CharacterLoadout(ICharacterTemplate partyMember)
        {
            this.PartyMember = partyMember;
            this.Equipment = new CharacterEquipment();
            this.passiveOrbSlots = new PositionalActionSlots<Item>(Party.MaxPassiveOrbsPerCharacter);
            this.abilityOrbSlots = new PositionalActionSlots<EquippedAbilityOrb>(PartyOrbLoadout.MaxAbilityOrbsPerCharacter);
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

        public EquippedAbilityOrb AbilityOrbAt(int slotIndex)
        {
            return this.abilityOrbSlots[slotIndex];
        }

        public Item AbilityItemAt(int slotIndex)
        {
            EquippedAbilityOrb equipped = this.abilityOrbSlots[slotIndex];
            return equipped != null ? equipped.AbilityItem : null;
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

        public Item FindAbilityItem(IItemTemplate abilityOrb)
        {
            EquippedAbilityOrb equipped = this.FindAbility(abilityOrb);
            return equipped != null ? equipped.AbilityItem : null;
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
            if (equipped == null || equipped.AbilityItem == null || !this.abilityOrbSlots.TryPlace(slotIndex, equipped))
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
            if (equipped == null || equipped.AbilityItem == null || !this.abilityOrbSlots.IsValidSlot(slotIndex) || this.abilityOrbSlots[slotIndex] == null)
            {
                return false;
            }

            this.abilityOrbSlots.Clear(slotIndex);
            bool placed = this.abilityOrbSlots.TryPlace(slotIndex, equipped);
            this.RebuildOccupiedAbilityOrbs();
            return placed;
        }

        public void Clear()
        {
            this.Equipment.Set(EquipmentSlot.Weapon, null);
            this.Equipment.Set(EquipmentSlot.Armor, null);
            this.Equipment.Set(EquipmentSlot.Accessory, null);
            this.ClearPassiveOrbs();
            this.ClearAbilityOrbs();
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

        private void RebuildOccupiedAbilityOrbs()
        {
            this.occupiedAbilityOrbs.Clear();
            this.occupiedAbilityItems.Clear();
            List<EquippedAbilityOrb> occupied = this.abilityOrbSlots.OccupiedInSlotOrder();
            for (int i = 0; i < occupied.Count; i++)
            {
                this.occupiedAbilityOrbs.Add(occupied[i]);
                if (occupied[i].AbilityItem != null)
                {
                    this.occupiedAbilityItems.Add(occupied[i].AbilityItem);
                }
            }
        }
    }
}
