using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Passives;

namespace Tactics.Runtime.Domain.Builds
{
    /// <summary>
    /// Shared party inventory and per-character equipment, Passive Orbs, and Ability/Support Orb assignments.
    /// Inventory entries stack by template identity so repeated loot remains visible.
    /// </summary>
    public sealed class PartyLoadout : IPartyInventory
    {
        public const int MaxPassiveOrbsPerCharacter = 4;
        public const int MaxActionBarItems = 4;

        private readonly GameCatalog catalog;
        private readonly BuildEvaluator evaluator;
        private readonly Dictionary<IActorTemplate, CharacterBuildLoadout> characters = new Dictionary<IActorTemplate, CharacterBuildLoadout>(TemplateIdentity<IActorTemplate>.Instance);
        private readonly Dictionary<IActorTemplate, PassiveItemLoadout> passiveItems = new Dictionary<IActorTemplate, PassiveItemLoadout>(TemplateIdentity<IActorTemplate>.Instance);
        private readonly Dictionary<IItemTemplate, int> equipmentCounts = new Dictionary<IItemTemplate, int>(TemplateIdentity<IItemTemplate>.Instance);
        private readonly Dictionary<IPassiveTemplate, int> passiveCounts = new Dictionary<IPassiveTemplate, int>(TemplateIdentity<IPassiveTemplate>.Instance);
        private readonly List<IItemTemplate> equipmentPool = new List<IItemTemplate>();
        private readonly List<IPassiveTemplate> passivePool = new List<IPassiveTemplate>();
        private readonly List<IItemTemplate> actionBarItems = new List<IItemTemplate>();

        public PartyOrbLoadout Orbs { get; }
        public IReadOnlyList<IItemTemplate> EquipmentPool => this.equipmentPool;
        public IReadOnlyList<IPassiveTemplate> PassivePool => this.passivePool;
        public IReadOnlyList<IItemTemplate> ActionBarItems => this.actionBarItems;
        public IReadOnlyList<IActorTemplate> Heroes => this.catalog.Slice4Heroes;

        public PartyLoadout(GameCatalog catalog)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.evaluator = new BuildEvaluator(this.catalog);
            this.Orbs = PartyOrbLoadout.CreateWithPools(this.catalog);
        }

        public static PartyLoadout CreateSandbox(GameCatalog catalog)
        {
            var loadout = new PartyLoadout(catalog);
            IReadOnlyList<IActorTemplate> heroes = catalog.Slice4Heroes;
            for (int i = 0; i < heroes.Count; i++)
            {
                loadout.EnsureCharacter(heroes[i]);
            }

            IActorTemplate brakka = CatalogFind.Actor(catalog, "brakka_s4");
            IActorTemplate iona = CatalogFind.Actor(catalog, "iona_s4");
            IActorTemplate vex = CatalogFind.Actor(catalog, "vex_s4");
            IActorTemplate orin = CatalogFind.Actor(catalog, "orin_s4");

            loadout.Orbs.TryAssignAbility(brakka, CatalogFind.Item(catalog, "orb_heavy_strike"));
            loadout.Orbs.TryAssignAbility(brakka, CatalogFind.Item(catalog, "orb_challenge"));
            loadout.Orbs.TryLinkSupport(brakka, CatalogFind.Item(catalog, "orb_heavy_strike"), CatalogFind.Item(catalog, "support_increased_damage"));
            loadout.Orbs.TryAssignAbility(iona, CatalogFind.Item(catalog, "orb_healing_light"));
            loadout.Orbs.TryAssignAbility(iona, CatalogFind.Item(catalog, "orb_ward"));
            loadout.Orbs.TryLinkSupport(iona, CatalogFind.Item(catalog, "orb_healing_light"), CatalogFind.Item(catalog, "support_extended_range"));
            loadout.Orbs.TryAssignAbility(vex, CatalogFind.Item(catalog, "orb_shadowstep"));
            loadout.Orbs.TryAssignAbility(vex, CatalogFind.Item(catalog, "orb_hamstring"));
            loadout.Orbs.TryAssignAbility(orin, CatalogFind.Item(catalog, "orb_fireball"));
            loadout.Orbs.TryAssignAbility(orin, CatalogFind.Item(catalog, "orb_frost_nova"));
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
            loadout.TryAssignPassive(brakka, CatalogFind.Passive(catalog, "passive_vitality"));
            loadout.TryAssignPassive(brakka, CatalogFind.Passive(catalog, "passive_bulwark"));
            loadout.TryEquip(iona, CatalogFind.Item(catalog, "blessed_mace"));
            loadout.TryEquip(iona, CatalogFind.Item(catalog, "silk_robe"));
            loadout.TryEquip(iona, CatalogFind.Item(catalog, "pendant_mercy"));
            loadout.TryAssignPassive(iona, CatalogFind.Passive(catalog, "passive_renewal"));
            loadout.TryEquip(vex, CatalogFind.Item(catalog, "viper_fang"));
            loadout.TryEquip(vex, CatalogFind.Item(catalog, "leather_coat"));
            loadout.TryAssignPassive(vex, CatalogFind.Passive(catalog, "passive_precision"));
            loadout.TryEquip(orin, CatalogFind.Item(catalog, "emberwood_staff"));
            loadout.TryEquip(orin, CatalogFind.Item(catalog, "silk_robe"));
            loadout.TryAssignPassive(orin, CatalogFind.Passive(catalog, "passive_focus"));
            return loadout;
        }

