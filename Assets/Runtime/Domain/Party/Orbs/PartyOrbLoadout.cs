using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Domain.Party.Loadouts;
using InventoryContainer = Tactics.Runtime.Domain.Party.Inventory.Inventory;

namespace Tactics.Runtime.Domain.Party.Orbs
{
    /// <summary>
    /// Runtime orb assignment for a party. Ability and Support Orbs are equipped as items.
    /// Occupancy lives on each Character Loadout.
    /// </summary>
    public sealed class PartyOrbLoadout
    {
        public const int MaxAbilityOrbsPerCharacter = 4;
        public const int MaxSupportOrbsPerAbility = 4;

        private readonly GameCatalog catalog;
        private readonly AbilityComposer composer = new AbilityComposer();
        private readonly Dictionary<ICharacterTemplate, CharacterLoadout> boundLoadouts;
        private readonly Func<ICharacterTemplate, CharacterLoadout> resolveLoadout;
        private readonly List<IItemTemplate> abilityOrbPool = new List<IItemTemplate>();
        private readonly List<IItemTemplate> supportOrbPool = new List<IItemTemplate>();
        private readonly List<Item> unequippedAbilityOrbs = new List<Item>();
        private readonly InventoryContainer inventory;

        internal IReadOnlyList<IItemTemplate> AbilityOrbPool => this.abilityOrbPool;
        internal IReadOnlyList<IItemTemplate> SupportOrbPool => this.supportOrbPool;

        internal PartyOrbLoadout(
            GameCatalog catalog,
            Func<ICharacterTemplate, CharacterLoadout> resolveLoadout,
            InventoryContainer inventory)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.resolveLoadout = resolveLoadout ?? throw new ArgumentNullException(nameof(resolveLoadout));
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            this.boundLoadouts = new Dictionary<ICharacterTemplate, CharacterLoadout>(TemplateIdentity<ICharacterTemplate>.Instance);
        }

        internal void ReplacePools(IReadOnlyList<IItemTemplate> abilityOrbs, IReadOnlyList<IItemTemplate> supportOrbs)
        {
            this.abilityOrbPool.Clear();
            this.supportOrbPool.Clear();
            this.AddPoolItems(this.abilityOrbPool, abilityOrbs);
            this.AddPoolItems(this.supportOrbPool, supportOrbs);
            this.abilityOrbPool.Sort(CompareItems);
            this.supportOrbPool.Sort(CompareItems);
        }

        /// <summary>
        /// Keeps unequipped Ability Orb Items, including their Support Containers, aligned with Inventory copies.
        /// </summary>
        internal void SyncUnequippedAbilityOrbs(IReadOnlyList<IItemTemplate> abilityOrbCopies)
        {
            var remaining = new List<Item>(this.unequippedAbilityOrbs);
            this.unequippedAbilityOrbs.Clear();
            if (abilityOrbCopies == null)
            {
                return;
            }

            for (int i = 0; i < abilityOrbCopies.Count; i++)
            {
                IItemTemplate template = abilityOrbCopies[i];
                if (template == null)
                {
                    continue;
                }

                Item match = this.TakeMatchingAbilityOrb(remaining, template);
                this.unequippedAbilityOrbs.Add(match ?? template.Create());
            }
        }

        /// <summary>
        /// Keeps unequipped Ability Orb Items aligned with the live Inventory Action Slot instances.
        /// </summary>
        internal void SyncUnequippedAbilityOrbItems(IReadOnlyList<Item> abilityOrbItems)
        {
            this.unequippedAbilityOrbs.Clear();
            if (abilityOrbItems == null)
            {
                return;
            }

            for (int i = 0; i < abilityOrbItems.Count; i++)
            {
                Item abilityItem = abilityOrbItems[i];
                if (abilityItem == null || abilityItem.Kind != ItemKind.AbilityOrb)
                {
                    continue;
                }

                this.unequippedAbilityOrbs.Add(abilityItem);
            }
        }

        internal Item FindAbilityOrbItem(IItemTemplate abilityOrb)
        {
            Item equipped = this.FindAbilityItem(abilityOrb);
            if (equipped != null)
            {
                return equipped;
            }

            return this.FindUnequippedAbilityOrb(abilityOrb);
        }

        internal IReadOnlyList<IItemTemplate> LinkedSupportOrbs(IItemTemplate abilityOrb)
        {
            var linked = new List<IItemTemplate>();
            Item abilityItem = this.FindAbilityOrbItem(abilityOrb);
            if (abilityItem == null)
            {
                return linked;
            }

            for (int i = 0; i < abilityItem.LinkedSupports.Count; i++)
            {
                linked.Add(abilityItem.LinkedSupports[i].Template);
            }

            return linked;
        }

        internal bool ContainsLinkedSupport(IItemTemplate supportOrb)
        {
            if (supportOrb == null)
            {
                return false;
            }

            foreach (CharacterLoadout loadout in this.KnownLoadouts())
            {
                if (this.AbilityItemsContainSupport(loadout.AbilityItems, supportOrb))
                {
                    return true;
                }
            }

            return this.AbilityItemsContainSupport(this.UnequippedAbilityOrbItems(), supportOrb);
        }

        internal bool TryTakeUnequippedAbilityOrb(IItemTemplate abilityOrb, out Item abilityItem)
        {
            abilityItem = this.TakeMatchingAbilityOrb(this.unequippedAbilityOrbs, abilityOrb);
            return abilityItem != null;
        }

        internal void AddUnequippedAbilityOrb(Item abilityItem)
        {
            if (abilityItem == null || abilityItem.Kind != ItemKind.AbilityOrb)
            {
                return;
            }

            this.unequippedAbilityOrbs.Add(abilityItem);
        }

        internal IReadOnlyList<Item> UnequippedAbilityOrbs => this.UnequippedAbilityOrbItems();

        internal CharacterLoadout EnsureCharacter(ICharacterTemplate partyMember)
        {
            if (partyMember == null)
            {
                throw new ArgumentNullException(nameof(partyMember));
            }

            CharacterLoadout loadout = this.resolveLoadout(partyMember);
            if (this.boundLoadouts != null)
            {
                this.boundLoadouts[partyMember] = loadout;
            }

            return loadout;
        }

        internal IReadOnlyList<Item> AbilityItems(ICharacterTemplate partyMember)
        {
            return this.EnsureCharacter(partyMember).AbilityItems;
        }

        internal CharacterLoadout Character(ICharacterTemplate partyMember)
        {
            return this.EnsureCharacter(partyMember);
        }

        internal void Clear()
        {
            foreach (CharacterLoadout loadout in this.KnownLoadouts())
            {
                loadout.ClearAbilityOrbs();
            }

            this.abilityOrbPool.Clear();
            this.supportOrbPool.Clear();
            this.unequippedAbilityOrbs.Clear();
        }

