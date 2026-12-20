using NUnit.Framework;
using Tactics.Runtime.Domain.AI;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Entities;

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
            Assert.IsNotNull(warrior.Runtime);
            Assert.IsNotNull(bruiser.Runtime);
            Assert.AreEqual("brakka_s2", warrior.Runtime.TemplateId);
            Assert.AreEqual("bruiser", bruiser.Runtime.TemplateId);
            Assert.AreEqual(warrior.uid, warrior.Runtime.Uid);
            Assert.AreEqual(warrior.cell, warrior.Runtime.Cell);
            Assert.AreSame(warrior.Runtime, world.Session.Actors[warrior.uid]);
            Assert.AreSame(bruiser.Runtime, world.Session.Actors[bruiser.uid]);
            Assert.AreEqual("attack", warrior.abilities[0].id);
            Assert.AreEqual("defend", warrior.abilities[1].id);
        }

        [Test]
        public void GivenPrototypeHero_WhenSpawnedWithEquipment_ThenHealthStillIncludesEquipmentConstitution()
        {
            // Given
            var catalog = new GameCatalog();
            var world = new CombatTestWorld("prototype", catalog, null);
            var cleric = world.Hero("iona");
            int expectedCon = catalog.Heroes["iona"].con + catalog.Items["chain_vest"].con;
            int expectedHp = CombatRules.RoundHalfUp((12 + expectedCon * 4) * new CombatRules().heroHealthScale);

            // Then
            Assert.AreEqual(expectedCon, cleric.con);
            Assert.AreEqual(expectedHp, cleric.maxHp);
            Assert.AreEqual("iona", cleric.Runtime.TemplateId);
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
            HexCoord liveCell = skirmisher.cell;
            var planner = new EnemyPlanner(world.Session.Board, world.Session.Actions, world.Session.Units);

            // When
            var plan = planner.MakePlan(skirmisher.uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual(liveCell, skirmisher.cell);
            Assert.AreEqual(liveCell, world.Session.Actors[skirmisher.uid].Cell);
        }

        [Test]
        public void GivenRegenerationPassive_WhenTurnStarts_ThenHealthIsRestoredThroughSharedHeal()
        {
            // Given
            var world = new CombatTestWorld("prototype");
            var cleric = world.Hero("iona");
            cleric.hp = cleric.maxHp - 5;
            int before = cleric.hp;

            // When
            bool began = cleric.BeginTurn(true);

            // Then
            Assert.IsTrue(began);
            Assert.AreEqual(before + 2, cleric.hp);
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
            grunt.hp = 1;
            int attack = world.AbilityIndex(warrior, "attack");
            int apBefore = warrior.ap;

            // When
            var result = world.Session.Actions.Perform(warrior.uid, attack, grunt.cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsFalse(grunt.isAlive);
            Assert.AreEqual(apBefore - 2 + 2, warrior.ap);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("Bloodlust")));
        }

        [Test]
        public void GivenSlice4PartyLoadout_WhenBuilt_ThenCombatTestWorldStillAppliesTheBuild()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Tactics.Runtime.Domain.Builds.PartyLoadout.CreateSandbox(catalog);

            // When
            var world = new CombatTestWorld("slice4", catalog, loadout.Orbs, loadout);
            var warrior = world.Hero("brakka_s4");

            // Then
            Assert.IsNotNull(warrior.Runtime);
            Assert.AreEqual("brakka_s4", warrior.Runtime.TemplateId);
            Assert.Greater(warrior.abilities.Count, 2);
            Assert.AreEqual("attack", warrior.abilities[0].id);
            Assert.AreEqual("defend", warrior.abilities[1].id);
        }
    }
}