        public CharacterBuildLoadout EnsureCharacter(IActorTemplate hero)
        {
            if (hero == null)
            {
                throw new ArgumentNullException(nameof(hero));
            }

            if (!this.characters.TryGetValue(hero, out CharacterBuildLoadout character))
            {
                character = new CharacterBuildLoadout(hero);
                this.characters[hero] = character;
            }

            this.Orbs.EnsureCharacter(hero);
            if (!this.passiveItems.ContainsKey(hero))
            {
                this.passiveItems[hero] = new PassiveItemLoadout();
            }

            return character;
        }

        public IReadOnlyList<Item> PassiveItems(IActorTemplate hero)
        {
            this.EnsureCharacter(hero);
            return this.passiveItems[hero].PassiveItems;
        }

        public CharacterBuild Evaluate(IActorTemplate hero)
        {
            return this.evaluator.Evaluate(hero, this.EnsureCharacter(hero), this.Orbs);
        }

        public List<Ability> BuildAbilities(IActorTemplate hero)
        {
            var abilities = new List<Ability>();
            foreach (ModifiedAbility modified in this.Evaluate(hero).Abilities)
            {
                abilities.Add(modified.Runtime);
            }

            return abilities;
        }

        public int EquipmentCount(IItemTemplate item)
        {
            return this.CountOf(this.equipmentCounts, item);
        }

        public int PassiveCount(IPassiveTemplate passive)
        {
            return this.CountOf(this.passiveCounts, passive);
        }

