using NUnit.Framework;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.AI;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Statuses;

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
            var encounter = CatalogFind.Encounter(catalog, "slice3");

            // Then
            Assert.IsTrue(encounter.Equipment);
            Assert.IsFalse(encounter.Passives);
            AssertStartingKit(catalog, loadout, "brakka_s3", "serrated_blade", "bulwark_plate", "orb_taunt", "orb_heavy_strike");
            AssertStartingKit(catalog, loadout, "iona_s3", "blessed_mace", "chain_vest", "orb_healing_light", "orb_blessing");
            AssertStartingKit(catalog, loadout, "vex_s3", "viper_fang", "leather_coat", "orb_backstab", "orb_kidney_shot");
            AssertStartingKit(catalog, loadout, "orin_s3", "emberwood_staff", "silk_robe", "orb_fireball", "orb_frost_nova");

            var world = new CombatTestWorld("slice3", catalog, loadout);
            foreach (var heroId in new[] { "brakka_s3", "iona_s3", "vex_s3", "orin_s3" })
            {
                var hero = world.Hero(heroId);
                Assert.AreEqual("attack", hero.Abilities[0].TemplateId);
                Assert.AreEqual("defend", hero.Abilities[1].TemplateId);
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
                IActorTemplate hero = CatalogFind.Actor(catalog, heroId);
                var character = loadout.Character(hero);

                // Then
                Assert.AreEqual(0, hero.Passives.Length);
                Assert.AreEqual(2, hero.Equipment.Length);
                Assert.AreEqual("weapon", hero.Equipment[0].Slot);
                Assert.AreEqual("armor", hero.Equipment[1].Slot);
                Assert.AreEqual(2, character.AbilityOrbs.Count);
                foreach (var equipped in character.AbilityOrbs)
                {
                    Assert.AreEqual(0, equipped.SupportOrbs.Count);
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
            var result = world.Session.Actions.Perform(warrior.Uid, defend, warrior.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(warrior.HasStatus(CatalogFind.Status(world.Session.Catalog, "guard")));
            Assert.AreEqual(armorBefore + 4, warrior.ArmorValue());
        }

        [Test]
        public void GivenIceBlockOrb_WhenAssignedAndCast_ThenTheMageGainsALargeShield()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyOrbLoadout.CreateSandbox(catalog);
            var assigned = loadout.TryAssignAbility(CatalogFind.Actor(catalog, "orin_s3"), CatalogFind.Item(catalog, "orb_ice_block"));
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var world = new CombatTestWorld("slice3", catalog, loadout);
            var mage = world.Hero("orin_s3");
            world.Ready(mage);
            int iceBlock = world.AbilityIndex(mage, "ice_block");

            // When
            var result = world.Session.Actions.Perform(mage.Uid, iceBlock, mage.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(mage.HasStatus(CatalogFind.Status(catalog, "shield")));
            Assert.AreEqual(12, FindStatus(mage, "shield").Amount);
        }

        [Test]
        public void GivenStealthedRogue_WhenEnemyPlans_ThenVisibleAlliesArePreferredUntilTheRogueAttacks()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyOrbLoadout.CreateSandbox(catalog);
            var assigned = loadout.TryAssignAbility(CatalogFind.Actor(catalog, "vex_s3"), CatalogFind.Item(catalog, "orb_stealth"));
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
            var stealthed = world.Session.Actions.Perform(rogue.Uid, stealth, rogue.Cell);
            var hiddenFoes = planner.Foes(skirmisher);
            var hiddenPlan = planner.MakePlan(skirmisher.Uid);

            // Then
            Assert.IsTrue(stealthed.isOk, stealthed.fail);
            Assert.IsTrue(rogue.HasStatus(CatalogFind.Status(catalog, "stealth")));
            CollectionAssert.DoesNotContain(hiddenFoes, rogue);
            Assert.IsNotNull(hiddenPlan);
            Assert.AreNotEqual(rogue.Cell, hiddenPlan.target);

            // When
            world.Ready(rogue);
            int attack = world.AbilityIndex(rogue, "attack");
            var revealed = world.Session.Actions.Perform(rogue.Uid, attack, skirmisher.Cell);
            var revealedFoes = planner.Foes(skirmisher);

            // Then
            Assert.IsTrue(revealed.isOk, revealed.fail);
            Assert.IsFalse(rogue.HasStatus(CatalogFind.Status(catalog, "stealth")));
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
            IActorTemplate hero = CatalogFind.Actor(catalog, heroId);
            CollectionAssert.AreEqual(new[] { weaponId, armorId }, new[] { hero.Equipment[0].Id, hero.Equipment[1].Id });
            Assert.AreEqual(0, hero.Abilities.Length);
            CollectionAssert.AreEqual(new[] { firstOrbId, secondOrbId }, new[] { hero.StartingAbilityOrbs[0].Id, hero.StartingAbilityOrbs[1].Id });
            Assert.AreEqual(2, loadout.Character(hero).AbilityOrbs.Count);
            Assert.AreEqual(firstOrbId, loadout.Character(hero).AbilityOrbs[0].AbilityOrb.Id);
            Assert.AreEqual(secondOrbId, loadout.Character(hero).AbilityOrbs[1].AbilityOrb.Id);
            Assert.IsTrue(CatalogFind.Item(catalog, firstOrbId) != null);
            Assert.IsTrue(CatalogFind.Item(catalog, secondOrbId) != null);
        }

        private static void AssertObtainable(GameCatalog catalog, string orbId, string abilityId)
        {
            Assert.IsTrue(CatalogFind.Item(catalog, orbId) != null, orbId);
            Assert.AreEqual(abilityId, CatalogFind.Item(catalog, orbId).GrantedAbility.Id);
            Assert.IsTrue(CatalogFind.Ability(catalog, abilityId) != null, abilityId);
        }

        private static Status FindStatus(Tactics.Runtime.Domain.Actors.Actor actor, string templateId)
        {
            for (int i = 0; i < actor.Statuses.Count; i++)
            {
                if (actor.Statuses[i].TemplateId == templateId)
                {
                    return actor.Statuses[i];
                }
            }

            return null;
        }
    }
}
