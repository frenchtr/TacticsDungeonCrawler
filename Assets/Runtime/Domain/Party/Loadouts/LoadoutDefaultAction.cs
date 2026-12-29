using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;

namespace Tactics.Runtime.Domain.Party.Loadouts
{
    /// <summary>
    /// Default Action for Loadout Items. Prefers the first empty legal Action Slot,
    /// then swaps with the first occupied legal Action Slot. Displaced Items go to
    /// the Inventory.
    /// </summary>
    public sealed class LoadoutDefaultAction
    {
        private readonly Party party;

        public LoadoutDefaultAction(Party party)
        {
            this.party = party;
        }

        public CompatibilityResult Perform(
            ICharacterTemplate partyMember,
            IItemTemplate item,
            bool fromInventory,
            IItemTemplate selectedAbilityOrb)
        {
            if (partyMember == null || item == null)
            {
                return CompatibilityResult.Incompatible("No Item is selected.");
            }

            CharacterLoadout loadout = this.party.EnsureCharacter(partyMember);
            if (loadout.IsLoadoutLocked)
            {
                return CompatibilityResult.Incompatible("That Action Slot is locked.");
            }

            if (item.Kind == ItemKind.Equipment)
            {
                return fromInventory
                    ? this.EquipEquipment(partyMember, item)
                    : this.UnequipEquipment(partyMember, item);
            }

            if (item.Kind == ItemKind.PassiveOrb)
            {
                return fromInventory
                    ? this.EquipPassiveOrb(partyMember, loadout, item)
                    : this.UnequipPassiveOrb(partyMember, item);
            }

            if (item.Kind == ItemKind.AbilityOrb)
            {
                return fromInventory
                    ? this.EquipAbilityOrb(partyMember, loadout, item)
                    : this.UnequipAbilityOrb(partyMember, item);
            }

            if (item.Kind == ItemKind.SupportOrb)
            {
                return fromInventory
                    ? this.LinkSupportOrb(partyMember, loadout, item, selectedAbilityOrb)
                    : this.UnlinkSupportOrb(partyMember, item, selectedAbilityOrb);
            }

            return CompatibilityResult.Compatible();
        }

        private CompatibilityResult EquipEquipment(ICharacterTemplate partyMember, IItemTemplate item)
        {
            IItemTemplate occupant = this.party.EquippedItem(partyMember, item.SlotKind);
            if (occupant != null && this.party.IsInventoryLocked)
            {
                return CompatibilityResult.Incompatible("The Inventory cannot accept that Item.");
            }

            CharacterLoadout loadout = this.party.EnsureCharacter(partyMember);
            ActionSlot destination = loadout.EquipmentActionSlot(item.SlotKind);
            if (destination != null && !destination.CanDrop(ActionButtonKind.Equipment))
            {
                return CompatibilityResult.Incompatible("That Action Slot is locked.");
            }

            return this.party.TryEquip(partyMember, item);
        }

        private CompatibilityResult UnequipEquipment(ICharacterTemplate partyMember, IItemTemplate item)
        {
            if (this.party.IsInventoryLocked)
            {
                return CompatibilityResult.Incompatible("The Inventory cannot accept that Item.");
            }

            CharacterLoadout loadout = this.party.EnsureCharacter(partyMember);
            ActionSlot source = loadout.EquipmentActionSlot(item.SlotKind);
            if (source != null && !source.CanPickUp())
            {
                return CompatibilityResult.Incompatible("That Action Slot is locked.");
            }

            return this.party.TryUnequip(partyMember, item.SlotKind);
        }

