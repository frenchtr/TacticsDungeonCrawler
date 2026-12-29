using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Party.Inventory;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Party.Loadouts;
using Inventory = Tactics.Runtime.Domain.Party.Inventory.Inventory;

namespace Tactics.Runtime.Domain.Party
{
    /// <summary>
    /// Recruited Party members, their Loadouts, and the shared Inventory.
    /// An Item lives in exactly one Container: the Inventory or one Loadout part.
    /// </summary>
    public sealed class Party : IPartyInventory
    {
        public const int MaxPassiveOrbsPerCharacter = 4;
        public const int ActionBarSlotCount = CharacterActionBar.SlotCount;
        public const int MaxPartyMembers = 4;

        private readonly GameCatalog catalog;
        private readonly LoadoutEvaluator evaluator;
        private readonly PartyOrbLoadout orbs;
        private readonly Dictionary<ICharacterTemplate, CharacterLoadout> characters = new Dictionary<ICharacterTemplate, CharacterLoadout>(TemplateIdentity<ICharacterTemplate>.Instance);
        private readonly Dictionary<ICharacterTemplate, CharacterActionBar> actionBars = new Dictionary<ICharacterTemplate, CharacterActionBar>(TemplateIdentity<ICharacterTemplate>.Instance);
        private readonly Dictionary<ICharacterTemplate, int> carriedHealth = new Dictionary<ICharacterTemplate, int>(TemplateIdentity<ICharacterTemplate>.Instance);
        private readonly Dictionary<ICharacterTemplate, int> carriedMana = new Dictionary<ICharacterTemplate, int>(TemplateIdentity<ICharacterTemplate>.Instance);
        private readonly Dictionary<ICharacterTemplate, int> maximumManaOverrides = new Dictionary<ICharacterTemplate, int>(TemplateIdentity<ICharacterTemplate>.Instance);
        private readonly List<ICharacterTemplate> partyMembers;
        private readonly List<ICharacterTemplate> newlyKilledMembers = new List<ICharacterTemplate>();
        private readonly LoadoutDefaultAction defaultAction;

        public Tactics.Runtime.Domain.Party.Inventory.Inventory Inventory { get; }

        public Container InventoryContainer => this.Inventory.Container;

        public bool IsInventoryLocked => this.Inventory.Container.IsLocked;
        public IReadOnlyList<IItemTemplate> EquipmentPool => this.ReadInventoryPool(false, ItemKind.Equipment, ItemKind.Consumable);
        public IReadOnlyList<IItemTemplate> PassiveOrbPool => this.ReadInventoryPool(false, ItemKind.PassiveOrb);
        public IReadOnlyList<IItemTemplate> AbilityOrbPool => this.ReadInventoryPool(true, ItemKind.AbilityOrb);
        public IReadOnlyList<IItemTemplate> SupportOrbPool => this.ReadInventoryPool(true, ItemKind.SupportOrb);
        public IReadOnlyList<ICharacterTemplate> PartyMembers => this.partyMembers;

        /// <summary>
        /// The 12 Action Bar Action Slots for a Character. Syncs shortcuts first.
        /// </summary>
        public IReadOnlyList<ActionBarShortcut> ActionBarSlots(ICharacterTemplate partyMember)
        {
            CharacterActionBar actionBar = this.EnsureActionBar(partyMember);
            this.SyncActionBar(partyMember, actionBar);
            return actionBar.Slots;
        }

        /// <summary>
        /// Action Bar Ability shortcuts for a Character, packed in Action Slot order.
        /// Empty Action Slots are omitted. Duplicates stay.
        /// </summary>
        public IReadOnlyList<IAbilityTemplate> ActionBarAbilities(ICharacterTemplate partyMember)
        {
            IReadOnlyList<ActionBarShortcut> slots = this.ActionBarSlots(partyMember);
            var abilities = new List<IAbilityTemplate>();
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && slots[i].Ability != null)
                {
                    abilities.Add(slots[i].Ability);
                }
            }

