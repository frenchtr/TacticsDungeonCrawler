using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Tests.EditMode.Combat
{
    public class Slice4LoadoutTests
    {
        [Test]
        public void GivenSlice4Catalog_WhenLoaded_ThenEquipmentPassivesAndPowerAreAuthored()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            var encounter = CatalogFind.Encounter(catalog, "slice4");

            // Then
            Assert.IsTrue(encounter.Loadouts);
            Assert.IsTrue(encounter.Orbs);
            Assert.AreEqual(4, encounter.PartyMembers.Length);
            Assert.GreaterOrEqual(catalog.ItemTemplates.Count, 12);
            Assert.IsTrue(CatalogFind.Passive(catalog, "passive_vitality") != null);
            Assert.IsTrue(CatalogFind.Passive(catalog, "passive_renewal") != null);
            Assert.AreEqual(6, CatalogFind.Character(catalog, "brakka_s4").Power);
            Assert.AreEqual(StatKind.Power, CatalogFind.Ability(catalog, "s3_healing_light").Effects[0].Stat);
        }

        [Test]
        public void GivenEquippedVitalityWarrior_WhenLoadoutIsEvaluated_ThenMaxHealthIncludesBaseAndSources()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);

            // When
            var build = loadout.Evaluate(CatalogFind.Character(catalog, "brakka_s4"));

            // Then
            Assert.AreEqual(6, build.BasePower);
            Assert.Greater(build.Power, build.BasePower);
            Assert.Greater(build.MaxHealth, 12 + build.BaseToughness * 4);
            Assert.IsTrue(build.Contributions.Exists(c => c.Source == "Vitality" && c.Stat == "Max Health"));
            Assert.IsTrue(build.Contributions.Exists(c => c.Source == "Iron Sword" && c.Stat == "Power"));
        }

        [Test]
        public void GivenAssignedPassiveItem_WhenLoadoutIsEvaluated_ThenThePassiveItemOwnsTheVitalityGrant()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);

            // When
            Item vitality = loadout.PassiveItems(CatalogFind.Character(catalog, "brakka_s4"))[0];
            var build = loadout.Evaluate(CatalogFind.Character(catalog, "brakka_s4"));

            // Then
            Assert.AreEqual(ItemKind.PassiveOrb, vitality.Kind);
            Assert.AreEqual("passive_vitality", vitality.Passive.Id);
            Assert.IsTrue(build.PassiveOrbs.Contains(vitality.Passive));
            Assert.AreEqual(ItemKind.AbilityOrb, loadout.Orbs.AbilityItems(CatalogFind.Character(catalog, "brakka_s4"))[0].Kind);
        }

        [Test]
        public void GivenPartyInventory_WhenWeaponIsTransferred_ThenTheOtherCharacterReceivesIt()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);
            string original = loadout.EquippedItem(CatalogFind.Character(catalog, "vex_s4"), EquipmentSlot.Weapon)?.Id;

            // When
            var result = loadout.TryTransferEquipment(CatalogFind.Character(catalog, "vex_s4"), CatalogFind.Character(catalog, "brakka_s4"), EquipmentSlot.Weapon);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(original, loadout.EquippedItem(CatalogFind.Character(catalog, "brakka_s4"), EquipmentSlot.Weapon)?.Id);
            Assert.IsTrue(loadout.EquippedItem(CatalogFind.Character(catalog, "vex_s4"), EquipmentSlot.Weapon) == null);
        }

        [Test]
        public void GivenInventoryPassive_WhenAssigned_ThenTheEvaluatedLoadoutListsTheOrb()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);

            // When
            var assigned = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "iona_s4"), CatalogFind.Passive(catalog, "passive_ironhide"));
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var result = assigned;
            var build = loadout.Evaluate(CatalogFind.Character(catalog, "iona_s4"));

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            CollectionAssert.Contains(build.PassiveOrbs, CatalogFind.Passive(catalog, "passive_ironhide"));
            Assert.Greater(build.MaxHealth, 12 + build.Toughness * 4);
        }

        [Test]
        public void GivenHunterEdge_WhenComparedAgainstIronSword_ThenTheControlledDamagePerkIsVisible()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            string comparison = LoadoutInspector.Compare(catalog, CatalogFind.Item(catalog, "hunter_edge"), CatalogFind.Item(catalog, "iron_sword"));

            // Then
            StringAssert.Contains("Hunter's Edge", comparison);
            StringAssert.Contains("controlled", comparison.ToLowerInvariant());
        }

        [Test]
        public void GivenChangedEquipment_WhenSlice4CombatStarts_ThenTheCharacterUsesTheEvaluatedLoadout()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);
            loadout.TryUnequip(CatalogFind.Character(catalog, "brakka_s4"), EquipmentSlot.Weapon);
            loadout.TryEquip(CatalogFind.Character(catalog, "brakka_s4"), CatalogFind.Item(catalog, "executioner_axe"));
            var expected = loadout.Evaluate(CatalogFind.Character(catalog, "brakka_s4"));

            // When
            var world = new CombatTestWorld("slice4", catalog, loadout.Orbs, loadout);
            var warrior = world.PartyMember("brakka_s4");

            // Then
            Assert.AreEqual(expected.Power, warrior.Power);
            Assert.AreEqual(expected.MaxHealth, warrior.MaxHealth);
            Assert.AreEqual(expected.LowHealthDamageMult, warrior.LowHealthDamageMultiplier, 0.001f);
            Assert.Greater(warrior.Abilities.Count, 0);
        }

        [Test]
        public void GivenRetaliationOrb_WhenTheCharacterIsStruck_ThenTheAttackerTakesRetaliationThroughCombatResolution()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);
            var assigned = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "iona_s4"), CatalogFind.Passive(catalog, "passive_retaliation"));
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var world = new CombatTestWorld("slice4", catalog, loadout.Orbs, loadout);
            var cleric = world.PartyMember("iona_s4");
            var attackers = world.Enemies("skirmisher");
            var skirmisher = attackers[0];
            world.Place(cleric, new CellCoord(0, 0));
            world.Place(skirmisher, new CellCoord(1, 0));
            world.Ready(skirmisher);
            int attackerHp = skirmisher.Health;
            int lunge = world.AbilityIndex(skirmisher, "attack");

            // When
            var result = world.Session.Actions.Perform(skirmisher.Uid, lunge, cleric.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(cleric.IsAlive);
            Assert.Less(skirmisher.Health, attackerHp);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("Retaliation")));
        }

        [Test]
        public void GivenOpportunistOrb_WhenAttackingARootedEnemy_ThenOutgoingDamageUsesThePassiveMultiplier()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);
            var assigned = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "orin_s4"), CatalogFind.Passive(catalog, "passive_opportunist"));
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var world = new CombatTestWorld("slice4", catalog, loadout.Orbs, loadout);
            var mage = world.PartyMember("orin_s4");
            var bruiser = world.Enemy("bruiser");
            world.Place(mage, new CellCoord(0, 0));
            world.Place(bruiser, new CellCoord(2, 0));
            world.Ready(mage);
            bruiser.AddCondition(CatalogFind.Condition(catalog, "root"), 2, 0, mage.Uid);
            var resolver = new PassiveResolver();

            // When
            float multiplier = resolver.OutgoingDamageMultiplier(mage, bruiser, mage.Abilities[world.AbilityIndex(mage, "attack")]);

            // Then
            Assert.Greater(mage.OpportunistMultiplier, 1f);
            Assert.AreEqual(mage.OpportunistMultiplier, multiplier, 0.001f);
        }

        [Test]
        public void GivenRenewalOrb_WhenTheEncounterEnds_ThenThePartyMemberRegainsHealth()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);
            loadout.TryUnequipPassiveOrb(CatalogFind.Character(catalog, "iona_s4"), CatalogFind.Passive(catalog, "passive_renewal"));
            loadout.TryUnequipPassiveOrb(CatalogFind.Character(catalog, "brakka_s4"), CatalogFind.Passive(catalog, "passive_bulwark"));
            var assigned = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "brakka_s4"), CatalogFind.Passive(catalog, "passive_renewal"));
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var world = new CombatTestWorld("slice4", catalog, loadout.Orbs, loadout);
            var warrior = world.PartyMember("brakka_s4");
            warrior.SetHealth(warrior.MaxHealth - 10);
            int before = warrior.Health;

            // When
            foreach (int uid in world.Session.EnemyUids)
            {
                world.Session.Characters[uid].TrueDamage(999);
            }

            world.Session.CheckEnd();

            // Then
            Assert.IsTrue(world.Session.isOver);
            Assert.Greater(warrior.Health, before);
        }

        [Test]
        public void GivenSlice3Sandbox_WhenAbilityOrbsAreAssigned_ThenSupportCompositionStillWorks()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyOrbLoadout.CreateSandbox(catalog);

            // When
            var linked = loadout.TryLinkSupport(CatalogFind.Character(catalog, "orin_s3"), CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_increased_area"));
            Assert.IsTrue(linked.IsCompatible, linked.Reason);
            var fireball = loadout.Compose(CatalogFind.Character(catalog, "orin_s3"), CatalogFind.Item(catalog, "orb_fireball"));

            // Then
            Assert.AreEqual(2, fireball.Runtime.AreaRadius);
            Assert.AreEqual(1, fireball.LinkedSupports.Count);
        }

        [Test]
        public void GivenAnyCombatant_WhenTheEncounterStarts_ThenAttackAndDefendAreInnate()
        {
            // Given
            var world = new CombatTestWorld("slice4");

            // When
            var warrior = world.PartyMember("brakka_s4");
            var grunt = world.Enemies("bruiser")[0];

            // Then
            Assert.AreEqual("attack", warrior.Abilities[0].TemplateId);
            Assert.AreEqual("defend", warrior.Abilities[1].TemplateId);
            Assert.AreEqual("attack", grunt.Abilities[0].TemplateId);
            Assert.AreEqual("defend", grunt.Abilities[1].TemplateId);
            Assert.Greater(world.AbilityIndex(warrior, "s3_heavy_strike"), 1);
        }

        [Test]
        public void GivenSandboxParty_WhenInspected_ThenEachPartyMemberHasARoleKit()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);

            // When
            var warrior = loadout.Evaluate(CatalogFind.Character(catalog, "brakka_s4"));
            var cleric = loadout.Evaluate(CatalogFind.Character(catalog, "iona_s4"));
            var rogue = loadout.Evaluate(CatalogFind.Character(catalog, "vex_s4"));
            var mage = loadout.Evaluate(CatalogFind.Character(catalog, "orin_s4"));

            // Then
            Assert.AreEqual("iron_sword", loadout.EquippedItem(CatalogFind.Character(catalog, "brakka_s4"), EquipmentSlot.Weapon)?.Id);
            Assert.AreEqual("blessed_mace", loadout.EquippedItem(CatalogFind.Character(catalog, "iona_s4"), EquipmentSlot.Weapon)?.Id);
            Assert.AreEqual("viper_fang", loadout.EquippedItem(CatalogFind.Character(catalog, "vex_s4"), EquipmentSlot.Weapon)?.Id);
            Assert.AreEqual("emberwood_staff", loadout.EquippedItem(CatalogFind.Character(catalog, "orin_s4"), EquipmentSlot.Weapon)?.Id);
            Assert.AreEqual(1, warrior.AttackRange);
            Assert.AreEqual(1, cleric.AttackRange);
            Assert.AreEqual(1, rogue.AttackRange);
            Assert.AreEqual(2, mage.AttackRange);
            CollectionAssert.Contains(warrior.PassiveOrbs, CatalogFind.Passive(catalog, "passive_vitality"));
            CollectionAssert.Contains(cleric.PassiveOrbs, CatalogFind.Passive(catalog, "passive_renewal"));
            Assert.IsTrue(warrior.Abilities.Exists(a => a.Runtime.TemplateId == "s2_challenge"));
            Assert.IsTrue(cleric.Abilities.Exists(a => a.Runtime.TemplateId == "s2_ward"));
            Assert.IsTrue(rogue.Abilities.Exists(a => a.Runtime.TemplateId == "s2_hamstring"));
            Assert.Greater(loadout.EquipmentPool.Count, 0);
        }

        [Test]
        public void GivenOwnedPassive_WhenTheSamePassiveIsGrantedAgain_ThenTheInventoryCountIncreases()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);
            int before = loadout.PassiveCount(CatalogFind.Passive(catalog, "passive_renewal"));

            // When
            loadout.Grant(new Reward(
                "Test",
                new System.Collections.Generic.List<Tactics.Runtime.Domain.Items.IItemTemplate>(),
                new System.Collections.Generic.List<Tactics.Runtime.Domain.Passives.IPassiveTemplate> { CatalogFind.Passive(catalog, "passive_renewal") }));

            // Then
            Assert.AreEqual(before + 1, loadout.PassiveCount(CatalogFind.Passive(catalog, "passive_renewal")));
            CollectionAssert.Contains(loadout.PassivePool, CatalogFind.Passive(catalog, "passive_renewal"));
        }

        [Test]
        public void GivenDifferentRewardSeeds_WhenVictoryRewardsAreRolled_ThenTheGrantsCanDiffer()
        {
            // Given
            var catalog = new GameCatalog();
            var first = Reward.Roll(catalog, true, new CombatRandom((min, max) => min));
            var second = Reward.Roll(catalog, true, new CombatRandom((min, max) => max - 1));

            // When
            string firstKey = string.Join(",", first.Equipment) + "|" + string.Join(",", first.PassiveOrbs);
            string secondKey = string.Join(",", second.Equipment) + "|" + string.Join(",", second.PassiveOrbs);

            // Then
            Assert.Greater(first.Equipment.Count, 0);
            Assert.Greater(second.Equipment.Count, 0);
            Assert.AreNotEqual(firstKey, secondKey);
        }

        [Test]
        public void GivenInventoryItem_WhenDropped_ThenTheInventoryCountDecreases()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);
            int before = loadout.EquipmentCount(CatalogFind.Item(catalog, "oak_bow"));

            // When
            var result = loadout.TryDropEquipment(CatalogFind.Item(catalog, "oak_bow"));

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(before - 1, loadout.EquipmentCount(CatalogFind.Item(catalog, "oak_bow")));
        }

        [Test]
        public void GivenHealthPotion_WhenUsed_ThenThePotionLeavesTheInventory()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);
            int before = loadout.EquipmentCount(CatalogFind.Item(catalog, "health_potion"));

            // When
            var used = loadout.TryUseItem(CatalogFind.Item(catalog, "health_potion"));
            var equipped = loadout.TryEquip(CatalogFind.Character(catalog, "brakka_s4"), CatalogFind.Item(catalog, "health_potion"));

            // Then
            Assert.IsTrue(used.IsCompatible, used.Reason);
            Assert.AreEqual(before - 1, loadout.EquipmentCount(CatalogFind.Item(catalog, "health_potion")));
            Assert.IsFalse(equipped.IsCompatible);
        }

        [Test]
        public void GivenWarriorLoadout_WhenPowerIsInspected_ThenItemContributionsAreListed()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);
            var build = loadout.Evaluate(CatalogFind.Character(catalog, "brakka_s4"));

            // When
            string inspection = LoadoutInspector.DescribeStat(build, "Power");

            // Then
            StringAssert.Contains("Power", inspection);
            StringAssert.Contains("Iron Sword", inspection);
        }

        [Test]
        public void GivenOccupiedWeaponSlot_WhenAReplacementIsDescribed_ThenTheCompareIncludesTheWornItem()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);
            var worn = loadout.EquippedItem(CatalogFind.Character(catalog, "brakka_s4"), EquipmentSlot.Weapon);

            // When
            string occupied = LoadoutInspector.DescribeItem(CatalogFind.Item(catalog, "oak_bow"), worn);
            string empty = LoadoutInspector.DescribeItem(CatalogFind.Item(catalog, "oak_bow"), null);

            // Then
            StringAssert.Contains("Compared with Iron Sword", occupied);
            StringAssert.Contains("Oak Bow", occupied);
            Assert.AreEqual(1, occupied.Split(new[] { "Oak Bow" }, System.StringSplitOptions.None).Length - 1);
            Assert.IsFalse(empty.Contains("Compared with"));
        }

        [Test]
        public void GivenIronSword_WhenHoveredWithoutAWornCompare_ThenTheTooltipListsItemStats()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            string tooltip = LoadoutInspector.DescribeItem(CatalogFind.Item(catalog, "iron_sword"), null);

            // Then
            StringAssert.Contains("Iron Sword", tooltip);
            StringAssert.Contains("Power +1", tooltip);
            StringAssert.Contains("Damage +1", tooltip);
            StringAssert.Contains("Range 1", tooltip);
            Assert.IsFalse(tooltip.Contains("Compared with"));
        }

        [Test]
        public void GivenHeavyStrike_WhenHovered_ThenTheTooltipListsAbilityCombatDetails()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);
            var build = loadout.Evaluate(CatalogFind.Character(catalog, "brakka_s4"));
            var heavyStrike = build.Abilities.Find(ability => ability.Runtime.TemplateId == "s3_heavy_strike");

            // When
            string tooltip = LoadoutInspector.DescribeAbility(heavyStrike);

            // Then
            Assert.IsNotNull(heavyStrike);
            StringAssert.Contains("Heavy Strike", tooltip);
            StringAssert.Contains("AP", tooltip);
            StringAssert.Contains("Range", tooltip);
            StringAssert.Contains("Supports:", tooltip);
        }

        [Test]
        public void GivenEmptyAbilityOrbSlots_WhenFourAbilityOrbsAreEquipped_ThenAFifthIsRejected()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = new Party(catalog);
            loadout.EnsureCharacter(CatalogFind.Character(catalog, "brakka_s4"));

            // When
            var first = loadout.Orbs.TryEquipAbilityOrb(CatalogFind.Character(catalog, "brakka_s4"), CatalogFind.Item(catalog, "orb_heavy_strike"));
            var second = loadout.Orbs.TryEquipAbilityOrb(CatalogFind.Character(catalog, "brakka_s4"), CatalogFind.Item(catalog, "orb_challenge"));
            var third = loadout.Orbs.TryEquipAbilityOrb(CatalogFind.Character(catalog, "brakka_s4"), CatalogFind.Item(catalog, "orb_shield_wall"));
            var fourth = loadout.Orbs.TryEquipAbilityOrb(CatalogFind.Character(catalog, "brakka_s4"), CatalogFind.Item(catalog, "orb_hamstring"));
            var fifth = loadout.Orbs.TryEquipAbilityOrb(CatalogFind.Character(catalog, "brakka_s4"), CatalogFind.Item(catalog, "orb_shadowstep"));

            // Then
            Assert.IsTrue(first.IsCompatible);
            Assert.IsTrue(second.IsCompatible);
            Assert.IsTrue(third.IsCompatible);
            Assert.IsTrue(fourth.IsCompatible);
            Assert.IsFalse(fifth.IsCompatible);
            Assert.AreEqual(4, loadout.Orbs.Character(CatalogFind.Character(catalog, "brakka_s4")).AbilityOrbs.Count);
            Assert.AreEqual(4, CatalogFind.Item(catalog, "orb_heavy_strike").MaxLinkedSupportOrbs);
        }

        [Test]
        public void GivenAssignedAbilityOrb_WhenFourSupportsAreLinked_ThenAFifthIsRejected()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = new Party(catalog);
            loadout.EnsureCharacter(CatalogFind.Character(catalog, "orin_s4"));
            loadout.Orbs.TryEquipAbilityOrb(CatalogFind.Character(catalog, "orin_s4"), CatalogFind.Item(catalog, "orb_fireball"));

            // When
            var first = loadout.Orbs.TryLinkSupport(CatalogFind.Character(catalog, "orin_s4"), CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_increased_area"));
            var second = loadout.Orbs.TryLinkSupport(CatalogFind.Character(catalog, "orin_s4"), CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_burning"));
            var third = loadout.Orbs.TryLinkSupport(CatalogFind.Character(catalog, "orin_s4"), CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_multicast"));
            var fourth = loadout.Orbs.TryLinkSupport(CatalogFind.Character(catalog, "orin_s4"), CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_increased_damage"));
            var fifth = loadout.Orbs.TryLinkSupport(CatalogFind.Character(catalog, "orin_s4"), CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_reduced_cost"));

            // Then
            Assert.IsTrue(first.IsCompatible, first.Reason);
            Assert.IsTrue(second.IsCompatible, second.Reason);
            Assert.IsTrue(third.IsCompatible, third.Reason);
            Assert.IsTrue(fourth.IsCompatible, fourth.Reason);
            Assert.IsFalse(fifth.IsCompatible);
            Assert.AreEqual(4, loadout.Orbs.Character(CatalogFind.Character(catalog, "orin_s4")).FindAbility(CatalogFind.Item(catalog, "orb_fireball")).SupportOrbs.Count);
        }

        [Test]
        public void GivenEmptyPassiveOrbSlots_WhenFourPassiveOrbsAreEquipped_ThenAFifthIsRejected()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);
            loadout.TryUnequipPassiveOrb(CatalogFind.Character(catalog, "brakka_s4"), CatalogFind.Passive(catalog, "passive_vitality"));
            loadout.TryUnequipPassiveOrb(CatalogFind.Character(catalog, "brakka_s4"), CatalogFind.Passive(catalog, "passive_bulwark"));

            // When
            var first = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "brakka_s4"), CatalogFind.Passive(catalog, "passive_vitality"));
            var second = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "brakka_s4"), CatalogFind.Passive(catalog, "passive_bulwark"));
            var third = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "brakka_s4"), CatalogFind.Passive(catalog, "passive_momentum"));
            var fourth = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "brakka_s4"), CatalogFind.Passive(catalog, "passive_executioner"));
            var fifth = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "brakka_s4"), CatalogFind.Passive(catalog, "passive_ironhide"));

            // Then
            Assert.IsTrue(first.IsCompatible, first.Reason);
            Assert.IsTrue(second.IsCompatible, second.Reason);
            Assert.IsTrue(third.IsCompatible, third.Reason);
            Assert.IsTrue(fourth.IsCompatible, fourth.Reason);
            Assert.IsFalse(fifth.IsCompatible);
            Assert.AreEqual(4, loadout.Evaluate(CatalogFind.Character(catalog, "brakka_s4")).PassiveOrbs.Count);
        }

        [Test]
        public void GivenHealthPotion_WhenPlacedOnActionBar_ThenActionBarContainsPotion()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);

            // When
            var result = loadout.TryPlaceActionBarItem(CatalogFind.Item(catalog, "health_potion"));

            // Then
            Assert.IsTrue(result.IsCompatible);
            Assert.AreEqual(1, loadout.ActionBarItems.Count);
            Assert.AreEqual("health_potion", loadout.ActionBarItems[0].Id);
        }

        [Test]
        public void GivenActionBarPotion_WhenLastPotionIsUsed_ThenActionBarSlotClears()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);
            loadout.TryPlaceActionBarItem(CatalogFind.Item(catalog, "health_potion"));

            // When
            loadout.TryUseItem(CatalogFind.Item(catalog, "health_potion"));
            loadout.TryUseItem(CatalogFind.Item(catalog, "health_potion"));

            // Then
            Assert.AreEqual(0, loadout.EquipmentCount(CatalogFind.Item(catalog, "health_potion")));
            Assert.AreEqual(0, loadout.ActionBarItems.Count);
        }

        [Test]
        public void GivenStaffEquipped_WhenAttackIsResolved_ThenWeaponRangeIsUsed()
        {
            // Given
            var world = new CombatTestWorld("slice4");
            var mage = world.PartyMember("orin_s4");

            // When
            int attack = world.AbilityIndex(mage, "attack");

            // Then
            Assert.AreEqual(2, mage.Abilities[attack].Range);
            Assert.IsTrue(mage.Abilities[attack].HasTag("ranged"));
        }
    }
}
