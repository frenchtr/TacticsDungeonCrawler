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
        }

        public CompatibilityResult TryEquipAbilityOrb(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            CharacterOrbLoadout character = this.EnsureCharacter(partyMember);
            return this.TryEquipAbilityOrbAt(partyMember, abilityOrb, character.FirstEmptyAbilityOrbSlot());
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

            CompatibilityResult granted = this.grants[partyMember].TryGrantAt(slotIndex, abilityOrb.Create());
            if (!granted.IsCompatible)
            {
                return granted;
            }

            this.Remove(this.abilityOrbPool, abilityOrb);
            character.TryPlaceAbilityOrb(slotIndex, new EquippedAbilityOrb(abilityOrb));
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

        public CompatibilityResult CanSwapOccupiedAbilityOrb(
            ICharacterTemplate destinationPartyMember,
            IItemTemplate occupant,
            IItemTemplate incoming,
            ICharacterTemplate sourcePartyMember,
            bool incomingFromInventory)
        {
            if (!this.IsAbilityOrb(incoming))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (!this.IsAbilityOrb(occupant))
            {
                return CompatibilityResult.Incompatible("That Ability Orb Action Slot is empty.");
            }

            if (TemplateIdentity<IItemTemplate>.Same(incoming, occupant))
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
                if (!this.Contains(this.abilityOrbPool, incoming))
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

            if (!TemplateIdentity<ICharacterTemplate>.Same(destinationPartyMember, sourcePartyMember))
            {
                return CompatibilityResult.Incompatible("Ability Orbs can swap Action Slots on the same Character.");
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

            return this.SwapEquippedAbilityOrbs(destinationPartyMember, occupant, incoming);
        }

        public CompatibilityResult TryUnequipAbilityOrb(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            CharacterOrbLoadout character = this.EnsureCharacter(partyMember);
            EquippedAbilityOrb equipped = character.FindAbility(abilityOrb);
            if (equipped == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            CompatibilityResult unequipped = this.grants[partyMember].TryUnequip(abilityOrb, out _);
            if (!unequipped.IsCompatible)
            {
                return unequipped;
            }

            for (int i = 0; i < equipped.SupportOrbs.Count; i++)
            {
                this.supportOrbPool.Add(equipped.SupportOrbs[i]);
            }

            character.ClearAbilityOrb(abilityOrb);
            this.abilityOrbPool.Add(abilityOrb);
            this.abilityOrbPool.Sort(CompareItems);
            this.supportOrbPool.Sort(CompareItems);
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

            IAbilityTemplate ability = abilityOrb.GrantedAbility;
            CompatibilityResult compatibility = SupportCompatibility.Evaluate(ability, supportOrb);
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

            CharacterOrbLoadout character = this.EnsureCharacter(partyMember);
            if (character.FindAbility(abilityOrb) != null)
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

        private CompatibilityResult SwapEquippedAbilityOrbs(
            ICharacterTemplate partyMember,
            IItemTemplate firstAbilityOrb,
            IItemTemplate secondAbilityOrb)
        {
            CharacterOrbLoadout character = this.EnsureCharacter(partyMember);
            int firstIndex = character.IndexOfAbility(firstAbilityOrb);
            int secondIndex = character.IndexOfAbility(secondAbilityOrb);
            if (firstIndex < 0 || secondIndex < 0)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not equipped on this Character.");
            }

            character.TrySwapAbilityOrbs(firstIndex, secondIndex);
            return this.grants[partyMember].TrySwap(firstAbilityOrb, secondAbilityOrb);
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

            EquippedAbilityOrb equippedOccupant = character.AbilityOrbAt(occupantIndex);
            CompatibilityResult replaced = this.grants[partyMember].TryReplace(occupant, incoming.Create());
            if (!replaced.IsCompatible)
            {
                return replaced;
            }

            for (int i = 0; i < equippedOccupant.SupportOrbs.Count; i++)
            {
                this.supportOrbPool.Add(equippedOccupant.SupportOrbs[i]);
            }

            this.Remove(this.abilityOrbPool, incoming);
            character.TryReplaceAbilityOrb(occupantIndex, new EquippedAbilityOrb(incoming));
            this.abilityOrbPool.Add(occupant);
            this.abilityOrbPool.Sort(CompareItems);
            this.supportOrbPool.Sort(CompareItems);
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
