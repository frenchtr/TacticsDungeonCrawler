using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Domain.Party.Loadouts;

namespace Tactics.Runtime.Domain.Party.Orbs
{
    /// <summary>
    /// Runtime orb assignment for a party. Ability and Support Orbs are equipped as items.
    /// </summary>
    public sealed class PartyOrbLoadout
    {
        public const int MaxAbilityOrbsPerCharacter = 4;
        public const int MaxSupportOrbsPerAbility = 4;

        private readonly GameCatalog catalog;
        private readonly AbilityComposer composer = new AbilityComposer();
        private readonly Dictionary<ICharacterTemplate, CharacterOrbLoadout> characters = new Dictionary<ICharacterTemplate, CharacterOrbLoadout>(TemplateIdentity<ICharacterTemplate>.Instance);
        private readonly Dictionary<ICharacterTemplate, AbilityOrbLoadout> grants = new Dictionary<ICharacterTemplate, AbilityOrbLoadout>(TemplateIdentity<ICharacterTemplate>.Instance);
        private readonly List<IItemTemplate> abilityOrbPool = new List<IItemTemplate>();
        private readonly List<IItemTemplate> supportOrbPool = new List<IItemTemplate>();
        private readonly List<Item> unequippedAbilityOrbs = new List<Item>();

        public IReadOnlyList<IItemTemplate> AbilityOrbPool => this.abilityOrbPool;
        public IReadOnlyList<IItemTemplate> SupportOrbPool => this.supportOrbPool;

        public PartyOrbLoadout(GameCatalog catalog)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public static PartyOrbLoadout CreateWithPools(GameCatalog catalog)
        {
            var loadout = new PartyOrbLoadout(catalog);
            for (int i = 0; i < catalog.ItemTemplates.Count; i++)
            {
                IItemTemplate item = catalog.ItemTemplates[i];
                if (item == null)
                {
                    continue;
                }

                if (item.Kind == ItemKind.AbilityOrb)
                {
                    loadout.abilityOrbPool.Add(item);
                }
                else if (item.Kind == ItemKind.SupportOrb)
                {
                    loadout.supportOrbPool.Add(item);
                }
            }

            loadout.abilityOrbPool.Sort(CompareItems);
            loadout.supportOrbPool.Sort(CompareItems);
            loadout.SyncUnequippedAbilityOrbs(loadout.abilityOrbPool);
            return loadout;
        }

        public void ReplacePools(IReadOnlyList<IItemTemplate> abilityOrbs, IReadOnlyList<IItemTemplate> supportOrbs)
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
        public void SyncUnequippedAbilityOrbs(IReadOnlyList<IItemTemplate> abilityOrbCopies)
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
        public void SyncUnequippedAbilityOrbItems(IReadOnlyList<Item> abilityOrbItems)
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

        public Item FindAbilityOrbItem(IItemTemplate abilityOrb)
        {
            Item equipped = this.FindAbilityItem(abilityOrb);
            if (equipped != null)
            {
                return equipped;
            }

            return this.FindUnequippedAbilityOrb(abilityOrb);
        }

        public IReadOnlyList<IItemTemplate> LinkedSupportOrbs(IItemTemplate abilityOrb)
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

        public bool ContainsLinkedSupport(IItemTemplate supportOrb)
        {
            if (supportOrb == null)
            {
                return false;
            }

            foreach (KeyValuePair<ICharacterTemplate, AbilityOrbLoadout> pair in this.grants)
            {
                if (this.AbilityItemsContainSupport(pair.Value.AbilityItems, supportOrb))
                {
                    return true;
                }
            }

            return this.AbilityItemsContainSupport(this.unequippedAbilityOrbs, supportOrb);
        }

        public bool TryTakeUnequippedAbilityOrb(IItemTemplate abilityOrb, out Item abilityItem)
        {
            abilityItem = this.TakeMatchingAbilityOrb(this.unequippedAbilityOrbs, abilityOrb);
            return abilityItem != null;
        }

        public void AddUnequippedAbilityOrb(Item abilityItem)
        {
            if (abilityItem == null || abilityItem.Kind != ItemKind.AbilityOrb)
            {
                return;
            }

            this.unequippedAbilityOrbs.Add(abilityItem);
        }

        public IReadOnlyList<Item> UnequippedAbilityOrbs => this.unequippedAbilityOrbs;

