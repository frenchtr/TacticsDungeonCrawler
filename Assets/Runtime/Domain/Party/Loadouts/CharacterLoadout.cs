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
    /// Each Loadout part is a Container of Action Slots that hold Items.
    /// </summary>
    public sealed class CharacterLoadout
    {
        private static readonly ActionButtonKind[] EquipmentKinds = { ActionButtonKind.Equipment };
        private static readonly ActionButtonKind[] PassiveOrbKinds = { ActionButtonKind.PassiveOrb };
        private static readonly ActionButtonKind[] AbilityOrbKinds = { ActionButtonKind.AbilityOrb };

        private readonly Container equipmentSlots;
        private readonly Container passiveOrbSlots;
        private readonly Container abilityOrbSlots;
        private readonly Dictionary<Item, EquippedAbilityOrb> equippedAbilityOrbs = new Dictionary<Item, EquippedAbilityOrb>();
        private readonly List<Item> occupiedPassiveOrbs = new List<Item>();
        private readonly List<EquippedAbilityOrb> occupiedAbilityOrbs = new List<EquippedAbilityOrb>();
        private readonly List<Item> occupiedAbilityItems = new List<Item>();

        public ICharacterTemplate PartyMember { get; }
        public CharacterEquipment Equipment { get; }
        public Container EquipmentContainer => this.equipmentSlots;
        public Container PassiveOrbContainer => this.passiveOrbSlots;
        public Container AbilityOrbContainer => this.abilityOrbSlots;
        public IReadOnlyList<Item> PassiveOrbs => this.occupiedPassiveOrbs;
        public int PassiveOrbSlotCount => this.passiveOrbSlots.SlotCount;
        public IReadOnlyList<EquippedAbilityOrb> AbilityOrbs => this.occupiedAbilityOrbs;
        public IReadOnlyList<Item> AbilityItems => this.occupiedAbilityItems;
        public int AbilityOrbSlotCount => this.abilityOrbSlots.SlotCount;

        public bool IsLoadoutLocked =>
            this.equipmentSlots.IsLocked
            || this.passiveOrbSlots.IsLocked
            || this.abilityOrbSlots.IsLocked;

        public CharacterLoadout(ICharacterTemplate partyMember)
        {
            this.PartyMember = partyMember;
            this.Equipment = new CharacterEquipment();
            this.equipmentSlots = new Container("Equipment", 3, EquipmentKinds);
            this.passiveOrbSlots = new Container("Passive Orbs", Party.MaxPassiveOrbsPerCharacter, PassiveOrbKinds);
            this.abilityOrbSlots = new Container("Ability Orbs", PartyOrbLoadout.MaxAbilityOrbsPerCharacter, AbilityOrbKinds);
        }

        public void Lock()
        {
            this.equipmentSlots.Lock();
            this.passiveOrbSlots.Lock();
            this.abilityOrbSlots.Lock();
            this.LockSupportContainers();
        }

        public void Unlock()
        {
            this.equipmentSlots.Unlock();
            this.passiveOrbSlots.Unlock();
            this.abilityOrbSlots.Unlock();
            this.UnlockSupportContainers();
        }

        public ActionSlot EquipmentActionSlot(EquipmentSlot slot)
        {
            return this.equipmentSlots.SlotAt(EquipmentIndex(slot));
        }

        public Item EquipmentAt(EquipmentSlot slot)
        {
            return this.Equipment.Get(slot);
        }

        public void SetEquipment(EquipmentSlot slot, Item item)
        {
            this.Equipment.Set(slot, item);
            ActionSlot actionSlot = this.EquipmentActionSlot(slot);
            if (actionSlot == null)
            {
                return;
            }

            if (item == null)
            {
                actionSlot.Vacate();
                return;
            }

            actionSlot.Occupy(item);
        }

        public Item PassiveOrbAt(int slotIndex)
        {
            return this.passiveOrbSlots.ItemAt(slotIndex);
        }

        public ActionSlot PassiveOrbActionSlot(int slotIndex)
        {
            return this.passiveOrbSlots.SlotAt(slotIndex);
        }

        public int OccupiedPassiveOrbCount => this.passiveOrbSlots.OccupiedCount;

        public int FirstEmptyPassiveOrbSlot()
        {
            return this.passiveOrbSlots.FirstEmptyIndex();
        }

        public int SlotIndexOfPassiveOrb(IItemTemplate passiveOrb)
        {
            return this.passiveOrbSlots.SlotIndexOf(passiveOrb);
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
            if (!this.passiveOrbSlots.TryReplace(slotIndex, passiveOrb))
            {
                return false;
            }

            this.RebuildOccupiedPassiveOrbs();
            return true;
        }

        public EquippedAbilityOrb AbilityOrbAt(int slotIndex)
        {
            Item abilityItem = this.abilityOrbSlots.ItemAt(slotIndex);
            if (abilityItem == null)
            {
                return null;
            }

            EquippedAbilityOrb equipped;
            return this.equippedAbilityOrbs.TryGetValue(abilityItem, out equipped) ? equipped : null;
        }

        public ActionSlot AbilityOrbActionSlot(int slotIndex)
        {
            return this.abilityOrbSlots.SlotAt(slotIndex);
        }

        public Item AbilityItemAt(int slotIndex)
        {
            return this.abilityOrbSlots.ItemAt(slotIndex);
        }

        public int OccupiedAbilityOrbCount => this.abilityOrbSlots.OccupiedCount;

        public int FirstEmptyAbilityOrbSlot()
        {
            return this.abilityOrbSlots.FirstEmptyIndex();
        }

        public EquippedAbilityOrb FindAbility(IItemTemplate abilityOrb)
        {
            int slotIndex = this.SlotIndexOfAbility(abilityOrb);
            return slotIndex < 0 ? null : this.AbilityOrbAt(slotIndex);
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
            return this.abilityOrbSlots.SlotIndexOf(abilityOrb);
        }

        public bool TryPlaceAbilityOrb(int slotIndex, EquippedAbilityOrb equipped)
        {
            if (equipped == null || equipped.AbilityItem == null || !this.abilityOrbSlots.TryPlace(slotIndex, equipped.AbilityItem))
            {
                return false;
            }

            this.equippedAbilityOrbs[equipped.AbilityItem] = equipped;
            if (this.abilityOrbSlots.IsLocked)
            {
                equipped.SupportContainer.Lock();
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

            Item abilityItem = this.abilityOrbSlots.Clear(slotIndex);
            EquippedAbilityOrb equipped = null;
            if (abilityItem != null)
            {
                this.equippedAbilityOrbs.TryGetValue(abilityItem, out equipped);
                this.equippedAbilityOrbs.Remove(abilityItem);
            }

            this.RebuildOccupiedAbilityOrbs();
            return equipped;
        }

        public void ClearAbilityOrbs()
        {
            this.abilityOrbSlots.ClearAll();
            this.equippedAbilityOrbs.Clear();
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
            if (equipped == null || equipped.AbilityItem == null || !this.abilityOrbSlots.IsValidSlot(slotIndex) || this.abilityOrbSlots.ItemAt(slotIndex) == null)
            {
                return false;
            }

            Item previous = this.abilityOrbSlots.Clear(slotIndex);
            if (previous != null)
            {
                this.equippedAbilityOrbs.Remove(previous);
            }

            bool placed = this.abilityOrbSlots.TryPlace(slotIndex, equipped.AbilityItem);
            if (placed)
            {
                this.equippedAbilityOrbs[equipped.AbilityItem] = equipped;
                if (this.abilityOrbSlots.IsLocked)
                {
                    equipped.SupportContainer.Lock();
                }
            }

            this.RebuildOccupiedAbilityOrbs();
            return placed;
        }

        public void Clear()
        {
            this.SetEquipment(EquipmentSlot.Weapon, null);
            this.SetEquipment(EquipmentSlot.Armor, null);
            this.SetEquipment(EquipmentSlot.Accessory, null);
            this.ClearPassiveOrbs();
            this.ClearAbilityOrbs();
        }

        private void RebuildOccupiedPassiveOrbs()
        {
            this.occupiedPassiveOrbs.Clear();
            for (int i = 0; i < this.passiveOrbSlots.SlotCount; i++)
            {
                Item passiveOrb = this.passiveOrbSlots.ItemAt(i);
                if (passiveOrb != null)
                {
                    this.occupiedPassiveOrbs.Add(passiveOrb);
                }
            }
        }

        private void RebuildOccupiedAbilityOrbs()
        {
            this.occupiedAbilityOrbs.Clear();
            this.occupiedAbilityItems.Clear();
            for (int i = 0; i < this.abilityOrbSlots.SlotCount; i++)
            {
                EquippedAbilityOrb equipped = this.AbilityOrbAt(i);
                if (equipped == null)
                {
                    continue;
                }

                this.occupiedAbilityOrbs.Add(equipped);
                if (equipped.AbilityItem != null)
                {
                    this.occupiedAbilityItems.Add(equipped.AbilityItem);
                }
            }
        }

        private void LockSupportContainers()
        {
            for (int i = 0; i < this.occupiedAbilityOrbs.Count; i++)
            {
                this.occupiedAbilityOrbs[i].SupportContainer.Lock();
            }
        }

        private void UnlockSupportContainers()
        {
            for (int i = 0; i < this.occupiedAbilityOrbs.Count; i++)
            {
                this.occupiedAbilityOrbs[i].SupportContainer.Unlock();
            }
        }

        private static int EquipmentIndex(EquipmentSlot slot)
        {
            if (slot == EquipmentSlot.Armor)
            {
                return 1;
            }

            if (slot == EquipmentSlot.Accessory)
            {
                return 2;
            }

            return 0;
        }
    }
}
