using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Party.Inventory;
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
        public const int MaxActionBarItems = 4;
        public const int MaxPartyMembers = 4;

        private readonly GameCatalog catalog;
        private readonly LoadoutEvaluator evaluator;
        private readonly PartyOrbLoadout orbs;
        private readonly Dictionary<ICharacterTemplate, CharacterLoadout> characters = new Dictionary<ICharacterTemplate, CharacterLoadout>(TemplateIdentity<ICharacterTemplate>.Instance);
        private readonly Dictionary<ICharacterTemplate, PassiveItemLoadout> passiveItems = new Dictionary<ICharacterTemplate, PassiveItemLoadout>(TemplateIdentity<ICharacterTemplate>.Instance);
        private readonly List<IItemTemplate> equipmentPool = new List<IItemTemplate>();
        private readonly List<IItemTemplate> passiveOrbPool = new List<IItemTemplate>();
        private readonly List<IItemTemplate> actionBarItems = new List<IItemTemplate>();
        private readonly Dictionary<ICharacterTemplate, CharacterActionBar> actionBars = new Dictionary<ICharacterTemplate, CharacterActionBar>(TemplateIdentity<ICharacterTemplate>.Instance);
        private readonly Dictionary<ICharacterTemplate, int> carriedHealth = new Dictionary<ICharacterTemplate, int>(TemplateIdentity<ICharacterTemplate>.Instance);
        private readonly List<ICharacterTemplate> partyMembers;
        private readonly List<ICharacterTemplate> newlyKilledMembers = new List<ICharacterTemplate>();

        public Tactics.Runtime.Domain.Party.Inventory.Inventory Inventory { get; }
        public IReadOnlyList<IItemTemplate> EquipmentPool => this.equipmentPool;
        public IReadOnlyList<IItemTemplate> PassiveOrbPool => this.passiveOrbPool;
        public IReadOnlyList<IItemTemplate> AbilityOrbPool => this.orbs.AbilityOrbPool;
        public IReadOnlyList<IItemTemplate> SupportOrbPool => this.orbs.SupportOrbPool;
        public IReadOnlyList<IItemTemplate> ActionBarItems => this.actionBarItems;
        public IReadOnlyList<ICharacterTemplate> PartyMembers => this.partyMembers;

        /// <summary>
        /// Action Bar Ability shortcuts for a Character. Syncs with the Ability Library first.
        /// </summary>
        public IReadOnlyList<IAbilityTemplate> ActionBarAbilities(ICharacterTemplate partyMember)
        {
            CharacterActionBar actionBar = this.EnsureActionBar(partyMember);
            actionBar.Sync(this.CurrentAbilityTemplates(partyMember));
            return actionBar.AbilityShortcuts;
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
            this.orbs = new PartyOrbLoadout(this.catalog);
            this.partyMembers = new List<ICharacterTemplate>(partyMembers ?? Array.Empty<ICharacterTemplate>());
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
        /// A Killed Character leaves the Party. Remaining members stay.
        /// Equipped Items return to the Inventory.
        /// </summary>
        public void RemoveKilledMembers()
        {
            bool removed = false;
            for (int i = this.partyMembers.Count - 1; i >= 0; i--)
            {
                ICharacterTemplate partyMember = this.partyMembers[i];
                if (partyMember == null)
                {
                    this.partyMembers.RemoveAt(i);
                    removed = true;
                    continue;
                }

                if (this.TryGetCarriedHealth(partyMember, out int health) && health <= 0)
                {
                    this.UnequipCharacter(partyMember);
                    this.partyMembers.RemoveAt(i);
                    this.carriedHealth.Remove(partyMember);
                    this.newlyKilledMembers.Add(partyMember);
                    removed = true;
                }
            }

            if (removed)
            {
                this.RebuildAvailablePools();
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
        /// Town restores every remaining Party member to full Health.
        /// </summary>
        public void RestoreFullHealth()
        {
            this.carriedHealth.Clear();
        }

        /// <summary>
        /// Rest restores full Health to Party members who are not Killed.
        /// Killed Characters stay Killed.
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

                this.RecordCarriedHealth(partyMember, this.Evaluate(partyMember).MaxHealth);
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

            this.orbs.EnsureCharacter(partyMember);
            if (!this.passiveItems.ContainsKey(partyMember))
            {
                this.passiveItems[partyMember] = new PassiveItemLoadout();
            }

            return character;
        }

        public IReadOnlyList<Item> PassiveItems(ICharacterTemplate partyMember)
        {
            this.EnsureCharacter(partyMember);
            return this.passiveItems[partyMember].PassiveItems;
        }

        public IReadOnlyList<Item> AbilityItems(ICharacterTemplate partyMember)
        {
            return this.orbs.AbilityItems(partyMember);
        }

        public IReadOnlyList<IItemTemplate> LinkedSupportOrbs(IItemTemplate abilityOrb)
        {
            return this.orbs.LinkedSupportOrbs(abilityOrb);
        }

        public CharacterOrbLoadout CharacterOrbs(ICharacterTemplate partyMember)
        {
            return this.orbs.Character(partyMember);
        }

        public EvaluatedLoadout Evaluate(ICharacterTemplate partyMember)
        {
            return this.evaluator.Evaluate(partyMember, this.EnsureCharacter(partyMember), this.orbs);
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
            Item previous = character.Equipment.Get(item.SlotKind);
            Item taken;
            if (!this.TryTakeInventoryItem(item, inventorySlotIndex, out taken))
            {
                return CompatibilityResult.Incompatible(item.Name + " is not available in the Inventory.");
            }

            character.Equipment.Set(item.SlotKind, taken ?? item.Create());
            if (previous != null)
            {
                this.Inventory.Add(previous);
            }

            this.RebuildAvailablePools();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryMoveEquipmentToCharacterActionSlot(
            ICharacterTemplate sourcePartyMember,
            ICharacterTemplate destinationPartyMember,
            EquipmentSlot slot)
        {
            CharacterLoadout source = this.EnsureCharacter(sourcePartyMember);
            Item item = source.Equipment.Get(slot);
            if (item == null)
            {
                return CompatibilityResult.Incompatible("That Action Slot is empty.");
            }

            CharacterLoadout destination = this.EnsureCharacter(destinationPartyMember);
            if (destination.Equipment.Get(slot) != null)
            {
                return CompatibilityResult.Incompatible("That Action Slot is occupied.");
            }

            source.Equipment.Set(slot, null);
            destination.Equipment.Set(slot, item);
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
            Item incomingItem = source.Equipment.Get(slot);
            Item occupantItem = destination.Equipment.Get(slot);
            source.Equipment.Set(slot, occupantItem);
            destination.Equipment.Set(slot, incomingItem);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnequip(ICharacterTemplate partyMember, EquipmentSlot slot)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            Item item = character.Equipment.Get(slot);
            if (item == null)
            {
                return CompatibilityResult.Incompatible("That slot is empty.");
            }

            character.Equipment.Set(slot, null);
            this.Inventory.Add(item);
            this.RebuildAvailablePools();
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

            Item taken = null;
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

                this.RebuildAvailablePools();
            }

            CompatibilityResult equipped = taken != null
                ? this.orbs.TryEquipAbilityOrbItemAt(partyMember, taken, slotIndex)
                : this.orbs.TryEquipAbilityOrbAt(partyMember, abilityOrb, slotIndex);
            if (!equipped.IsCompatible)
            {
                if (taken != null)
                {
                    this.Inventory.TryPlaceAt(inventorySlotIndex, taken);
                    this.RebuildAvailablePools();
                }

                return equipped;
            }

            if (taken == null)
            {
                this.Inventory.Remove(abilityOrb);
            }

            this.RebuildAvailablePools();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryMoveAbilityOrbToActionSlot(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            int slotIndex)
        {
            return this.orbs.TryMoveAbilityOrbToActionSlot(partyMember, abilityOrb, slotIndex);
        }

        public CompatibilityResult TryMoveAbilityOrbToCharacterActionSlot(
            ICharacterTemplate sourcePartyMember,
            ICharacterTemplate destinationPartyMember,
            IItemTemplate abilityOrb,
            int slotIndex)
        {
            return this.orbs.TryMoveAbilityOrbToCharacterActionSlot(
                sourcePartyMember,
                destinationPartyMember,
                abilityOrb,
                slotIndex);
        }

        public CompatibilityResult TryUnequipAbilityOrb(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            CharacterOrbLoadout character = this.orbs.Character(partyMember);
            EquippedAbilityOrb equipped = character.FindAbility(abilityOrb);
            if (equipped == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            Item abilityItem = this.orbs.EquippedAbilityOrbItem(partyMember, abilityOrb);
            CompatibilityResult unequipped = this.orbs.TryUnequipAbilityOrb(partyMember, abilityOrb);
            if (!unequipped.IsCompatible)
            {
                return unequipped;
            }

            if (abilityItem != null)
            {
                this.Inventory.Add(abilityItem);
            }
            else
            {
                this.Inventory.Add(abilityOrb);
            }

            this.RebuildAvailablePools();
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
            Item occupantItem = this.orbs.EquippedAbilityOrbItem(destinationPartyMember, occupant);
            CompatibilityResult swapped = this.orbs.TrySwapOccupiedAbilityOrb(
                destinationPartyMember,
                occupant,
                incoming,
                sourcePartyMember,
                incomingFromInventory);
            if (!swapped.IsCompatible)
            {
                return swapped;
            }

            if (incomingFromInventory)
            {
                this.Inventory.Remove(incoming);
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

                this.RebuildAvailablePools();
            }

            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult PreviewLink(IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            return this.orbs.PreviewLink(abilityOrb, supportOrb);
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

            this.RebuildAvailablePools();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryMoveSupportOrbToActionSlot(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            IItemTemplate supportOrb,
            int slotIndex)
        {
            return this.orbs.TryMoveSupportOrbToActionSlot(partyMember, abilityOrb, supportOrb, slotIndex);
        }

        public CompatibilityResult TryMoveSupportOrbToCharacterActionSlot(
            ICharacterTemplate sourcePartyMember,
            IItemTemplate sourceAbilityOrb,
            ICharacterTemplate destinationPartyMember,
            IItemTemplate destinationAbilityOrb,
            IItemTemplate supportOrb,
            int slotIndex)
        {
            return this.orbs.TryMoveSupportOrbToCharacterActionSlot(
                sourcePartyMember,
                sourceAbilityOrb,
                destinationPartyMember,
                destinationAbilityOrb,
                supportOrb,
                slotIndex);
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
            CompatibilityResult swapped = this.orbs.TrySwapOccupiedSupportOrb(
                destinationPartyMember,
                destinationAbilityOrb,
                occupant,
                incoming,
                sourcePartyMember,
                sourceAbilityOrb,
                incomingFromInventory);
            if (!swapped.IsCompatible)
            {
                return swapped;
            }

            if (incomingFromInventory)
            {
                this.Inventory.Remove(incoming);
                this.Inventory.Add(occupant);
                this.RebuildAvailablePools();
            }

            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnlinkSupport(ICharacterTemplate partyMember, IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            CompatibilityResult unlinked = this.orbs.TryUnlinkSupport(partyMember, abilityOrb, supportOrb);
            if (!unlinked.IsCompatible)
            {
                return unlinked;
            }

            this.Inventory.Add(supportOrb);
            this.RebuildAvailablePools();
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

            Item runtime;
            if (!this.TryTakeInventoryItem(passiveOrb, inventorySlotIndex, out runtime))
            {
                return CompatibilityResult.Incompatible(passiveOrb.Name + " is not available in the Inventory.");
            }

            if (runtime == null)
            {
                runtime = passiveOrb.Create();
            }

            CompatibilityResult assigned = this.passiveItems[partyMember].TryEquipAt(slotIndex, runtime);
            if (!assigned.IsCompatible)
            {
                this.Inventory.Add(runtime);
                this.RebuildAvailablePools();
                return assigned;
            }

            if (!character.TryPlacePassiveOrb(slotIndex, runtime))
            {
                this.passiveItems[partyMember].TryUnequip(passiveOrb, out _);
                this.Inventory.Add(runtime);
                this.RebuildAvailablePools();
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is occupied.");
            }

            this.RebuildAvailablePools();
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

            CompatibilityResult moved = this.passiveItems[partyMember].TryMove(passiveOrb, slotIndex);
            if (!moved.IsCompatible)
            {
                return moved;
            }

            character.TryMovePassiveOrb(fromSlotIndex, slotIndex);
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

            CompatibilityResult unequipped = this.passiveItems[sourcePartyMember].TryUnequip(passiveOrb, out Item passiveItem);
            if (!unequipped.IsCompatible)
            {
                return unequipped;
            }

            source.ClearPassiveOrb(passiveOrb);
            CompatibilityResult equipped = this.passiveItems[destinationPartyMember].TryEquipAt(slotIndex, passiveItem);
            if (!equipped.IsCompatible)
            {
                this.passiveItems[sourcePartyMember].TryEquipAt(sourceSlotIndex, passiveItem);
                source.TryPlacePassiveOrb(sourceSlotIndex, passiveItem);
                return equipped;
            }

            if (!destination.TryPlacePassiveOrb(slotIndex, passiveItem))
            {
                this.passiveItems[destinationPartyMember].TryUnequip(passiveOrb, out _);
                this.passiveItems[sourcePartyMember].TryEquipAt(sourceSlotIndex, passiveItem);
                source.TryPlacePassiveOrb(sourceSlotIndex, passiveItem);
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is occupied.");
            }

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

            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TrySwapOccupiedPassiveOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            bool incomingFromInventory)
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
                return this.SwapInventoryPassiveOrbIntoOccupiedSlot(destinationPartyMember, occupant, incoming);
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
            CompatibilityResult swapped = this.passiveItems[destinationPartyMember].TrySwap(occupant, incoming);
            if (!swapped.IsCompatible)
            {
                return swapped;
            }

            character.TrySwapPassiveOrbs(firstIndex, secondIndex);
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

            CompatibilityResult unequippedIncoming = this.passiveItems[sourcePartyMember].TryUnequip(incoming, out Item incomingItem);
            if (!unequippedIncoming.IsCompatible)
            {
                return unequippedIncoming;
            }

            CompatibilityResult unequippedOccupant = this.passiveItems[destinationPartyMember].TryUnequip(occupant, out Item occupantItem);
            if (!unequippedOccupant.IsCompatible)
            {
                this.passiveItems[sourcePartyMember].TryEquipAt(sourceIndex, incomingItem);
                return unequippedOccupant;
            }

            source.ClearPassiveOrb(incoming);
            destination.ClearPassiveOrb(occupant);

            CompatibilityResult equippedIncoming = this.passiveItems[destinationPartyMember].TryEquipAt(destinationIndex, incomingItem);
            if (!equippedIncoming.IsCompatible)
            {
                this.passiveItems[sourcePartyMember].TryEquipAt(sourceIndex, incomingItem);
                this.passiveItems[destinationPartyMember].TryEquipAt(destinationIndex, occupantItem);
                source.TryPlacePassiveOrb(sourceIndex, incomingItem);
                destination.TryPlacePassiveOrb(destinationIndex, occupantItem);
                return equippedIncoming;
            }

            CompatibilityResult equippedOccupant = this.passiveItems[sourcePartyMember].TryEquipAt(sourceIndex, occupantItem);
            if (!equippedOccupant.IsCompatible)
            {
                this.passiveItems[destinationPartyMember].TryUnequip(incoming, out _);
                this.passiveItems[sourcePartyMember].TryEquipAt(sourceIndex, incomingItem);
                this.passiveItems[destinationPartyMember].TryEquipAt(destinationIndex, occupantItem);
                source.TryPlacePassiveOrb(sourceIndex, incomingItem);
                destination.TryPlacePassiveOrb(destinationIndex, occupantItem);
                return equippedOccupant;
            }

            destination.TryPlacePassiveOrb(destinationIndex, incomingItem);
            source.TryPlacePassiveOrb(sourceIndex, occupantItem);
            return CompatibilityResult.Compatible();
        }

        private CompatibilityResult SwapInventoryPassiveOrbIntoOccupiedSlot(
            ICharacterTemplate partyMember,
            IItemTemplate occupant,
            IItemTemplate incoming)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            int occupantIndex = character.SlotIndexOfPassiveOrb(occupant);
            if (occupantIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Passive Orb is not equipped on this Character.");
            }

            Item incomingItem = incoming.Create();
            CompatibilityResult replaced = this.passiveItems[partyMember].TryReplace(occupant, incomingItem, out _);
            if (!replaced.IsCompatible)
            {
                return replaced;
            }

            if (!character.TryReplacePassiveOrb(occupantIndex, incomingItem))
            {
                return CompatibilityResult.Incompatible("That Passive Orb Action Slot is occupied.");
            }

            this.Inventory.Remove(incoming);
            this.Inventory.Add(occupant);
            this.RebuildAvailablePools();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnequipPassiveOrb(ICharacterTemplate partyMember, IItemTemplate passiveOrb)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            if (!this.ContainsPassiveOrb(character.PassiveOrbs, passiveOrb))
            {
                return CompatibilityResult.Incompatible("That Passive Orb is not equipped on this Character.");
            }

            CompatibilityResult unassigned = this.passiveItems[partyMember].TryUnequip(passiveOrb, out _);
            if (!unassigned.IsCompatible)
            {
                return unassigned;
            }

            character.ClearPassiveOrb(passiveOrb);
            this.Inventory.Add(passiveOrb);
            this.RebuildAvailablePools();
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
            this.RebuildAvailablePools();
            this.ClearMissingActionBarItems();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryPlaceActionBarItem(IItemTemplate item)
        {
            if (item == null || !this.catalog.Contains(item))
            {
                return CompatibilityResult.Incompatible("Unknown item.");
            }

            if (!item.IsConsumable)
            {
                return CompatibilityResult.Incompatible(item.Name + " cannot be placed on the action bar.");
            }

            if (this.AvailableCount(item) <= 0)
            {
                return CompatibilityResult.Incompatible(item.Name + " is not in the Inventory.");
            }

            if (this.ContainsItem(this.actionBarItems, item))
            {
                return CompatibilityResult.Compatible();
            }

            if (this.actionBarItems.Count >= MaxActionBarItems)
            {
                return CompatibilityResult.Incompatible("The action bar has no empty item slots.");
            }

            this.actionBarItems.Add(item);
            return CompatibilityResult.Compatible();
        }

        /// <summary>
        /// Places an Ability Library shortcut on the Character's Action Bar.
        /// The Ability stays in the Ability Library.
        /// </summary>
        public CompatibilityResult TryPlaceActionBarAbility(ICharacterTemplate partyMember, IAbilityTemplate ability)
        {
            if (partyMember == null)
            {
                return CompatibilityResult.Incompatible("Unknown Character.");
            }

            CharacterActionBar actionBar = this.EnsureActionBar(partyMember);
            return actionBar.TryPlaceAbility(ability, this.CurrentAbilityTemplates(partyMember));
        }

        public CompatibilityResult TryClearActionBarItem(IItemTemplate item)
        {
            if (!this.RemoveItem(this.actionBarItems, item))
            {
                return CompatibilityResult.Incompatible("That item is not on the action bar.");
            }

            return CompatibilityResult.Compatible();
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
            this.RebuildAvailablePools();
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
            this.RebuildAvailablePools();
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
            Item item = from.Equipment.Get(slot);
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

            this.RebuildAvailablePools();
        }

        public IItemTemplate EquippedItem(ICharacterTemplate partyMember, EquipmentSlot slot)
        {
            Item item = this.EnsureCharacter(partyMember).Equipment.Get(slot);
            return item != null ? item.Template : null;
        }

        public CompatibilityResult TryAddItem(IItemTemplate item)
        {
            if (item == null || !this.catalog.Contains(item))
            {
                return CompatibilityResult.Incompatible("Unknown item.");
            }

            this.Inventory.Add(item);
            this.RebuildAvailablePools();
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
            this.RebuildAvailablePools();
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

            this.RebuildAvailablePools();
            return CompatibilityResult.Compatible();
        }

        public Item TakeInventoryItemAt(int slotIndex)
        {
            Item item = this.Inventory.TakeAt(slotIndex);
            if (item != null)
            {
                this.RebuildAvailablePools();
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
            this.RebuildAvailablePools();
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

            this.RebuildAvailablePools();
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
            this.RebuildAvailablePools();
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
                CharacterLoadout character = this.characters[partyMember];
                character.Equipment.Set(EquipmentSlot.Weapon, null);
                character.Equipment.Set(EquipmentSlot.Armor, null);
                character.Equipment.Set(EquipmentSlot.Accessory, null);
                character.ClearPassiveOrbs();
                if (this.passiveItems.TryGetValue(partyMember, out PassiveItemLoadout passiveLoadout))
                {
                    while (passiveLoadout.PassiveItems.Count > 0)
                    {
                        passiveLoadout.TryUnequip(passiveLoadout.PassiveItems[0].Template, out _);
                    }
                }
            }

            this.orbs.Clear();
            this.Inventory.Clear();
            this.actionBarItems.Clear();
            this.RebuildAvailablePools();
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
                character.Equipment.Set(EquipmentSlot.Weapon, null);
                character.Equipment.Set(EquipmentSlot.Armor, null);
                character.Equipment.Set(EquipmentSlot.Accessory, null);
                character.ClearPassiveOrbs();
            }

            if (this.passiveItems.TryGetValue(partyMember, out PassiveItemLoadout passiveLoadout))
            {
                while (passiveLoadout.PassiveItems.Count > 0)
                {
                    passiveLoadout.TryUnequip(passiveLoadout.PassiveItems[0].Template, out _);
                }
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
            this.RebuildAvailablePools();
        }

        private void RebuildAvailablePools()
        {
            this.equipmentPool.Clear();
            this.passiveOrbPool.Clear();
            var abilityOrbs = new List<IItemTemplate>();
            var supportOrbs = new List<IItemTemplate>();
            for (int i = 0; i < this.Inventory.Items.Count; i++)
            {
                IItemTemplate item = this.Inventory.Items[i];
                if (item.Kind == ItemKind.Equipment || item.Kind == ItemKind.Consumable)
                {
                    if (this.AvailableCount(item) > 0)
                    {
                        this.equipmentPool.Add(item);
                    }
                }
                else if (item.Kind == ItemKind.PassiveOrb && this.AvailablePassiveCount(item) > 0)
                {
                    this.passiveOrbPool.Add(item);
                }
                else if (item.Kind == ItemKind.AbilityOrb && this.AvailableOrbCount(item) > 0)
                {
                    abilityOrbs.Add(item);
                }
                else if (item.Kind == ItemKind.SupportOrb && this.AvailableOrbCount(item) > 0)
                {
                    supportOrbs.Add(item);
                }
            }

            this.orbs.ReplacePools(abilityOrbs, supportOrbs);
            this.orbs.SyncUnequippedAbilityOrbItems(this.Inventory.OccupiedAbilityOrbs());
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

                CharacterOrbLoadout orbs = this.orbs.Character(partyMember);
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
            IReadOnlyList<Item> unequipped = this.orbs.UnequippedAbilityOrbs;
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
            for (int i = this.actionBarItems.Count - 1; i >= 0; i--)
            {
                if (this.EquipmentCount(this.actionBarItems[i]) <= 0)
                {
                    this.actionBarItems.RemoveAt(i);
                }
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