        public CharacterOrbLoadout EnsureCharacter(ICharacterTemplate partyMember)
        {
            if (partyMember == null)
            {
                throw new ArgumentNullException(nameof(partyMember));
            }

            if (!this.characters.TryGetValue(partyMember, out CharacterOrbLoadout character))
            {
                character = new CharacterOrbLoadout(partyMember);
                this.characters[partyMember] = character;
            }

            if (!this.grants.ContainsKey(partyMember))
            {
                this.grants[partyMember] = new AbilityOrbLoadout();
            }

            return character;
        }

        public IReadOnlyList<Item> AbilityItems(ICharacterTemplate partyMember)
        {
            this.EnsureCharacter(partyMember);
            return this.grants[partyMember].AbilityItems;
        }

        public CharacterOrbLoadout Character(ICharacterTemplate partyMember)
        {
            return this.EnsureCharacter(partyMember);
        }

        public void Clear()
        {
            foreach (CharacterOrbLoadout character in this.characters.Values)
            {
                character.ClearAbilityOrbs();
            }

            foreach (AbilityOrbLoadout grant in this.grants.Values)
            {
                grant.Clear();
            }

            this.abilityOrbPool.Clear();
            this.supportOrbPool.Clear();
            this.unequippedAbilityOrbs.Clear();
        }

        public void ClearCharacter(ICharacterTemplate partyMember)
        {
            if (partyMember == null)
            {
                return;
            }

            this.EnsureCharacter(partyMember).ClearAbilityOrbs();
            this.grants[partyMember].Clear();
        }

        public CompatibilityResult TryEquipAbilityOrb(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            CharacterOrbLoadout character = this.EnsureCharacter(partyMember);
            return this.TryEquipAbilityOrbAt(partyMember, abilityOrb, character.FirstEmptyAbilityOrbSlot());
        }

        public Item EquippedAbilityOrbItem(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            if (partyMember == null || abilityOrb == null)
            {
                return null;
            }

            this.EnsureCharacter(partyMember);
            if (!this.grants.ContainsKey(partyMember))
            {
                return null;
            }

            int slotIndex = this.EnsureCharacter(partyMember).SlotIndexOfAbility(abilityOrb);
            return slotIndex < 0 ? null : this.grants[partyMember].AbilityItemAt(slotIndex);
        }

