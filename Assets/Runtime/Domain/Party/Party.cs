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
    /// Inventory membership includes equipped Items. Available pools hide equipped Items.
    /// </summary>
    public sealed class Party : IPartyInventory
    {
        public const int MaxPassiveOrbsPerCharacter = 4;
        public const int MaxActionBarItems = 4;

        private readonly GameCatalog catalog;
        private readonly LoadoutEvaluator evaluator;
        private readonly PartyOrbLoadout orbs;
        private readonly Dictionary<ICharacterTemplate, CharacterLoadout> characters = new Dictionary<ICharacterTemplate, CharacterLoadout>(TemplateIdentity<ICharacterTemplate>.Instance);
        private readonly Dictionary<ICharacterTemplate, PassiveItemLoadout> passiveItems = new Dictionary<ICharacterTemplate, PassiveItemLoadout>(TemplateIdentity<ICharacterTemplate>.Instance);
        private readonly List<IItemTemplate> equipmentPool = new List<IItemTemplate>();
        private readonly List<IItemTemplate> passiveOrbPool = new List<IItemTemplate>();
        private readonly List<IItemTemplate> actionBarItems = new List<IItemTemplate>();
        private readonly Dictionary<ICharacterTemplate, int> carriedHealth = new Dictionary<ICharacterTemplate, int>(TemplateIdentity<ICharacterTemplate>.Instance);

        public Tactics.Runtime.Domain.Party.Inventory.Inventory Inventory { get; }
        public IReadOnlyList<IItemTemplate> EquipmentPool => this.equipmentPool;
        public IReadOnlyList<IItemTemplate> PassiveOrbPool => this.passiveOrbPool;
        public IReadOnlyList<IItemTemplate> AbilityOrbPool => this.orbs.AbilityOrbPool;
        public IReadOnlyList<IItemTemplate> SupportOrbPool => this.orbs.SupportOrbPool;
        public IReadOnlyList<IItemTemplate> ActionBarItems => this.actionBarItems;
        public IReadOnlyList<ICharacterTemplate> PartyMembers { get; }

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
            this.PartyMembers = partyMembers ?? Array.Empty<ICharacterTemplate>();
        }

        public static Party CreateSandbox(GameCatalog catalog)
        {
            var loadout = new Party(catalog, ResolvePlaceholderPartyMembers(catalog));
            loadout.FillCatalogOrbPools();
            IReadOnlyList<ICharacterTemplate> partyMembers = loadout.PartyMembers;
            for (int i = 0; i < partyMembers.Count; i++)
            {
                loadout.EnsureCharacter(partyMembers[i]);
            }

            ICharacterTemplate brakka = CatalogFind.Character(catalog, "brakka_s4");
            ICharacterTemplate iona = CatalogFind.Character(catalog, "iona_s4");
            ICharacterTemplate vex = CatalogFind.Character(catalog, "vex_s4");
            ICharacterTemplate orin = CatalogFind.Character(catalog, "orin_s4");

            loadout.TryEquipAbilityOrb(brakka, CatalogFind.Item(catalog, "orb_heavy_strike"));
            loadout.TryEquipAbilityOrb(brakka, CatalogFind.Item(catalog, "orb_challenge"));
            loadout.TryLinkSupport(brakka, CatalogFind.Item(catalog, "orb_heavy_strike"), CatalogFind.Item(catalog, "support_increased_damage"));
            loadout.TryEquipAbilityOrb(iona, CatalogFind.Item(catalog, "orb_healing_light"));
            loadout.TryEquipAbilityOrb(iona, CatalogFind.Item(catalog, "orb_ward"));
            loadout.TryLinkSupport(iona, CatalogFind.Item(catalog, "orb_healing_light"), CatalogFind.Item(catalog, "support_extended_range"));
            loadout.TryEquipAbilityOrb(vex, CatalogFind.Item(catalog, "orb_shadowstep"));
            loadout.TryEquipAbilityOrb(vex, CatalogFind.Item(catalog, "orb_hamstring"));
            loadout.TryEquipAbilityOrb(orin, CatalogFind.Item(catalog, "orb_fireball"));
            loadout.TryEquipAbilityOrb(orin, CatalogFind.Item(catalog, "orb_frost_nova"));
            loadout.TryLinkSupport(orin, CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_increased_area"));
            loadout.TryLinkSupport(orin, CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_burning"));
            loadout.TryLinkSupport(orin, CatalogFind.Item(catalog, "orb_frost_nova"), CatalogFind.Item(catalog, "support_reduced_cost"));

            loadout.AddEquipment(CatalogFind.Item(catalog, "iron_sword"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "chain_vest"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "iron_ring"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "blessed_mace"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "silk_robe"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "silk_robe"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "pendant_mercy"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "viper_fang"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "leather_coat"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "emberwood_staff"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "serrated_blade"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "bulwark_plate"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "executioner_axe"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "oak_bow"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "war_hammer"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "scout_cloak"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "luck_charm"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "health_potion"));
            loadout.AddEquipment(CatalogFind.Item(catalog, "health_potion"));
            loadout.AddItem(CatalogFind.Item(catalog, "passive_vitality"));
            loadout.AddItem(CatalogFind.Item(catalog, "passive_precision"));
            loadout.AddItem(CatalogFind.Item(catalog, "passive_retaliation"));
            loadout.AddItem(CatalogFind.Item(catalog, "passive_bulwark"));
            loadout.AddItem(CatalogFind.Item(catalog, "passive_momentum"));
            loadout.AddItem(CatalogFind.Item(catalog, "passive_executioner"));
            loadout.AddItem(CatalogFind.Item(catalog, "passive_opportunist"));
            loadout.AddItem(CatalogFind.Item(catalog, "passive_renewal"));
            loadout.AddItem(CatalogFind.Item(catalog, "passive_focus"));
            loadout.AddItem(CatalogFind.Item(catalog, "passive_ironhide"));

            loadout.TryEquip(brakka, CatalogFind.Item(catalog, "iron_sword"));
            loadout.TryEquip(brakka, CatalogFind.Item(catalog, "chain_vest"));
            loadout.TryEquip(brakka, CatalogFind.Item(catalog, "iron_ring"));
            loadout.TryEquipPassiveOrb(brakka, CatalogFind.Item(catalog, "passive_vitality"));
            loadout.TryEquipPassiveOrb(brakka, CatalogFind.Item(catalog, "passive_bulwark"));
            loadout.TryEquip(iona, CatalogFind.Item(catalog, "blessed_mace"));
            loadout.TryEquip(iona, CatalogFind.Item(catalog, "silk_robe"));
            loadout.TryEquip(iona, CatalogFind.Item(catalog, "pendant_mercy"));
            loadout.TryEquipPassiveOrb(iona, CatalogFind.Item(catalog, "passive_renewal"));
            loadout.TryEquip(vex, CatalogFind.Item(catalog, "viper_fang"));
            loadout.TryEquip(vex, CatalogFind.Item(catalog, "leather_coat"));
            loadout.TryEquipPassiveOrb(vex, CatalogFind.Item(catalog, "passive_precision"));
            loadout.TryEquip(orin, CatalogFind.Item(catalog, "emberwood_staff"));
            loadout.TryEquip(orin, CatalogFind.Item(catalog, "silk_robe"));
            loadout.TryEquipPassiveOrb(orin, CatalogFind.Item(catalog, "passive_focus"));
            loadout.TryPlaceActionBarItem(CatalogFind.Item(catalog, "health_potion"));
            return loadout;
        }

        /// <summary>
        /// New-game Party: four rebuilt Characters with empty Loadouts.
        /// Prepare moves chosen Stash Items into the Inventory.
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
        /// Town restores every Party member to full Health, including Killed Characters.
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
            int available = this.Inventory.Count(item) - this.EquippedItemCount(item);
            return available < 0 ? 0 : available;
        }

        public bool ContainsInInventory(IItemTemplate item)
        {
            if (item == null)
            {
                return false;
            }

            if (this.Inventory.Contains(item))
            {
                return true;
            }

            if (item.Kind == ItemKind.AbilityOrb || item.Kind == ItemKind.SupportOrb)
            {
                return this.OrbIsHeld(item);
            }

            return false;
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
            int available = this.Inventory.Count(passiveOrb) - this.EquippedPassiveCount(passiveOrb);
            return available < 0 ? 0 : available;
        }

        public CompatibilityResult TryEquip(ICharacterTemplate partyMember, IItemTemplate item)
        {
            if (item == null || !this.catalog.Contains(item))
            {
                return CompatibilityResult.Incompatible("Unknown equipment.");
            }

            if (item.IsConsumable)
            {
                return CompatibilityResult.Incompatible(item.Name + " cannot be equipped.");
            }

            if (!this.ContainsInInventory(item) || this.AvailableCount(item) <= 0)
            {
                return CompatibilityResult.Incompatible(item.Name + " is not available in the Inventory.");
            }

            CharacterLoadout character = this.EnsureCharacter(partyMember);
            character.Equipment.Set(item.SlotKind, item.Create());
            this.RebuildAvailablePools();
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
            this.RebuildAvailablePools();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryEquipAbilityOrb(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            return this.orbs.TryEquipAbilityOrb(partyMember, abilityOrb);
        }

        public CompatibilityResult TryUnequipAbilityOrb(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            return this.orbs.TryUnequipAbilityOrb(partyMember, abilityOrb);
        }

        public CompatibilityResult TryLinkSupport(ICharacterTemplate partyMember, IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            return this.orbs.TryLinkSupport(partyMember, abilityOrb, supportOrb);
        }

        public CompatibilityResult TryUnlinkSupport(ICharacterTemplate partyMember, IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            return this.orbs.TryUnlinkSupport(partyMember, abilityOrb, supportOrb);
        }

        public CompatibilityResult TryEquipPassiveOrb(ICharacterTemplate partyMember, IItemTemplate passiveOrb)
        {
            if (passiveOrb == null || !this.catalog.Contains(passiveOrb) || passiveOrb.Kind != ItemKind.PassiveOrb)
            {
                return CompatibilityResult.Incompatible("Unknown Passive Orb.");
            }

            if (!this.Inventory.Contains(passiveOrb) || this.AvailablePassiveCount(passiveOrb) <= 0)
            {
                return CompatibilityResult.Incompatible(passiveOrb.Name + " is not available in the Inventory.");
            }

            CharacterLoadout character = this.EnsureCharacter(partyMember);
            if (character.PassiveOrbs.Count >= MaxPassiveOrbsPerCharacter)
            {
                return CompatibilityResult.Incompatible("This character already has " + MaxPassiveOrbsPerCharacter + " Passive Orbs.");
            }

            Item runtime = passiveOrb.Create();
            CompatibilityResult assigned = this.passiveItems[partyMember].TryEquip(runtime);
            if (!assigned.IsCompatible)
            {
                return assigned;
            }

            character.PassiveOrbs.Add(runtime);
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

            this.RemovePassiveOrbFromList(character.PassiveOrbs, passiveOrb);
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

        public void ReturnInventoryTo(Tactics.Runtime.Domain.Town.Stash stash)
        {
            if (stash == null)
            {
                throw new ArgumentNullException(nameof(stash));
            }

            IReadOnlyList<IItemTemplate> held = this.Inventory.Items;
            var copies = new List<IItemTemplate>();
            for (int i = 0; i < held.Count; i++)
            {
                IItemTemplate item = held[i];
                int count = this.Inventory.Count(item);
                for (int copy = 0; copy < count; copy++)
                {
                    copies.Add(item);
                }
            }

            this.ClearInventory();
            for (int i = 0; i < copies.Count; i++)
            {
                stash.Add(copies[i]);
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
                character.PassiveOrbs.Clear();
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

        private static IReadOnlyList<ICharacterTemplate> ResolvePlaceholderPartyMembers(GameCatalog catalog)
        {
            return new ICharacterTemplate[]
            {
                CatalogFind.Character(catalog, "brakka_s4"),
                CatalogFind.Character(catalog, "iona_s4"),
                CatalogFind.Character(catalog, "vex_s4"),
                CatalogFind.Character(catalog, "orin_s4")
            };
        }

        private void FillCatalogOrbPools()
        {
            PartyOrbLoadout catalogPools = PartyOrbLoadout.CreateWithPools(this.catalog);
            this.orbs.ReplacePools(catalogPools.AbilityOrbPool, catalogPools.SupportOrbPool);
            for (int i = 0; i < this.orbs.AbilityOrbPool.Count; i++)
            {
                this.Inventory.Add(this.orbs.AbilityOrbPool[i]);
            }

            for (int i = 0; i < this.orbs.SupportOrbPool.Count; i++)
            {
                this.Inventory.Add(this.orbs.SupportOrbPool[i]);
            }

            this.RebuildAvailablePools();
        }

        private void AddEquipment(IItemTemplate item)
        {
            this.AddItem(item);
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
            int available = this.Inventory.Count(orb) - this.EquippedOrbCount(orb);
            return available < 0 ? 0 : available;
        }

        private int EquippedOrbCount(IItemTemplate orb)
        {
            int count = 0;
            IReadOnlyList<ICharacterTemplate> members = this.PartyMembers;
            for (int i = 0; i < members.Count; i++)
            {
                CharacterOrbLoadout character = this.orbs.Character(members[i]);
                for (int a = 0; a < character.AbilityOrbs.Count; a++)
                {
                    EquippedAbilityOrb equipped = character.AbilityOrbs[a];
                    if (TemplateIdentity<IItemTemplate>.Same(equipped.AbilityOrb, orb))
                    {
                        count++;
                    }

                    if (this.ContainsItem(equipped.SupportOrbs, orb))
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private int EquippedItemCount(IItemTemplate item)
        {
            int count = 0;
            foreach (CharacterLoadout character in this.characters.Values)
            {
                if (this.SameEquipped(character.Equipment.Weapon, item))
                {
                    count++;
                }

                if (this.SameEquipped(character.Equipment.Armor, item))
                {
                    count++;
                }

                if (this.SameEquipped(character.Equipment.Accessory, item))
                {
                    count++;
                }
            }

            return count;
        }

        private int EquippedPassiveCount(IItemTemplate passiveOrb)
        {
            int count = 0;
            foreach (CharacterLoadout character in this.characters.Values)
            {
                if (this.ContainsPassiveOrb(character.PassiveOrbs, passiveOrb))
                {
                    count++;
                }
            }

            return count;
        }

        private bool OrbIsHeld(IItemTemplate orb)
        {
            if (this.ContainsItem(this.orbs.AbilityOrbPool, orb) || this.ContainsItem(this.orbs.SupportOrbPool, orb))
            {
                return true;
            }

            IReadOnlyList<ICharacterTemplate> members = this.PartyMembers;
            for (int i = 0; i < members.Count; i++)
            {
                CharacterOrbLoadout character = this.orbs.Character(members[i]);
                for (int a = 0; a < character.AbilityOrbs.Count; a++)
                {
                    EquippedAbilityOrb equipped = character.AbilityOrbs[a];
                    if (TemplateIdentity<IItemTemplate>.Same(equipped.AbilityOrb, orb) || this.ContainsItem(equipped.SupportOrbs, orb))
                    {
                        return true;
                    }
                }
            }

            return false;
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

        private bool ContainsPassiveOrb(IList<Item> passiveOrbs, IItemTemplate passiveOrb)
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

        private void RemovePassiveOrbFromList(IList<Item> passiveOrbs, IItemTemplate passiveOrb)
        {
            for (int i = 0; i < passiveOrbs.Count; i++)
            {
                if (passiveOrbs[i] != null && TemplateIdentity<IItemTemplate>.Same(passiveOrbs[i].Template, passiveOrb))
                {
                    passiveOrbs.RemoveAt(i);
                    return;
                }
            }
        }
    }
}
