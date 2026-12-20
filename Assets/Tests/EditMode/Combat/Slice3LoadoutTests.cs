using NUnit.Framework;
using Tactics.Runtime.Domain.AI;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Orbs;

namespace Tactics.Tests.EditMode.Combat
{
    public class Slice3LoadoutTests
    {
        [Test]
        public void GivenSlice3Party_WhenLoaded_ThenEachHeroStartsWithWeaponArmorInnatesAndRoleOrbs()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyOrbLoadout.CreateSandbox(catalog);

            // When
            var encounter = catalog.Encounters["slice3"];

            // Then
            Assert.IsTrue(encounter.equipment);
            Assert.IsFalse(encounter.passives);
            AssertStartingKit(catalog, loadout, "brakka_s3", "serrated_blade", "bulwark_plate", "orb_taunt", "orb_heavy_strike");
            AssertStartingKit(catalog, loadout, "iona_s3", "blessed_mace", "chain_vest", "orb_healing_light", "orb_blessing");
            AssertStartingKit(catalog, loadout, "vex_s3", "viper_fang", "leather_coat", "orb_backstab", "orb_kidney_shot");
            AssertStartingKit(catalog, loadout, "orin_s3", "emberwood_staff", "silk_robe", "orb_fireball", "orb_frost_nova");

            var world = new CombatTestWorld("slice3", catalog, loadout);
            foreach (var heroId in new[] { "brakka_s3", "iona_s3", "vex_s3", "orin_s3" })
            {
                var hero = world.Hero(heroId);
                Assert.AreEqual("attack", hero.abilities[0].id);
                Assert.AreEqual("defend", hero.abilities[1].id);
            }
        }

        [Test]
        public void GivenStartingLoadout_WhenInspected_ThenNoSupportOrPassiveOrbsAreEquipped()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyOrbLoadout.CreateSandbox(catalog);

