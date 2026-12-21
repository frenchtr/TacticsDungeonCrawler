using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Passives;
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
        private readonly Dictionary<ICharacterTemplate, CharacterLoadout> characters = new Dictionary<ICharacterTemplate, CharacterLoadout>(TemplateIdentity<ICharacterTemplate>.Instance);
        private readonly Dictionary<ICharacterTemplate, PassiveItemLoadout> passiveItems = new Dictionary<ICharacterTemplate, PassiveItemLoadout>(TemplateIdentity<ICharacterTemplate>.Instance);
        private readonly List<IItemTemplate> equipmentPool = new List<IItemTemplate>();
        private readonly List<IPassiveTemplate> passivePool = new List<IPassiveTemplate>();
        private readonly List<IItemTemplate> actionBarItems = new List<IItemTemplate>();

        public PartyOrbLoadout Orbs { get; }
        public Tactics.Runtime.Domain.Party.Inventory.Inventory Inventory { get; }
        public IReadOnlyList<IItemTemplate> EquipmentPool => this.equipmentPool;
        public IReadOnlyList<IPassiveTemplate> PassivePool => this.passivePool;
        public IReadOnlyList<IItemTemplate> ActionBarItems => this.actionBarItems;
        public IReadOnlyList<ICharacterTemplate> PartyMembers { get; }

        public Party(GameCatalog catalog)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.evaluator = new LoadoutEvaluator(this.catalog);
            this.Inventory = new Tactics.Runtime.Domain.Party.Inventory.Inventory();
            this.Orbs = PartyOrbLoadout.CreateWithPools(this.catalog);
            this.PartyMembers = ResolvePartyMembers(this.catalog);
            this.AddOrbPoolsToInventory();
        }

        public static Party CreateSandbox(GameCatalog catalog)
        {
            var loadout = new Party(catalog);
            IReadOnlyList<ICharacterTemplate> partyMembers = loadout.PartyMembers;
            for (int i = 0; i < partyMembers.Count; i++)
            {
                loadout.EnsureCharacter(partyMembers[i]);
            }

            ICharacterTemplate brakka = CatalogFind.Character(catalog, "brakka_s4");
            ICharacterTemplate iona = CatalogFind.Character(catalog, "iona_s4");
            ICharacterTemplate vex = CatalogFind.Character(catalog, "vex_s4");
            ICharacterTemplate orin = CatalogFind.Character(catalog, "orin_s4");

            loadout.Orbs.TryEquipAbilityOrb(brakka, CatalogFind.Item(catalog, "orb_heavy_strike"));
            loadout.Orbs.TryEquipAbilityOrb(brakka, CatalogFind.Item(catalog, "orb_challenge"));
            loadout.Orbs.TryLinkSupport(brakka, CatalogFind.Item(catalog, "orb_heavy_strike"), CatalogFind.Item(catalog, "support_increased_damage"));
            loadout.Orbs.TryEquipAbilityOrb(iona, CatalogFind.Item(catalog, "orb_healing_light"));
            loadout.Orbs.TryEquipAbilityOrb(iona, CatalogFind.Item(catalog, "orb_ward"));
            loadout.Orbs.TryLinkSupport(iona, CatalogFind.Item(catalog, "orb_healing_light"), CatalogFind.Item(catalog, "support_extended_range"));
            loadout.Orbs.TryEquipAbilityOrb(vex, CatalogFind.Item(catalog, "orb_shadowstep"));
            loadout.Orbs.TryEquipAbilityOrb(vex, CatalogFind.Item(catalog, "orb_hamstring"));
            loadout.Orbs.TryEquipAbilityOrb(orin, CatalogFind.Item(catalog, "orb_fireball"));
            loadout.Orbs.TryEquipAbilityOrb(orin, CatalogFind.Item(catalog, "orb_frost_nova"));
            loadout.Orbs.TryLinkSupport(orin, CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_increased_area"));
            loadout.Orbs.TryLinkSupport(orin, CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_burning"));
            loadout.Orbs.TryLinkSupport(orin, CatalogFind.Item(catalog, "orb_frost_nova"), CatalogFind.Item(catalog, "support_reduced_cost"));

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
            loadout.AddPassive(CatalogFind.Passive(catalog, "passive_vitality"));
            loadout.AddPassive(CatalogFind.Passive(catalog, "passive_precision"));
            loadout.AddPassive(CatalogFind.Passive(catalog, "passive_retaliation"));
            loadout.AddPassive(CatalogFind.Passive(catalog, "passive_bulwark"));
            loadout.AddPassive(CatalogFind.Passive(catalog, "passive_momentum"));
            loadout.AddPassive(CatalogFind.Passive(catalog, "passive_executioner"));
            loadout.AddPassive(CatalogFind.Passive(catalog, "passive_opportunist"));
            loadout.AddPassive(CatalogFind.Passive(catalog, "passive_renewal"));
            loadout.AddPassive(CatalogFind.Passive(catalog, "passive_focus"));
            loadout.AddPassive(CatalogFind.Passive(catalog, "passive_ironhide"));

            loadout.TryEquip(brakka, CatalogFind.Item(catalog, "iron_sword"));
            loadout.TryEquip(brakka, CatalogFind.Item(catalog, "chain_vest"));
            loadout.TryEquip(brakka, CatalogFind.Item(catalog, "iron_ring"));
            loadout.TryEquipPassiveOrb(brakka, CatalogFind.Passive(catalog, "passive_vitality"));
            loadout.TryEquipPassiveOrb(brakka, CatalogFind.Passive(catalog, "passive_bulwark"));
            loadout.TryEquip(iona, CatalogFind.Item(catalog, "blessed_mace"));
            loadout.TryEquip(iona, CatalogFind.Item(catalog, "silk_robe"));
            loadout.TryEquip(iona, CatalogFind.Item(catalog, "pendant_mercy"));
            loadout.TryEquipPassiveOrb(iona, CatalogFind.Passive(catalog, "passive_renewal"));
            loadout.TryEquip(vex, CatalogFind.Item(catalog, "viper_fang"));
            loadout.TryEquip(vex, CatalogFind.Item(catalog, "leather_coat"));
            loadout.TryEquipPassiveOrb(vex, CatalogFind.Passive(catalog, "passive_precision"));
            loadout.TryEquip(orin, CatalogFind.Item(catalog, "emberwood_staff"));
            loadout.TryEquip(orin, CatalogFind.Item(catalog, "silk_robe"));
            loadout.TryEquipPassiveOrb(orin, CatalogFind.Passive(catalog, "passive_focus"));
            loadout.TryPlaceActionBarItem(CatalogFind.Item(catalog, "health_potion"));
            return loadout;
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

            this.Orbs.EnsureCharacter(partyMember);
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

        public EvaluatedLoadout Evaluate(ICharacterTemplate partyMember)
        {
            return this.evaluator.Evaluate(partyMember, this.EnsureCharacter(partyMember), this.Orbs);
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

            if (item.Kind == ItemKind.PassiveOrb && item.Passive != null)
            {
                return this.Inventory.Contains(item.Passive);
            }

            return false;
        }

        public int PassiveCount(IPassiveTemplate passive)
        {
            return this.AvailablePassiveCount(passive);
        }

        public int PassiveInventoryCount(IPassiveTemplate passive)
        {
            return this.Inventory.PassiveCount(passive);
        }

        public int AvailablePassiveCount(IPassiveTemplate passive)
        {
            int available = this.Inventory.PassiveCount(passive) - this.EquippedPassiveCount(passive);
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
            character.Equipment.Set(item.SlotKind, item);
            this.RebuildAvailablePools();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnequip(ICharacterTemplate partyMember, EquipmentSlot slot)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            IItemTemplate item = character.Equipment.Get(slot);
            if (item == null)
            {
                return CompatibilityResult.Incompatible("That slot is empty.");
            }

            character.Equipment.Set(slot, null);
            this.RebuildAvailablePools();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryEquipPassiveOrb(ICharacterTemplate partyMember, IPassiveTemplate passive)
        {
            if (passive == null || !this.catalog.Contains(passive))
            {
                return CompatibilityResult.Incompatible("Unknown Passive Orb.");
            }

            if (!this.Inventory.Contains(passive) || this.AvailablePassiveCount(passive) <= 0)
            {
                return CompatibilityResult.Incompatible(passive.Name + " is not available in the Inventory.");
            }

            CharacterLoadout character = this.EnsureCharacter(partyMember);
            if (character.PassiveOrbs.Count >= MaxPassiveOrbsPerCharacter)
            {
                return CompatibilityResult.Incompatible("This character already has " + MaxPassiveOrbsPerCharacter + " Passive Orbs.");
            }

            CompatibilityResult assigned = this.passiveItems[partyMember].TryEquip(this.CreatePassiveItem(passive));
            if (!assigned.IsCompatible)
            {
                return assigned;
            }

            character.PassiveOrbs.Add(passive);
            this.RebuildAvailablePools();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnequipPassiveOrb(ICharacterTemplate partyMember, IPassiveTemplate passive)
        {
            CharacterLoadout character = this.EnsureCharacter(partyMember);
            if (!this.ContainsPassive(character.PassiveOrbs, passive))
            {
                return CompatibilityResult.Incompatible("That Passive Orb is not equipped on this Character.");
            }

            IItemTemplate passiveItem = CatalogFind.ItemForPassive(this.catalog, passive);
            CompatibilityResult unassigned = this.passiveItems[partyMember].TryUnequip(passiveItem, out _);
            if (!unassigned.IsCompatible)
            {
                return unassigned;
            }

            this.RemovePassiveFromList(character.PassiveOrbs, passive);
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

        public CompatibilityResult TryDropPassive(IPassiveTemplate passive)
        {
            if (passive == null || !this.catalog.Contains(passive))
            {
                return CompatibilityResult.Incompatible("Unknown Passive Orb.");
            }

            if (this.AvailablePassiveCount(passive) <= 0)
            {
                return CompatibilityResult.Incompatible(passive.Name + " is not available in the Inventory.");
            }

            this.Inventory.Remove(passive);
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

        public CompatibilityResult TryDropAssignedPassive(ICharacterTemplate partyMember, IPassiveTemplate passive)
        {
            CompatibilityResult unassign = this.TryUnequipPassiveOrb(partyMember, passive);
            if (!unassign.IsCompatible)
            {
                return unassign;
            }

            return this.TryDropPassive(passive);
        }

        public CompatibilityResult TryTransferEquipment(ICharacterTemplate fromPartyMember, ICharacterTemplate toPartyMember, EquipmentSlot slot)
        {
            CharacterLoadout from = this.EnsureCharacter(fromPartyMember);
            IItemTemplate item = from.Equipment.Get(slot);
            if (item == null)
            {
                return CompatibilityResult.Incompatible("That slot is empty.");
            }

            CompatibilityResult unequip = this.TryUnequip(fromPartyMember, slot);
            if (!unequip.IsCompatible)
            {
                return unequip;
            }

            return this.TryEquip(toPartyMember, item);
        }

        public CompatibilityResult TryTransferPassive(ICharacterTemplate fromPartyMember, ICharacterTemplate toPartyMember, IPassiveTemplate passive)
        {
            CompatibilityResult unassign = this.TryUnequipPassiveOrb(fromPartyMember, passive);
            if (!unassign.IsCompatible)
            {
                return unassign;
            }

            CompatibilityResult assign = this.TryEquipPassiveOrb(toPartyMember, passive);
            if (!assign.IsCompatible)
            {
                this.TryEquipPassiveOrb(fromPartyMember, passive);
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
            return this.EnsureCharacter(partyMember).Equipment.Get(slot);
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

            this.Orbs.Clear();
            this.Inventory.Clear();
            this.actionBarItems.Clear();
            this.RebuildAvailablePools();
        }

        private static IReadOnlyList<ICharacterTemplate> ResolvePartyMembers(GameCatalog catalog)
        {
            return new ICharacterTemplate[]
            {
                CatalogFind.Character(catalog, "brakka_s4"),
                CatalogFind.Character(catalog, "iona_s4"),
                CatalogFind.Character(catalog, "vex_s4"),
                CatalogFind.Character(catalog, "orin_s4")
            };
        }

        private void AddOrbPoolsToInventory()
        {
            for (int i = 0; i < this.Orbs.AbilityOrbPool.Count; i++)
            {
                this.Inventory.Add(this.Orbs.AbilityOrbPool[i]);
            }

            for (int i = 0; i < this.Orbs.SupportOrbPool.Count; i++)
            {
                this.Inventory.Add(this.Orbs.SupportOrbPool[i]);
            }
        }

        private void AddEquipment(IItemTemplate item)
        {
            if (item == null || !this.catalog.Contains(item))
            {
                return;
            }

            this.Inventory.Add(item);
            this.RebuildAvailablePools();
        }

        private void AddPassive(IPassiveTemplate passive)
        {
            if (passive == null || !this.catalog.Contains(passive))
            {
                return;
            }

            this.Inventory.Add(passive);
            this.RebuildAvailablePools();
        }

        private Item CreatePassiveItem(IPassiveTemplate passive)
        {
            IItemTemplate item = CatalogFind.ItemForPassive(this.catalog, passive);
            if (item == null)
            {
                throw new InvalidOperationException("No Passive Orb item exists for " + (passive != null ? passive.Id : string.Empty));
            }

            return item.Create();
        }

        private void RebuildAvailablePools()
        {
            this.equipmentPool.Clear();
            for (int i = 0; i < this.Inventory.Items.Count; i++)
            {
                IItemTemplate item = this.Inventory.Items[i];
                if (item.Kind != ItemKind.Equipment && item.Kind != ItemKind.Consumable)
                {
                    continue;
                }

                if (this.AvailableCount(item) > 0)
                {
                    this.equipmentPool.Add(item);
                }
            }

            this.passivePool.Clear();
            for (int i = 0; i < this.Inventory.Passives.Count; i++)
            {
                IPassiveTemplate passive = this.Inventory.Passives[i];
                if (this.AvailablePassiveCount(passive) > 0)
                {
                    this.passivePool.Add(passive);
                }
            }
        }

        private int EquippedItemCount(IItemTemplate item)
        {
            int count = 0;
            foreach (CharacterLoadout character in this.characters.Values)
            {
                if (TemplateIdentity<IItemTemplate>.Same(character.Equipment.Weapon, item))
                {
                    count++;
                }

                if (TemplateIdentity<IItemTemplate>.Same(character.Equipment.Armor, item))
                {
                    count++;
                }

                if (TemplateIdentity<IItemTemplate>.Same(character.Equipment.Accessory, item))
                {
                    count++;
                }
            }

            return count;
        }

        private int EquippedPassiveCount(IPassiveTemplate passive)
        {
            int count = 0;
            foreach (CharacterLoadout character in this.characters.Values)
            {
                if (this.ContainsPassive(character.PassiveOrbs, passive))
                {
                    count++;
                }
            }

            return count;
        }

        private bool OrbIsHeld(IItemTemplate orb)
        {
            if (this.ContainsItem(this.Orbs.AbilityOrbPool, orb) || this.ContainsItem(this.Orbs.SupportOrbPool, orb))
            {
                return true;
            }

            IReadOnlyList<ICharacterTemplate> members = this.PartyMembers;
            for (int i = 0; i < members.Count; i++)
            {
                CharacterOrbLoadout character = this.Orbs.Character(members[i]);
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

        private bool ContainsPassive(IList<IPassiveTemplate> passives, IPassiveTemplate passive)
        {
            for (int i = 0; i < passives.Count; i++)
            {
                if (TemplateIdentity<IPassiveTemplate>.Same(passives[i], passive))
                {
                    return true;
                }
            }

            return false;
        }

        private void RemovePassiveFromList(IList<IPassiveTemplate> passives, IPassiveTemplate passive)
        {
            for (int i = 0; i < passives.Count; i++)
            {
                if (TemplateIdentity<IPassiveTemplate>.Same(passives[i], passive))
                {
                    passives.RemoveAt(i);
                    return;
                }
            }
        }

        private static int CompareItems(IItemTemplate left, IItemTemplate right)
        {
            string leftId = left != null ? left.Id : string.Empty;
            string rightId = right != null ? right.Id : string.Empty;
            return string.CompareOrdinal(leftId, rightId);
        }

        private static int ComparePassives(IPassiveTemplate left, IPassiveTemplate right)
        {
            string leftId = left != null ? left.Id : string.Empty;
            string rightId = right != null ? right.Id : string.Empty;
            return string.CompareOrdinal(leftId, rightId);
        }
    }
}