        private CompatibilityResult EquipPassiveOrb(
            ICharacterTemplate partyMember,
            CharacterLoadout loadout,
            IItemTemplate passiveOrb)
        {
            int destinationIndex = loadout.PassiveOrbContainer.DefaultActionSlotIndex(ActionButtonKind.PassiveOrb);
            if (destinationIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Action Slot is locked.");
            }

            if (loadout.PassiveOrbAt(destinationIndex) == null)
            {
                return this.party.TryEquipPassiveOrbAt(partyMember, passiveOrb, destinationIndex);
            }

            if (this.party.IsInventoryLocked)
            {
                return CompatibilityResult.Incompatible("The Inventory cannot accept that Item.");
            }

            Item occupant = loadout.PassiveOrbAt(destinationIndex);
            ActionSlot destination = loadout.PassiveOrbActionSlot(destinationIndex);
            if (destination == null || !destination.CanPickUp())
            {
                return CompatibilityResult.Incompatible("That Action Slot is locked.");
            }

            return this.party.TrySwapOccupiedPassiveOrb(
                partyMember,
                occupant.Template,
                passiveOrb,
                null,
                true);
        }

        private CompatibilityResult UnequipPassiveOrb(ICharacterTemplate partyMember, IItemTemplate passiveOrb)
        {
            if (this.party.IsInventoryLocked)
            {
                return CompatibilityResult.Incompatible("The Inventory cannot accept that Item.");
            }

            return this.party.TryUnequipPassiveOrb(partyMember, passiveOrb);
        }

        private CompatibilityResult EquipAbilityOrb(
            ICharacterTemplate partyMember,
            CharacterLoadout loadout,
            IItemTemplate abilityOrb)
        {
            int destinationIndex = loadout.AbilityOrbContainer.DefaultActionSlotIndex(ActionButtonKind.AbilityOrb);
            if (destinationIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Action Slot is locked.");
            }

            if (loadout.AbilityOrbAt(destinationIndex) == null)
            {
                return this.party.TryEquipAbilityOrbAt(partyMember, abilityOrb, destinationIndex);
            }

            if (this.party.IsInventoryLocked)
            {
                return CompatibilityResult.Incompatible("The Inventory cannot accept that Item.");
            }

            EquippedAbilityOrb occupant = loadout.AbilityOrbAt(destinationIndex);
            ActionSlot destination = loadout.AbilityOrbActionSlot(destinationIndex);
            if (occupant == null || destination == null || !destination.CanPickUp())
            {
                return CompatibilityResult.Incompatible("That Action Slot is locked.");
            }

            return this.party.TrySwapOccupiedAbilityOrb(
                partyMember,
                occupant.AbilityOrb,
                abilityOrb,
                null,
                true);
        }

        private CompatibilityResult UnequipAbilityOrb(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            if (this.party.IsInventoryLocked)
            {
                return CompatibilityResult.Incompatible("The Inventory cannot accept that Item.");
            }

            return this.party.TryUnequipAbilityOrb(partyMember, abilityOrb);
        }

        private CompatibilityResult LinkSupportOrb(
            ICharacterTemplate partyMember,
            CharacterLoadout loadout,
            IItemTemplate supportOrb,
            IItemTemplate selectedAbilityOrb)
        {
            if (selectedAbilityOrb != null)
            {
                return this.LinkOrSwapSupport(partyMember, selectedAbilityOrb, supportOrb);
            }

            bool foundAbilityOrb = false;
            CompatibilityResult lastFailure = CompatibilityResult.Incompatible("No compatible Ability Orb can take that Support Orb.");
            for (int i = 0; i < PartyOrbLoadout.MaxAbilityOrbsPerCharacter; i++)
            {
                EquippedAbilityOrb equipped = loadout.AbilityOrbAt(i);
                if (equipped == null)
                {
                    continue;
                }

                foundAbilityOrb = true;
                CompatibilityResult preview = this.PreviewDefaultLinkSupport(partyMember, equipped, supportOrb);
                if (!preview.IsCompatible)
                {
                    lastFailure = preview;
                    continue;
                }

                CompatibilityResult linked = this.LinkOrSwapSupport(partyMember, equipped.AbilityOrb, supportOrb);
                if (linked.IsCompatible)
                {
                    return linked;
                }

                lastFailure = linked;
            }

            if (!foundAbilityOrb)
            {
                return CompatibilityResult.Incompatible("Equip an Ability Orb before linking Support Orbs.");
            }

            return lastFailure;
        }