        public CompatibilityResult TryEquip(IActorTemplate hero, IItemTemplate item)
        {
            if (item == null || !this.catalog.Contains(item))
            {
                return CompatibilityResult.Incompatible("Unknown equipment.");
            }

            if (item.IsConsumable)
            {
                return CompatibilityResult.Incompatible(item.Name + " cannot be equipped.");
            }

            if (this.EquipmentCount(item) <= 0)
            {
                return CompatibilityResult.Incompatible(item.Name + " is not in the party inventory.");
            }

            CharacterBuildLoadout character = this.EnsureCharacter(hero);
            IItemTemplate previous = character.Equipment.Get(item.SlotKind);
            this.RemoveEquipment(item);
            if (previous != null)
            {
                this.AddEquipment(previous);
            }

            character.Equipment.Set(item.SlotKind, item);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnequip(IActorTemplate hero, EquipmentSlot slot)
        {
            CharacterBuildLoadout character = this.EnsureCharacter(hero);
            IItemTemplate item = character.Equipment.Get(slot);
            if (item == null)
            {
                return CompatibilityResult.Incompatible("That slot is empty.");
            }

            character.Equipment.Set(slot, null);
            this.AddEquipment(item);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryAssignPassive(IActorTemplate hero, IPassiveTemplate passive)
        {
            if (passive == null || !this.catalog.Contains(passive))
            {
                return CompatibilityResult.Incompatible("Unknown Passive Orb.");
            }

            if (this.PassiveCount(passive) <= 0)
            {
                return CompatibilityResult.Incompatible(passive.Name + " is not in the party inventory.");
            }

            CharacterBuildLoadout character = this.EnsureCharacter(hero);
            if (character.PassiveOrbs.Count >= MaxPassiveOrbsPerCharacter)
            {
                return CompatibilityResult.Incompatible("This character already has " + MaxPassiveOrbsPerCharacter + " Passive Orbs.");
            }

            CompatibilityResult assigned = this.passiveItems[hero].TryAssign(this.CreatePassiveItem(passive));
            if (!assigned.IsCompatible)
            {
                return assigned;
            }

            this.RemovePassive(passive);
            character.PassiveOrbs.Add(passive);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnassignPassive(IActorTemplate hero, IPassiveTemplate passive)
        {
            CharacterBuildLoadout character = this.EnsureCharacter(hero);
            if (!this.ContainsPassive(character.PassiveOrbs, passive))
            {
                return CompatibilityResult.Incompatible("That Passive Orb is not assigned to this character.");
            }

            IItemTemplate passiveItem = CatalogFind.ItemForPassive(this.catalog, passive);
            CompatibilityResult unassigned = this.passiveItems[hero].TryUnassign(passiveItem, out _);
            if (!unassigned.IsCompatible)
            {
                return unassigned;
            }

            this.RemovePassiveFromList(character.PassiveOrbs, passive);
            this.AddPassive(passive);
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

            if (this.EquipmentCount(item) <= 0)
            {
                return CompatibilityResult.Incompatible(item.Name + " is not in the party inventory.");
            }

            this.RemoveEquipment(item);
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

            if (this.EquipmentCount(item) <= 0)
            {
                return CompatibilityResult.Incompatible(item.Name + " is not in the party inventory.");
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

            if (this.EquipmentCount(item) <= 0)
            {
                return CompatibilityResult.Incompatible(item.Name + " is not in the party inventory.");
            }

            this.RemoveEquipment(item);
            this.ClearMissingActionBarItems();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryDropPassive(IPassiveTemplate passive)
        {
            if (passive == null || !this.catalog.Contains(passive))
            {
                return CompatibilityResult.Incompatible("Unknown Passive Orb.");
            }

            if (this.PassiveCount(passive) <= 0)
            {
                return CompatibilityResult.Incompatible(passive.Name + " is not in the party inventory.");
            }

            this.RemovePassive(passive);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryDropEquipped(IActorTemplate hero, EquipmentSlot slot)
        {
            IItemTemplate item = this.EquippedItem(hero, slot);
            CompatibilityResult unequip = this.TryUnequip(hero, slot);
            if (!unequip.IsCompatible)
            {
                return unequip;
            }

            return this.TryDropEquipment(item);
        }

        public CompatibilityResult TryDropAssignedPassive(IActorTemplate hero, IPassiveTemplate passive)
        {
            CompatibilityResult unassign = this.TryUnassignPassive(hero, passive);
            if (!unassign.IsCompatible)
            {
                return unassign;
            }

            return this.TryDropPassive(passive);
        }

        public CompatibilityResult TryTransferEquipment(IActorTemplate fromHero, IActorTemplate toHero, EquipmentSlot slot)
        {
            CharacterBuildLoadout from = this.EnsureCharacter(fromHero);
            IItemTemplate item = from.Equipment.Get(slot);
            if (item == null)
            {
                return CompatibilityResult.Incompatible("That slot is empty.");
            }

            CompatibilityResult unequip = this.TryUnequip(fromHero, slot);
            if (!unequip.IsCompatible)
            {
                return unequip;
            }

            return this.TryEquip(toHero, item);
        }

        public CompatibilityResult TryTransferPassive(IActorTemplate fromHero, IActorTemplate toHero, IPassiveTemplate passive)
        {
            CompatibilityResult unassign = this.TryUnassignPassive(fromHero, passive);
            if (!unassign.IsCompatible)
            {
                return unassign;
            }

            CompatibilityResult assign = this.TryAssignPassive(toHero, passive);
            if (!assign.IsCompatible)
            {
                this.TryAssignPassive(fromHero, passive);
            }

            return assign;
        }

        public void Grant(CombatReward reward)
        {
            if (reward == null)
            {
                return;
            }

            for (int i = 0; i < reward.Equipment.Count; i++)
            {
                this.AddEquipment(reward.Equipment[i]);
            }

            for (int i = 0; i < reward.PassiveOrbs.Count; i++)
            {
                this.AddPassive(reward.PassiveOrbs[i]);
            }
        }

        public IItemTemplate EquippedItem(IActorTemplate hero, EquipmentSlot slot)
        {
            return this.EnsureCharacter(hero).Equipment.Get(slot);
        }

        private void AddEquipment(IItemTemplate item)
        {
            if (item == null || !this.catalog.Contains(item))
            {
                return;
            }

            this.equipmentCounts[item] = this.EquipmentCount(item) + 1;
            this.RebuildItemPool(this.equipmentCounts, this.equipmentPool);
        }

        private void AddPassive(IPassiveTemplate passive)
        {
            if (passive == null || !this.catalog.Contains(passive))
            {
                return;
            }

            this.passiveCounts[passive] = this.PassiveCount(passive) + 1;
            this.RebuildPassivePool();
        }

        private void RemoveEquipment(IItemTemplate item)
        {
            int next = this.EquipmentCount(item) - 1;
            if (next <= 0)
            {
                this.equipmentCounts.Remove(item);
            }
            else
            {
                this.equipmentCounts[item] = next;
            }

            this.RebuildItemPool(this.equipmentCounts, this.equipmentPool);
        }

        private void RemovePassive(IPassiveTemplate passive)
        {
            int next = this.PassiveCount(passive) - 1;
            if (next <= 0)
            {
                this.passiveCounts.Remove(passive);
            }
            else
            {
                this.passiveCounts[passive] = next;
            }

            this.RebuildPassivePool();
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

        private int CountOf<TTemplate>(Dictionary<TTemplate, int> counts, TTemplate template)
            where TTemplate : class
        {
            if (template == null || !counts.TryGetValue(template, out int count))
            {
                return 0;
            }

            return count;
        }

        private void RebuildItemPool(Dictionary<IItemTemplate, int> counts, List<IItemTemplate> pool)
        {
            pool.Clear();
            foreach (KeyValuePair<IItemTemplate, int> pair in counts)
            {
                if (pair.Value > 0)
                {
                    pool.Add(pair.Key);
                }
            }

            pool.Sort(CompareItems);
        }

        private void RebuildPassivePool()
        {
            this.passivePool.Clear();
            foreach (KeyValuePair<IPassiveTemplate, int> pair in this.passiveCounts)
            {
                if (pair.Value > 0)
                {
                    this.passivePool.Add(pair.Key);
                }
            }

            this.passivePool.Sort(ComparePassives);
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

        private bool ContainsItem(IList<IItemTemplate> items, IItemTemplate item)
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
