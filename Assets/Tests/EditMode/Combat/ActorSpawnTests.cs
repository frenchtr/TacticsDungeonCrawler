using NUnit.Framework;
using Tactics.Runtime.Domain.AI;
using Tactics.Runtime.Domain.Builds;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Tests.EditMode.Combat
{
    public class ActorSpawnTests
    {
        [Test]
        public void GivenSliceEncounter_WhenBuilt_ThenUnitsAreSpawnedFromActorTemplates()
        {
            // Given
            var world = new CombatTestWorld("slice2a");

            // When
            var warrior = world.Hero("brakka_s2");
            var bruiser = world.Enemy("bruiser");

            // Then
            Assert.IsNotNull(warrior);
            Assert.IsNotNull(bruiser);
            Assert.AreEqual("brakka_s2", warrior.TemplateId);
            Assert.AreEqual("bruiser", bruiser.TemplateId);
            Assert.AreSame(warrior, world.Session.Actors[warrior.Uid]);
            Assert.AreSame(bruiser, world.Session.Actors[bruiser.Uid]);
            Assert.AreEqual("attack", warrior.Abilities[0].TemplateId);
            Assert.AreEqual("defend", warrior.Abilities[1].TemplateId);
        }

        [Test]
        public void GivenPrototypeHero_WhenSpawnedWithEquipment_ThenHealthStillIncludesEquipmentConstitution()
        {
            // Given
            var catalog = new GameCatalog();
            var world = new CombatTestWorld("prototype", catalog, null);
            var cleric = world.Hero("iona");
            int expectedCon = CatalogFind.Actor(catalog, "iona").Con + CatalogFind.Item(catalog, "chain_vest").Con;
            int expectedHp = CombatRules.RoundHalfUp((12 + expectedCon * 4) * new CombatRules().heroHealthScale);

            // Then
            Assert.AreEqual(expectedCon, cleric.Con);
            Assert.AreEqual(expectedHp, cleric.MaxHp);
            Assert.AreEqual("iona", cleric.TemplateId);
        }

        [Test]
        public void GivenPlannerPrediction_WhenHitsArePredicted_ThenLiveActorCellIsUnchanged()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var skirmisher = world.Enemy("skirmisher");
            var warrior = world.Hero("brakka_s2");
            var mage = world.Hero("orin_s2");
            world.Place(skirmisher, new HexCoord(0, 0));
            world.Place(warrior, new HexCoord(1, 0));
            world.Place(mage, new HexCoord(-1, 0));
            world.Place(world.Hero("iona_s2"), new HexCoord(-2, 2));
            world.Place(world.Hero("vex_s2"), new HexCoord(-2, -2));
            world.Place(world.Enemies("skirmisher")[1], new HexCoord(3, 2));
            world.Place(world.Enemy("bruiser"), new HexCoord(3, -2));
            world.Ready(skirmisher);
            HexCoord liveCell = skirmisher.Cell;
            var planner = new EnemyPlanner(world.Session.Board, world.Session.Actions, world.Session.Units);

            // When
            var plan = planner.MakePlan(skirmisher.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual(liveCell, skirmisher.Cell);
        }

        [Test]
        public void GivenRegenerationPassive_WhenTurnStarts_ThenHealthIsRestoredThroughSharedHeal()
        {
            // Given
            var world = new CombatTestWorld("prototype");
            var cleric = world.Hero("iona");
            cleric.SetHp(cleric.MaxHp - 5);
            int before = cleric.Hp;

            // When
            bool began = cleric.BeginTurn(true);

            // Then
            Assert.IsTrue(began);
            Assert.AreEqual(before + 2, cleric.Hp);
        }

        [Test]
        public void GivenBloodlustPassive_WhenEnemyIsDefeated_ThenActionPointsAreRestoredThroughSharedGainAP()
        {
            // Given
            var world = new CombatTestWorld("prototype");
            var warrior = world.Hero("brakka");
            var grunt = world.Enemies("grunt")[0];
            world.Place(warrior, new HexCoord(-2, 2));
            world.Place(grunt, new HexCoord(-1, 1));
            world.Ready(warrior);
            grunt.SetHp(1);
            int attack = world.AbilityIndex(warrior, "attack");
            int apBefore = warrior.Ap;

            // When
            var result = world.Session.Actions.Perform(warrior.Uid, attack, grunt.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsFalse(grunt.IsAlive);
            Assert.AreEqual(apBefore - 2 + 2, warrior.Ap);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("Bloodlust")));
        }

        [Test]
        public void GivenSlice4PartyLoadout_WhenBuilt_ThenCombatTestWorldStillAppliesTheBuild()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyLoadout.CreateSandbox(catalog);

            // When
            var world = new CombatTestWorld("slice4", catalog, loadout.Orbs, loadout);
            var warrior = world.Hero("brakka_s4");

            // Then
            Assert.IsNotNull(warrior);
            Assert.AreEqual("brakka_s4", warrior.TemplateId);
            Assert.Greater(warrior.Abilities.Count, 2);
            Assert.AreEqual("attack", warrior.Abilities[0].TemplateId);
            Assert.AreEqual("defend", warrior.Abilities[1].TemplateId);
        }
    }
}