            // When
            foreach (var heroId in new[] { "brakka_s3", "iona_s3", "vex_s3", "orin_s3" })
            {
                var hero = catalog.Heroes[heroId];
                var character = loadout.Character(heroId);

                // Then
                Assert.AreEqual(0, hero.passives.Length);
                Assert.AreEqual(2, hero.equipment.Length);
                Assert.AreEqual("weapon", catalog.Items[hero.equipment[0]].slot);
                Assert.AreEqual("armor", catalog.Items[hero.equipment[1]].slot);
                Assert.AreEqual(2, character.AbilityOrbs.Count);
                foreach (var equipped in character.AbilityOrbs)
                {
                    Assert.AreEqual(0, equipped.SupportOrbIds.Count);
                }
            }
        }

        [Test]
        public void GivenObtainableAbilityOrbs_WhenCatalogIsLoaded_ThenRoleUtilityAndDefenseAbilitiesExist()
        {
            // Given
            var catalog = new GameCatalog();

            // Then
            AssertObtainable(catalog, "orb_cleave", "cleave");
            AssertObtainable(catalog, "orb_shield_bash", "shield_bash");
            AssertObtainable(catalog, "orb_charge", "charge");
            AssertObtainable(catalog, "orb_shield_wall", "s3_shield_wall");
            AssertObtainable(catalog, "orb_prayer_of_healing", "prayer_of_healing");
            AssertObtainable(catalog, "orb_mass_ward", "mass_ward");
            AssertObtainable(catalog, "orb_sanctuary", "sanctuary");
            AssertObtainable(catalog, "orb_throwing_knives", "knives");
            AssertObtainable(catalog, "orb_hamstring", "s2_hamstring");
            AssertObtainable(catalog, "orb_shadowstep", "s3_shadowstep");
            AssertObtainable(catalog, "orb_stealth", "stealth");
            AssertObtainable(catalog, "orb_smoke_bomb", "smoke_bomb");
            AssertObtainable(catalog, "orb_firebolt", "firebolt");
            AssertObtainable(catalog, "orb_frost_snare", "chill");
            AssertObtainable(catalog, "orb_blink", "blink");
            AssertObtainable(catalog, "orb_ice_block", "ice_block");
        }

        [Test]
        public void GivenSlice3Combat_WhenHeroDefends_ThenGuardArmorIsApplied()
        {
            // Given
            var world = new CombatTestWorld("slice3");
            var warrior = world.Hero("brakka_s3");
            world.Ready(warrior);
            int armorBefore = warrior.ArmorValue();
            int defend = world.AbilityIndex(warrior, "defend");

            // When
            var result = world.Session.Actions.Perform(warrior.uid, defend, warrior.cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(warrior.HasStatus("guard"));
            Assert.AreEqual(armorBefore + 4, warrior.ArmorValue());
        }

        [Test]
        public void GivenIceBlockOrb_WhenAssignedAndCast_ThenTheMageGainsALargeShield()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyOrbLoadout.CreateSandbox(catalog);
            var assigned = loadout.TryAssignAbility("orin_s3", "orb_ice_block");
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var world = new CombatTestWorld("slice3", catalog, loadout);
            var mage = world.Hero("orin_s3");
            world.Ready(mage);
            int iceBlock = world.AbilityIndex(mage, "ice_block");

            // When
            var result = world.Session.Actions.Perform(mage.uid, iceBlock, mage.cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(mage.HasStatus("shield"));
            Assert.AreEqual(12, mage.statuses["shield"].amount);
        }

        [Test]
        public void GivenStealthedRogue_WhenEnemyPlans_ThenVisibleAlliesArePreferredUntilTheRogueAttacks()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyOrbLoadout.CreateSandbox(catalog);
            var assigned = loadout.TryAssignAbility("vex_s3", "orb_stealth");
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var world = new CombatTestWorld("slice3", catalog, loadout);
            var rogue = world.Hero("vex_s3");
            var warrior = world.Hero("brakka_s3");
            var skirmisher = world.Enemy("skirmisher");
            world.Place(rogue, new HexCoord(0, 0));
            world.Place(warrior, new HexCoord(1, 0));
            world.Place(world.Hero("iona_s3"), new HexCoord(-2, 2));
            world.Place(world.Hero("orin_s3"), new HexCoord(-2, -2));
            world.Place(skirmisher, new HexCoord(0, 1));
            world.Place(world.Enemy("bruiser"), new HexCoord(3, 2));
            world.Place(world.Enemies("skirmisher")[1], new HexCoord(3, -2));
            world.Ready(rogue);
            world.Ready(skirmisher);
            int stealth = world.AbilityIndex(rogue, "stealth");
            var planner = new EnemyPlanner(world.Session.Board, world.Session.Actions, world.Session.Units);

            // When
            var stealthed = world.Session.Actions.Perform(rogue.uid, stealth, rogue.cell);
            var hiddenFoes = planner.Foes(skirmisher);
            var hiddenPlan = planner.MakePlan(skirmisher.uid);

            // Then
            Assert.IsTrue(stealthed.isOk, stealthed.fail);
            Assert.IsTrue(rogue.HasStatus("stealth"));
            CollectionAssert.DoesNotContain(hiddenFoes, rogue);
            Assert.IsNotNull(hiddenPlan);
            Assert.AreNotEqual(rogue.cell, hiddenPlan.target);

            // When
            world.Ready(rogue);
            int attack = world.AbilityIndex(rogue, "attack");
            var revealed = world.Session.Actions.Perform(rogue.uid, attack, skirmisher.cell);
            var revealedFoes = planner.Foes(skirmisher);

            // Then
            Assert.IsTrue(revealed.isOk, revealed.fail);
            Assert.IsFalse(rogue.HasStatus("stealth"));
            CollectionAssert.Contains(revealedFoes, rogue);
        }

        private static void AssertStartingKit(
            GameCatalog catalog,
            PartyOrbLoadout loadout,
            string heroId,
            string weaponId,
            string armorId,
            string firstOrbId,
            string secondOrbId)
        {
            var hero = catalog.Heroes[heroId];
            CollectionAssert.AreEqual(new[] { weaponId, armorId }, hero.equipment);
            Assert.AreEqual(0, hero.abilities.Length);
            CollectionAssert.AreEqual(new[] { firstOrbId, secondOrbId }, hero.startingAbilityOrbs);
            Assert.AreEqual(2, loadout.Character(heroId).AbilityOrbs.Count);
            Assert.AreEqual(firstOrbId, loadout.Character(heroId).AbilityOrbs[0].AbilityOrbId);
            Assert.AreEqual(secondOrbId, loadout.Character(heroId).AbilityOrbs[1].AbilityOrbId);
            Assert.IsTrue(catalog.AbilityOrbs.ContainsKey(firstOrbId));
            Assert.IsTrue(catalog.AbilityOrbs.ContainsKey(secondOrbId));
        }

        private static void AssertObtainable(GameCatalog catalog, string orbId, string abilityId)
        {
            Assert.IsTrue(catalog.AbilityOrbs.ContainsKey(orbId), orbId);
            Assert.AreEqual(abilityId, catalog.AbilityOrbs[orbId].abilityId);
            Assert.IsTrue(catalog.Abilities.ContainsKey(abilityId), abilityId);
        }
    }
}
