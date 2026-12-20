using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Entities;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Builds
{
    /// <summary>
    /// Shared party inventory and per-character equipment, Passive Orbs, and Ability/Support Orb assignments.
    /// Inventory entries stack by id so repeated loot remains visible.
    /// </summary>
    public sealed class PartyLoadout : IPartyInventory
    {
        public const int MaxPassiveOrbsPerCharacter = 4;
        public const int MaxActionBarItems = 4;
        public static readonly string[] Slice4HeroIds = { "brakka_s4", "iona_s4", "vex_s4", "orin_s4" };

        private readonly GameCatalog catalog;
        private readonly BuildEvaluator evaluator;
        private readonly Dictionary<string, CharacterBuildLoadout> characters = new Dictionary<string, CharacterBuildLoadout>();
        private readonly Dictionary<string, PassiveItemLoadout> passiveItems = new Dictionary<string, PassiveItemLoadout>();
        private readonly Dictionary<string, int> equipmentCounts = new Dictionary<string, int>();
        private readonly Dictionary<string, int> passiveCounts = new Dictionary<string, int>();
        private readonly List<string> equipmentPool = new List<string>();
        private readonly List<string> passivePool = new List<string>();
        private readonly List<string> actionBarItems = new List<string>();

        public PartyOrbLoadout Orbs { get; }
        public IReadOnlyList<string> EquipmentPool => this.equipmentPool;
        public IReadOnlyList<string> PassivePool => this.passivePool;
        public IReadOnlyList<string> ActionBarItems => this.actionBarItems;

        public PartyLoadout(GameCatalog catalog)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.evaluator = new BuildEvaluator(this.catalog);
            this.Orbs = PartyOrbLoadout.CreateWithPools(this.catalog);
        }

        public static PartyLoadout CreateSandbox(GameCatalog catalog)
        {
            var loadout = new PartyLoadout(catalog);
            foreach (var heroId in Slice4HeroIds)
            {
                loadout.EnsureCharacter(heroId);
            }

            loadout.Orbs.TryAssignAbility("brakka_s4", "orb_heavy_strike");
            loadout.Orbs.TryAssignAbility("brakka_s4", "orb_challenge");
            loadout.Orbs.TryLinkSupport("brakka_s4", "orb_heavy_strike", "support_increased_damage");
            loadout.Orbs.TryAssignAbility("iona_s4", "orb_healing_light");
            loadout.Orbs.TryAssignAbility("iona_s4", "orb_ward");
            loadout.Orbs.TryLinkSupport("iona_s4", "orb_healing_light", "support_extended_range");
            loadout.Orbs.TryAssignAbility("vex_s4", "orb_shadowstep");
            loadout.Orbs.TryAssignAbility("vex_s4", "orb_hamstring");
            loadout.Orbs.TryAssignAbility("orin_s4", "orb_fireball");
            loadout.Orbs.TryAssignAbility("orin_s4", "orb_frost_nova");
            loadout.Orbs.TryLinkSupport("orin_s4", "orb_fireball", "support_increased_area");
            loadout.Orbs.TryLinkSupport("orin_s4", "orb_fireball", "support_burning");
            loadout.Orbs.TryLinkSupport("orin_s4", "orb_frost_nova", "support_reduced_cost");

            loadout.AddEquipment("iron_sword");
            loadout.AddEquipment("chain_vest");
            loadout.AddEquipment("iron_ring");
            loadout.AddEquipment("blessed_mace");
            loadout.AddEquipment("silk_robe");
            loadout.AddEquipment("silk_robe");
            loadout.AddEquipment("pendant_mercy");
            loadout.AddEquipment("viper_fang");
            loadout.AddEquipment("leather_coat");
            loadout.AddEquipment("emberwood_staff");
            loadout.AddEquipment("serrated_blade");
            loadout.AddEquipment("bulwark_plate");
            loadout.AddEquipment("executioner_axe");
            loadout.AddEquipment("oak_bow");
            loadout.AddEquipment("war_hammer");
            loadout.AddEquipment("scout_cloak");
            loadout.AddEquipment("luck_charm");
            loadout.AddEquipment("health_potion");
            loadout.AddEquipment("health_potion");
            loadout.AddPassive("passive_vitality");
            loadout.AddPassive("passive_precision");
            loadout.AddPassive("passive_retaliation");
            loadout.AddPassive("passive_bulwark");
            loadout.AddPassive("passive_momentum");
            loadout.AddPassive("passive_executioner");
            loadout.AddPassive("passive_opportunist");
            loadout.AddPassive("passive_renewal");
            loadout.AddPassive("passive_focus");
            loadout.AddPassive("passive_ironhide");

            loadout.TryEquip("brakka_s4", "iron_sword");
            loadout.TryEquip("brakka_s4", "chain_vest");
            loadout.TryEquip("brakka_s4", "iron_ring");
            loadout.TryAssignPassive("brakka_s4", "passive_vitality");
            loadout.TryAssignPassive("brakka_s4", "passive_bulwark");
            loadout.TryEquip("iona_s4", "blessed_mace");
            loadout.TryEquip("iona_s4", "silk_robe");
            loadout.TryEquip("iona_s4", "pendant_mercy");
            loadout.TryAssignPassive("iona_s4", "passive_renewal");
            loadout.TryEquip("vex_s4", "viper_fang");
            loadout.TryEquip("vex_s4", "leather_coat");
            loadout.TryAssignPassive("vex_s4", "passive_precision");
            loadout.TryEquip("orin_s4", "emberwood_staff");
            loadout.TryEquip("orin_s4", "silk_robe");
            loadout.TryAssignPassive("orin_s4", "passive_focus");
            return loadout;
        }

        public CharacterBuildLoadout EnsureCharacter(string heroDefId)
        {
            if (!this.characters.TryGetValue(heroDefId, out var character))
            {
                character = new CharacterBuildLoadout(heroDefId);
                this.characters[heroDefId] = character;
            }

            this.Orbs.EnsureCharacter(heroDefId);
            if (!this.passiveItems.ContainsKey(heroDefId))
            {
                this.passiveItems[heroDefId] = new PassiveItemLoadout();
            }

            return character;
        }

        public IReadOnlyList<Item> PassiveItems(string heroDefId)
        {
            this.EnsureCharacter(heroDefId);
            return this.passiveItems[heroDefId].PassiveItems;
        }

        public CharacterBuild Evaluate(string heroDefId)
        {
            return this.evaluator.Evaluate(heroDefId, this.EnsureCharacter(heroDefId), this.Orbs);
        }

        public List<AbilityDef> BuildAbilities(string heroDefId)
        {
            var abilities = new List<AbilityDef>();
            foreach (var modified in this.Evaluate(heroDefId).Abilities)
            {
                abilities.Add(modified.Ability);
            }

            return abilities;
        }

        public int EquipmentCount(string itemId)
        {
            return this.CountOf(this.equipmentCounts, itemId);
        }

        public int PassiveCount(string passiveId)
        {
            return this.CountOf(this.passiveCounts, passiveId);
        }

        public CompatibilityResult TryEquip(string heroDefId, string itemId)
        {
            if (!this.catalog.Items.TryGetValue(itemId, out var item))
            {
                return CompatibilityResult.Incompatible("Unknown equipment.");
            }

            if (item.IsConsumable)
            {
                return CompatibilityResult.Incompatible($"{item.name} cannot be equipped.");
            }

            if (this.EquipmentCount(itemId) <= 0)
            {
                return CompatibilityResult.Incompatible($"{item.name} is not in the party inventory.");
            }

            var character = this.EnsureCharacter(heroDefId);
            string previous = character.Equipment.Get(item.SlotKind);
            this.RemoveEquipment(itemId);
            if (!string.IsNullOrEmpty(previous))
            {
                this.AddEquipment(previous);
            }

            character.Equipment.Set(item.SlotKind, itemId);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnequip(string heroDefId, EquipmentSlot slot)
        {
            var character = this.EnsureCharacter(heroDefId);
            string itemId = character.Equipment.Get(slot);
            if (string.IsNullOrEmpty(itemId))
            {
                return CompatibilityResult.Incompatible("That slot is empty.");
            }

            character.Equipment.Set(slot, null);
            this.AddEquipment(itemId);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryAssignPassive(string heroDefId, string passiveId)
        {
            if (!this.catalog.Passives.TryGetValue(passiveId, out var passive) || string.IsNullOrEmpty(passive.id))
            {
                return CompatibilityResult.Incompatible("Unknown Passive Orb.");
            }

            if (this.PassiveCount(passiveId) <= 0)
            {
                return CompatibilityResult.Incompatible($"{passive.name} is not in the party inventory.");
            }

            var character = this.EnsureCharacter(heroDefId);
            if (character.PassiveOrbIds.Count >= MaxPassiveOrbsPerCharacter)
            {
                return CompatibilityResult.Incompatible("This character already has " + MaxPassiveOrbsPerCharacter + " Passive Orbs.");
            }

            CompatibilityResult assigned = this.passiveItems[heroDefId].TryAssign(this.CreatePassiveItem(passiveId));
            if (!assigned.IsCompatible)
            {
                return assigned;
            }

            this.RemovePassive(passiveId);
            character.PassiveOrbIds.Add(passiveId);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnassignPassive(string heroDefId, string passiveId)
        {
            var character = this.EnsureCharacter(heroDefId);
            if (!character.PassiveOrbIds.Contains(passiveId))
            {
                return CompatibilityResult.Incompatible("That Passive Orb is not assigned to this character.");
            }

            CompatibilityResult unassigned = this.passiveItems[heroDefId].TryUnassign(passiveId, out _);
            if (!unassigned.IsCompatible)
            {
                return unassigned;
            }

            character.PassiveOrbIds.Remove(passiveId);
            this.AddPassive(passiveId);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUseItem(string itemId)
        {
            if (!this.catalog.Items.TryGetValue(itemId, out var item))
            {
                return CompatibilityResult.Incompatible("Unknown item.");
            }

            if (!item.IsConsumable)
            {
                return CompatibilityResult.Incompatible($"{item.name} cannot be used.");
            }

            if (this.EquipmentCount(itemId) <= 0)
            {
                return CompatibilityResult.Incompatible($"{item.name} is not in the party inventory.");
            }

            this.RemoveEquipment(itemId);
            this.ClearMissingActionBarItems();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryPlaceActionBarItem(string itemId)
        {
            if (!this.catalog.Items.TryGetValue(itemId, out var item))
            {
                return CompatibilityResult.Incompatible("Unknown item.");
            }

            if (!item.IsConsumable)
            {
                return CompatibilityResult.Incompatible($"{item.name} cannot be placed on the action bar.");
            }

            if (this.EquipmentCount(itemId) <= 0)
            {
                return CompatibilityResult.Incompatible($"{item.name} is not in the party inventory.");
            }

            if (this.actionBarItems.Contains(itemId))
            {
                return CompatibilityResult.Compatible();
            }

            if (this.actionBarItems.Count >= MaxActionBarItems)
            {
                return CompatibilityResult.Incompatible("The action bar has no empty item slots.");
            }

            this.actionBarItems.Add(itemId);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryClearActionBarItem(string itemId)
        {
            if (!this.actionBarItems.Remove(itemId))
            {
                return CompatibilityResult.Incompatible("That item is not on the action bar.");
            }

            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryDropEquipment(string itemId)
        {
            if (!this.catalog.Items.TryGetValue(itemId, out var item))
            {
                return CompatibilityResult.Incompatible("Unknown item.");
            }

            if (this.EquipmentCount(itemId) <= 0)
            {
                return CompatibilityResult.Incompatible($"{item.name} is not in the party inventory.");
            }

            this.RemoveEquipment(itemId);
            this.ClearMissingActionBarItems();
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryDropPassive(string passiveId)
        {
            if (!this.catalog.Passives.TryGetValue(passiveId, out var passive) || string.IsNullOrEmpty(passive.id))
            {
                return CompatibilityResult.Incompatible("Unknown Passive Orb.");
            }

            if (this.PassiveCount(passiveId) <= 0)
            {
                return CompatibilityResult.Incompatible($"{passive.name} is not in the party inventory.");
            }

            this.RemovePassive(passiveId);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryDropEquipped(string heroDefId, EquipmentSlot slot)
        {
            string itemId = this.EquippedItemId(heroDefId, slot);
            var unequip = this.TryUnequip(heroDefId, slot);
            if (!unequip.IsCompatible)
            {
                return unequip;
            }

            return this.TryDropEquipment(itemId);
        }

        public CompatibilityResult TryDropAssignedPassive(string heroDefId, string passiveId)
        {
            var unassign = this.TryUnassignPassive(heroDefId, passiveId);
            if (!unassign.IsCompatible)
            {
                return unassign;
            }

            return this.TryDropPassive(passiveId);
        }

        public CompatibilityResult TryTransferEquipment(string fromHeroId, string toHeroId, EquipmentSlot slot)
        {
            var from = this.EnsureCharacter(fromHeroId);
            string itemId = from.Equipment.Get(slot);
            if (string.IsNullOrEmpty(itemId))
            {
                return CompatibilityResult.Incompatible("That slot is empty.");
            }

            var unequip = this.TryUnequip(fromHeroId, slot);
            if (!unequip.IsCompatible)
            {
                return unequip;
            }

            return this.TryEquip(toHeroId, itemId);
        }

        public CompatibilityResult TryTransferPassive(string fromHeroId, string toHeroId, string passiveId)
        {
            var unassign = this.TryUnassignPassive(fromHeroId, passiveId);
            if (!unassign.IsCompatible)
            {
                return unassign;
            }

            var assign = this.TryAssignPassive(toHeroId, passiveId);
            if (!assign.IsCompatible)
            {
                this.TryAssignPassive(fromHeroId, passiveId);
            }

            return assign;
        }

        public void Grant(CombatReward reward)
        {
            if (reward == null)
            {
                return;
            }

            foreach (var itemId in reward.EquipmentIds)
            {
                this.AddEquipment(itemId);
            }

            foreach (var passiveId in reward.PassiveOrbIds)
            {
                this.AddPassive(passiveId);
            }
        }

        public string EquippedItemId(string heroDefId, EquipmentSlot slot)
        {
            return this.EnsureCharacter(heroDefId).Equipment.Get(slot);
        }

        private void AddEquipment(string itemId)
        {
            if (!this.catalog.Items.ContainsKey(itemId))
            {
                return;
            }

            this.equipmentCounts[itemId] = this.EquipmentCount(itemId) + 1;
            this.RebuildPool(this.equipmentCounts, this.equipmentPool);
        }

        private void AddPassive(string passiveId)
        {
            if (!this.catalog.Passives.ContainsKey(passiveId))
            {
                return;
            }

            this.passiveCounts[passiveId] = this.PassiveCount(passiveId) + 1;
            this.RebuildPool(this.passiveCounts, this.passivePool);
        }

        private void RemoveEquipment(string itemId)
        {
            int next = this.EquipmentCount(itemId) - 1;
            if (next <= 0)
            {
                this.equipmentCounts.Remove(itemId);
            }
            else
            {
                this.equipmentCounts[itemId] = next;
            }

            this.RebuildPool(this.equipmentCounts, this.equipmentPool);
        }

        private void RemovePassive(string passiveId)
        {
            int next = this.PassiveCount(passiveId) - 1;
            if (next <= 0)
            {
                this.passiveCounts.Remove(passiveId);
            }
            else
            {
                this.passiveCounts[passiveId] = next;
            }

            this.RebuildPool(this.passiveCounts, this.passivePool);
        }

        private Item CreatePassiveItem(string passiveId)
        {
            if (this.catalog.ItemTemplates.TryGetValue(passiveId, out IItemTemplate template))
            {
                return template.Create();
            }

            return ItemDefinition.FromPassiveOrb(this.catalog.Passives[passiveId]).Create();
        }

        private int CountOf(Dictionary<string, int> counts, string id)
        {
            if (string.IsNullOrEmpty(id) || !counts.TryGetValue(id, out int count))
            {
                return 0;
            }

            return count;
        }

        private void RebuildPool(Dictionary<string, int> counts, List<string> pool)
        {
            pool.Clear();
            foreach (var pair in counts)
            {
                if (pair.Value > 0)
                {
                    pool.Add(pair.Key);
                }
            }

            pool.Sort(StringComparer.Ordinal);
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
    }
}