        private CompatibilityResult UnlinkSupportOrb(
            ICharacterTemplate partyMember,
            IItemTemplate supportOrb,
            IItemTemplate abilityOrb)
        {
            if (this.party.IsInventoryLocked)
            {
                return CompatibilityResult.Incompatible("The Inventory cannot accept that Item.");
            }

            return this.party.TryUnlinkSupport(partyMember, abilityOrb, supportOrb);
        }

        private CompatibilityResult PreviewDefaultLinkSupport(
            ICharacterTemplate partyMember,
            EquippedAbilityOrb equipped,
            IItemTemplate supportOrb)
        {
            if (equipped == null || supportOrb == null)
            {
                return CompatibilityResult.Incompatible("Equip an Ability Orb before linking Support Orbs.");
            }

            CompatibilityResult preview = this.party.PreviewLink(partyMember, equipped.AbilityOrb, supportOrb);
            if (!preview.IsCompatible)
            {
                return preview;
            }

            if (supportOrb.SupportUniquePerAbility && LoadoutDefaultAction.AbilityAlreadyHasSupport(equipped, supportOrb))
            {
                return CompatibilityResult.Incompatible(supportOrb.Name + " can only be linked once to an ability.");
            }

            return CompatibilityResult.Compatible();
        }

        private CompatibilityResult LinkOrSwapSupport(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            IItemTemplate supportOrb)
        {
            EquippedAbilityOrb equipped = this.party.CharacterOrbs(partyMember).FindAbility(abilityOrb);
            if (equipped == null)
            {
                return CompatibilityResult.Incompatible("Equip an Ability Orb before linking Support Orbs.");
            }

            int slotLimit = System.Math.Min(PartyOrbLoadout.MaxSupportOrbsPerAbility, abilityOrb.MaxLinkedSupportOrbs);
            int destinationIndex = equipped.SupportContainer.DefaultActionSlotIndex(ActionButtonKind.SupportOrb);
            if (destinationIndex < 0 || destinationIndex >= slotLimit)
            {
                destinationIndex = equipped.FirstEmptySupportOrbSlot(slotLimit);
            }

            if (destinationIndex >= 0
                && destinationIndex < slotLimit
                && equipped.SupportOrbAt(destinationIndex) == null)
            {
                return this.party.TryLinkSupportAt(partyMember, abilityOrb, supportOrb, destinationIndex);
            }

            if (this.party.IsInventoryLocked)
            {
                return CompatibilityResult.Incompatible("The Inventory cannot accept that Item.");
            }

            IItemTemplate occupant = LoadoutDefaultAction.FirstOccupiedSupportOrb(equipped, slotLimit);
            if (occupant == null)
            {
                return CompatibilityResult.Incompatible(abilityOrb.Name + " already has the maximum number of Support Orbs.");
            }

            ActionSlot destination = equipped.SupportActionSlot(LoadoutDefaultAction.SlotIndexOfSupport(equipped, occupant));
            if (destination != null)
            {
                ActionSlot incoming = new ActionSlot(new[] { ActionButtonKind.SupportOrb });
                incoming.Occupy(supportOrb.Create());
                if (!ActionSlot.CanSwap(incoming, destination))
                {
                    return CompatibilityResult.Incompatible("That Action Slot is locked.");
                }
            }

            return this.party.TrySwapOccupiedSupportOrb(
                partyMember,
                abilityOrb,
                occupant,
                supportOrb,
                null,
                null,
                true);
        }

        private static IItemTemplate FirstOccupiedSupportOrb(EquippedAbilityOrb equipped, int slotLimit)
        {
            for (int i = 0; i < slotLimit; i++)
            {
                IItemTemplate supportOrb = equipped.SupportOrbAt(i);
                if (supportOrb != null)
                {
                    return supportOrb;
                }
            }

            return null;
        }

        private static int SlotIndexOfSupport(EquippedAbilityOrb equipped, IItemTemplate supportOrb)
        {
            return equipped.SlotIndexOfSupport(supportOrb);
        }

        private static bool AbilityAlreadyHasSupport(EquippedAbilityOrb equipped, IItemTemplate supportOrb)
        {
            for (int i = 0; i < equipped.SupportOrbs.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(equipped.SupportOrbs[i], supportOrb))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
