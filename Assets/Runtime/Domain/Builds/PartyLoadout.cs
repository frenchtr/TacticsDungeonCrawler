using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Orbs;

namespace Tactics.Runtime.Domain.Builds
{
    /// <summary>
    /// Shared party inventory and per-character equipment, Passive Orbs, and Ability/Support Orb assignments.
    /// </summary>
    public sealed class PartyLoadout
    {
        public const int MaxPassiveOrbsPerCharacter = 2;
        public static readonly string[] Slice4HeroIds = { "brakka_s4", "iona_s4", "vex_s4", "orin_s4" };

        private readonly GameCatalog catalog;
        private readonly BuildEvaluator evaluator;
        private readonly Dictionary<string, CharacterBuildLoadout> characters = new Dictionary<string, CharacterBuildLoadout>();
        private readonly List<string> equipmentPool = new List<string>();
        private readonly List<string> passivePool = new List<string>();

        public PartyOrbLoadout Orbs { get; }
        public IReadOnlyList<string> EquipmentPool => this.equipmentPool;
        public IReadOnlyList<string> PassivePool => this.passivePool;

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
            loadout.Orbs.TryAssignAbility("brakka_s4", "orb_shield_wall");
            loadout.Orbs.TryLinkSupport("brakka_s4", "orb_heavy_strike", "support_increased_damage");
            loadout.Orbs.TryAssignAbility("iona_s4", "orb_healing_light");
            loadout.Orbs.TryLinkSupport("iona_s4", "orb_healing_light", "support_extended_range");
            loadout.Orbs.TryAssignAbility("vex_s4", "orb_shadowstep");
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
            loadout.AddEquipment("pendant_mercy");
            loadout.AddEquipment("viper_fang");
            loadout.AddEquipment("leather_coat");
            loadout.AddEquipment("emberwood_staff");
            loadout.AddEquipment("serrated_blade");
            loadout.AddEquipment("bulwark_plate");
            loadout.AddEquipment("executioner_axe");
            loadout.AddPassive("passive_vitality");
            loadout.AddPassive("passive_precision");
            loadout.AddPassive("passive_retaliation");
            loadout.AddPassive("passive_bulwark");
            loadout.AddPassive("passive_momentum");
            loadout.AddPassive("passive_executioner");
            loadout.AddPassive("passive_opportunist");
            loadout.AddPassive("passive_renewal");

            loadout.TryEquip("brakka_s4", "iron_sword");
            loadout.TryEquip("brakka_s4", "chain_vest");
            loadout.TryEquip("brakka_s4", "iron_ring");
            loadout.TryAssignPassive("brakka_s4", "passive_vitality");
            loadout.TryEquip("iona_s4", "blessed_mace");
            loadout.TryEquip("iona_s4", "silk_robe");
            loadout.TryEquip("iona_s4", "pendant_mercy");
            loadout.TryEquip("vex_s4", "viper_fang");
            loadout.TryEquip("vex_s4", "leather_coat");
            loadout.TryAssignPassive("vex_s4", "passive_precision");
            loadout.TryEquip("orin_s4", "emberwood_staff");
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
            return character;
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

        public CompatibilityResult TryEquip(string heroDefId, string itemId)
        {
            if (!this.catalog.Items.TryGetValue(itemId, out var item))
            {
                return CompatibilityResult.Incompatible("Unknown equipment.");
            }

            if (!this.equipmentPool.Contains(itemId))
            {
                return CompatibilityResult.Incompatible($"{item.name} is not in the party inventory.");
            }

            var character = this.EnsureCharacter(heroDefId);
            string previous = character.Equipment.Get(item.SlotKind);
            this.equipmentPool.Remove(itemId);
            if (!string.IsNullOrEmpty(previous))
            {
                this.equipmentPool.Add(previous);
            }

            character.Equipment.Set(item.SlotKind, itemId);
            this.equipmentPool.Sort(StringComparer.Ordinal);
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
            this.equipmentPool.Add(itemId);
            this.equipmentPool.Sort(StringComparer.Ordinal);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryAssignPassive(string heroDefId, string passiveId)
        {
            if (!this.catalog.Passives.TryGetValue(passiveId, out var passive) || string.IsNullOrEmpty(passive.id))
            {
                return CompatibilityResult.Incompatible("Unknown Passive Orb.");
            }

            if (!this.passivePool.Contains(passiveId))
            {
                return CompatibilityResult.Incompatible($"{passive.name} is not in the party inventory.");
            }

            var character = this.EnsureCharacter(heroDefId);
            if (character.PassiveOrbIds.Count >= MaxPassiveOrbsPerCharacter)
            {
                return CompatibilityResult.Incompatible("This character already has 2 Passive Orbs.");
            }

            this.passivePool.Remove(passiveId);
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

            character.PassiveOrbIds.Remove(passiveId);
            this.passivePool.Add(passiveId);
            this.passivePool.Sort(StringComparer.Ordinal);
            return CompatibilityResult.Compatible();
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
            if (this.catalog.Items.ContainsKey(itemId) && !this.equipmentPool.Contains(itemId) && !this.IsEquipped(itemId))
            {
                this.equipmentPool.Add(itemId);
                this.equipmentPool.Sort(StringComparer.Ordinal);
            }
        }

        private void AddPassive(string passiveId)
        {
            if (this.catalog.Passives.ContainsKey(passiveId) && !this.passivePool.Contains(passiveId) && !this.IsPassiveAssigned(passiveId))
            {
                this.passivePool.Add(passiveId);
                this.passivePool.Sort(StringComparer.Ordinal);
            }
        }

        private bool IsEquipped(string itemId)
        {
            foreach (var character in this.characters.Values)
            {
                if (character.Equipment.WeaponId == itemId || character.Equipment.ArmorId == itemId || character.Equipment.AccessoryId == itemId)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsPassiveAssigned(string passiveId)
        {
            foreach (var character in this.characters.Values)
            {
                if (character.PassiveOrbIds.Contains(passiveId))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