            return abilities;
        }

        /// <summary>
        /// Action Bar Consumable shortcuts for a Character, packed in Action Slot order.
        /// Empty Action Slots are omitted. Duplicates stay. The Items stay in the Inventory.
        /// </summary>
        public IReadOnlyList<IItemTemplate> ActionBarItems(ICharacterTemplate partyMember)
        {
            IReadOnlyList<ActionBarShortcut> slots = this.ActionBarSlots(partyMember);
            var items = new List<IItemTemplate>();
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && slots[i].Consumable != null)
                {
                    items.Add(slots[i].Consumable);
                }
            }

            return items;
        }

        public Party(GameCatalog catalog)
            : this(catalog, ResolveStartingPartyMembers(catalog))
        {
        }

        private Party(GameCatalog catalog, IReadOnlyList<ICharacterTemplate> partyMembers)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.evaluator = new LoadoutEvaluator(this.catalog);
            this.Inventory = new Tactics.Runtime.Domain.Party.Inventory.Inventory();
            this.orbs = new PartyOrbLoadout(this.catalog, this.EnsureCharacter, this.Inventory);
            this.partyMembers = new List<ICharacterTemplate>(partyMembers ?? Array.Empty<ICharacterTemplate>());
            this.defaultAction = new LoadoutDefaultAction(this);
        }

        /// <summary>
        /// Catalog Party used by tests and fallback Combat: Rowan, Sera, Nyx, and Alden.
        /// </summary>
        public static Party CreateStartingParty(GameCatalog catalog)
        {
            var loadout = new Party(catalog, ResolveStartingPartyMembers(catalog));
            IReadOnlyList<ICharacterTemplate> partyMembers = loadout.PartyMembers;
            for (int i = 0; i < partyMembers.Count; i++)
            {
                loadout.EnsureCharacter(partyMembers[i]);
            }

            return loadout;
        }

        /// <summary>
        /// Empty Party. A new game fills it from the Recruit pool.
        /// </summary>
        public static Party CreateEmpty(GameCatalog catalog)
        {
            return new Party(catalog, Array.Empty<ICharacterTemplate>());
        }

        /// <summary>
        /// Remembers current Health after a Skirmish. Zero Health is Killed.
        /// Armor is not carried; each Combat refills it.
        /// </summary>
        public void RecordCarriedHealth(ICharacterTemplate partyMember, int health)
        {
            if (partyMember == null)
            {
                throw new ArgumentNullException(nameof(partyMember));
            }

            this.carriedHealth[partyMember] = health < 0 ? 0 : health;
        }

        public bool TryGetCarriedHealth(ICharacterTemplate partyMember, out int health)
        {
            health = 0;
            if (partyMember == null)
            {
                return false;
            }

            return this.carriedHealth.TryGetValue(partyMember, out health);
        }

        /// <summary>
        /// Remembers current Mana after a Skirmish. Mana carries like Health.
        /// </summary>
        public void RecordCarriedMana(ICharacterTemplate partyMember, int mana)
        {
            if (partyMember == null)
            {
                throw new ArgumentNullException(nameof(partyMember));
            }

            this.carriedMana[partyMember] = mana < 0 ? 0 : mana;
        }

        public bool TryGetCarriedMana(ICharacterTemplate partyMember, out int mana)
        {
            mana = 0;
            if (partyMember == null)
            {
                return false;
            }

            return this.carriedMana.TryGetValue(partyMember, out mana);
        }

        /// <summary>
        /// Clamps carried Mana to the evaluated Loadout maximum. A rise leaves current Mana where it is.
        /// </summary>
        public void ClampCarriedMana(ICharacterTemplate partyMember)
        {
            if (partyMember == null)
            {
                throw new ArgumentNullException(nameof(partyMember));
            }

            if (!this.TryGetCarriedMana(partyMember, out int mana))
            {
                return;
            }

            int maximumMana = this.Evaluate(partyMember).MaxMana;
            if (mana > maximumMana)
            {
                this.RecordCarriedMana(partyMember, maximumMana);
            }
        }

        /// <summary>
        /// Applies a maximum Mana change after Loadout evaluation.
        /// Until Loadout Items can change maximum Mana, tests use this public clamp path.
        /// </summary>
        public void ApplyMaximumManaChange(ICharacterTemplate partyMember, int maximumMana)
        {
            if (partyMember == null)
            {
                throw new ArgumentNullException(nameof(partyMember));
            }

            this.maximumManaOverrides[partyMember] = maximumMana < 0 ? 0 : maximumMana;
            this.ClampCarriedMana(partyMember);
        }

        private void ClampCarriedManaAfterLoadoutChange(
            CompatibilityResult result,
            ICharacterTemplate firstPartyMember,
            ICharacterTemplate secondPartyMember = null)
        {
            if (result == null || !result.IsCompatible)
            {
                return;
            }

            this.ClampCarriedManaAfterLoadoutChange(firstPartyMember, secondPartyMember);
        }

        private void ClampCarriedManaAfterLoadoutChange(
            ICharacterTemplate firstPartyMember,
            ICharacterTemplate secondPartyMember = null)
        {
            if (firstPartyMember != null)
            {
                this.ClampCarriedMana(firstPartyMember);
            }

            if (secondPartyMember != null
                && !TemplateIdentity<ICharacterTemplate>.Same(firstPartyMember, secondPartyMember))
            {
                this.ClampCarriedMana(secondPartyMember);
            }
        }

        /// <summary>
        /// A Killed Character leaves the Party. Remaining members stay.
        /// Equipped Items return to the Inventory.
        /// </summary>
        public void RemoveKilledMembers()
        {
            for (int i = this.partyMembers.Count - 1; i >= 0; i--)
            {
                ICharacterTemplate partyMember = this.partyMembers[i];
                if (partyMember == null)
                {
                    this.partyMembers.RemoveAt(i);
                    continue;
                }

                if (this.TryGetCarriedHealth(partyMember, out int health) && health <= 0)
                {
                    this.UnequipCharacter(partyMember);
                    this.partyMembers.RemoveAt(i);
                    this.carriedHealth.Remove(partyMember);
                    this.carriedMana.Remove(partyMember);
                    this.maximumManaOverrides.Remove(partyMember);
                    this.newlyKilledMembers.Add(partyMember);
                }
            }
        }

        /// <summary>
        /// Characters removed as Killed since the last take.
        /// </summary>
        public IReadOnlyList<ICharacterTemplate> TakeNewlyKilledMembers()
        {
            var killed = new ICharacterTemplate[this.newlyKilledMembers.Count];
            for (int i = 0; i < this.newlyKilledMembers.Count; i++)
            {
                killed[i] = this.newlyKilledMembers[i];
            }

            this.newlyKilledMembers.Clear();
            return killed;
        }

        /// <summary>
        /// Adds a recruit to the Party when there is room.
        /// </summary>
        public CompatibilityResult TryRecruit(ICharacterTemplate recruit)
        {
            if (recruit == null)
            {
                return CompatibilityResult.Incompatible("That Character cannot be recruited.");
            }

            if (this.ContainsMember(recruit))
            {
                return CompatibilityResult.Incompatible(recruit.DisplayName + " is already in the Party.");
            }

            if (this.partyMembers.Count >= MaxPartyMembers)
            {
                return CompatibilityResult.Incompatible("The Party is full.");
            }

            this.partyMembers.Add(recruit);
            this.EnsureCharacter(recruit);
            this.carriedHealth.Remove(recruit);
            this.carriedMana.Remove(recruit);
            this.maximumManaOverrides.Remove(recruit);
            return CompatibilityResult.Compatible();
        }

        /// <summary>
        /// Adds and equips the Character's starting Equipment and Ability Orbs.
        /// </summary>
        public void ApplyStartingKit(ICharacterTemplate partyMember)
        {
            if (partyMember == null)
            {
                throw new ArgumentNullException(nameof(partyMember));
            }

            this.EnsureCharacter(partyMember);
            IItemTemplate[] equipment = partyMember.Equipment;
            if (equipment != null)
            {
                for (int i = 0; i < equipment.Length; i++)
                {
                    this.AddAndEquip(partyMember, equipment[i]);
                }
            }

            IItemTemplate[] abilityOrbs = partyMember.StartingAbilityOrbs;
            if (abilityOrbs != null)
            {
                for (int i = 0; i < abilityOrbs.Length; i++)
                {
                    IItemTemplate abilityOrb = abilityOrbs[i];
                    if (abilityOrb == null)
                    {
                        continue;
                    }

                    CompatibilityResult added = this.TryAddItem(abilityOrb);
                    if (!added.IsCompatible)
                    {
                        throw new InvalidOperationException(added.Reason);
                    }

                    CompatibilityResult equipped = this.TryEquipAbilityOrb(partyMember, abilityOrb);
                    if (!equipped.IsCompatible)
                    {
                        throw new InvalidOperationException(equipped.Reason);
                    }
                }
            }
        }

        public void ApplyStartingSupport(ICharacterTemplate partyMember, IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            if (supportOrb == null)
            {
                return;
            }

            CompatibilityResult added = this.TryAddItem(supportOrb);
            if (!added.IsCompatible)
            {
                throw new InvalidOperationException(added.Reason);
            }

            CompatibilityResult linked = this.TryLinkSupport(partyMember, abilityOrb, supportOrb);
            if (!linked.IsCompatible)
            {
                throw new InvalidOperationException(linked.Reason);
            }
        }

        public void ApplyStartingPassive(ICharacterTemplate partyMember, IItemTemplate passiveOrb)
        {
            if (passiveOrb == null)
            {
                return;
            }

            CompatibilityResult added = this.TryAddItem(passiveOrb);
            if (!added.IsCompatible)
            {
                throw new InvalidOperationException(added.Reason);
            }

            CompatibilityResult equipped = this.TryEquipPassiveOrb(partyMember, passiveOrb);
            if (!equipped.IsCompatible)
            {
                throw new InvalidOperationException(equipped.Reason);
            }
        }

        /// <summary>
        /// Town restores every remaining Party member to full Health and full Mana.
        /// </summary>
        public void RestoreFullResources()
        {
            this.carriedHealth.Clear();
            this.carriedMana.Clear();
            this.maximumManaOverrides.Clear();
        }

        /// <summary>
        /// Rest restores half of missing Health, rounded half up, and full Mana, to Party members who are not Killed.
        /// A Character already at full Health stays at full Health. Killed Characters stay Killed.
        /// </summary>
        public void Rest()
        {
            for (int i = 0; i < this.PartyMembers.Count; i++)
            {
                ICharacterTemplate partyMember = this.PartyMembers[i];
                if (partyMember == null)
                {
                    continue;
                }

                if (this.TryGetCarriedHealth(partyMember, out int carriedHealth) && carriedHealth <= 0)
                {
                    this.RecordCarriedHealth(partyMember, 0);
                    continue;
                }

                EvaluatedLoadout build = this.Evaluate(partyMember);
                int maxHealth = build.MaxHealth;
                int currentHealth = maxHealth;
                if (this.TryGetCarriedHealth(partyMember, out carriedHealth))
                {
                    currentHealth = carriedHealth;
                }

                if (currentHealth > maxHealth)
                {
                    currentHealth = maxHealth;
                }

                int missingHealth = maxHealth - currentHealth;
                int recoveredHealth = 0;
                if (missingHealth > 0)
                {
                    recoveredHealth = (missingHealth + 1) / 2;
                }

                this.RecordCarriedHealth(partyMember, currentHealth + recoveredHealth);
                this.RecordCarriedMana(partyMember, build.MaxMana);
            }
        }

        public CharacterLoadout EnsureCharacter(ICharacterTemplate partyMember)
        {
            if (partyMember == null)
            {
                throw new ArgumentNullException(nameof(partyMember));
            }

            if (!this.characters.TryGetValue(partyMember, out CharacterLoadout character))
            {
                character = new CharacterLoadout(partyMember);
                this.characters[partyMember] = character;
            }

            return character;
        }

        public IReadOnlyList<Item> PassiveItems(ICharacterTemplate partyMember)
        {
            return this.EnsureCharacter(partyMember).PassiveOrbs;
        }

        public IReadOnlyList<Item> AbilityItems(ICharacterTemplate partyMember)
        {
            return this.orbs.AbilityItems(partyMember);
        }

        public IReadOnlyList<IItemTemplate> LinkedSupportOrbs(IItemTemplate abilityOrb)
        {
            return this.orbs.LinkedSupportOrbs(abilityOrb);
        }

        public CharacterLoadout CharacterOrbs(ICharacterTemplate partyMember)
        {
            return this.EnsureCharacter(partyMember);
        }

        public EvaluatedLoadout Evaluate(ICharacterTemplate partyMember)
        {
            EvaluatedLoadout build = this.evaluator.Evaluate(partyMember, this.EnsureCharacter(partyMember), this.orbs);
            if (this.maximumManaOverrides.TryGetValue(partyMember, out int maximumMana))
            {
                build.MaxMana = maximumMana;
            }

            return build;
        }

        public List<Ability> LoadoutAbilities(ICharacterTemplate partyMember)
        {
            var abilities = new List<Ability>();
            foreach (ModifiedAbility modified in this.Evaluate(partyMember).Abilities)
            {
                abilities.Add(modified.Runtime);
            }

            return abilities;
        }

        public int EquipmentCount(IItemTemplate item)
        {
            return this.AvailableCount(item);
        }

        public int InventoryCount(IItemTemplate item)
        {
            return this.Inventory.Count(item);
        }

        public int AvailableCount(IItemTemplate item)
        {
            return this.Inventory.Count(item);
        }

        public bool ContainsInInventory(IItemTemplate item)
        {
            return this.Inventory.Contains(item);
        }

        /// <summary>
        /// Holdings check across the Inventory and Party Loadouts.
        /// An equipped Item is not described as being in the Inventory.
        /// </summary>
        public bool HasItem(IItemTemplate item)
        {
            if (item == null)
            {
                return false;
            }

            if (this.Inventory.Contains(item))
            {
                return true;
            }

            if (this.orbs.ContainsLinkedSupport(item))
            {
                return true;
            }

            return this.LoadoutContains(item);
        }

        public int PassiveCount(IItemTemplate passiveOrb)
        {
            return this.AvailablePassiveCount(passiveOrb);
        }

        public int PassiveInventoryCount(IItemTemplate passiveOrb)
        {
            return this.Inventory.Count(passiveOrb);
        }

        public int AvailablePassiveCount(IItemTemplate passiveOrb)
        {
            return this.Inventory.Count(passiveOrb);
        }

        public CompatibilityResult TryEquip(ICharacterTemplate partyMember, IItemTemplate item)
        {
            return this.TryEquip(partyMember, item, -1);
        }

        public CompatibilityResult TryEquip(ICharacterTemplate partyMember, IItemTemplate item, int inventorySlotIndex)
        {
            if (item == null || !this.catalog.Contains(item))
            {
                return CompatibilityResult.Incompatible("Unknown equipment.");
            }

            if (item.IsConsumable)
            {
                return CompatibilityResult.Incompatible(item.Name + " cannot be equipped.");
            }

            if (!this.Inventory.Contains(item))
            {
                return CompatibilityResult.Incompatible(item.Name + " is not available in the Inventory.");
            }

            CharacterLoadout character = this.EnsureCharacter(partyMember);
            Item previous = character.EquipmentAt(item.SlotKind);
            Item taken;
            if (!this.TryTakeInventoryItem(item, inventorySlotIndex, out taken))
            {
                return CompatibilityResult.Incompatible(item.Name + " is not available in the Inventory.");
            }

            character.SetEquipment(item.SlotKind, taken ?? item.Create());
            if (previous != null)
            {
                this.Inventory.Add(previous);
            }

            this.ClampCarriedMana(partyMember);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryMoveEquipmentToCharacterActionSlot(
            ICharacterTemplate sourcePartyMember,
            ICharacterTemplate destinationPartyMember,
            EquipmentSlot slot)
        {
            CharacterLoadout source = this.EnsureCharacter(sourcePartyMember);
            Item item = source.EquipmentAt(slot);
            if (item == null)
            {
                return CompatibilityResult.Incompatible("That Action Slot is empty.");
            }

            CharacterLoadout destination = this.EnsureCharacter(destinationPartyMember);
            if (destination.EquipmentAt(slot) != null)
            {
                return CompatibilityResult.Incompatible("That Action Slot is occupied.");
            }

            if (!ActionSlot.CanDropHeldItem(source.EquipmentActionSlot(slot), destination.EquipmentActionSlot(slot)))
            {
                return CompatibilityResult.Incompatible("That Action Slot is locked.");
            }

            source.SetEquipment(slot, null);
            destination.SetEquipment(slot, item);
            this.ClampCarriedManaAfterLoadoutChange(sourcePartyMember, destinationPartyMember);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult CanSwapOccupiedEquipment(
            ICharacterTemplate destinationPartyMember,
            EquipmentSlot slot,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember)
        {
            if (incoming == null || incoming.Kind != ItemKind.Equipment)
            {
                return CompatibilityResult.Incompatible("Unknown Equipment.");
            }

            if (incoming.SlotKind != slot)
            {
                return CompatibilityResult.Incompatible("That Equipment cannot occupy this Action Slot.");
            }

            if (sourcePartyMember == null)
            {
                return CompatibilityResult.Incompatible("That Equipment has no source Action Slot.");
            }

            IItemTemplate sourceItem = this.EquippedItem(sourcePartyMember, slot);
            if (sourceItem == null || !TemplateIdentity<IItemTemplate>.Same(sourceItem, incoming))
            {
                return CompatibilityResult.Incompatible("That Equipment is not equipped on this Character.");
            }

            IItemTemplate occupant = this.EquippedItem(destinationPartyMember, slot);
            if (occupant == null)
            {
                return CompatibilityResult.Incompatible("That Action Slot is empty.");
            }

            if (TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember)
                && TemplateIdentity<IItemTemplate>.Same(incoming, occupant))
            {
                return CompatibilityResult.Incompatible("That Equipment is already in this Action Slot.");
            }

            CharacterLoadout sourceLoadout = this.EnsureCharacter(sourcePartyMember);
            CharacterLoadout destinationLoadout = this.EnsureCharacter(destinationPartyMember);
            if (!ActionSlot.CanSwap(
                sourceLoadout.EquipmentActionSlot(slot),
                destinationLoadout.EquipmentActionSlot(slot)))
            {
                return CompatibilityResult.Incompatible("Those Action Slots cannot swap.");
            }

            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TrySwapOccupiedEquipment(
            ICharacterTemplate destinationPartyMember,
            EquipmentSlot slot,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember)
        {
            CompatibilityResult canSwap = this.CanSwapOccupiedEquipment(
                destinationPartyMember,
                slot,
                incoming,
                sourcePartyMember);
            if (!canSwap.IsCompatible)
            {
                return canSwap;
            }

            CharacterLoadout source = this.EnsureCharacter(sourcePartyMember);
            CharacterLoadout destination = this.EnsureCharacter(destinationPartyMember);
            Item incomingItem = source.EquipmentAt(slot);
            Item occupantItem = destination.EquipmentAt(slot);
            source.SetEquipment(slot, occupantItem);
            destination.SetEquipment(slot, incomingItem);
            this.ClampCarriedManaAfterLoadoutChange(sourcePartyMember, destinationPartyMember);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnequip(ICharacterTemplate partyMember, EquipmentSlot slot)
        {
            return this.TryUnequip(partyMember, slot, -1);
        }

        public CompatibilityResult TryUnequip(
            ICharacterTemplate partyMember,
            EquipmentSlot slot,
            int inventorySlotIndex)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            Item item = character.EquipmentAt(slot);
            if (item == null)
            {
                return CompatibilityResult.Incompatible("That slot is empty.");
            }

            CompatibilityResult destination = this.CanPlaceUnequippedItem(inventorySlotIndex);
            if (!destination.IsCompatible)
            {
                return destination;
            }

            character.SetEquipment(slot, null);
            CompatibilityResult placed = this.PlaceUnequippedItem(item, inventorySlotIndex);
            if (!placed.IsCompatible)
            {
                character.SetEquipment(slot, item);
                return placed;
            }

            this.ClampCarriedMana(partyMember);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryEquipAbilityOrb(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            return this.TryEquipAbilityOrbAt(
                partyMember,
                abilityOrb,
                this.orbs.Character(partyMember).FirstEmptyAbilityOrbSlot());
        }

        public CompatibilityResult TryEquipAbilityOrbAt(ICharacterTemplate partyMember, IItemTemplate abilityOrb, int slotIndex)
        {
            return this.TryEquipAbilityOrbAt(partyMember, abilityOrb, slotIndex, -1);
        }

        public CompatibilityResult TryEquipAbilityOrbAt(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            int slotIndex,
            int inventorySlotIndex)
        {
            if (abilityOrb == null || !this.Inventory.Contains(abilityOrb))
            {
                return CompatibilityResult.Incompatible((abilityOrb != null ? abilityOrb.Name : "That Ability Orb") + " is not available in the Inventory.");
            }

            int sourceSlotIndex = inventorySlotIndex >= 0
                ? inventorySlotIndex
                : this.Inventory.FirstMatchingSlot(abilityOrb);
            Item taken;
            if (inventorySlotIndex >= 0)
            {
                if (!this.Inventory.TryTakeAbilityOrbAt(inventorySlotIndex, out taken)
                    || taken == null
                    || !TemplateIdentity<IItemTemplate>.Same(taken.Template, abilityOrb))
                {
                    if (taken != null)
                    {
                        this.Inventory.TryPlaceAt(inventorySlotIndex, taken);
                    }

                    return CompatibilityResult.Incompatible(abilityOrb.Name + " is not available in the Inventory.");
                }
            }
            else if (!this.Inventory.TryTakeAbilityOrb(abilityOrb, out taken) || taken == null)
            {
                return CompatibilityResult.Incompatible(abilityOrb.Name + " is not available in the Inventory.");
            }

            CompatibilityResult equipped = this.orbs.TryEquipAbilityOrbItemAt(partyMember, taken, slotIndex);
            if (!equipped.IsCompatible)
            {
                this.Inventory.TryPlaceAt(sourceSlotIndex, taken);
                return equipped;
            }

            this.ClampCarriedMana(partyMember);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryMoveAbilityOrbToActionSlot(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            int slotIndex)
        {
            CompatibilityResult moved = this.orbs.TryMoveAbilityOrbToActionSlot(partyMember, abilityOrb, slotIndex);
            this.ClampCarriedManaAfterLoadoutChange(moved, partyMember);
            return moved;
        }

        public CompatibilityResult TryMoveAbilityOrbToCharacterActionSlot(
            ICharacterTemplate sourcePartyMember,
            ICharacterTemplate destinationPartyMember,
            IItemTemplate abilityOrb,
            int slotIndex)
        {
            CompatibilityResult moved = this.orbs.TryMoveAbilityOrbToCharacterActionSlot(
                sourcePartyMember,
                destinationPartyMember,
                abilityOrb,
                slotIndex);
            this.ClampCarriedManaAfterLoadoutChange(moved, sourcePartyMember, destinationPartyMember);
            return moved;
        }

        public CompatibilityResult TryUnequipAbilityOrb(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            return this.TryUnequipAbilityOrb(partyMember, abilityOrb, -1);
        }

        public CompatibilityResult TryUnequipAbilityOrb(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            int inventorySlotIndex)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            EquippedAbilityOrb equipped = character.FindAbility(abilityOrb);
            if (equipped == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            CompatibilityResult destination = this.CanPlaceUnequippedItem(inventorySlotIndex);
            if (!destination.IsCompatible)
            {
                return destination;
            }

            int abilitySlotIndex = character.SlotIndexOfAbility(abilityOrb);
            Item abilityItem = this.orbs.EquippedAbilityOrbItem(partyMember, abilityOrb);
            CompatibilityResult unequipped = this.orbs.TryUnequipAbilityOrb(partyMember, abilityOrb);
            if (!unequipped.IsCompatible)
            {
                return unequipped;
            }

            Item returning = abilityItem ?? (abilityOrb != null ? abilityOrb.Create() : null);
            CompatibilityResult placed = this.PlaceUnequippedItem(returning, inventorySlotIndex);
            if (!placed.IsCompatible)
            {
                if (returning != null && abilitySlotIndex >= 0)
                {
                    this.orbs.TryEquipAbilityOrbItemAt(partyMember, returning, abilitySlotIndex);
                }

                return placed;
            }

            this.ClampCarriedMana(partyMember);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult CanSwapOccupiedAbilityOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            bool incomingFromInventory,
            bool incomingMustBeAvailable = true)
        {
            return this.orbs.CanSwapOccupiedAbilityOrb(
                destinationPartyMember,
                occupant,
                incoming,
                sourcePartyMember,
                incomingFromInventory,
                incomingMustBeAvailable);
        }

        public CompatibilityResult TrySwapOccupiedAbilityOrb(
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

        public CompatibilityResult TrySwapOccupiedAbilityOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            bool incomingFromInventory,
            int inventorySlotIndex)
        {
            Item occupantItem = this.orbs.EquippedAbilityOrbItem(destinationPartyMember, occupant);
            CompatibilityResult swapped = this.orbs.TrySwapOccupiedAbilityOrb(
                destinationPartyMember,
                occupant,
                incoming,
                sourcePartyMember,
                incomingFromInventory,
                inventorySlotIndex);
            if (!swapped.IsCompatible)
            {
                return swapped;
            }

            if (incomingFromInventory)
            {
                if (!this.TakeSwappedInventoryItem(incoming, inventorySlotIndex))
                {
                    return CompatibilityResult.Incompatible(incoming.Name + " is not available in the Inventory.");
                }

                if (occupantItem == null)
                {
                    occupantItem = this.FindUnequippedAbilityOrbItem(occupant);
                }

                if (occupantItem != null)
                {
                    this.Inventory.Add(occupantItem);
                }
                else
                {
                    this.Inventory.Add(occupant);
                }
            }

            this.ClampCarriedManaAfterLoadoutChange(sourcePartyMember, destinationPartyMember);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult PreviewLink(IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            return this.orbs.PreviewLink(abilityOrb, supportOrb);
        }

        public CompatibilityResult PreviewLink(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            IItemTemplate supportOrb)
        {
            return this.orbs.PreviewLink(partyMember, abilityOrb, supportOrb);
        }

        public ModifiedAbility Compose(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            return this.orbs.Compose(partyMember, abilityOrb);
        }

        public CompatibilityResult TryLinkSupport(ICharacterTemplate partyMember, IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            return this.TryLinkSupportAt(partyMember, abilityOrb, supportOrb, -1);
        }

        public CompatibilityResult TryLinkSupportAt(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            IItemTemplate supportOrb,
            int slotIndex)
        {
            return this.TryLinkSupportAt(partyMember, abilityOrb, supportOrb, slotIndex, -1);
        }

        public CompatibilityResult TryLinkSupportAt(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            IItemTemplate supportOrb,
            int slotIndex,
            int inventorySlotIndex)
        {
            if (supportOrb == null || !this.Inventory.Contains(supportOrb))
            {
                return CompatibilityResult.Incompatible((supportOrb != null ? supportOrb.Name : "That Support Orb") + " is not available in the Inventory.");
            }

            CompatibilityResult linked = slotIndex < 0
                ? this.orbs.TryLinkSupport(partyMember, abilityOrb, supportOrb)
                : this.orbs.TryLinkSupportAt(partyMember, abilityOrb, supportOrb, slotIndex);
            if (!linked.IsCompatible)
            {
                return linked;
            }

            Item taken;
            if (!this.TryTakeInventoryItem(supportOrb, inventorySlotIndex, out taken))
            {
                this.orbs.TryUnlinkSupport(partyMember, abilityOrb, supportOrb);
                return CompatibilityResult.Incompatible(supportOrb.Name + " is not available in the Inventory.");
            }

            this.ClampCarriedMana(partyMember);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryMoveSupportOrbToActionSlot(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            IItemTemplate supportOrb,
            int slotIndex)
        {
            CompatibilityResult moved = this.orbs.TryMoveSupportOrbToActionSlot(partyMember, abilityOrb, supportOrb, slotIndex);
            this.ClampCarriedManaAfterLoadoutChange(moved, partyMember);
            return moved;
        }

        public CompatibilityResult TryMoveSupportOrbToCharacterActionSlot(
            ICharacterTemplate sourcePartyMember,
            IItemTemplate sourceAbilityOrb,
            ICharacterTemplate destinationPartyMember,
            IItemTemplate destinationAbilityOrb,
            IItemTemplate supportOrb,
            int slotIndex)
        {
            CompatibilityResult moved = this.orbs.TryMoveSupportOrbToCharacterActionSlot(
                sourcePartyMember,
                sourceAbilityOrb,
                destinationPartyMember,
                destinationAbilityOrb,
                supportOrb,
                slotIndex);
            this.ClampCarriedManaAfterLoadoutChange(moved, sourcePartyMember, destinationPartyMember);
            return moved;
        }

        public CompatibilityResult CanSwapOccupiedSupportOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate destinationAbilityOrb,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            IItemTemplate sourceAbilityOrb,
            bool incomingFromInventory,
            bool incomingMustBeAvailable = true)
        {
            return this.orbs.CanSwapOccupiedSupportOrb(
                destinationPartyMember,
                destinationAbilityOrb,
                occupant,
                incoming,
                sourcePartyMember,
                sourceAbilityOrb,
                incomingFromInventory,
                incomingMustBeAvailable);
        }

        public CompatibilityResult TrySwapOccupiedSupportOrb(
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

        public CompatibilityResult TrySwapOccupiedSupportOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate destinationAbilityOrb,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            IItemTemplate sourceAbilityOrb,
            bool incomingFromInventory,
            int inventorySlotIndex)
        {
            CompatibilityResult swapped = this.orbs.TrySwapOccupiedSupportOrb(
                destinationPartyMember,
                destinationAbilityOrb,
                occupant,
                incoming,
                sourcePartyMember,
                sourceAbilityOrb,
                incomingFromInventory,
                inventorySlotIndex);
            if (!swapped.IsCompatible)
            {
                return swapped;
            }

            if (incomingFromInventory)
            {
                if (!this.TakeSwappedInventoryItem(incoming, inventorySlotIndex))
                {
                    return CompatibilityResult.Incompatible(incoming.Name + " is not available in the Inventory.");
                }

                this.Inventory.Add(occupant);
            }

            this.ClampCarriedManaAfterLoadoutChange(sourcePartyMember, destinationPartyMember);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnlinkSupport(ICharacterTemplate partyMember, IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            return this.TryUnlinkSupport(partyMember, abilityOrb, supportOrb, -1);
        }

        public CompatibilityResult TryUnlinkSupport(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            IItemTemplate supportOrb,
            int inventorySlotIndex)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            EquippedAbilityOrb equipped = character.FindAbility(abilityOrb);
            if (equipped == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            CompatibilityResult destination = this.CanPlaceUnequippedItem(inventorySlotIndex);
            if (!destination.IsCompatible)
            {
                return destination;
            }

            int supportSlotIndex = equipped.SlotIndexOfSupport(supportOrb);
            Item supportItem = supportSlotIndex >= 0 ? equipped.SupportItemAt(supportSlotIndex) : null;
            CompatibilityResult unlinked = this.orbs.TryUnlinkSupport(partyMember, abilityOrb, supportOrb);
            if (!unlinked.IsCompatible)
            {
                return unlinked;
            }

            Item returning = supportItem ?? (supportOrb != null ? supportOrb.Create() : null);
            CompatibilityResult placed = this.PlaceUnequippedItem(returning, inventorySlotIndex);
            if (!placed.IsCompatible)
            {
                if (returning != null && supportSlotIndex >= 0 && equipped.AbilityItem != null)
                {
                    equipped.AbilityItem.TryLinkSupport(returning);
                    equipped.TryPlaceSupportOrb(supportSlotIndex, supportOrb);
                }

                return placed;
            }

            this.ClampCarriedMana(partyMember);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryEquipPassiveOrb(ICharacterTemplate partyMember, IItemTemplate passiveOrb)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            return this.TryEquipPassiveOrbAt(partyMember, passiveOrb, character.FirstEmptyPassiveOrbSlot());
        }

        public CompatibilityResult TryEquipPassiveOrbAt(ICharacterTemplate partyMember, IItemTemplate passiveOrb, int slotIndex)
        {
            return this.TryEquipPassiveOrbAt(partyMember, passiveOrb, slotIndex, -1);
        }

        public CompatibilityResult TryEquipPassiveOrbAt(
            ICharacterTemplate partyMember,
            IItemTemplate passiveOrb,
            int slotIndex,
            int inventorySlotIndex)
        {
            if (passiveOrb == null || !this.catalog.Contains(passiveOrb) || passiveOrb.Kind != ItemKind.PassiveOrb)
            {
                return CompatibilityResult.Incompatible("Unknown Passive Orb.");
            }

            if (!this.Inventory.Contains(passiveOrb))
            {
                return CompatibilityResult.Incompatible(passiveOrb.Name + " is not available in the Inventory.");
            }

            CharacterLoadout character = this.EnsureCharacter(partyMember);
            if (character.OccupiedPassiveOrbCount >= MaxPassiveOrbsPerCharacter)
            {
                return CompatibilityResult.Incompatible("This character already has " + MaxPassiveOrbsPerCharacter + " Passive Orbs.");
            }

            if (slotIndex < 0 || slotIndex >= MaxPassiveOrbsPerCharacter)
            {
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is not available.");
            }

            if (character.PassiveOrbAt(slotIndex) != null)
            {
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is occupied.");
            }

            Item runtime;
            if (!this.TryTakeInventoryItem(passiveOrb, inventorySlotIndex, out runtime))
            {
                return CompatibilityResult.Incompatible(passiveOrb.Name + " is not available in the Inventory.");
            }

            if (runtime == null)
            {
                runtime = passiveOrb.Create();
            }

            if (!character.TryPlacePassiveOrb(slotIndex, runtime))
            {
                this.ReturnTakenInventoryItem(runtime, inventorySlotIndex);
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is occupied.");
            }

            this.ClampCarriedMana(partyMember);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryMovePassiveOrbToActionSlot(
            ICharacterTemplate partyMember,
            IItemTemplate passiveOrb,
            int slotIndex)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            int fromSlotIndex = character.SlotIndexOfPassiveOrb(passiveOrb);
            if (fromSlotIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Passive Orb is not equipped on this Character.");
            }

            if (slotIndex < 0 || slotIndex >= MaxPassiveOrbsPerCharacter)
            {
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is not available.");
            }

            if (fromSlotIndex == slotIndex)
            {
                return CompatibilityResult.Compatible();
            }

            if (character.PassiveOrbAt(slotIndex) != null)
            {
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is occupied.");
            }

            character.TryMovePassiveOrb(fromSlotIndex, slotIndex);
            this.ClampCarriedMana(partyMember);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryMovePassiveOrbToCharacterActionSlot(
            ICharacterTemplate sourcePartyMember,
            ICharacterTemplate destinationPartyMember,
            IItemTemplate passiveOrb,
            int slotIndex)
        {
            if (TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember))
            {
                return this.TryMovePassiveOrbToActionSlot(sourcePartyMember, passiveOrb, slotIndex);
            }

            CharacterLoadout source = this.EnsureCharacter(sourcePartyMember);
            int sourceSlotIndex = source.SlotIndexOfPassiveOrb(passiveOrb);
            if (sourceSlotIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Passive Orb is not equipped on this Character.");
            }

            CharacterLoadout destination = this.EnsureCharacter(destinationPartyMember);
            if (slotIndex < 0 || slotIndex >= MaxPassiveOrbsPerCharacter)
            {
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is not available.");
            }

            if (destination.PassiveOrbAt(slotIndex) != null)
            {
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is occupied.");
            }

            Item passiveItem = source.ClearPassiveOrb(passiveOrb);
            if (passiveItem == null)
            {
                return CompatibilityResult.Incompatible("That Passive Orb is not equipped on this Character.");
            }

            if (!destination.TryPlacePassiveOrb(slotIndex, passiveItem))
            {
                source.TryPlacePassiveOrb(sourceSlotIndex, passiveItem);
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is occupied.");
            }

            this.ClampCarriedManaAfterLoadoutChange(sourcePartyMember, destinationPartyMember);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult CanSwapOccupiedPassiveOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            bool incomingFromInventory,
            bool incomingMustBeAvailable = true)
        {
            if (incoming == null || incoming.Kind != ItemKind.PassiveOrb || !this.catalog.Contains(incoming))
            {
                return CompatibilityResult.Incompatible("Unknown Passive Orb.");
            }

            if (occupant == null || occupant.Kind != ItemKind.PassiveOrb)
            {
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is empty.");
            }

            if (TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember)
                && TemplateIdentity<IItemTemplate>.Same(incoming, occupant))
            {
                return CompatibilityResult.Incompatible("That Passive Orb is already in this Action Slot.");
            }

            CharacterLoadout destination = this.EnsureCharacter(destinationPartyMember);
            if (destination.SlotIndexOfPassiveOrb(occupant) < 0)
            {
                return CompatibilityResult.Incompatible("That Passive Orb is not equipped on this Character.");
            }

            if (incomingFromInventory)
            {
                if (incomingMustBeAvailable && !this.Inventory.Contains(incoming))
                {
                    return CompatibilityResult.Incompatible(incoming.Name + " is not available in the Inventory.");
                }

                ActionSlot destinationSlot = destination.PassiveOrbActionSlot(destination.SlotIndexOfPassiveOrb(occupant));
                if (destinationSlot != null && destinationSlot.IsLocked)
                {
                    return CompatibilityResult.Incompatible("That Action Slot is locked.");
                }

                return CompatibilityResult.Compatible();
            }

            if (sourcePartyMember == null)
            {
                return CompatibilityResult.Incompatible("That Passive Orb has no source Action Slot.");
            }

            CharacterLoadout source = this.EnsureCharacter(sourcePartyMember);
            if (source.SlotIndexOfPassiveOrb(incoming) < 0)
            {
                return CompatibilityResult.Incompatible("That Passive Orb is not equipped on this Character.");
            }

            if (!ActionSlot.CanSwap(
                source.PassiveOrbActionSlot(source.SlotIndexOfPassiveOrb(incoming)),
                destination.PassiveOrbActionSlot(destination.SlotIndexOfPassiveOrb(occupant))))
            {
                return CompatibilityResult.Incompatible("Those Action Slots cannot swap.");
            }

            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TrySwapOccupiedPassiveOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            bool incomingFromInventory)
        {
            return this.TrySwapOccupiedPassiveOrb(
                destinationPartyMember,
                occupant,
                incoming,
                sourcePartyMember,
                incomingFromInventory,
                -1);
        }

        public CompatibilityResult TrySwapOccupiedPassiveOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            bool incomingFromInventory,
            int inventorySlotIndex)
        {
            CompatibilityResult canSwap = this.CanSwapOccupiedPassiveOrb(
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
                return this.SwapInventoryPassiveOrbIntoOccupiedSlot(
                    destinationPartyMember,
                    occupant,
                    incoming,
                    inventorySlotIndex);
            }

            if (!TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember))
            {
                return this.SwapEquippedPassiveOrbsBetweenCharacters(
                    sourcePartyMember,
                    destinationPartyMember,
                    occupant,
                    incoming);
            }

            CharacterLoadout character = this.EnsureCharacter(destinationPartyMember);
            int firstIndex = character.SlotIndexOfPassiveOrb(occupant);
            int secondIndex = character.SlotIndexOfPassiveOrb(incoming);
            if (firstIndex < 0 || secondIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Passive Orb is not equipped on this Character.");
            }

            character.TrySwapPassiveOrbs(firstIndex, secondIndex);
            this.ClampCarriedMana(destinationPartyMember);
            return CompatibilityResult.Compatible();
        }

        private CompatibilityResult SwapEquippedPassiveOrbsBetweenCharacters(
            ICharacterTemplate sourcePartyMember,
            ICharacterTemplate destinationPartyMember,
            IItemTemplate occupant,
            IItemTemplate incoming)
        {
            CharacterLoadout source = this.EnsureCharacter(sourcePartyMember);
            CharacterLoadout destination = this.EnsureCharacter(destinationPartyMember);
            int sourceIndex = source.SlotIndexOfPassiveOrb(incoming);
            int destinationIndex = destination.SlotIndexOfPassiveOrb(occupant);
            if (sourceIndex < 0 || destinationIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Passive Orb is not equipped on this Character.");
            }

            Item incomingItem = source.ClearPassiveOrb(incoming);
            Item occupantItem = destination.ClearPassiveOrb(occupant);
            if (incomingItem == null || occupantItem == null)
            {
                if (incomingItem != null)
                {
                    source.TryPlacePassiveOrb(sourceIndex, incomingItem);
                }

                if (occupantItem != null)
                {
                    destination.TryPlacePassiveOrb(destinationIndex, occupantItem);
                }

                return CompatibilityResult.Incompatible("That Passive Orb is not equipped on this Character.");
            }

            if (!destination.TryPlacePassiveOrb(destinationIndex, incomingItem)
                || !source.TryPlacePassiveOrb(sourceIndex, occupantItem))
            {
                destination.ClearPassiveOrb(incoming);
                source.ClearPassiveOrb(occupant);
                source.TryPlacePassiveOrb(sourceIndex, incomingItem);
                destination.TryPlacePassiveOrb(destinationIndex, occupantItem);
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is occupied.");
            }

            this.ClampCarriedManaAfterLoadoutChange(sourcePartyMember, destinationPartyMember);
            return CompatibilityResult.Compatible();
        }

        private CompatibilityResult SwapInventoryPassiveOrbIntoOccupiedSlot(
            ICharacterTemplate partyMember,
            IItemTemplate occupant,
            IItemTemplate incoming,
            int inventorySlotIndex)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            int occupantIndex = character.SlotIndexOfPassiveOrb(occupant);
            if (occupantIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Passive Orb is not equipped on this Character.");
            }

            Item occupantItem = character.PassiveOrbAt(occupantIndex);
            Item incomingItem;
            if (inventorySlotIndex >= 0)
            {
                if (!this.TryTakeInventoryItem(incoming, inventorySlotIndex, out incomingItem) || incomingItem == null)
                {
                    return CompatibilityResult.Incompatible(incoming.Name + " is not available in the Inventory.");
                }
            }
            else
            {
                incomingItem = incoming.Create();
            }

            if (!character.TryReplacePassiveOrb(occupantIndex, incomingItem))
            {
                if (inventorySlotIndex >= 0 && incomingItem != null)
                {
                    this.ReturnTakenInventoryItem(incomingItem, inventorySlotIndex);
                }

                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is occupied.");
            }

            if (inventorySlotIndex < 0)
            {
                this.Inventory.Remove(incoming);
            }

            if (occupantItem != null)
            {
                this.Inventory.Add(occupantItem);
            }
            else
            {
                this.Inventory.Add(occupant);
            }

            this.ClampCarriedMana(partyMember);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnequipPassiveOrb(ICharacterTemplate partyMember, IItemTemplate passiveOrb)
        {
            return this.TryUnequipPassiveOrb(partyMember, passiveOrb, -1);
        }

        public CompatibilityResult TryUnequipPassiveOrb(
            ICharacterTemplate partyMember,
            IItemTemplate passiveOrb,
            int inventorySlotIndex)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            if (!this.ContainsPassiveOrb(character.PassiveOrbs, passiveOrb))
            {
                return CompatibilityResult.Incompatible("That Passive Orb is not equipped on this Character.");
            }

            CompatibilityResult destination = this.CanPlaceUnequippedItem(inventorySlotIndex);
            if (!destination.IsCompatible)
            {
                return destination;
            }

            int passiveSlotIndex = character.SlotIndexOfPassiveOrb(passiveOrb);
            Item passiveItem = character.ClearPassiveOrb(passiveOrb);
            Item returning = passiveItem ?? (passiveOrb != null ? passiveOrb.Create() : null);
            CompatibilityResult placed = this.PlaceUnequippedItem(returning, inventorySlotIndex);
            if (!placed.IsCompatible)
            {
                if (returning != null && passiveSlotIndex >= 0)
                {
                    character.TryPlacePassiveOrb(passiveSlotIndex, returning);
                }

                return placed;
            }

            this.ClampCarriedMana(partyMember);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUseItem(IItemTemplate item)
        {
            if (item == null || !this.catalog.Contains(item))
            {
                return CompatibilityResult.Incompatible("Unknown item.");
            }

            if (!item.IsConsumable)
            {
                return CompatibilityResult.Incompatible(item.Name + " cannot be used.");
            }

            if (this.AvailableCount(item) <= 0)
            {
                return CompatibilityResult.Incompatible(item.Name + " is not in the Inventory.");
            }

            this.Inventory.Remove(item);
            this.ClearMissingActionBarItems();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryPlaceActionBarItem(IItemTemplate item)
        {
            return this.TryPlaceActionBarItem(this.FirstPartyMember(), item, -1);
        }

        public CompatibilityResult TryPlaceActionBarItem(ICharacterTemplate partyMember, IItemTemplate item, int slotIndex)
        {
            if (partyMember == null)
            {
                return CompatibilityResult.Incompatible("Unknown Character.");
            }

            if (item == null || !this.catalog.Contains(item))
            {
                return CompatibilityResult.Incompatible("Unknown item.");
            }

            CharacterActionBar actionBar = this.EnsureActionBar(partyMember);
            return actionBar.TryPlaceConsumable(
                item,
                this.CurrentAbilityTemplates(partyMember),
                this.InventoryConsumables(),
                slotIndex);
        }

        /// <summary>
        /// Places an Ability Library shortcut on the Character's Action Bar.
        /// The Ability stays in the Ability Library.
        /// </summary>
        public CompatibilityResult TryPlaceActionBarAbility(ICharacterTemplate partyMember, IAbilityTemplate ability)
        {
            return this.TryPlaceActionBarAbility(partyMember, ability, -1);
        }

        public CompatibilityResult TryPlaceActionBarAbility(ICharacterTemplate partyMember, IAbilityTemplate ability, int slotIndex)
        {
            if (partyMember == null)
            {
                return CompatibilityResult.Incompatible("Unknown Character.");
            }

            CharacterActionBar actionBar = this.EnsureActionBar(partyMember);
            return actionBar.TryPlaceAbility(
                ability,
                this.CurrentAbilityTemplates(partyMember),
                this.InventoryConsumables(),
                slotIndex);
        }

        public CompatibilityResult TryMoveActionBarShortcut(ICharacterTemplate partyMember, int fromSlot, int toSlot)
        {
            if (partyMember == null)
            {
                return CompatibilityResult.Incompatible("Unknown Character.");
            }

            CharacterActionBar actionBar = this.EnsureActionBar(partyMember);
            return actionBar.TryMove(
                fromSlot,
                toSlot,
                this.CurrentAbilityTemplates(partyMember),
                this.InventoryConsumables());
        }

        public CompatibilityResult TryClearActionBarSlot(ICharacterTemplate partyMember, int slotIndex)
        {
            if (partyMember == null)
            {
                return CompatibilityResult.Incompatible("Unknown Character.");
            }

            CharacterActionBar actionBar = this.EnsureActionBar(partyMember);
            return actionBar.TryClear(
                slotIndex,
                this.CurrentAbilityTemplates(partyMember),
                this.InventoryConsumables());
        }

        public CompatibilityResult TryClearActionBarItem(IItemTemplate item)
        {
            ICharacterTemplate partyMember = this.FirstPartyMember();
            if (partyMember == null)
            {
                return CompatibilityResult.Incompatible("Unknown Character.");
            }

            IReadOnlyList<ActionBarShortcut> slots = this.ActionBarSlots(partyMember);
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && TemplateIdentity<IItemTemplate>.Same(slots[i].Consumable, item))
                {
                    return this.TryClearActionBarSlot(partyMember, i);
                }
            }

            return CompatibilityResult.Incompatible("That item is not on the action bar.");
        }

        public CompatibilityResult TryDropEquipment(IItemTemplate item)
        {
            if (item == null || !this.catalog.Contains(item))
            {
                return CompatibilityResult.Incompatible("Unknown item.");
            }

            if (this.AvailableCount(item) <= 0)
            {
                return CompatibilityResult.Incompatible(item.Name + " is not available in the Inventory.");
            }

            this.Inventory.Remove(item);
            this.ClearMissingActionBarItems();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryDropPassive(IItemTemplate passiveOrb)
        {
            if (passiveOrb == null || !this.catalog.Contains(passiveOrb) || passiveOrb.Kind != ItemKind.PassiveOrb)
            {
                return CompatibilityResult.Incompatible("Unknown Passive Orb.");
            }

            if (this.AvailablePassiveCount(passiveOrb) <= 0)
            {
                return CompatibilityResult.Incompatible(passiveOrb.Name + " is not available in the Inventory.");
            }

            this.Inventory.Remove(passiveOrb);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryDropEquipped(ICharacterTemplate partyMember, EquipmentSlot slot)
        {
            IItemTemplate item = this.EquippedItem(partyMember, slot);
            CompatibilityResult unequip = this.TryUnequip(partyMember, slot);
            if (!unequip.IsCompatible)
            {
                return unequip;
            }

            return this.TryDropEquipment(item);
        }

        public CompatibilityResult TryDropAssignedPassive(ICharacterTemplate partyMember, IItemTemplate passiveOrb)
        {
            CompatibilityResult unassign = this.TryUnequipPassiveOrb(partyMember, passiveOrb);
            if (!unassign.IsCompatible)
            {
                return unassign;
            }

            return this.TryDropPassive(passiveOrb);
        }

        public CompatibilityResult TryTransferEquipment(ICharacterTemplate fromPartyMember, ICharacterTemplate toPartyMember, EquipmentSlot slot)
        {
            CharacterLoadout from = this.EnsureCharacter(fromPartyMember);
            Item item = from.EquipmentAt(slot);
            if (item == null)
            {
                return CompatibilityResult.Incompatible("That slot is empty.");
            }

            CompatibilityResult unequip = this.TryUnequip(fromPartyMember, slot);
            if (!unequip.IsCompatible)
            {
                return unequip;
            }

            return this.TryEquip(toPartyMember, item.Template);
        }

        public CompatibilityResult TryTransferPassive(ICharacterTemplate fromPartyMember, ICharacterTemplate toPartyMember, IItemTemplate passiveOrb)
        {
            CompatibilityResult unassign = this.TryUnequipPassiveOrb(fromPartyMember, passiveOrb);
            if (!unassign.IsCompatible)
            {
                return unassign;
            }

            CompatibilityResult assign = this.TryEquipPassiveOrb(toPartyMember, passiveOrb);
            if (!assign.IsCompatible)
            {
                this.TryEquipPassiveOrb(fromPartyMember, passiveOrb);
            }

            return assign;
        }

        public void Grant(Reward reward)
        {
            if (reward == null)
            {
                return;
            }

            for (int i = 0; i < reward.Equipment.Count; i++)
            {
                this.Inventory.Add(reward.Equipment[i]);
            }

            for (int i = 0; i < reward.PassiveOrbs.Count; i++)
            {
                this.Inventory.Add(reward.PassiveOrbs[i]);
            }

        }

        public IItemTemplate EquippedItem(ICharacterTemplate partyMember, EquipmentSlot slot)
        {
            Item item = this.EnsureCharacter(partyMember).EquipmentAt(slot);
            return item != null ? item.Template : null;
        }

        public void LockLoadouts()
        {
            for (int i = 0; i < this.PartyMembers.Count; i++)
            {
                this.EnsureCharacter(this.PartyMembers[i]).Lock();
            }
        }

        public void UnlockLoadouts()
        {
            for (int i = 0; i < this.PartyMembers.Count; i++)
            {
                this.EnsureCharacter(this.PartyMembers[i]).Unlock();
            }
        }

        public void LockInventory()
        {
            this.Inventory.Container.Lock();
        }

        public void UnlockInventory()
        {
            this.Inventory.Container.Unlock();
        }

        public CompatibilityResult TryPerformDefaultAction(
            ICharacterTemplate partyMember,
            IItemTemplate item,
            bool fromInventory,
            IItemTemplate selectedAbilityOrb = null)
        {
            return this.defaultAction.Perform(partyMember, item, fromInventory, selectedAbilityOrb);
        }

        public CompatibilityResult TryAddItem(IItemTemplate item)
        {
            if (item == null || !this.catalog.Contains(item))
            {
                return CompatibilityResult.Incompatible("Unknown item.");
            }

            this.Inventory.Add(item);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryAddItemInstance(Item item)
        {
            if (item == null || item.Template == null || !this.catalog.Contains(item.Template))
            {
                return CompatibilityResult.Incompatible("Unknown item.");
            }

            if (item.Kind == ItemKind.AbilityOrb)
            {
                return this.TryAddAbilityOrbItem(item);
            }

            this.Inventory.Add(item);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryPlaceInventoryItem(Item item, int slotIndex)
        {
            if (item == null || item.Template == null || !this.catalog.Contains(item.Template))
            {
                return CompatibilityResult.Incompatible("Unknown item.");
            }

            if (slotIndex < 0)
            {
                return this.TryAddItemInstance(item);
            }

            if (!this.Inventory.TryPlaceAt(slotIndex, item))
            {
                return CompatibilityResult.Incompatible("That Inventory Action Slot cannot take " + item.Name + ".");
            }

            return CompatibilityResult.Compatible();
        }

        public Item TakeInventoryItemAt(int slotIndex)
        {
            Item item = this.Inventory.TakeAt(slotIndex);
            if (item != null)
            {
                this.ClearMissingActionBarItems();
            }

            return item;
        }

        public CompatibilityResult TryAddAbilityOrbItem(Item abilityItem)
        {
            if (abilityItem == null || abilityItem.Template == null || !this.catalog.Contains(abilityItem.Template))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (abilityItem.Kind != ItemKind.AbilityOrb)
            {
                return CompatibilityResult.Incompatible(abilityItem.Name + " is not an Ability Orb.");
            }

            this.Inventory.Add(abilityItem);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryTakeAvailableAbilityOrb(IItemTemplate abilityOrb, out Item abilityItem)
        {
            abilityItem = null;
            if (abilityOrb == null || !this.catalog.Contains(abilityOrb) || abilityOrb.Kind != ItemKind.AbilityOrb)
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (!this.Inventory.Contains(abilityOrb) || !this.HasAvailableCopy(abilityOrb))
            {
                return CompatibilityResult.Incompatible(abilityOrb.Name + " is not available in the Inventory.");
            }

            if (!this.Inventory.TryTakeAbilityOrb(abilityOrb, out abilityItem))
            {
                return CompatibilityResult.Incompatible(abilityOrb.Name + " is not available in the Inventory.");
            }

            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryReturnAvailableItem(IItemTemplate item)
        {
            if (item == null || !this.catalog.Contains(item))
            {
                return CompatibilityResult.Incompatible("Unknown item.");
            }

            if (!this.Inventory.Contains(item) || !this.HasAvailableCopy(item))
            {
                return CompatibilityResult.Incompatible(item.Name + " is not available in the Inventory.");
            }

            this.Inventory.Remove(item);
            this.ClearMissingActionBarItems();
            return CompatibilityResult.Compatible();
        }

        /// <summary>
        /// Sends remaining Inventory Items and Party Loadout Items to the Stash.
        /// </summary>
        public void ReturnAdventureItemsTo(Tactics.Runtime.Domain.Town.Stash stash)
        {
            if (stash == null)
            {
                throw new ArgumentNullException(nameof(stash));
            }

            List<IItemTemplate> copies = this.CollectAdventureItems();
            var abilityOrbItems = new List<Item>();
            this.CollectAdventureAbilityOrbs(abilityOrbItems);
            this.ClearInventory();
            for (int i = 0; i < copies.Count; i++)
            {
                stash.Add(copies[i]);
            }

            for (int i = 0; i < abilityOrbItems.Count; i++)
            {
                stash.Add(abilityOrbItems[i]);
            }
        }

        public void ClearInventory()
        {
            foreach (ICharacterTemplate partyMember in this.characters.Keys)
            {
                this.characters[partyMember].Clear();
            }

            this.orbs.Clear();
            this.Inventory.Clear();
            this.ClearMissingActionBarItems();
        }

        private bool ContainsMember(ICharacterTemplate candidate)
        {
            for (int i = 0; i < this.partyMembers.Count; i++)
            {
                if (TemplateIdentity<ICharacterTemplate>.Same(this.partyMembers[i], candidate))
                {
                    return true;
                }
            }

            return false;
        }

        private void AddAndEquip(ICharacterTemplate partyMember, IItemTemplate item)
        {
            if (item == null)
            {
                return;
            }

            CompatibilityResult added = this.TryAddItem(item);
            if (!added.IsCompatible)
            {
                throw new InvalidOperationException(added.Reason);
            }

            CompatibilityResult equipped = this.TryEquip(partyMember, item);
            if (!equipped.IsCompatible)
            {
                throw new InvalidOperationException(equipped.Reason);
            }
        }

        private void UnequipCharacter(ICharacterTemplate partyMember)
        {
            if (partyMember == null)
            {
                return;
            }

            if (this.characters.TryGetValue(partyMember, out CharacterLoadout character))
            {
                character.SetEquipment(EquipmentSlot.Weapon, null);
                character.SetEquipment(EquipmentSlot.Armor, null);
                character.SetEquipment(EquipmentSlot.Accessory, null);
                character.ClearPassiveOrbs();
            }

            this.orbs.ClearCharacter(partyMember);
        }

        private static IReadOnlyList<ICharacterTemplate> ResolveStartingPartyMembers(GameCatalog catalog)
        {
            return new ICharacterTemplate[]
            {
                CatalogFind.Character(catalog, "rowan"),
                CatalogFind.Character(catalog, "sera"),
                CatalogFind.Character(catalog, "nyx"),
                CatalogFind.Character(catalog, "alden")
            };
        }

        private void AddItem(IItemTemplate item)
        {
            if (item == null || !this.catalog.Contains(item))
            {
                return;
            }

            this.Inventory.Add(item);
        }

        private List<IItemTemplate> ReadInventoryPool(bool sortById, params ItemKind[] kinds)
        {
            var pool = new List<IItemTemplate>();
            IReadOnlyList<IItemTemplate> held = this.Inventory.Items;
            for (int i = 0; i < held.Count; i++)
            {
                IItemTemplate item = held[i];
                if (item == null || this.Inventory.Count(item) <= 0)
                {
                    continue;
                }

                for (int k = 0; k < kinds.Length; k++)
                {
                    if (item.Kind == kinds[k])
                    {
                        pool.Add(item);
                        break;
                    }
                }
            }

            if (sortById)
            {
                pool.Sort(CompareItemIds);
            }

            return pool;
        }

        private static int CompareItemIds(IItemTemplate left, IItemTemplate right)
        {
            string leftId = left != null ? left.Id : string.Empty;
            string rightId = right != null ? right.Id : string.Empty;
            return string.CompareOrdinal(leftId, rightId);
        }

        private CompatibilityResult CanPlaceUnequippedItem(int inventorySlotIndex)
        {
            if (inventorySlotIndex < 0)
            {
                return CompatibilityResult.Compatible();
            }

            if (this.Inventory.ItemAt(inventorySlotIndex) != null)
            {
                return CompatibilityResult.Incompatible("That Inventory Action Slot is occupied.");
            }

            return CompatibilityResult.Compatible();
        }

        private CompatibilityResult PlaceUnequippedItem(Item item, int inventorySlotIndex)
        {
            if (item == null || item.Template == null)
            {
                return CompatibilityResult.Incompatible("That Item cannot enter the Inventory.");
            }

            if (inventorySlotIndex < 0)
            {
                return this.TryAddItemInstance(item);
            }

            return this.TryPlaceInventoryItem(item, inventorySlotIndex);
        }

        private void ReturnTakenInventoryItem(Item item, int inventorySlotIndex)
        {
            if (item == null)
            {
                return;
            }

            if (inventorySlotIndex >= 0 && this.Inventory.TryPlaceAt(inventorySlotIndex, item))
            {
                return;
            }

            this.Inventory.Add(item);
        }

        private bool TakeSwappedInventoryItem(IItemTemplate incoming, int inventorySlotIndex)
        {
            if (inventorySlotIndex >= 0)
            {
                Item taken;
                return this.TryTakeInventoryItem(incoming, inventorySlotIndex, out taken);
            }

            return this.Inventory.Remove(incoming);
        }

        private bool TryTakeInventoryItem(IItemTemplate item, int inventorySlotIndex, out Item taken)
        {
            taken = null;
            if (item == null)
            {
                return false;
            }

            if (inventorySlotIndex >= 0)
            {
                taken = this.Inventory.ItemAt(inventorySlotIndex);
                if (taken == null || !TemplateIdentity<IItemTemplate>.Same(taken.Template, item))
                {
                    taken = null;
                    return false;
                }

                this.Inventory.TakeAt(inventorySlotIndex);
                return true;
            }

            if (item.Kind == ItemKind.AbilityOrb)
            {
                return this.Inventory.TryTakeAbilityOrb(item, out taken);
            }

            int slotIndex = this.Inventory.FirstMatchingSlot(item);
            if (slotIndex < 0)
            {
                return false;
            }

            taken = this.Inventory.TakeAt(slotIndex);
            return taken != null;
        }

        private Item FindUnequippedAbilityOrbItem(IItemTemplate abilityOrb)
        {
            int slotIndex = this.Inventory.FirstMatchingSlot(abilityOrb);
            Item item = this.Inventory.ItemAt(slotIndex);
            return item != null && item.Kind == ItemKind.AbilityOrb ? item : null;
        }

        private bool HasAvailableCopy(IItemTemplate item)
        {
            if (item.Kind == ItemKind.PassiveOrb)
            {
                return this.AvailablePassiveCount(item) > 0;
            }

            if (item.Kind == ItemKind.AbilityOrb || item.Kind == ItemKind.SupportOrb)
            {
                return this.AvailableOrbCount(item) > 0;
            }

            return this.AvailableCount(item) > 0;
        }

        private int AvailableOrbCount(IItemTemplate orb)
        {
            return this.Inventory.Count(orb);
        }

        private bool LoadoutContains(IItemTemplate item)
        {
            IReadOnlyList<ICharacterTemplate> members = this.PartyMembers;
            for (int i = 0; i < members.Count; i++)
            {
                ICharacterTemplate partyMember = members[i];
                CharacterLoadout character = this.EnsureCharacter(partyMember);
                if (this.SameEquipped(character.Equipment.Weapon, item)
                    || this.SameEquipped(character.Equipment.Armor, item)
                    || this.SameEquipped(character.Equipment.Accessory, item)
                    || this.ContainsPassiveOrb(character.PassiveOrbs, item))
                {
                    return true;
                }

                CharacterLoadout orbs = this.EnsureCharacter(partyMember);
                for (int a = 0; a < orbs.AbilityOrbs.Count; a++)
                {
                    EquippedAbilityOrb equipped = orbs.AbilityOrbs[a];
                    if (TemplateIdentity<IItemTemplate>.Same(equipped.AbilityOrb, item)
                        || this.ContainsItem(equipped.SupportOrbs, item))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private List<IItemTemplate> CollectAdventureItems()
        {
            var copies = new List<IItemTemplate>();
            IReadOnlyList<IItemTemplate> held = this.Inventory.Items;
            for (int i = 0; i < held.Count; i++)
            {
                IItemTemplate item = held[i];
                if (item.Kind == ItemKind.AbilityOrb)
                {
                    continue;
                }

                int count = this.Inventory.Count(item);
                for (int copy = 0; copy < count; copy++)
                {
                    copies.Add(item);
                }
            }

            IReadOnlyList<ICharacterTemplate> members = this.PartyMembers;
            for (int i = 0; i < members.Count; i++)
            {
                this.CollectLoadoutItems(members[i], copies);
            }

            return copies;
        }

        private void CollectLoadoutItems(ICharacterTemplate partyMember, List<IItemTemplate> copies)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            this.AddEquippedTemplate(copies, character.Equipment.Weapon);
            this.AddEquippedTemplate(copies, character.Equipment.Armor);
            this.AddEquippedTemplate(copies, character.Equipment.Accessory);
            for (int i = 0; i < character.PassiveOrbs.Count; i++)
            {
                this.AddEquippedTemplate(copies, character.PassiveOrbs[i]);
            }
        }

        private void CollectAdventureAbilityOrbs(List<Item> abilityOrbItems)
        {
            IReadOnlyList<Item> unequipped = this.Inventory.OccupiedAbilityOrbs();
            for (int i = 0; i < unequipped.Count; i++)
            {
                abilityOrbItems.Add(unequipped[i]);
            }

            IReadOnlyList<ICharacterTemplate> members = this.PartyMembers;
            for (int i = 0; i < members.Count; i++)
            {
                IReadOnlyList<Item> equipped = this.orbs.AbilityItems(members[i]);
                for (int a = 0; a < equipped.Count; a++)
                {
                    abilityOrbItems.Add(equipped[a]);
                }
            }
        }

        private void AddEquippedTemplate(List<IItemTemplate> copies, Item item)
        {
            if (item != null && item.Template != null)
            {
                copies.Add(item.Template);
            }
        }

        private void ClearMissingActionBarItems()
        {
            IReadOnlyList<IItemTemplate> consumables = this.InventoryConsumables();
            foreach (KeyValuePair<ICharacterTemplate, CharacterActionBar> pair in this.actionBars)
            {
                this.SyncActionBar(pair.Key, pair.Value, consumables);
            }
        }

        private CharacterActionBar EnsureActionBar(ICharacterTemplate partyMember)
        {
            this.EnsureCharacter(partyMember);
            if (!this.actionBars.TryGetValue(partyMember, out CharacterActionBar actionBar))
            {
                actionBar = new CharacterActionBar();
                this.actionBars[partyMember] = actionBar;
            }

            return actionBar;
        }

        private void SyncActionBar(ICharacterTemplate partyMember, CharacterActionBar actionBar)
        {
            this.SyncActionBar(partyMember, actionBar, this.InventoryConsumables());
        }

        private void SyncActionBar(
            ICharacterTemplate partyMember,
            CharacterActionBar actionBar,
            IReadOnlyList<IItemTemplate> consumables)
        {
            actionBar.Sync(this.CurrentAbilityTemplates(partyMember), consumables);
        }

        private List<IItemTemplate> InventoryConsumables()
        {
            var consumables = new List<IItemTemplate>();
            IReadOnlyList<IItemTemplate> items = this.Inventory.Items;
            for (int i = 0; i < items.Count; i++)
            {
                IItemTemplate item = items[i];
                if (item != null && item.IsConsumable)
                {
                    consumables.Add(item);
                }
            }

            return consumables;
        }

        private ICharacterTemplate FirstPartyMember()
        {
            return this.partyMembers.Count > 0 ? this.partyMembers[0] : null;
        }

        private List<IAbilityTemplate> CurrentAbilityTemplates(ICharacterTemplate partyMember)
        {
            var abilities = new List<IAbilityTemplate>();
            EvaluatedLoadout build = this.Evaluate(partyMember);
            for (int i = 0; i < build.Abilities.Count; i++)
            {
                ModifiedAbility modified = build.Abilities[i];
                IAbilityTemplate ability = modified.Runtime != null ? modified.Runtime.Template : modified.BaseTemplate;
                if (ability != null)
                {
                    abilities.Add(ability);
                }
            }

            return abilities;
        }

        private bool SameEquipped(Item equipped, IItemTemplate item)
        {
            return equipped != null && TemplateIdentity<IItemTemplate>.Same(equipped.Template, item);
        }

        private bool ContainsItem(IReadOnlyList<IItemTemplate> items, IItemTemplate item)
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

        private bool RemoveItem(IList<IItemTemplate> items, IItemTemplate item)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(items[i], item))
                {
                    items.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        private bool ContainsPassiveOrb(IReadOnlyList<Item> passiveOrbs, IItemTemplate passiveOrb)
        {
            for (int i = 0; i < passiveOrbs.Count; i++)
            {
                if (passiveOrbs[i] != null && TemplateIdentity<IItemTemplate>.Same(passiveOrbs[i].Template, passiveOrb))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
