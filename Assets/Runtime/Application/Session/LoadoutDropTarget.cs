using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Application.Session
{
    /// <summary>
    /// Destination Loadout Action Slot for a Stash or Inventory Item drop.
    /// </summary>
    public sealed class LoadoutDropTarget
    {
        public LoadoutDropTarget(
            ICharacterTemplate partyMember,
            LoadoutDropKind kind,
            EquipmentSlot equipmentSlot = EquipmentSlot.Weapon,
            int slotIndex = -1,
            IItemTemplate abilityOrb = null)
        {
            this.PartyMember = partyMember;
            this.Kind = kind;
            this.EquipmentSlot = equipmentSlot;
            this.SlotIndex = slotIndex;
            this.AbilityOrb = abilityOrb;
        }

        public ICharacterTemplate PartyMember { get; }

        public LoadoutDropKind Kind { get; }

        public EquipmentSlot EquipmentSlot { get; }

        public int SlotIndex { get; }

        public IItemTemplate AbilityOrb { get; }

        public static LoadoutDropTarget Equipment(ICharacterTemplate partyMember, EquipmentSlot slot)
        {
            return new LoadoutDropTarget(partyMember, LoadoutDropKind.Equipment, slot);
        }

        public static LoadoutDropTarget PassiveOrb(ICharacterTemplate partyMember, int slotIndex)
        {
            return new LoadoutDropTarget(partyMember, LoadoutDropKind.PassiveOrb, slotIndex: slotIndex);
        }

        public static LoadoutDropTarget ForAbilityOrb(ICharacterTemplate partyMember, int slotIndex)
        {
            return new LoadoutDropTarget(partyMember, LoadoutDropKind.AbilityOrb, slotIndex: slotIndex);
        }

        public static LoadoutDropTarget SupportOrb(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            int slotIndex)
        {
            return new LoadoutDropTarget(
                partyMember,
                LoadoutDropKind.SupportOrb,
                slotIndex: slotIndex,
                abilityOrb: abilityOrb);
        }

        public static LoadoutDropTarget Party(ICharacterTemplate partyMember)
        {
            return new LoadoutDropTarget(partyMember, LoadoutDropKind.Party);
        }
    }
}