        internal void ClearCharacter(ICharacterTemplate partyMember)
        {
            if (partyMember == null)
            {
                return;
            }

            this.EnsureCharacter(partyMember).ClearAbilityOrbs();
        }

        internal CompatibilityResult TryEquipAbilityOrb(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            return this.TryEquipAbilityOrbAt(partyMember, abilityOrb, character.FirstEmptyAbilityOrbSlot());
        }

        internal Item EquippedAbilityOrbItem(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            if (partyMember == null || abilityOrb == null)
            {
                return null;
            }

            return this.EnsureCharacter(partyMember).FindAbilityItem(abilityOrb);
        }

        internal CompatibilityResult TryEquipAbilityOrbItemAt(ICharacterTemplate partyMember, Item abilityItem, int slotIndex)
        {
            if (abilityItem == null || !this.IsAbilityOrb(abilityItem.Template))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            CharacterLoadout character = this.EnsureCharacter(partyMember);
            CompatibilityResult canPlace = this.CanPlaceAbilityOrb(character, abilityItem, slotIndex);
            if (!canPlace.IsCompatible)
            {
                return canPlace;
            }

            this.RemoveAvailableAbilityOrb(abilityItem.Template);
            character.TryPlaceAbilityOrb(slotIndex, this.CreateEquippedAbilityOrb(abilityItem));
            return CompatibilityResult.Compatible();
        }

