using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using Tactics.Tests.EditMode.Combat;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class Slice4LoadoutTests
    {
        [Test]
        public void GivenSlice4Catalog_WhenLoaded_ThenEquipmentPassivesAndPowerAreAuthored()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            var encounter = CatalogFind.Encounter(catalog, "ridge_watch");

            // Then
            Assert.AreEqual("ridge_watch", encounter.Id);
            Assert.AreEqual(4, encounter.PartyMembers.Length);
            Assert.GreaterOrEqual(catalog.ItemTemplates.Count, 12);
            Assert.IsTrue(CatalogFind.Item(catalog, "passive_vitality") != null);
            Assert.IsTrue(CatalogFind.Item(catalog, "passive_renewal") != null);
            Assert.AreEqual(6, CatalogFind.Character(catalog, "rowan").Power);
            Assert.AreEqual(StatKind.Power, CatalogFind.Ability(catalog, "s3_healing_light").Effects[0].Stat);
        }

        [Test]
        public void GivenEquippedVitalityWarrior_WhenLoadoutIsEvaluated_ThenMaxHealthIncludesBaseAndSources()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);

            // When
            var build = loadout.Evaluate(CatalogFind.Character(catalog, "rowan"));

            // Then
            Assert.AreEqual(6, build.BasePower);
            Assert.Greater(build.Power, build.BasePower);
            Assert.Greater(build.MaxHealth, 12 + build.BaseToughness * 4);
            Assert.IsTrue(build.Contributions.Exists(c => c.Source == "Vitality" && c.Stat == "Max Health"));
            Assert.IsTrue(build.Contributions.Exists(c => c.Source == "War Hammer" && c.Stat == "Power"));
        }

        [Test]
        public void GivenAssignedPassiveItem_WhenLoadoutIsEvaluated_ThenThePassiveItemOwnsTheVitalityGrant()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);

            // When
            Item vitality = loadout.PassiveItems(CatalogFind.Character(catalog, "rowan"))[0];
            var build = loadout.Evaluate(CatalogFind.Character(catalog, "rowan"));

            // Then
            Assert.AreEqual(ItemKind.PassiveOrb, vitality.Kind);
            Assert.AreEqual("passive_vitality", vitality.GrantedCondition.Id);
            Assert.IsTrue(build.PassiveOrbs.Contains(vitality.Template));
            Assert.AreEqual(ItemKind.AbilityOrb, loadout.AbilityItems(CatalogFind.Character(catalog, "rowan"))[0].Kind);
        }

        [Test]
        public void GivenPartyInventory_WhenWeaponIsTransferred_ThenTheOtherCharacterReceivesIt()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
            string original = loadout.EquippedItem(CatalogFind.Character(catalog, "nyx"), EquipmentSlot.Weapon)?.Id;

            // When
            var result = loadout.TryTransferEquipment(CatalogFind.Character(catalog, "nyx"), CatalogFind.Character(catalog, "rowan"), EquipmentSlot.Weapon);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(original, loadout.EquippedItem(CatalogFind.Character(catalog, "rowan"), EquipmentSlot.Weapon)?.Id);
            Assert.IsTrue(loadout.EquippedItem(CatalogFind.Character(catalog, "nyx"), EquipmentSlot.Weapon) == null);
        }

        [Test]
        public void GivenInventoryPassive_WhenAssigned_ThenTheEvaluatedLoadoutListsTheOrb()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
            loadout.TryAddItem(CatalogFind.Item(catalog, "passive_ironhide"));

            // When
            var assigned = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "sera"), CatalogFind.Item(catalog, "passive_ironhide"));
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var result = assigned;
            var build = loadout.Evaluate(CatalogFind.Character(catalog, "sera"));

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            CollectionAssert.Contains(build.PassiveOrbs, CatalogFind.Item(catalog, "passive_ironhide"));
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
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
            loadout.TryAddItem(CatalogFind.Item(catalog, "executioner_axe"));
            loadout.TryUnequip(CatalogFind.Character(catalog, "rowan"), EquipmentSlot.Weapon);
            loadout.TryEquip(CatalogFind.Character(catalog, "rowan"), CatalogFind.Item(catalog, "executioner_axe"));
            var expected = loadout.Evaluate(CatalogFind.Character(catalog, "rowan"));

            // When
            var world = new CombatTestWorld("ridge_watch", catalog, loadout);
            var warrior = world.PartyMember("rowan");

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
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
            loadout.TryAddItem(CatalogFind.Item(catalog, "passive_retaliation"));
            var assigned = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "sera"), CatalogFind.Item(catalog, "passive_retaliation"));
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var world = new CombatTestWorld("ridge_watch", catalog, loadout);
            var cleric = world.PartyMember("sera");
            var attackers = world.Enemies("skirmish_skirmisher");
            var skirmisher = attackers[0];
            world.Place(cleric, new CellCoord(0, 0));
            world.Place(skirmisher, new CellCoord(1, 0));
            world.Ready(skirmisher);
            int attackerHp = skirmisher.Health;
            int lunge = world.AbilityIndex(skirmisher, "attack");

            // When
            var result = world.Session.TryAbility(skirmisher.Uid, lunge, cleric.Cell);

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
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
            loadout.TryAddItem(CatalogFind.Item(catalog, "passive_opportunist"));
            var assigned = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "alden"), CatalogFind.Item(catalog, "passive_opportunist"));
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var world = new CombatTestWorld("ridge_watch", catalog, loadout);
            var mage = world.PartyMember("alden");
            var bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(0, 0));
            world.Place(bruiser, new CellCoord(2, 0));
            world.Ready(mage);
            bruiser.AddCondition(CatalogFind.Condition(catalog, "root"), 2, 0, mage.Uid);
            var resolver = new GrantedConditionResolver();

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
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
            loadout.TryUnequipPassiveOrb(CatalogFind.Character(catalog, "sera"), CatalogFind.Item(catalog, "passive_renewal"));
            loadout.TryUnequipPassiveOrb(CatalogFind.Character(catalog, "rowan"), CatalogFind.Item(catalog, "passive_bulwark"));
            var assigned = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "rowan"), CatalogFind.Item(catalog, "passive_renewal"));
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var world = new CombatTestWorld("ridge_watch", catalog, loadout);
            var warrior = world.PartyMember("rowan");
            warrior.SetHealth(warrior.MaxHealth - 10);
            int before = warrior.Health;

            // When
            world.DefeatSide("enemy");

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
            var loadout = StartingPartyFixture.CreateOrbLoadout(catalog);

            // When
            var fireball = loadout.Compose(CatalogFind.Character(catalog, "alden"), CatalogFind.Item(catalog, "orb_fireball"));

            // Then
            Assert.AreEqual(2, fireball.Runtime.AreaRadius);
            Assert.AreEqual(2, fireball.LinkedSupports.Count);
        }

        [Test]
        public void GivenAnyCombatant_WhenTheEncounterStarts_ThenAttackAndDefendAreInnate()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");

            // When
            var warrior = world.PartyMember("rowan");
            var grunt = world.Enemies("skirmish_bruiser")[0];

            // Then
            Assert.AreEqual("attack", warrior.Abilities[0].TemplateId);
            Assert.AreEqual("defend", warrior.Abilities[1].TemplateId);
            Assert.AreEqual("attack", grunt.Abilities[0].TemplateId);
            Assert.AreEqual("defend", grunt.Abilities[1].TemplateId);
            Assert.Greater(world.AbilityIndex(warrior, "s3_shield_wall"), 1);
        }

        [Test]
        public void GivenSandboxParty_WhenInspected_ThenEachPartyMemberHasARoleKit()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);

            // When
            var warrior = loadout.Evaluate(CatalogFind.Character(catalog, "rowan"));
            var cleric = loadout.Evaluate(CatalogFind.Character(catalog, "sera"));
            var rogue = loadout.Evaluate(CatalogFind.Character(catalog, "nyx"));
            var mage = loadout.Evaluate(CatalogFind.Character(catalog, "alden"));

            // Then
            Assert.AreEqual("war_hammer", loadout.EquippedItem(CatalogFind.Character(catalog, "rowan"), EquipmentSlot.Weapon)?.Id);
            Assert.AreEqual("blessed_mace", loadout.EquippedItem(CatalogFind.Character(catalog, "sera"), EquipmentSlot.Weapon)?.Id);
            Assert.AreEqual("viper_fang", loadout.EquippedItem(CatalogFind.Character(catalog, "nyx"), EquipmentSlot.Weapon)?.Id);
            Assert.AreEqual("emberwood_staff", loadout.EquippedItem(CatalogFind.Character(catalog, "alden"), EquipmentSlot.Weapon)?.Id);
            Assert.AreEqual(1, warrior.AttackRange);
            Assert.AreEqual(1, cleric.AttackRange);
            Assert.AreEqual(1, rogue.AttackRange);
            Assert.AreEqual(2, mage.AttackRange);
            CollectionAssert.Contains(warrior.PassiveOrbs, CatalogFind.Item(catalog, "passive_vitality"));
            CollectionAssert.Contains(cleric.PassiveOrbs, CatalogFind.Item(catalog, "passive_renewal"));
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
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
            int before = loadout.PassiveCount(CatalogFind.Item(catalog, "passive_renewal"));

            // When
            loadout.Grant(new Reward(
                "Test",
                new System.Collections.Generic.List<Tactics.Runtime.Domain.Items.IItemTemplate>(),
                new System.Collections.Generic.List<Tactics.Runtime.Domain.Items.IItemTemplate> { CatalogFind.Item(catalog, "passive_renewal") }));

            // Then
            Assert.AreEqual(before + 1, loadout.PassiveCount(CatalogFind.Item(catalog, "passive_renewal")));
            CollectionAssert.Contains(loadout.PassiveOrbPool, CatalogFind.Item(catalog, "passive_renewal"));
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
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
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
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
            int before = loadout.EquipmentCount(CatalogFind.Item(catalog, "health_potion"));

            // When
            var used = loadout.TryUseItem(CatalogFind.Item(catalog, "health_potion"));
            var equipped = loadout.TryEquip(CatalogFind.Character(catalog, "rowan"), CatalogFind.Item(catalog, "health_potion"));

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
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
            var build = loadout.Evaluate(CatalogFind.Character(catalog, "rowan"));

            // When
            string inspection = LoadoutInspector.DescribeStat(build, "Power");

            // Then
            StringAssert.Contains("Power", inspection);
            StringAssert.Contains("War Hammer", inspection);
        }

        [Test]
        public void GivenOccupiedWeaponSlot_WhenAReplacementIsDescribed_ThenTheCompareIncludesTheWornItem()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
            var worn = loadout.EquippedItem(CatalogFind.Character(catalog, "rowan"), EquipmentSlot.Weapon);

            // When
            string occupied = LoadoutInspector.DescribeItem(CatalogFind.Item(catalog, "oak_bow"), worn);
            string empty = LoadoutInspector.DescribeItem(CatalogFind.Item(catalog, "oak_bow"), null);

            // Then
            StringAssert.Contains("Compared with War Hammer", occupied);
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
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
            var build = loadout.Evaluate(CatalogFind.Character(catalog, "rowan"));
            var shieldWall = build.Abilities.Find(ability => ability.Runtime.TemplateId == "s3_shield_wall");

            // When
            string tooltip = LoadoutInspector.DescribeAbility(shieldWall);

            // Then
            Assert.IsNotNull(shieldWall);
            StringAssert.Contains("Shield Wall", tooltip);
            StringAssert.Contains("AP", tooltip);
            StringAssert.Contains("Range", tooltip);
            StringAssert.Contains("Supports:", tooltip);
        }

        [Test]
        public void GivenEmptyAbilityOrbSlots_WhenFourAbilityOrbsAreEquipped_ThenAFifthIsRejected()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = new PartyModel(catalog);
            loadout.EnsureCharacter(CatalogFind.Character(catalog, "rowan"));
            loadout.TryAddItem(CatalogFind.Item(catalog, "orb_heavy_strike"));
            loadout.TryAddItem(CatalogFind.Item(catalog, "orb_challenge"));
            loadout.TryAddItem(CatalogFind.Item(catalog, "orb_shield_wall"));
            loadout.TryAddItem(CatalogFind.Item(catalog, "orb_hamstring"));
            loadout.TryAddItem(CatalogFind.Item(catalog, "orb_shadowstep"));

            // When
            var first = loadout.TryEquipAbilityOrb(CatalogFind.Character(catalog, "rowan"), CatalogFind.Item(catalog, "orb_heavy_strike"));
            var second = loadout.TryEquipAbilityOrb(CatalogFind.Character(catalog, "rowan"), CatalogFind.Item(catalog, "orb_challenge"));
            var third = loadout.TryEquipAbilityOrb(CatalogFind.Character(catalog, "rowan"), CatalogFind.Item(catalog, "orb_shield_wall"));
            var fourth = loadout.TryEquipAbilityOrb(CatalogFind.Character(catalog, "rowan"), CatalogFind.Item(catalog, "orb_hamstring"));
            var fifth = loadout.TryEquipAbilityOrb(CatalogFind.Character(catalog, "rowan"), CatalogFind.Item(catalog, "orb_shadowstep"));

            // Then
            Assert.IsTrue(first.IsCompatible);
            Assert.IsTrue(second.IsCompatible);
            Assert.IsTrue(third.IsCompatible);
            Assert.IsTrue(fourth.IsCompatible);
            Assert.IsFalse(fifth.IsCompatible);
            Assert.AreEqual(4, loadout.CharacterOrbs(CatalogFind.Character(catalog, "rowan")).AbilityOrbs.Count);
            Assert.AreEqual(4, CatalogFind.Item(catalog, "orb_heavy_strike").MaxLinkedSupportOrbs);
        }

        [Test]
        public void GivenAssignedAbilityOrb_WhenFourSupportsAreLinked_ThenAFifthIsRejected()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = new PartyModel(catalog);
            loadout.EnsureCharacter(CatalogFind.Character(catalog, "alden"));
            loadout.TryAddItem(CatalogFind.Item(catalog, "orb_fireball"));
            loadout.TryAddItem(CatalogFind.Item(catalog, "support_increased_area"));
            loadout.TryAddItem(CatalogFind.Item(catalog, "support_burning"));
            loadout.TryAddItem(CatalogFind.Item(catalog, "support_multicast"));
            loadout.TryAddItem(CatalogFind.Item(catalog, "support_increased_damage"));
            loadout.TryAddItem(CatalogFind.Item(catalog, "support_reduced_cost"));
            loadout.TryEquipAbilityOrb(CatalogFind.Character(catalog, "alden"), CatalogFind.Item(catalog, "orb_fireball"));

            // When
            var first = loadout.TryLinkSupport(CatalogFind.Character(catalog, "alden"), CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_increased_area"));
            var second = loadout.TryLinkSupport(CatalogFind.Character(catalog, "alden"), CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_burning"));
            var third = loadout.TryLinkSupport(CatalogFind.Character(catalog, "alden"), CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_multicast"));
            var fourth = loadout.TryLinkSupport(CatalogFind.Character(catalog, "alden"), CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_increased_damage"));
            var fifth = loadout.TryLinkSupport(CatalogFind.Character(catalog, "alden"), CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_reduced_cost"));

            // Then
            Assert.IsTrue(first.IsCompatible, first.Reason);
            Assert.IsTrue(second.IsCompatible, second.Reason);
            Assert.IsTrue(third.IsCompatible, third.Reason);
            Assert.IsTrue(fourth.IsCompatible, fourth.Reason);
            Assert.IsFalse(fifth.IsCompatible);
            Assert.AreEqual(4, loadout.CharacterOrbs(CatalogFind.Character(catalog, "alden")).FindAbility(CatalogFind.Item(catalog, "orb_fireball")).SupportOrbs.Count);
        }

        [Test]
        public void GivenEmptyPassiveOrbSlots_WhenFourPassiveOrbsAreEquipped_ThenAFifthIsRejected()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
            loadout.TryAddItem(CatalogFind.Item(catalog, "passive_momentum"));
            loadout.TryAddItem(CatalogFind.Item(catalog, "passive_executioner"));
            loadout.TryAddItem(CatalogFind.Item(catalog, "passive_ironhide"));
            loadout.TryUnequipPassiveOrb(CatalogFind.Character(catalog, "rowan"), CatalogFind.Item(catalog, "passive_vitality"));
            loadout.TryUnequipPassiveOrb(CatalogFind.Character(catalog, "rowan"), CatalogFind.Item(catalog, "passive_bulwark"));

            // When
            var first = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "rowan"), CatalogFind.Item(catalog, "passive_vitality"));
            var second = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "rowan"), CatalogFind.Item(catalog, "passive_bulwark"));
            var third = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "rowan"), CatalogFind.Item(catalog, "passive_momentum"));
            var fourth = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "rowan"), CatalogFind.Item(catalog, "passive_executioner"));
            var fifth = loadout.TryEquipPassiveOrb(CatalogFind.Character(catalog, "rowan"), CatalogFind.Item(catalog, "passive_ironhide"));

            // Then
            Assert.IsTrue(first.IsCompatible, first.Reason);
            Assert.IsTrue(second.IsCompatible, second.Reason);
            Assert.IsTrue(third.IsCompatible, third.Reason);
            Assert.IsTrue(fourth.IsCompatible, fourth.Reason);
            Assert.IsFalse(fifth.IsCompatible);
            Assert.AreEqual(4, loadout.Evaluate(CatalogFind.Character(catalog, "rowan")).PassiveOrbs.Count);
        }

        [Test]
        public void GivenHealthPotion_WhenPlacedOnActionBar_ThenActionBarContainsPotion()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);

            // When
            ICharacterTemplate rowan = CatalogFind.Character(catalog, "rowan");
            var potion = CatalogFind.Item(catalog, "health_potion");
            loadout.ActionBarSlots(rowan);
            for (int i = 0; i < PartyModel.ActionBarSlotCount; i++)
            {
                loadout.TryClearActionBarSlot(rowan, i);
            }

            var result = loadout.TryPlaceActionBarItem(rowan, potion, 0);

            // Then
            Assert.IsTrue(result.IsCompatible);
            Assert.AreEqual(1, loadout.ActionBarItems(rowan).Count);
            Assert.AreEqual("health_potion", loadout.ActionBarItems(rowan)[0].Id);
        }

        [Test]
        public void GivenActionBarPotion_WhenLastPotionIsUsed_ThenActionBarSlotClears()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
            ICharacterTemplate rowan = CatalogFind.Character(catalog, "rowan");
            loadout.TryPlaceActionBarItem(rowan, CatalogFind.Item(catalog, "health_potion"), 0);

            // When
            loadout.TryUseItem(CatalogFind.Item(catalog, "health_potion"));
            loadout.TryUseItem(CatalogFind.Item(catalog, "health_potion"));

            // Then
            Assert.AreEqual(0, loadout.EquipmentCount(CatalogFind.Item(catalog, "health_potion")));
            Assert.IsFalse(ContainsActionBarItem(loadout.ActionBarItems(rowan), "health_potion"));
        }

        [Test]
        public void GivenStaffEquipped_WhenAttackIsResolved_ThenWeaponRangeIsUsed()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            var mage = world.PartyMember("alden");

            // When
            int attack = world.AbilityIndex(mage, "attack");

            // Then
            Assert.AreEqual(2, mage.Abilities[attack].Range);
            Assert.IsTrue(mage.Abilities[attack].HasTag("ranged"));
        }

        private static bool ContainsActionBarItem(System.Collections.Generic.IReadOnlyList<IItemTemplate> items, string itemId)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].Id == itemId)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
