using System;
using System.Collections.Generic;
using Tactics.Runtime.Application.Adventure;
using Tactics.Runtime.Application.Town;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party.Orbs;
using AdventureOuting = Tactics.Runtime.Application.Adventure.Adventure;
using ApplicationTown = Tactics.Runtime.Application.Town.Town;
using DomainTown = Tactics.Runtime.Domain.Town.Town;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Application.Session
{
    /// <summary>
    /// Owns the current Adventure. Town is a referenced module, not owned solely here.
    /// </summary>
    public sealed class GameSession
    {
        private readonly GameCatalog catalog;
        private readonly CombatRandom random;

        public GameSession(GameCatalog catalog, CombatRandom random)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            this.Party = Party.CreateEmpty(this.catalog);
            this.Town = new ApplicationTown(new DomainTown(this.catalog, this.random));
            this.FillStartingStash();
            this.Town.BeginRecruiting(this.Party);
            this.Adventure = this.CreateAdventure();
        }

        public AdventureOuting Adventure { get; private set; }

        public Party Party { get; }

        public ApplicationTown Town { get; }

        public GameCatalog Catalog => this.catalog;

        public bool CanReachStash => this.Adventure == null || !this.Adventure.IsStarted;

        public bool IsAwaitingOutfit => this.Adventure != null && this.Adventure.IsAwaitingOutfit;

        public bool IsAtCampsite => this.Adventure != null && this.Adventure.CurrentCampsite != null;

        public bool IsAtOutset => this.Adventure != null && this.Adventure.IsAtOutset;

        public bool IsCombatEncounterInProgress => this.Adventure != null && this.Adventure.CurrentCombat != null;

        public int OutfitHealth(ICharacterTemplate partyMember)
        {
            return this.Adventure.OutfitHealth(partyMember);
        }

        public int OutfitMana(ICharacterTemplate partyMember)
        {
            return this.Adventure.OutfitMana(partyMember);
        }

        public event Action TownRequested;

        public event Action PrepareRequested;

        public event Action AdventureChanged;

        public event Action<Summary> SummaryRequested;

        public void EnterTown()
        {
            this.Town.Enter();
            this.TownRequested?.Invoke();
        }

        public void OpenPrepare()
        {
            this.PrepareRequested?.Invoke();
        }

        public IReadOnlyList<Tactics.Runtime.Domain.Town.RecruitOffer> ListRecruits()
        {
            return this.Town.ListRecruits();
        }

        public CompatibilityResult TryRecruit(ICharacterTemplate recruit)
        {
            return this.Town.TryRecruit(this.Party, recruit);
        }

        public CompatibilityResult TryTakeFromStash(IItemTemplate item)
        {
            if (!this.CanReachStash)
            {
                return CompatibilityResult.Incompatible("The Stash is unreachable until Town.");
            }

            if (item == null || this.Town.Stash.Count(item) <= 0)
            {
                return CompatibilityResult.Incompatible("That Item is not in the Stash.");
            }

            if (item.Kind == ItemKind.AbilityOrb)
            {
                if (!this.Town.Stash.TryTakeAbilityOrb(item, out Item abilityItem))
                {
                    return CompatibilityResult.Incompatible("That Item is not in the Stash.");
                }

                CompatibilityResult addedAbilityOrb = this.Party.TryAddAbilityOrbItem(abilityItem);
                if (!addedAbilityOrb.IsCompatible)
                {
                    this.Town.Stash.Add(abilityItem);
                    return addedAbilityOrb;
                }

                return CompatibilityResult.Compatible();
            }

            if (!this.Town.Stash.Remove(item))
            {
                return CompatibilityResult.Incompatible("That Item is not in the Stash.");
            }

            CompatibilityResult added = this.Party.TryAddItem(item);
            if (!added.IsCompatible)
            {
                this.Town.Stash.Add(item);
                return added;
            }

            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryPerformStashDefaultAction(
            ICharacterTemplate partyMember,
            IItemTemplate item,
            IItemTemplate selectedAbilityOrb = null)
        {
            if (item != null && (item.IsConsumable || item.Kind == ItemKind.Consumable))
            {
                if (this.Party.IsInventoryLocked)
                {
                    return CompatibilityResult.Incompatible("The Inventory cannot accept that Item.");
                }

                return this.TryTakeFromStash(item);
            }

            CompatibilityResult taken = this.TryTakeFromStash(item);
            if (!taken.IsCompatible)
            {
                return taken;
            }

            CompatibilityResult placed = this.Party.TryPerformDefaultAction(partyMember, item, true, selectedAbilityOrb);
            if (placed.IsCompatible)
            {
                return placed;
            }

            CompatibilityResult returned = this.TryReturnToStash(item);
            return returned.IsCompatible ? placed : returned;
        }

        public CompatibilityResult TryReturnToStash(IItemTemplate item)
        {
            if (!this.CanReachStash)
            {
                return CompatibilityResult.Incompatible("The Stash is unreachable until Town.");
            }

            if (item != null && item.Kind == ItemKind.AbilityOrb)
            {
                CompatibilityResult taken = this.Party.TryTakeAvailableAbilityOrb(item, out Item abilityItem);
                if (!taken.IsCompatible)
                {
                    return taken;
                }

                this.Town.Stash.Add(abilityItem);
                return CompatibilityResult.Compatible();
            }

            CompatibilityResult returned = this.Party.TryReturnAvailableItem(item);
            if (!returned.IsCompatible)
            {
                return returned;
            }

            this.Town.Stash.Add(item);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryTakeStashItemAt(int slotIndex, out Item item)
        {
            item = null;
            if (!this.CanReachStash)
            {
                return CompatibilityResult.Incompatible("The Stash is unreachable until Town.");
            }

            item = this.Town.Stash.TakeAt(slotIndex);
            if (item == null)
            {
                return CompatibilityResult.Incompatible("That Stash Action Slot is empty.");
            }

            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryPlaceStashItem(Item item, int slotIndex)
        {
            if (!this.CanReachStash)
            {
                return CompatibilityResult.Incompatible("The Stash is unreachable until Town.");
            }

            if (item == null || item.Template == null)
            {
                return CompatibilityResult.Incompatible("Unknown item.");
            }

            if (slotIndex < 0)
            {
                this.Town.Stash.Add(item);
                return CompatibilityResult.Compatible();
            }

            if (!this.Town.Stash.TryPlaceAt(slotIndex, item))
            {
                return CompatibilityResult.Incompatible("That Stash Action Slot cannot take " + item.Name + ".");
            }

            return CompatibilityResult.Compatible();
        }

        /// <summary>
        /// Drops the Stash Item in the named Action Slot onto a Loadout Action Slot.
        /// A failed place returns that Item to the Stash Action Slot it left.
        /// </summary>
        public CompatibilityResult TryDropStashItemOntoLoadout(int stashSlotIndex, LoadoutDropTarget destination)
        {
            if (!this.CanReachStash)
            {
                return CompatibilityResult.Incompatible("The Stash is unreachable until Town.");
            }

            Item item;
            CompatibilityResult taken = this.TryTakeStashItemAt(stashSlotIndex, out item);
            if (!taken.IsCompatible)
            {
                return taken;
            }

            CompatibilityResult added = this.Party.TryAddItemInstance(item);
            if (!added.IsCompatible)
            {
                this.TryPlaceStashItem(item, stashSlotIndex);
                return added;
            }

            int inventorySlotIndex = this.FindInventorySlot(item);
            CompatibilityResult placed = this.TryDropInventoryItemOntoLoadout(inventorySlotIndex, destination);
            if (placed.IsCompatible)
            {
                return placed;
            }

            Item leftover = inventorySlotIndex >= 0 ? this.Party.TakeInventoryItemAt(inventorySlotIndex) : null;
            if (leftover == null)
            {
                leftover = this.TakeInventoryItemByReference(item);
            }

            if (leftover != null)
            {
                this.TryPlaceStashItem(leftover, stashSlotIndex);
            }

            return placed;
        }

        /// <summary>
        /// Drops the Inventory Item in the named Action Slot onto a Loadout Action Slot.
        /// A failed place returns that Item to the Inventory Action Slot it left.
        /// </summary>
        public CompatibilityResult TryDropInventoryItemOntoLoadout(int inventorySlotIndex, LoadoutDropTarget destination)
        {
            if (destination == null || destination.PartyMember == null)
            {
                return CompatibilityResult.Incompatible("That Loadout Action Slot cannot take this Item.");
            }

            Item item = inventorySlotIndex >= 0 ? this.Party.Inventory.ItemAt(inventorySlotIndex) : null;
            if (item == null || item.Template == null)
            {
                return CompatibilityResult.Incompatible("That Inventory Action Slot is empty.");
            }

            CompatibilityResult placed = this.PlaceInventoryItemOntoLoadout(item, inventorySlotIndex, destination);
            if (placed.IsCompatible)
            {
                return placed;
            }

            this.ReturnFailedInventoryLoadoutDrop(item, inventorySlotIndex);
            return placed;
        }

        public void Embark()
        {
            if (this.Adventure.IsOver)
            {
                throw new InvalidOperationException("A finished Adventure cannot Embark.");
            }

            if (this.Party.PartyMembers.Count == 0)
            {
                throw new InvalidOperationException("Recruit a Character before Embark.");
            }

            this.Adventure.Begin();
        }

        public void ChooseDoor(int doorIndex)
        {
            this.Adventure.ChooseDoor(doorIndex);
        }

        public void CompleteCombatEncounter(bool victory)
        {
            this.Adventure.CompleteCombatEncounter(victory);
            this.RememberKilledMembers();
        }

        public void ContinueAfterOutfit()
        {
            this.Adventure.ContinueAfterOutfit();
        }

        public void ContinueAfterRest()
        {
            this.Adventure.ContinueAfterRest();
        }

        public CompatibilityResult TryUseOutfitConsumable(ICharacterTemplate partyMember, IItemTemplate item)
        {
            return this.Adventure.TryUseOutfitConsumable(partyMember, item);
        }

        public void ReturnToTown()
        {
            if (this.Adventure.IsOver)
            {
                this.SettleAdventureInventory();
                this.Party.RestoreFullResources();
                this.Town.AdvanceRecruitsAfterAdventure(this.Party);
                this.UnbindAdventure();
                this.Adventure = this.CreateAdventure();
                this.AdventureChanged?.Invoke();
            }

            this.EnterTown();
        }

        private CompatibilityResult PlaceInventoryItemOntoLoadout(
            Item item,
            int inventorySlotIndex,
            LoadoutDropTarget destination)
        {
            IItemTemplate template = item.Template;
            ICharacterTemplate partyMember = destination.PartyMember;
            CharacterLoadout loadout = this.Party.EnsureCharacter(partyMember);

            if (destination.Kind == LoadoutDropKind.Party)
            {
                return this.PlaceInventoryItemOntoParty(template, inventorySlotIndex, partyMember);
            }

            if (template.Kind == ItemKind.Equipment || destination.Kind == LoadoutDropKind.Equipment)
            {
                if (template.Kind != ItemKind.Equipment)
                {
                    return CompatibilityResult.Incompatible(template.Name + " cannot be equipped.");
                }

                if (destination.Kind != LoadoutDropKind.Equipment)
                {
                    return CompatibilityResult.Incompatible(template.Name + " cannot occupy that Loadout Action Slot.");
                }

                if (template.SlotKind != destination.EquipmentSlot)
                {
                    return CompatibilityResult.Incompatible("That Equipment cannot occupy this Action Slot.");
                }

                return this.Party.TryEquip(partyMember, template, inventorySlotIndex);
            }

            if (template.Kind == ItemKind.PassiveOrb || destination.Kind == LoadoutDropKind.PassiveOrb)
            {
                if (template.Kind != ItemKind.PassiveOrb)
                {
                    return CompatibilityResult.Incompatible(template.Name + " cannot occupy a Passive Orb Action Slot.");
                }

                int slotIndex = destination.SlotIndex;
                Item occupant = slotIndex >= 0 ? loadout.PassiveOrbAt(slotIndex) : null;
                if (occupant != null)
                {
                    return this.Party.TrySwapOccupiedPassiveOrb(
                        partyMember,
                        occupant.Template,
                        template,
                        null,
                        true,
                        inventorySlotIndex);
                }

                return slotIndex >= 0
                    ? this.Party.TryEquipPassiveOrbAt(partyMember, template, slotIndex, inventorySlotIndex)
                    : this.Party.TryEquipPassiveOrb(partyMember, template);
            }

            if (template.Kind == ItemKind.AbilityOrb || destination.Kind == LoadoutDropKind.AbilityOrb)
            {
                if (template.Kind != ItemKind.AbilityOrb)
                {
                    return CompatibilityResult.Incompatible(template.Name + " cannot occupy an Ability Orb Action Slot.");
                }

                int slotIndex = destination.SlotIndex;
                EquippedAbilityOrb occupant = slotIndex >= 0 ? loadout.AbilityOrbAt(slotIndex) : null;
                if (occupant != null)
                {
                    return this.Party.TrySwapOccupiedAbilityOrb(
                        partyMember,
                        occupant.AbilityOrb,
                        template,
                        null,
                        true,
                        inventorySlotIndex);
                }

                return slotIndex >= 0
                    ? this.Party.TryEquipAbilityOrbAt(partyMember, template, slotIndex, inventorySlotIndex)
                    : this.Party.TryEquipAbilityOrb(partyMember, template);
            }

            if (template.Kind == ItemKind.SupportOrb || destination.Kind == LoadoutDropKind.SupportOrb)
            {
                if (template.Kind != ItemKind.SupportOrb)
                {
                    return CompatibilityResult.Incompatible(template.Name + " cannot occupy a Support Orb Action Slot.");
                }

                IItemTemplate abilityOrb = destination.AbilityOrb;
                if (abilityOrb == null)
                {
                    return CompatibilityResult.Incompatible("That Support Orb needs an Ability Orb.");
                }

                EquippedAbilityOrb equipped = loadout.FindAbility(abilityOrb);
                IItemTemplate occupant = equipped != null && destination.SlotIndex >= 0
                    ? equipped.SupportOrbAt(destination.SlotIndex)
                    : null;
                if (occupant != null)
                {
                    return this.Party.TrySwapOccupiedSupportOrb(
                        partyMember,
                        abilityOrb,
                        occupant,
                        template,
                        null,
                        null,
                        true,
                        inventorySlotIndex);
                }

                return destination.SlotIndex >= 0
                    ? this.Party.TryLinkSupportAt(partyMember, abilityOrb, template, destination.SlotIndex, inventorySlotIndex)
                    : this.Party.TryLinkSupport(partyMember, abilityOrb, template);
            }

            return CompatibilityResult.Incompatible(template.Name + " cannot be dropped onto that Loadout Action Slot.");
        }

        private CompatibilityResult PlaceInventoryItemOntoParty(
            IItemTemplate template,
            int inventorySlotIndex,
            ICharacterTemplate partyMember)
        {
            if (template.Kind == ItemKind.Equipment)
            {
                return this.Party.TryEquip(partyMember, template, inventorySlotIndex);
            }

            if (template.Kind == ItemKind.PassiveOrb)
            {
                CharacterLoadout loadout = this.Party.EnsureCharacter(partyMember);
                return this.Party.TryEquipPassiveOrbAt(
                    partyMember,
                    template,
                    loadout.FirstEmptyPassiveOrbSlot(),
                    inventorySlotIndex);
            }

            if (template.Kind == ItemKind.AbilityOrb)
            {
                CharacterLoadout loadout = this.Party.EnsureCharacter(partyMember);
                return this.Party.TryEquipAbilityOrbAt(
                    partyMember,
                    template,
                    loadout.FirstEmptyAbilityOrbSlot(),
                    inventorySlotIndex);
            }

            return CompatibilityResult.Incompatible(template.Name + " cannot be dropped onto that Character.");
        }

        private void ReturnFailedInventoryLoadoutDrop(Item item, int inventorySlotIndex)
        {
            if (item == null || inventorySlotIndex < 0)
            {
                return;
            }

            Item occupant = this.Party.Inventory.ItemAt(inventorySlotIndex);
            if (occupant != null)
            {
                return;
            }

            int currentSlot = this.FindInventorySlot(item);
            if (currentSlot < 0 || currentSlot == inventorySlotIndex)
            {
                return;
            }

            Item leftover = this.Party.TakeInventoryItemAt(currentSlot);
            if (leftover != null)
            {
                this.Party.TryPlaceInventoryItem(leftover, inventorySlotIndex);
            }
        }

        private int FindInventorySlot(Item item)
        {
            if (item == null)
            {
                return -1;
            }

            for (int i = 0; i < this.Party.Inventory.SlotCount; i++)
            {
                if (object.ReferenceEquals(this.Party.Inventory.ItemAt(i), item))
                {
                    return i;
                }
            }

            return -1;
        }

        private Item TakeInventoryItemByReference(Item item)
        {
            int slotIndex = this.FindInventorySlot(item);
            return slotIndex >= 0 ? this.Party.TakeInventoryItemAt(slotIndex) : null;
        }

        private void SettleAdventureInventory()
        {
            bool defeated = this.Adventure.Summary != null && this.Adventure.Summary.IsDefeat;
            if (defeated)
            {
                this.Party.ClearInventory();
                return;
            }

            this.Party.ReturnAdventureItemsTo(this.Town.Stash);
        }

        private void FillStartingStash()
        {
            IReadOnlyList<Tactics.Runtime.Domain.Town.StartingStashItem> startingStash = this.catalog.StartingStash;
            for (int i = 0; i < startingStash.Count; i++)
            {
                Tactics.Runtime.Domain.Town.StartingStashItem entry = startingStash[i];
                if (entry == null || entry.Item == null)
                {
                    continue;
                }

                for (int copy = 0; copy < entry.Count; copy++)
                {
                    this.Town.Stash.Add(entry.Item);
                }
            }
        }

        private AdventureOuting CreateAdventure()
        {
            AdventureOuting adventure = new AdventureOuting(this.catalog, this.random, this.Party);
            adventure.SummaryReady += this.OnSummaryReady;
            return adventure;
        }

        private void UnbindAdventure()
        {
            this.Adventure.SummaryReady -= this.OnSummaryReady;
        }

        private void RememberKilledMembers()
        {
            IReadOnlyList<ICharacterTemplate> killed = this.Party.TakeNewlyKilledMembers();
            for (int i = 0; i < killed.Count; i++)
            {
                this.Town.RememberGone(killed[i]);
            }
        }

        private void OnSummaryReady(Summary summary)
        {
            this.SummaryRequested?.Invoke(summary);
        }
    }
}