        internal CompatibilityResult TryEquipAbilityOrbAt(ICharacterTemplate partyMember, IItemTemplate abilityOrb, int slotIndex)
        {
            if (!this.IsAbilityOrb(abilityOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (!this.HasAvailableAbilityOrb(abilityOrb))
            {
                return CompatibilityResult.Incompatible(abilityOrb.Name + " is already equipped.");
            }

            CharacterLoadout character = this.EnsureCharacter(partyMember);
            Item abilityItem = this.FindUnequippedAbilityOrb(abilityOrb);
            CompatibilityResult canPlace = this.CanPlaceAbilityOrb(character, abilityItem ?? abilityOrb.Create(), slotIndex);
            if (!canPlace.IsCompatible)
            {
                return canPlace;
            }

            abilityItem = this.inventory != null
                ? this.FindUnequippedAbilityOrb(abilityOrb)
                : this.TakeMatchingAbilityOrb(this.unequippedAbilityOrbs, abilityOrb);
            if (abilityItem == null)
            {
                return CompatibilityResult.Incompatible(abilityOrb.Name + " is already equipped.");
            }

            this.RemoveAvailableAbilityOrb(abilityOrb);
            character.TryPlaceAbilityOrb(slotIndex, this.CreateEquippedAbilityOrb(abilityItem));
            return CompatibilityResult.Compatible();
        }

        internal CompatibilityResult TryMoveAbilityOrbToActionSlot(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            int slotIndex)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            int fromSlotIndex = character.SlotIndexOfAbility(abilityOrb);
            if (fromSlotIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            if (slotIndex < 0 || slotIndex >= MaxAbilityOrbsPerCharacter)
            {
                return CompatibilityResult.Incompatible("That Ability Orb Action Slot is not available.");
            }

            if (fromSlotIndex == slotIndex)
            {
                return CompatibilityResult.Compatible();
            }

            if (character.AbilityOrbAt(slotIndex) != null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb Action Slot is occupied.");
            }

            character.TryMoveAbilityOrb(fromSlotIndex, slotIndex);
            return CompatibilityResult.Compatible();
        }

        internal CompatibilityResult TryMoveAbilityOrbToCharacterActionSlot(
            ICharacterTemplate sourcePartyMember,
            ICharacterTemplate destinationPartyMember,
            IItemTemplate abilityOrb,
            int slotIndex)
        {
            if (TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember))
            {
                return this.TryMoveAbilityOrbToActionSlot(sourcePartyMember, abilityOrb, slotIndex);
            }

            CharacterLoadout source = this.EnsureCharacter(sourcePartyMember);
            int sourceSlotIndex = source.SlotIndexOfAbility(abilityOrb);
            EquippedAbilityOrb equipped = source.FindAbility(abilityOrb);
            if (equipped == null || sourceSlotIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            CharacterLoadout destination = this.EnsureCharacter(destinationPartyMember);
            if (slotIndex < 0 || slotIndex >= MaxAbilityOrbsPerCharacter)
            {
                return CompatibilityResult.Incompatible("That Ability Orb Action Slot is not available.");
            }

            if (destination.AbilityOrbAt(slotIndex) != null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb Action Slot is occupied.");
            }

            CompatibilityResult canOccupy = this.CanOccupyAbilityOrbActionSlot(destinationPartyMember, abilityOrb);
            if (!canOccupy.IsCompatible)
            {
                return canOccupy;
            }

            source.ClearAbilityOrb(abilityOrb);
            if (!destination.TryPlaceAbilityOrb(slotIndex, equipped))
            {
                source.TryPlaceAbilityOrb(sourceSlotIndex, equipped);
                return CompatibilityResult.Incompatible("That Ability Orb Action Slot is occupied.");
            }

            return CompatibilityResult.Compatible();
        }

        internal CompatibilityResult CanSwapOccupiedAbilityOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            bool incomingFromInventory,
            bool incomingMustBeAvailable = true)
        {
            if (!this.IsAbilityOrb(incoming))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (!this.IsAbilityOrb(occupant))
            {
                return CompatibilityResult.Incompatible("That Ability Orb Action Slot is empty.");
            }

            if ((sourcePartyMember == null
                    || TemplateIdentity<ICharacterTemplate>.Same(destinationPartyMember, sourcePartyMember))
                && TemplateIdentity<IItemTemplate>.Same(incoming, occupant))
            {
                return CompatibilityResult.Incompatible("That Ability Orb is already in this Action Slot.");
            }

            CharacterLoadout destination = this.EnsureCharacter(destinationPartyMember);
            if (destination.FindAbility(occupant) == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            if (incomingFromInventory)
            {
                if (incomingMustBeAvailable && !this.HasAvailableAbilityOrb(incoming))
                {
                    return CompatibilityResult.Incompatible(incoming.Name + " is already equipped.");
                }

                CompatibilityResult incomingFits = this.CanOccupyAbilityOrbActionSlot(destinationPartyMember, incoming);
                if (!incomingFits.IsCompatible)
                {
                    return incomingFits;
                }

                ActionSlot destinationSlot = destination.AbilityOrbActionSlot(destination.SlotIndexOfAbility(occupant));
                if (destinationSlot != null && destinationSlot.IsLocked)
                {
                    return CompatibilityResult.Incompatible("That Action Slot is locked.");
                }

                return this.CanOccupyInventory(occupant);
            }

            if (sourcePartyMember == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb has no source Action Slot.");
            }

            CharacterLoadout source = this.EnsureCharacter(sourcePartyMember);
            if (source.FindAbility(incoming) == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            if (!ActionSlot.CanSwap(
                source.AbilityOrbActionSlot(source.SlotIndexOfAbility(incoming)),
                destination.AbilityOrbActionSlot(destination.SlotIndexOfAbility(occupant))))
            {
                return CompatibilityResult.Incompatible("Those Action Slots cannot swap.");
            }

            if (incoming.GrantedAbility == null)
            {
                return CompatibilityResult.Incompatible(incoming.Name + " has no granted ability.");
            }

            if (occupant.GrantedAbility == null)
            {
                return CompatibilityResult.Incompatible(occupant.Name + " has no granted ability.");
            }

            if (!TemplateIdentity<ICharacterTemplate>.Same(destinationPartyMember, sourcePartyMember))
            {
                CompatibilityResult incomingFits = this.CanOccupyAbilityOrbActionSlot(
                    destinationPartyMember,
                    incoming,
                    occupant);
                if (!incomingFits.IsCompatible)
                {
                    return incomingFits;
                }

                CompatibilityResult occupantFits = this.CanOccupyAbilityOrbActionSlot(
                    sourcePartyMember,
                    occupant,
                    incoming);
                if (!occupantFits.IsCompatible)
                {
                    return occupantFits;
                }
            }

            return CompatibilityResult.Compatible();
        }

        internal CompatibilityResult TrySwapOccupiedAbilityOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            bool incomingFromInventory)
        {
            return this.TrySwapOccupiedAbilityOrb(
                destinationPartyMember,
                occupant,
                incoming,
                sourcePartyMember,
                incomingFromInventory,
                -1);
        }

        internal CompatibilityResult TrySwapOccupiedAbilityOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            bool incomingFromInventory,
            int inventorySlotIndex)
        {
            CompatibilityResult canSwap = this.CanSwapOccupiedAbilityOrb(
                destinationPartyMember,
                occupant,
                incoming,
                sourcePartyMember,
                incomingFromInventory);
            if (!canSwap.IsCompatible)
            {
                return canSwap;
            }

            if (incomingFromInventory)
            {
                return this.SwapInventoryAbilityOrbIntoOccupiedSlot(
                    destinationPartyMember,
                    occupant,
                    incoming,
                    inventorySlotIndex);
            }

            return this.SwapEquippedAbilityOrbs(sourcePartyMember, destinationPartyMember, occupant, incoming);
        }

        internal CompatibilityResult TryUnequipAbilityOrb(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            EquippedAbilityOrb equipped = character.FindAbility(abilityOrb);
            if (equipped == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            character.ClearAbilityOrb(abilityOrb);
            if (this.inventory == null)
            {
                this.unequippedAbilityOrbs.Add(equipped.AbilityItem);
                this.abilityOrbPool.Add(abilityOrb);
                this.abilityOrbPool.Sort(CompareItems);
            }

            return CompatibilityResult.Compatible();
        }

        internal CompatibilityResult TryLinkSupport(ICharacterTemplate partyMember, IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            EquippedAbilityOrb equipped = this.EnsureCharacter(partyMember).FindAbility(abilityOrb);
            int slotLimit = this.SupportSlotLimit(abilityOrb);
            int slotIndex = equipped != null ? equipped.FirstEmptySupportOrbSlot(slotLimit) : -1;
            return this.TryLinkSupportAt(partyMember, abilityOrb, supportOrb, slotIndex);
        }

        internal CompatibilityResult TryLinkSupportAt(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            IItemTemplate supportOrb,
            int slotIndex)
        {
            if (!this.IsSupportOrb(supportOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Support Orb.");
            }

            if (!this.HasAvailableSupportOrb(supportOrb))
            {
                return CompatibilityResult.Incompatible(supportOrb.Name + " is already linked.");
            }

            CharacterLoadout character = this.EnsureCharacter(partyMember);
            EquippedAbilityOrb equipped = character.FindAbility(abilityOrb);
            if (equipped == null)
            {
                return CompatibilityResult.Incompatible("Equip an Ability Orb before linking Support Orbs.");
            }

            if (!this.IsAbilityOrb(abilityOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            int slotLimit = this.SupportSlotLimit(abilityOrb);
            if (equipped.OccupiedSupportOrbCount >= slotLimit)
            {
                return CompatibilityResult.Incompatible(abilityOrb.Name + " already has the maximum number of Support Orbs.");
            }

            if (slotIndex < 0 || slotIndex >= slotLimit)
            {
                return CompatibilityResult.Incompatible("That Support Orb Action Slot is not available.");
            }

            if (equipped.SupportOrbAt(slotIndex) != null)
            {
                return CompatibilityResult.Incompatible("That Support Orb Action Slot is occupied.");
            }

            if (supportOrb.SupportUniquePerAbility)
            {
                for (int i = 0; i < equipped.SupportOrbs.Count; i++)
                {
                    IItemTemplate linked = equipped.SupportOrbs[i];
                    if (TemplateIdentity<IItemTemplate>.Same(linked, supportOrb))
                    {
                        return CompatibilityResult.Incompatible(supportOrb.Name + " can only be linked once to an ability.");
                    }
                }
            }

            CompatibilityResult compatibility = SupportCompatibility.Evaluate(
                this.ComposeEquipped(equipped).Runtime,
                supportOrb);
            if (!compatibility.IsCompatible)
            {
                return compatibility;
            }

            CompatibilityResult remaining = this.RejectIfLinkedSupportsFailAfter(equipped, supportOrb);
            if (!remaining.IsCompatible)
            {
                return remaining;
            }

            CompatibilityResult linkResult = equipped.AbilityItem.TryLinkSupport(supportOrb.Create());
            if (!linkResult.IsCompatible)
            {
                return linkResult;
            }

            this.RemoveAvailableSupportOrb(supportOrb);
            equipped.TryPlaceSupportOrb(slotIndex, supportOrb);
            return CompatibilityResult.Compatible();
        }

        internal CompatibilityResult TryMoveSupportOrbToActionSlot(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            IItemTemplate supportOrb,
            int slotIndex)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            EquippedAbilityOrb equipped = character.FindAbility(abilityOrb);
            if (equipped == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            int fromSlotIndex = equipped.SlotIndexOfSupport(supportOrb);
            if (fromSlotIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Support Orb is not linked to this ability.");
            }

            int slotLimit = this.SupportSlotLimit(abilityOrb);
            if (slotIndex < 0 || slotIndex >= slotLimit)
            {
                return CompatibilityResult.Incompatible("That Support Orb Action Slot is not available.");
            }

            if (fromSlotIndex == slotIndex)
            {
                return CompatibilityResult.Compatible();
            }

            if (equipped.SupportOrbAt(slotIndex) != null)
            {
                return CompatibilityResult.Incompatible("That Support Orb Action Slot is occupied.");
            }

            equipped.TryMoveSupportOrb(fromSlotIndex, slotIndex);
            return CompatibilityResult.Compatible();
        }

        internal CompatibilityResult TryMoveSupportOrbToCharacterActionSlot(
            ICharacterTemplate sourcePartyMember,
            IItemTemplate sourceAbilityOrb,
            ICharacterTemplate destinationPartyMember,
            IItemTemplate destinationAbilityOrb,
            IItemTemplate supportOrb,
            int slotIndex)
        {
            if (TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember)
                && TemplateIdentity<IItemTemplate>.Same(sourceAbilityOrb, destinationAbilityOrb))
            {
                return this.TryMoveSupportOrbToActionSlot(
                    sourcePartyMember,
                    sourceAbilityOrb,
                    supportOrb,
                    slotIndex);
            }

            CharacterLoadout source = this.EnsureCharacter(sourcePartyMember);
            EquippedAbilityOrb sourceAbility = source.FindAbility(sourceAbilityOrb);
            if (sourceAbility == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            int sourceSlotIndex = sourceAbility.SlotIndexOfSupport(supportOrb);
            if (sourceSlotIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Support Orb is not linked to this ability.");
            }

            CharacterLoadout destination = this.EnsureCharacter(destinationPartyMember);
            EquippedAbilityOrb destinationAbility = destination.FindAbility(destinationAbilityOrb);
            if (destinationAbility == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            int slotLimit = this.SupportSlotLimit(destinationAbilityOrb);
            if (slotIndex < 0 || slotIndex >= slotLimit)
            {
                return CompatibilityResult.Incompatible("That Support Orb Action Slot is not available.");
            }

            if (destinationAbility.SupportOrbAt(slotIndex) != null)
            {
                return CompatibilityResult.Incompatible("That Support Orb Action Slot is occupied.");
            }

            CompatibilityResult canLink = this.CanSupportOccupyAbility(
                destinationAbilityOrb,
                destinationAbility,
                supportOrb,
                null,
                null);
            if (!canLink.IsCompatible)
            {
                return canLink;
            }

            CompatibilityResult unlinked = sourceAbility.AbilityItem.TryUnlinkSupport(supportOrb, out Item supportItem);
            if (!unlinked.IsCompatible)
            {
                return unlinked;
            }

            sourceAbility.ClearSupportOrb(supportOrb);
            CompatibilityResult linked = destinationAbility.AbilityItem.TryLinkSupport(supportItem);
            if (!linked.IsCompatible)
            {
                sourceAbility.AbilityItem.TryLinkSupport(supportItem);
                sourceAbility.TryPlaceSupportOrb(sourceSlotIndex, supportOrb);
                return linked;
            }

            destinationAbility.TryPlaceSupportOrb(slotIndex, supportOrb);
            return CompatibilityResult.Compatible();
        }

        internal CompatibilityResult CanSwapOccupiedSupportOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate destinationAbilityOrb,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            IItemTemplate sourceAbilityOrb,
            bool incomingFromInventory,
            bool incomingMustBeAvailable = true)
        {
            if (!this.IsSupportOrb(incoming))
            {
                return CompatibilityResult.Incompatible("Unknown Support Orb.");
            }

            if (!this.IsSupportOrb(occupant))
            {
                return CompatibilityResult.Incompatible("That Support Orb Action Slot is empty.");
            }

            bool sameCharacter = sourcePartyMember != null
                && TemplateIdentity<ICharacterTemplate>.Same(destinationPartyMember, sourcePartyMember);
            if (sameCharacter && TemplateIdentity<IItemTemplate>.Same(incoming, occupant))
            {
                return CompatibilityResult.Incompatible("That Support Orb is already in this Action Slot.");
            }

            CharacterLoadout destination = this.EnsureCharacter(destinationPartyMember);
            EquippedAbilityOrb destinationAbility = destination.FindAbility(destinationAbilityOrb);
            if (destinationAbility == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            if (!this.Contains(destinationAbility.SupportOrbs, occupant))
            {
                return CompatibilityResult.Incompatible("That Support Orb is not linked to this ability.");
            }

            if (incomingFromInventory)
            {
                if (incomingMustBeAvailable && !this.HasAvailableSupportOrb(incoming))
                {
                    return CompatibilityResult.Incompatible(incoming.Name + " is already linked.");
                }

                ActionSlot destinationSlot = destinationAbility.SupportActionSlot(destinationAbility.SlotIndexOfSupport(occupant));
                if (destinationSlot != null && destinationSlot.IsLocked)
                {
                    return CompatibilityResult.Incompatible("That Action Slot is locked.");
                }

                return this.CanSupportOccupyAbility(destinationAbilityOrb, destinationAbility, incoming, occupant, null);
            }

            if (sourcePartyMember == null || sourceAbilityOrb == null)
            {
                return CompatibilityResult.Incompatible("That Support Orb has no source Action Slot.");
            }

            CharacterLoadout source = this.EnsureCharacter(sourcePartyMember);
            EquippedAbilityOrb sourceAbility = source.FindAbility(sourceAbilityOrb);
            if (sourceAbility == null || !this.Contains(sourceAbility.SupportOrbs, incoming))
            {
                return CompatibilityResult.Incompatible("That Support Orb is not linked to this ability.");
            }

            if (!ActionSlot.CanSwap(
                sourceAbility.SupportActionSlot(sourceAbility.SlotIndexOfSupport(incoming)),
                destinationAbility.SupportActionSlot(destinationAbility.SlotIndexOfSupport(occupant))))
            {
                return CompatibilityResult.Incompatible("Those Action Slots cannot swap.");
            }

            bool sameAbility = TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember)
                && TemplateIdentity<IItemTemplate>.Same(sourceAbilityOrb, destinationAbilityOrb);
            CompatibilityResult incomingFits = this.CanSupportOccupyAbility(
                destinationAbilityOrb,
                destinationAbility,
                incoming,
                occupant,
                sameAbility ? incoming : null);
            if (!incomingFits.IsCompatible)
            {
                return incomingFits;
            }

            return this.CanSupportOccupyAbility(
                sourceAbilityOrb,
                sourceAbility,
                occupant,
                incoming,
                sameAbility ? occupant : null);
        }

        internal CompatibilityResult TrySwapOccupiedSupportOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate destinationAbilityOrb,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            IItemTemplate sourceAbilityOrb,
            bool incomingFromInventory)
        {
            return this.TrySwapOccupiedSupportOrb(
                destinationPartyMember,
                destinationAbilityOrb,
                occupant,
                incoming,
                sourcePartyMember,
                sourceAbilityOrb,
                incomingFromInventory,
                -1);
        }

        internal CompatibilityResult TrySwapOccupiedSupportOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate destinationAbilityOrb,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            IItemTemplate sourceAbilityOrb,
            bool incomingFromInventory,
            int inventorySlotIndex)
        {
            CompatibilityResult canSwap = this.CanSwapOccupiedSupportOrb(
                destinationPartyMember,
                destinationAbilityOrb,
                occupant,
                incoming,
                sourcePartyMember,
                sourceAbilityOrb,
                incomingFromInventory);
            if (!canSwap.IsCompatible)
            {
                return canSwap;
            }

            if (incomingFromInventory)
            {
                return this.SwapInventorySupportOrbIntoOccupiedSlot(
                    destinationPartyMember,
                    destinationAbilityOrb,
                    occupant,
                    incoming,
                    inventorySlotIndex);
            }

            return this.SwapEquippedSupportOrbs(
                sourcePartyMember,
                destinationPartyMember,
                destinationAbilityOrb,
                occupant,
                sourceAbilityOrb,
                incoming);
        }

        internal CompatibilityResult TryUnlinkSupport(ICharacterTemplate partyMember, IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            EquippedAbilityOrb equipped = character.FindAbility(abilityOrb);
            if (equipped == null || !this.Contains(equipped.SupportOrbs, supportOrb))
            {
                return CompatibilityResult.Incompatible("That Support Orb is not linked to this ability.");
            }

            CompatibilityResult unlinked = equipped.AbilityItem.TryUnlinkSupport(supportOrb, out _);
            if (!unlinked.IsCompatible)
            {
                return unlinked;
            }

            equipped.ClearSupportOrb(supportOrb);
            if (this.inventory == null)
            {
                this.supportOrbPool.Add(supportOrb);
                this.supportOrbPool.Sort(CompareItems);
            }

            return CompatibilityResult.Compatible();
        }

        internal CompatibilityResult PreviewLink(IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            if (!this.IsAbilityOrb(abilityOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (!this.IsSupportOrb(supportOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Support Orb.");
            }

            return SupportCompatibility.Evaluate(abilityOrb.GrantedAbility, supportOrb);
        }

        internal CompatibilityResult PreviewLink(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            IItemTemplate supportOrb)
        {
            if (!this.IsAbilityOrb(abilityOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (!this.IsSupportOrb(supportOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Support Orb.");
            }

            EquippedAbilityOrb equipped = partyMember != null
                ? this.EnsureCharacter(partyMember).FindAbility(abilityOrb)
                : null;
            if (equipped == null)
            {
                return SupportCompatibility.Evaluate(abilityOrb.GrantedAbility, supportOrb);
            }

            CompatibilityResult compatibility = SupportCompatibility.Evaluate(
                this.ComposeEquipped(equipped).Runtime,
                supportOrb);
            if (!compatibility.IsCompatible)
            {
                return compatibility;
            }

            return this.RejectIfLinkedSupportsFailAfter(equipped, supportOrb);
        }

        internal ModifiedAbility Compose(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            EquippedAbilityOrb equipped = this.EnsureCharacter(partyMember).FindAbility(abilityOrb);
            if (equipped == null)
            {
                throw new InvalidOperationException("Ability Orb is not assigned: " + (abilityOrb != null ? abilityOrb.Id : string.Empty));
            }

            return this.ComposeEquipped(equipped);
        }

        internal List<ModifiedAbility> ComposeCharacter(ICharacterTemplate partyMember)
        {
            var result = new List<ModifiedAbility>();
            foreach (EquippedAbilityOrb equipped in this.EnsureCharacter(partyMember).AbilityOrbs)
            {
                result.Add(this.ComposeEquipped(equipped));
            }

            return result;
        }

        internal List<Ability> LoadoutAbilities(ICharacterTemplate partyMember)
        {
            var abilities = new List<Ability>();
            foreach (ModifiedAbility modified in this.ComposeCharacter(partyMember))
            {
                abilities.Add(modified.Runtime);
            }

            return abilities;
        }

        private IEnumerable<CharacterLoadout> KnownLoadouts()
        {
            return this.boundLoadouts.Values;
        }

        private CompatibilityResult CanPlaceAbilityOrb(CharacterLoadout character, Item abilityItem, int slotIndex)
        {
            if (abilityItem == null)
            {
                return CompatibilityResult.Incompatible("No ability item is selected.");
            }

            if (abilityItem.Kind != ItemKind.AbilityOrb)
            {
                return CompatibilityResult.Incompatible(abilityItem.Name + " does not grant an ability.");
            }

            if (abilityItem.GrantedAbility == null)
            {
                return CompatibilityResult.Incompatible(abilityItem.Name + " has no granted ability.");
            }

            if (character.FindAbility(abilityItem.Template) != null)
            {
                return CompatibilityResult.Incompatible(abilityItem.Name + " is already granted.");
            }

            if (character.OccupiedAbilityOrbCount >= MaxAbilityOrbsPerCharacter)
            {
                return CompatibilityResult.Incompatible("This character already has " + MaxAbilityOrbsPerCharacter + " Ability Orbs.");
            }

            if (slotIndex < 0 || slotIndex >= MaxAbilityOrbsPerCharacter)
            {
                return CompatibilityResult.Incompatible("That Ability Orb Action Slot is not available.");
            }

            if (character.AbilityOrbAt(slotIndex) != null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb Action Slot is occupied.");
            }

            return CompatibilityResult.Compatible();
        }

        private CompatibilityResult CanOccupyAbilityOrbActionSlot(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb)
        {
            if (!this.IsAbilityOrb(abilityOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (abilityOrb.GrantedAbility == null)
            {
                return CompatibilityResult.Incompatible(abilityOrb.Name + " has no granted ability.");
            }

            return this.CanOccupyAbilityOrbActionSlot(partyMember, abilityOrb, null);
        }

        private CompatibilityResult CanOccupyAbilityOrbActionSlot(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            IItemTemplate leavingAbilityOrb)
        {
            if (!this.IsAbilityOrb(abilityOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (abilityOrb.GrantedAbility == null)
            {
                return CompatibilityResult.Incompatible(abilityOrb.Name + " has no granted ability.");
            }

            CharacterLoadout character = this.EnsureCharacter(partyMember);
            EquippedAbilityOrb found = character.FindAbility(abilityOrb);
            if (found != null
                && (leavingAbilityOrb == null
                    || !TemplateIdentity<IItemTemplate>.Same(found.AbilityOrb, leavingAbilityOrb)))
            {
                return CompatibilityResult.Incompatible(abilityOrb.Name + " is already equipped.");
            }

            return CompatibilityResult.Compatible();
        }

        private CompatibilityResult CanOccupyInventory(IItemTemplate abilityOrb)
        {
            if (!this.IsAbilityOrb(abilityOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            return CompatibilityResult.Compatible();
        }

        private CompatibilityResult CanSupportOccupyAbility(
            IItemTemplate abilityOrb,
            EquippedAbilityOrb equipped,
            IItemTemplate supportOrb,
            IItemTemplate leavingSupportOrb,
            IItemTemplate movingSupportOrb)
        {
            if (!this.IsAbilityOrb(abilityOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            CompatibilityResult compatibility = this.EvaluateSupportAgainstEquippedAbility(
                abilityOrb,
                equipped,
                supportOrb,
                leavingSupportOrb);
            if (!compatibility.IsCompatible)
            {
                return compatibility;
            }

            if (supportOrb.SupportUniquePerAbility)
            {
                for (int i = 0; i < equipped.SupportOrbs.Count; i++)
                {
                    IItemTemplate linked = equipped.SupportOrbs[i];
                    if (!TemplateIdentity<IItemTemplate>.Same(linked, supportOrb))
                    {
                        continue;
                    }

                    if (leavingSupportOrb != null && TemplateIdentity<IItemTemplate>.Same(linked, leavingSupportOrb))
                    {
                        continue;
                    }

                    if (movingSupportOrb != null && TemplateIdentity<IItemTemplate>.Same(linked, movingSupportOrb))
                    {
                        continue;
                    }

                    return CompatibilityResult.Incompatible(supportOrb.Name + " can only be linked once to an ability.");
                }
            }

            return this.RejectIfLinkedSupportsFailAfter(
                equipped,
                this.RemainingSupports(equipped, leavingSupportOrb, movingSupportOrb),
                supportOrb);
        }

        private List<IItemTemplate> RemainingSupports(
            EquippedAbilityOrb equipped,
            IItemTemplate leavingSupportOrb)
        {
            return this.RemainingSupports(equipped, leavingSupportOrb, null);
        }

        private List<IItemTemplate> RemainingSupports(
            EquippedAbilityOrb equipped,
            IItemTemplate leavingSupportOrb,
            IItemTemplate movingSupportOrb)
        {
            var remaining = new List<IItemTemplate>();
            bool skippedLeaving = false;
            bool skippedMoving = false;
            for (int i = 0; i < equipped.SupportOrbs.Count; i++)
            {
                IItemTemplate linked = equipped.SupportOrbs[i];
                if (!skippedLeaving
                    && leavingSupportOrb != null
                    && TemplateIdentity<IItemTemplate>.Same(linked, leavingSupportOrb))
                {
                    skippedLeaving = true;
                    continue;
                }

                if (!skippedMoving
                    && movingSupportOrb != null
                    && TemplateIdentity<IItemTemplate>.Same(linked, movingSupportOrb))
                {
                    skippedMoving = true;
                    continue;
                }

                remaining.Add(linked);
            }

            return remaining;
        }

        private CompatibilityResult EvaluateSupportAgainstEquippedAbility(
            IItemTemplate abilityOrb,
            EquippedAbilityOrb equipped,
            IItemTemplate supportOrb,
            IItemTemplate leavingSupportOrb)
        {
            var remaining = new List<IItemTemplate>();
            bool skippedLeaving = false;
            for (int i = 0; i < equipped.SupportOrbs.Count; i++)
            {
                IItemTemplate linked = equipped.SupportOrbs[i];
                if (!skippedLeaving
                    && leavingSupportOrb != null
                    && TemplateIdentity<IItemTemplate>.Same(linked, leavingSupportOrb))
                {
                    skippedLeaving = true;
                    continue;
                }

                remaining.Add(linked);
            }

            ModifiedAbility composed = new AbilityComposer().Compose(abilityOrb.GrantedAbility, remaining);
            return SupportCompatibility.Evaluate(composed.Runtime, supportOrb);
        }

        private CompatibilityResult RejectIfLinkedSupportsFailAfter(
            EquippedAbilityOrb equipped,
            IItemTemplate incoming)
        {
            return this.RejectIfLinkedSupportsFailAfter(
                equipped,
                this.RemainingSupports(equipped, null),
                incoming);
        }

        private CompatibilityResult RejectIfLinkedSupportsFailAfter(
            EquippedAbilityOrb equipped,
            IReadOnlyList<IItemTemplate> remainingLinked,
            IItemTemplate incoming)
        {
            var next = new List<IItemTemplate>();
            for (int i = 0; i < remainingLinked.Count; i++)
            {
                next.Add(remainingLinked[i]);
            }

            next.Add(incoming);
            IAbilityTemplate definition = equipped.AbilityItem != null && equipped.AbilityItem.GrantedAbility != null
                ? equipped.AbilityItem.GrantedAbility
                : equipped.AbilityOrb.GrantedAbility;
            ModifiedAbility composed = this.composer.Compose(definition, next);
            for (int i = 0; i < remainingLinked.Count; i++)
            {
                CompatibilityResult linked = SupportCompatibility.Evaluate(
                    composed.Runtime,
                    remainingLinked[i]);
                if (!linked.IsCompatible)
                {
                    return linked;
                }
            }

            return CompatibilityResult.Compatible();
        }

        private CompatibilityResult SwapInventorySupportOrbIntoOccupiedSlot(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            IItemTemplate occupant,
            IItemTemplate incoming,
            int inventorySlotIndex)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            EquippedAbilityOrb equipped = character.FindAbility(abilityOrb);
            if (equipped == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            int occupantIndex = equipped.SlotIndexOfSupport(occupant);
            if (occupantIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Support Orb is not linked to this ability.");
            }

            Item incomingItem = incoming.Create();
            if (inventorySlotIndex >= 0 && this.inventory != null)
            {
                incomingItem = this.inventory.ItemAt(inventorySlotIndex);
                if (incomingItem == null
                    || !TemplateIdentity<IItemTemplate>.Same(incomingItem.Template, incoming))
                {
                    return CompatibilityResult.Incompatible(incoming.Name + " is not available in the Inventory.");
                }
            }

            CompatibilityResult unlinked = equipped.AbilityItem.TryUnlinkSupport(occupant, out Item occupantItem);
            if (!unlinked.IsCompatible)
            {
                return unlinked;
            }

            CompatibilityResult linked = equipped.AbilityItem.TryLinkSupport(incomingItem);
            if (!linked.IsCompatible)
            {
                equipped.AbilityItem.TryLinkSupport(occupantItem);
                return linked;
            }

            equipped.TryReplaceSupportOrb(occupantIndex, incoming);
            if (this.inventory == null)
            {
                this.Remove(this.supportOrbPool, incoming);
                this.supportOrbPool.Add(occupant);
                this.supportOrbPool.Sort(CompareItems);
            }

            return CompatibilityResult.Compatible();
        }

        private CompatibilityResult SwapEquippedSupportOrbs(
            ICharacterTemplate sourcePartyMember,
            ICharacterTemplate destinationPartyMember,
            IItemTemplate destinationAbilityOrb,
            IItemTemplate occupant,
            IItemTemplate sourceAbilityOrb,
            IItemTemplate incoming)
        {
            CharacterLoadout source = this.EnsureCharacter(sourcePartyMember);
            CharacterLoadout destination = this.EnsureCharacter(destinationPartyMember);
            EquippedAbilityOrb destinationAbility = destination.FindAbility(destinationAbilityOrb);
            EquippedAbilityOrb sourceAbility = source.FindAbility(sourceAbilityOrb);
            if (destinationAbility == null || sourceAbility == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            int destinationIndex = destinationAbility.SlotIndexOfSupport(occupant);
            int sourceIndex = sourceAbility.SlotIndexOfSupport(incoming);
            if (destinationIndex < 0 || sourceIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Support Orb is not linked to this ability.");
            }

            if (TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember)
                && TemplateIdentity<IItemTemplate>.Same(destinationAbilityOrb, sourceAbilityOrb))
            {
                destinationAbility.TrySwapSupportOrbs(sourceIndex, destinationIndex);
                return CompatibilityResult.Compatible();
            }

            CompatibilityResult unlinkedIncoming = sourceAbility.AbilityItem.TryUnlinkSupport(incoming, out Item incomingItem);
            if (!unlinkedIncoming.IsCompatible)
            {
                return unlinkedIncoming;
            }

            CompatibilityResult unlinkedOccupant = destinationAbility.AbilityItem.TryUnlinkSupport(occupant, out Item occupantItem);
            if (!unlinkedOccupant.IsCompatible)
            {
                sourceAbility.AbilityItem.TryLinkSupport(incomingItem);
                return unlinkedOccupant;
            }

            CompatibilityResult linkedIncoming = destinationAbility.AbilityItem.TryLinkSupport(incomingItem);
            if (!linkedIncoming.IsCompatible)
            {
                sourceAbility.AbilityItem.TryLinkSupport(incomingItem);
                destinationAbility.AbilityItem.TryLinkSupport(occupantItem);
                return linkedIncoming;
            }

            CompatibilityResult linkedOccupant = sourceAbility.AbilityItem.TryLinkSupport(occupantItem);
            if (!linkedOccupant.IsCompatible)
            {
                destinationAbility.AbilityItem.TryUnlinkSupport(incoming, out _);
                sourceAbility.AbilityItem.TryLinkSupport(incomingItem);
                destinationAbility.AbilityItem.TryLinkSupport(occupantItem);
                return linkedOccupant;
            }

            sourceAbility.ClearSupportOrb(incoming);
            destinationAbility.TryReplaceSupportOrb(destinationIndex, incoming);
            sourceAbility.TryPlaceSupportOrb(sourceIndex, occupant);
            return CompatibilityResult.Compatible();
        }

        private CompatibilityResult SwapEquippedAbilityOrbs(
            ICharacterTemplate sourcePartyMember,
            ICharacterTemplate destinationPartyMember,
            IItemTemplate occupant,
            IItemTemplate incoming)
        {
            if (TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember))
            {
                CharacterLoadout character = this.EnsureCharacter(destinationPartyMember);
                int firstIndex = character.IndexOfAbility(occupant);
                int secondIndex = character.IndexOfAbility(incoming);
                if (firstIndex < 0 || secondIndex < 0)
                {
                    return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
                }

                character.TrySwapAbilityOrbs(firstIndex, secondIndex);
                return CompatibilityResult.Compatible();
            }

            CharacterLoadout source = this.EnsureCharacter(sourcePartyMember);
            CharacterLoadout destination = this.EnsureCharacter(destinationPartyMember);
            int sourceIndex = source.IndexOfAbility(incoming);
            int destinationIndex = destination.IndexOfAbility(occupant);
            EquippedAbilityOrb incomingEquipped = source.FindAbility(incoming);
            EquippedAbilityOrb occupantEquipped = destination.FindAbility(occupant);
            if (sourceIndex < 0 || destinationIndex < 0 || incomingEquipped == null || occupantEquipped == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            source.ClearAbilityOrb(incoming);
            destination.ClearAbilityOrb(occupant);
            if (!destination.TryPlaceAbilityOrb(destinationIndex, incomingEquipped)
                || !source.TryPlaceAbilityOrb(sourceIndex, occupantEquipped))
            {
                destination.ClearAbilityOrb(incoming);
                source.ClearAbilityOrb(occupant);
                source.TryPlaceAbilityOrb(sourceIndex, incomingEquipped);
                destination.TryPlaceAbilityOrb(destinationIndex, occupantEquipped);
                return CompatibilityResult.Incompatible("That Ability Orb Action Slot is occupied.");
            }

            return CompatibilityResult.Compatible();
        }

        private CompatibilityResult SwapInventoryAbilityOrbIntoOccupiedSlot(
            ICharacterTemplate partyMember,
            IItemTemplate occupant,
            IItemTemplate incoming,
            int inventorySlotIndex)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            int occupantIndex = character.IndexOfAbility(occupant);
            EquippedAbilityOrb occupantEquipped = character.AbilityOrbAt(occupantIndex);
            if (occupantIndex < 0 || occupantEquipped == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            Item incomingItem;
            if (inventorySlotIndex >= 0 && this.inventory != null)
            {
                incomingItem = this.inventory.ItemAt(inventorySlotIndex);
                if (incomingItem == null
                    || !TemplateIdentity<IItemTemplate>.Same(incomingItem.Template, incoming))
                {
                    return CompatibilityResult.Incompatible(incoming.Name + " is not available in the Inventory.");
                }
            }
            else
            {
                incomingItem = this.inventory != null
                    ? this.FindUnequippedAbilityOrb(incoming)
                    : this.TakeMatchingAbilityOrb(this.unequippedAbilityOrbs, incoming);
            }

            if (incomingItem == null)
            {
                return CompatibilityResult.Incompatible(incoming.Name + " is already equipped.");
            }

            if (incomingItem.GrantedAbility == null)
            {
                if (this.inventory == null)
                {
                    this.unequippedAbilityOrbs.Add(incomingItem);
                }

                return CompatibilityResult.Incompatible(incoming.Name + " has no granted ability.");
            }

            if (character.FindAbility(incoming) != null
                && !TemplateIdentity<IItemTemplate>.Same(incoming, occupant))
            {
                if (this.inventory == null)
                {
                    this.unequippedAbilityOrbs.Add(incomingItem);
                }

                return CompatibilityResult.Incompatible(incoming.Name + " is already granted.");
            }

            character.TryReplaceAbilityOrb(occupantIndex, this.CreateEquippedAbilityOrb(incomingItem));
            if (this.inventory == null)
            {
                this.Remove(this.abilityOrbPool, incoming);
                this.unequippedAbilityOrbs.Add(occupantEquipped.AbilityItem);
                this.abilityOrbPool.Add(occupant);
                this.abilityOrbPool.Sort(CompareItems);
            }

            return CompatibilityResult.Compatible();
        }

        private ModifiedAbility ComposeEquipped(EquippedAbilityOrb equipped)
        {
            Item abilityItem = equipped.AbilityItem;
            IAbilityTemplate definition = abilityItem != null && abilityItem.GrantedAbility != null
                ? abilityItem.GrantedAbility
                : equipped.AbilityOrb.GrantedAbility;
            var supports = new List<IItemTemplate>();
            if (abilityItem != null)
            {
                for (int i = 0; i < abilityItem.LinkedSupports.Count; i++)
                {
                    supports.Add(abilityItem.LinkedSupports[i].Template);
                }
            }
            else
            {
                for (int i = 0; i < equipped.SupportOrbs.Count; i++)
                {
                    supports.Add(equipped.SupportOrbs[i]);
                }
            }

            return this.composer.Compose(definition, supports);
        }

        private Item FindAbilityItem(IItemTemplate abilityOrb)
        {
            foreach (CharacterLoadout loadout in this.KnownLoadouts())
            {
                Item abilityItem = loadout.FindAbilityItem(abilityOrb);
                if (abilityItem != null)
                {
                    return abilityItem;
                }
            }

            return null;
        }

        private Item FindUnequippedAbilityOrb(IItemTemplate abilityOrb)
        {
            IReadOnlyList<Item> abilityOrbs = this.UnequippedAbilityOrbItems();
            for (int i = 0; i < abilityOrbs.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(abilityOrbs[i].Template, abilityOrb))
                {
                    return abilityOrbs[i];
                }
            }

            return null;
        }

        private IReadOnlyList<Item> UnequippedAbilityOrbItems()
        {
            if (this.inventory != null)
            {
                return this.inventory.OccupiedAbilityOrbs();
            }

            return this.unequippedAbilityOrbs;
        }

        private bool HasAvailableAbilityOrb(IItemTemplate abilityOrb)
        {
            if (this.inventory != null)
            {
                return this.inventory.Contains(abilityOrb);
            }

            return this.Contains(this.abilityOrbPool, abilityOrb);
        }

        private bool HasAvailableSupportOrb(IItemTemplate supportOrb)
        {
            if (this.inventory != null)
            {
                return this.inventory.Contains(supportOrb);
            }

            return this.Contains(this.supportOrbPool, supportOrb);
        }

        private void RemoveAvailableAbilityOrb(IItemTemplate abilityOrb)
        {
            if (this.inventory != null)
            {
                return;
            }

            this.Remove(this.abilityOrbPool, abilityOrb);
        }

        private void RemoveAvailableSupportOrb(IItemTemplate supportOrb)
        {
            if (this.inventory != null)
            {
                return;
            }

            this.Remove(this.supportOrbPool, supportOrb);
        }

        private Item TakeMatchingAbilityOrb(List<Item> abilityOrbs, IItemTemplate abilityOrb)
        {
            if (abilityOrbs == null || abilityOrb == null)
            {
                return null;
            }

            for (int i = 0; i < abilityOrbs.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(abilityOrbs[i].Template, abilityOrb))
                {
                    Item match = abilityOrbs[i];
                    abilityOrbs.RemoveAt(i);
                    return match;
                }
            }

            return null;
        }

        private EquippedAbilityOrb CreateEquippedAbilityOrb(Item abilityItem)
        {
            var equipped = new EquippedAbilityOrb(abilityItem);
            this.CopyLinkedSupports(equipped, abilityItem);
            return equipped;
        }

        private void CopyLinkedSupports(EquippedAbilityOrb equipped, Item abilityItem)
        {
            if (equipped == null)
            {
                return;
            }

            while (equipped.SupportOrbs.Count > 0)
            {
                equipped.ClearSupportOrb(equipped.SupportOrbs[0]);
            }

            if (abilityItem == null)
            {
                return;
            }

            int slotLimit = this.SupportSlotLimit(equipped.AbilityOrb);
            for (int i = 0; i < abilityItem.LinkedSupports.Count; i++)
            {
                int slotIndex = equipped.FirstEmptySupportOrbSlot(slotLimit);
                if (slotIndex < 0)
                {
                    break;
                }

                equipped.TryPlaceSupportOrb(slotIndex, abilityItem.LinkedSupports[i].Template);
            }
        }

        private bool AbilityItemsContainSupport(IReadOnlyList<Item> abilityItems, IItemTemplate supportOrb)
        {
            for (int i = 0; i < abilityItems.Count; i++)
            {
                Item abilityItem = abilityItems[i];
                if (abilityItem == null)
                {
                    continue;
                }

                for (int s = 0; s < abilityItem.LinkedSupports.Count; s++)
                {
                    if (TemplateIdentity<IItemTemplate>.Same(abilityItem.LinkedSupports[s].Template, supportOrb))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private int SupportSlotLimit(IItemTemplate abilityOrb)
        {
            if (abilityOrb == null)
            {
                return 0;
            }

            return Math.Min(MaxSupportOrbsPerAbility, abilityOrb.MaxLinkedSupportOrbs);
        }

        private bool IsAbilityOrb(IItemTemplate orb)
        {
            return orb != null && orb.Kind == ItemKind.AbilityOrb && this.catalog.Contains(orb);
        }

        private bool IsSupportOrb(IItemTemplate support)
        {
            return support != null && support.Kind == ItemKind.SupportOrb && this.catalog.Contains(support);
        }

        private bool Contains(IReadOnlyList<IItemTemplate> items, IItemTemplate item)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(items[i], item))
                {
                    return true;
                }
            }

            return false;
        }

        private void Remove(IList<IItemTemplate> items, IItemTemplate item)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(items[i], item))
                {
                    items.RemoveAt(i);
                    return;
                }
            }
        }

        private void AddPoolItems(List<IItemTemplate> pool, IReadOnlyList<IItemTemplate> items)
        {
            if (items == null)
            {
                return;
            }

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null)
                {
                    pool.Add(items[i]);
                }
            }
        }

        private static int CompareItems(IItemTemplate left, IItemTemplate right)
        {
            string leftId = left != null ? left.Id : string.Empty;
            string rightId = right != null ? right.Id : string.Empty;
            return string.CompareOrdinal(leftId, rightId);
        }
    }
}