        public CompatibilityResult TryEquipAbilityOrbItemAt(ICharacterTemplate partyMember, Item abilityItem, int slotIndex)
        {
            if (abilityItem == null || !this.IsAbilityOrb(abilityItem.Template))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            CharacterOrbLoadout character = this.EnsureCharacter(partyMember);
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

            CompatibilityResult granted = this.grants[partyMember].TryGrantAt(slotIndex, abilityItem);
            if (!granted.IsCompatible)
            {
                return granted;
            }

            this.Remove(this.abilityOrbPool, abilityItem.Template);
            character.TryPlaceAbilityOrb(slotIndex, this.CreateEquippedAbilityOrb(abilityItem));
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryEquipAbilityOrbAt(ICharacterTemplate partyMember, IItemTemplate abilityOrb, int slotIndex)
        {
            if (!this.IsAbilityOrb(abilityOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (!this.Contains(this.abilityOrbPool, abilityOrb))
            {
                return CompatibilityResult.Incompatible(abilityOrb.Name + " is already equipped.");
            }

            CharacterOrbLoadout character = this.EnsureCharacter(partyMember);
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

            Item abilityItem = this.TakeMatchingAbilityOrb(this.unequippedAbilityOrbs, abilityOrb);
            if (abilityItem == null)
            {
                return CompatibilityResult.Incompatible(abilityOrb.Name + " is already equipped.");
            }

            CompatibilityResult granted = this.grants[partyMember].TryGrantAt(slotIndex, abilityItem);
            if (!granted.IsCompatible)
            {
                this.unequippedAbilityOrbs.Add(abilityItem);
                return granted;
            }

            this.Remove(this.abilityOrbPool, abilityOrb);
            character.TryPlaceAbilityOrb(slotIndex, this.CreateEquippedAbilityOrb(abilityItem));
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryMoveAbilityOrbToActionSlot(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            int slotIndex)
        {
            CharacterOrbLoadout character = this.EnsureCharacter(partyMember);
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

            CompatibilityResult moved = this.grants[partyMember].TryMove(abilityOrb, slotIndex);
            if (!moved.IsCompatible)
            {
                return moved;
            }

            character.TryMoveAbilityOrb(fromSlotIndex, slotIndex);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryMoveAbilityOrbToCharacterActionSlot(
            ICharacterTemplate sourcePartyMember,
            ICharacterTemplate destinationPartyMember,
            IItemTemplate abilityOrb,
            int slotIndex)
        {
            if (TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember))
            {
                return this.TryMoveAbilityOrbToActionSlot(sourcePartyMember, abilityOrb, slotIndex);
            }

            CharacterOrbLoadout source = this.EnsureCharacter(sourcePartyMember);
            int sourceSlotIndex = source.SlotIndexOfAbility(abilityOrb);
            EquippedAbilityOrb equipped = source.FindAbility(abilityOrb);
            if (equipped == null || sourceSlotIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            CharacterOrbLoadout destination = this.EnsureCharacter(destinationPartyMember);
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

            CompatibilityResult unequipped = this.grants[sourcePartyMember].TryUnequip(abilityOrb, out Item abilityItem);
            if (!unequipped.IsCompatible)
            {
                return unequipped;
            }

            source.ClearAbilityOrb(abilityOrb);
            CompatibilityResult granted = this.grants[destinationPartyMember].TryGrantAt(slotIndex, abilityItem);
            if (!granted.IsCompatible)
            {
                this.grants[sourcePartyMember].TryGrantAt(sourceSlotIndex, abilityItem);
                source.TryPlaceAbilityOrb(sourceSlotIndex, equipped);
                return granted;
            }

            destination.TryPlaceAbilityOrb(slotIndex, equipped);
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

            CharacterOrbLoadout destination = this.EnsureCharacter(destinationPartyMember);
            if (destination.FindAbility(occupant) == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            if (incomingFromInventory)
            {
                if (incomingMustBeAvailable && !this.Contains(this.abilityOrbPool, incoming))
                {
                    return CompatibilityResult.Incompatible(incoming.Name + " is already equipped.");
                }

                CompatibilityResult incomingFits = this.CanOccupyAbilityOrbActionSlot(destinationPartyMember, incoming);
                if (!incomingFits.IsCompatible)
                {
                    return incomingFits;
                }

                return this.CanOccupyInventory(occupant);
            }

            if (sourcePartyMember == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb has no source Action Slot.");
            }

            CharacterOrbLoadout source = this.EnsureCharacter(sourcePartyMember);
            if (source.FindAbility(incoming) == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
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

        public CompatibilityResult TrySwapOccupiedAbilityOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            bool incomingFromInventory)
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
                return this.SwapInventoryAbilityOrbIntoOccupiedSlot(destinationPartyMember, occupant, incoming);
            }

            return this.SwapEquippedAbilityOrbs(sourcePartyMember, destinationPartyMember, occupant, incoming);
        }

        public CompatibilityResult TryUnequipAbilityOrb(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            CharacterOrbLoadout character = this.EnsureCharacter(partyMember);
            EquippedAbilityOrb equipped = character.FindAbility(abilityOrb);
            if (equipped == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            CompatibilityResult unequipped = this.grants[partyMember].TryUnequip(abilityOrb, out Item removed);
            if (!unequipped.IsCompatible)
            {
                return unequipped;
            }

            character.ClearAbilityOrb(abilityOrb);
            this.unequippedAbilityOrbs.Add(removed);
            this.abilityOrbPool.Add(abilityOrb);
            this.abilityOrbPool.Sort(CompareItems);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryLinkSupport(ICharacterTemplate partyMember, IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            EquippedAbilityOrb equipped = this.EnsureCharacter(partyMember).FindAbility(abilityOrb);
            int slotLimit = this.SupportSlotLimit(abilityOrb);
            int slotIndex = equipped != null ? equipped.FirstEmptySupportOrbSlot(slotLimit) : -1;
            return this.TryLinkSupportAt(partyMember, abilityOrb, supportOrb, slotIndex);
        }

        public CompatibilityResult TryLinkSupportAt(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            IItemTemplate supportOrb,
            int slotIndex)
        {
            if (!this.IsSupportOrb(supportOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Support Orb.");
            }

            if (!this.Contains(this.supportOrbPool, supportOrb))
            {
                return CompatibilityResult.Incompatible(supportOrb.Name + " is already linked.");
            }

            CharacterOrbLoadout character = this.EnsureCharacter(partyMember);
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

            CompatibilityResult linkResult = this.grants[partyMember].TryLinkSupport(abilityOrb, supportOrb.Create());
            if (!linkResult.IsCompatible)
            {
                return linkResult;
            }

            this.Remove(this.supportOrbPool, supportOrb);
            equipped.TryPlaceSupportOrb(slotIndex, supportOrb);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryMoveSupportOrbToActionSlot(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            IItemTemplate supportOrb,
            int slotIndex)
        {
            CharacterOrbLoadout character = this.EnsureCharacter(partyMember);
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

        public CompatibilityResult TryMoveSupportOrbToCharacterActionSlot(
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

            CharacterOrbLoadout source = this.EnsureCharacter(sourcePartyMember);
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

            CharacterOrbLoadout destination = this.EnsureCharacter(destinationPartyMember);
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

            CompatibilityResult unlinked = this.grants[sourcePartyMember].TryUnlinkSupport(
                sourceAbilityOrb,
                supportOrb,
                out Item supportItem);
            if (!unlinked.IsCompatible)
            {
                return unlinked;
            }

            sourceAbility.ClearSupportOrb(supportOrb);
            CompatibilityResult linked = this.grants[destinationPartyMember].TryLinkSupport(
                destinationAbilityOrb,
                supportItem);
            if (!linked.IsCompatible)
            {
                this.grants[sourcePartyMember].TryLinkSupport(sourceAbilityOrb, supportItem);
                sourceAbility.TryPlaceSupportOrb(sourceSlotIndex, supportOrb);
                return linked;
            }

            destinationAbility.TryPlaceSupportOrb(slotIndex, supportOrb);
            return CompatibilityResult.Compatible();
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

            CharacterOrbLoadout destination = this.EnsureCharacter(destinationPartyMember);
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
                if (incomingMustBeAvailable && !this.Contains(this.supportOrbPool, incoming))
                {
                    return CompatibilityResult.Incompatible(incoming.Name + " is already linked.");
                }

                return this.CanSupportOccupyAbility(destinationAbilityOrb, destinationAbility, incoming, occupant, null);
            }

            if (sourcePartyMember == null || sourceAbilityOrb == null)
            {
                return CompatibilityResult.Incompatible("That Support Orb has no source Action Slot.");
            }

            CharacterOrbLoadout source = this.EnsureCharacter(sourcePartyMember);
            EquippedAbilityOrb sourceAbility = source.FindAbility(sourceAbilityOrb);
            if (sourceAbility == null || !this.Contains(sourceAbility.SupportOrbs, incoming))
            {
                return CompatibilityResult.Incompatible("That Support Orb is not linked to this ability.");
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

        public CompatibilityResult TrySwapOccupiedSupportOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate destinationAbilityOrb,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            IItemTemplate sourceAbilityOrb,
            bool incomingFromInventory)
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
                    incoming);
            }

            return this.SwapEquippedSupportOrbs(
                sourcePartyMember,
                destinationPartyMember,
                destinationAbilityOrb,
                occupant,
                sourceAbilityOrb,
                incoming);
        }

        public CompatibilityResult TryUnlinkSupport(ICharacterTemplate partyMember, IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            CharacterOrbLoadout character = this.EnsureCharacter(partyMember);
            EquippedAbilityOrb equipped = character.FindAbility(abilityOrb);
            if (equipped == null || !this.Contains(equipped.SupportOrbs, supportOrb))
            {
                return CompatibilityResult.Incompatible("That Support Orb is not linked to this ability.");
            }

            CompatibilityResult unlinked = this.grants[partyMember].TryUnlinkSupport(abilityOrb, supportOrb, out _);
            if (!unlinked.IsCompatible)
            {
                return unlinked;
            }

            equipped.ClearSupportOrb(supportOrb);
            this.supportOrbPool.Add(supportOrb);
            this.supportOrbPool.Sort(CompareItems);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult PreviewLink(IItemTemplate abilityOrb, IItemTemplate supportOrb)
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

        public ModifiedAbility Compose(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            EquippedAbilityOrb equipped = this.EnsureCharacter(partyMember).FindAbility(abilityOrb);
            if (equipped == null)
            {
                throw new InvalidOperationException("Ability Orb is not assigned: " + (abilityOrb != null ? abilityOrb.Id : string.Empty));
            }

            return this.ComposeEquipped(equipped);
        }

        public List<ModifiedAbility> ComposeCharacter(ICharacterTemplate partyMember)
        {
            var result = new List<ModifiedAbility>();
            foreach (EquippedAbilityOrb equipped in this.EnsureCharacter(partyMember).AbilityOrbs)
            {
                result.Add(this.ComposeEquipped(equipped));
            }

            return result;
        }

        public List<Ability> LoadoutAbilities(ICharacterTemplate partyMember)
        {
            var abilities = new List<Ability>();
            foreach (ModifiedAbility modified in this.ComposeCharacter(partyMember))
            {
                abilities.Add(modified.Runtime);
            }

            return abilities;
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

            CharacterOrbLoadout character = this.EnsureCharacter(partyMember);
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

            return CompatibilityResult.Compatible();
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

        private CompatibilityResult SwapInventorySupportOrbIntoOccupiedSlot(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            IItemTemplate occupant,
            IItemTemplate incoming)
        {
            CharacterOrbLoadout character = this.EnsureCharacter(partyMember);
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

            CompatibilityResult unlinked = this.grants[partyMember].TryUnlinkSupport(abilityOrb, occupant, out Item occupantItem);
            if (!unlinked.IsCompatible)
            {
                return unlinked;
            }

            CompatibilityResult linked = this.grants[partyMember].TryLinkSupport(abilityOrb, incoming.Create());
            if (!linked.IsCompatible)
            {
                this.grants[partyMember].TryLinkSupport(abilityOrb, occupantItem);
                return linked;
            }

            equipped.TryReplaceSupportOrb(occupantIndex, incoming);
            this.Remove(this.supportOrbPool, incoming);
            this.supportOrbPool.Add(occupant);
            this.supportOrbPool.Sort(CompareItems);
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
            CharacterOrbLoadout source = this.EnsureCharacter(sourcePartyMember);
            CharacterOrbLoadout destination = this.EnsureCharacter(destinationPartyMember);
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

            CompatibilityResult unlinkedIncoming = this.grants[sourcePartyMember].TryUnlinkSupport(sourceAbilityOrb, incoming, out Item incomingItem);
            if (!unlinkedIncoming.IsCompatible)
            {
                return unlinkedIncoming;
            }

            CompatibilityResult unlinkedOccupant = this.grants[destinationPartyMember].TryUnlinkSupport(destinationAbilityOrb, occupant, out Item occupantItem);
            if (!unlinkedOccupant.IsCompatible)
            {
                this.grants[sourcePartyMember].TryLinkSupport(sourceAbilityOrb, incomingItem);
                return unlinkedOccupant;
            }

            CompatibilityResult linkedIncoming = this.grants[destinationPartyMember].TryLinkSupport(destinationAbilityOrb, incomingItem);
            if (!linkedIncoming.IsCompatible)
            {
                this.grants[sourcePartyMember].TryLinkSupport(sourceAbilityOrb, incomingItem);
                this.grants[destinationPartyMember].TryLinkSupport(destinationAbilityOrb, occupantItem);
                return linkedIncoming;
            }

            CompatibilityResult linkedOccupant = this.grants[sourcePartyMember].TryLinkSupport(sourceAbilityOrb, occupantItem);
            if (!linkedOccupant.IsCompatible)
            {
                this.grants[destinationPartyMember].TryUnlinkSupport(destinationAbilityOrb, incoming, out _);
                this.grants[sourcePartyMember].TryLinkSupport(sourceAbilityOrb, incomingItem);
                this.grants[destinationPartyMember].TryLinkSupport(destinationAbilityOrb, occupantItem);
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
                CharacterOrbLoadout character = this.EnsureCharacter(destinationPartyMember);
                int firstIndex = character.IndexOfAbility(occupant);
                int secondIndex = character.IndexOfAbility(incoming);
                if (firstIndex < 0 || secondIndex < 0)
                {
                    return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
                }

                character.TrySwapAbilityOrbs(firstIndex, secondIndex);
                return this.grants[destinationPartyMember].TrySwap(occupant, incoming);
            }

            CharacterOrbLoadout source = this.EnsureCharacter(sourcePartyMember);
            CharacterOrbLoadout destination = this.EnsureCharacter(destinationPartyMember);
            int sourceIndex = source.IndexOfAbility(incoming);
            int destinationIndex = destination.IndexOfAbility(occupant);
            EquippedAbilityOrb incomingEquipped = source.FindAbility(incoming);
            EquippedAbilityOrb occupantEquipped = destination.FindAbility(occupant);
            if (sourceIndex < 0 || destinationIndex < 0 || incomingEquipped == null || occupantEquipped == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            CompatibilityResult unequippedIncoming = this.grants[sourcePartyMember].TryUnequip(incoming, out Item incomingItem);
            if (!unequippedIncoming.IsCompatible)
            {
                return unequippedIncoming;
            }

            CompatibilityResult unequippedOccupant = this.grants[destinationPartyMember].TryUnequip(occupant, out Item occupantItem);
            if (!unequippedOccupant.IsCompatible)
            {
                this.grants[sourcePartyMember].TryGrantAt(sourceIndex, incomingItem);
                return unequippedOccupant;
            }

            source.ClearAbilityOrb(incoming);
            destination.ClearAbilityOrb(occupant);

            CompatibilityResult grantedIncoming = this.grants[destinationPartyMember].TryGrantAt(destinationIndex, incomingItem);
            if (!grantedIncoming.IsCompatible)
            {
                this.grants[sourcePartyMember].TryGrantAt(sourceIndex, incomingItem);
                this.grants[destinationPartyMember].TryGrantAt(destinationIndex, occupantItem);
                source.TryPlaceAbilityOrb(sourceIndex, incomingEquipped);
                destination.TryPlaceAbilityOrb(destinationIndex, occupantEquipped);
                return grantedIncoming;
            }

            CompatibilityResult grantedOccupant = this.grants[sourcePartyMember].TryGrantAt(sourceIndex, occupantItem);
            if (!grantedOccupant.IsCompatible)
            {
                this.grants[destinationPartyMember].TryUnequip(incoming, out _);
                this.grants[sourcePartyMember].TryGrantAt(sourceIndex, incomingItem);
                this.grants[destinationPartyMember].TryGrantAt(destinationIndex, occupantItem);
                source.TryPlaceAbilityOrb(sourceIndex, incomingEquipped);
                destination.TryPlaceAbilityOrb(destinationIndex, occupantEquipped);
                return grantedOccupant;
            }

            destination.TryPlaceAbilityOrb(destinationIndex, incomingEquipped);
            source.TryPlaceAbilityOrb(sourceIndex, occupantEquipped);
            return CompatibilityResult.Compatible();
        }

        private CompatibilityResult SwapInventoryAbilityOrbIntoOccupiedSlot(
            ICharacterTemplate partyMember,
            IItemTemplate occupant,
            IItemTemplate incoming)
        {
            CharacterOrbLoadout character = this.EnsureCharacter(partyMember);
            int occupantIndex = character.IndexOfAbility(occupant);
            if (occupantIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            Item incomingItem = this.TakeMatchingAbilityOrb(this.unequippedAbilityOrbs, incoming);
            if (incomingItem == null)
            {
                return CompatibilityResult.Incompatible(incoming.Name + " is already equipped.");
            }

            CompatibilityResult replaced = this.grants[partyMember].TryReplace(occupant, incomingItem, out Item removedOccupant);
            if (!replaced.IsCompatible)
            {
                this.unequippedAbilityOrbs.Add(incomingItem);
                return replaced;
            }

            this.Remove(this.abilityOrbPool, incoming);
            character.TryReplaceAbilityOrb(occupantIndex, this.CreateEquippedAbilityOrb(incomingItem));
            this.unequippedAbilityOrbs.Add(removedOccupant);
            this.abilityOrbPool.Add(occupant);
            this.abilityOrbPool.Sort(CompareItems);
            return CompatibilityResult.Compatible();
        }

        private ModifiedAbility ComposeEquipped(EquippedAbilityOrb equipped)
        {
            Item abilityItem = this.FindAbilityItem(equipped.AbilityOrb);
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
            foreach (KeyValuePair<ICharacterTemplate, AbilityOrbLoadout> pair in this.grants)
            {
                IReadOnlyList<Item> items = pair.Value.AbilityItems;
                for (int i = 0; i < items.Count; i++)
                {
                    if (TemplateIdentity<IItemTemplate>.Same(items[i].Template, abilityOrb))
                    {
                        return items[i];
                    }
                }
            }

            return null;
        }

        private Item FindUnequippedAbilityOrb(IItemTemplate abilityOrb)
        {
            for (int i = 0; i < this.unequippedAbilityOrbs.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(this.unequippedAbilityOrbs[i].Template, abilityOrb))
                {
                    return this.unequippedAbilityOrbs[i];
                }
            }

            return null;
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
            var equipped = new EquippedAbilityOrb(abilityItem.Template);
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
