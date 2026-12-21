using NUnit.Framework;
using Tactics.Runtime.Domain.Combat.AI;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Tests.EditMode.Combat
{
    public class CharacterSpawnTests
    {
        [Test]
        public void GivenSliceEncounter_WhenBuilt_ThenCharactersAreSpawnedFromCharacterTemplates()
        {
            // Given
            var world = new CombatTestWorld("slice2a");

            // When
            var warrior = world.PartyMember("brakka_s2");
            var bruiser = world.Enemy("bruiser");

            // Then
            Assert.IsNotNull(warrior);
            Assert.IsNotNull(bruiser);
            Assert.AreEqual("brakka_s2", warrior.TemplateId);
            Assert.AreEqual("bruiser", bruiser.TemplateId);
            Assert.AreSame(warrior, world.Session.Characters[warrior.Uid]);
            Assert.AreSame(bruiser, world.Session.Characters[bruiser.Uid]);
            Assert.AreEqual("attack", warrior.Abilities[0].TemplateId);
            Assert.AreEqual("defend", warrior.Abilities[1].TemplateId);
        }

        [Test]
        public void GivenPrototypeCharacter_WhenSpawnedWithEquipment_ThenHealthStillIncludesEquipmentToughness()
        {
            // Given
            var catalog = new GameCatalog();
            var world = new CombatTestWorld("prototype", catalog, null);
            var cleric = world.PartyMember("iona");
            int expectedToughness = CatalogFind.Character(catalog, "iona").Toughness + CatalogFind.Item(catalog, "chain_vest").Toughness;
            int expectedHealth = CombatRules.RoundHalfUp((12 + expectedToughness * 4) * new CombatRules().partyMemberHealthScale);

            // Then
            Assert.AreEqual(expectedToughness, cleric.Toughness);
            Assert.AreEqual(expectedHealth, cleric.MaxHealth);
            Assert.AreEqual("iona", cleric.TemplateId);
        }

        [Test]
        public void GivenPlannerPrediction_WhenHitsArePredicted_ThenLiveCharacterCellIsUnchanged()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var skirmisher = world.Enemy("skirmisher");
            var warrior = world.PartyMember("brakka_s2");
            var mage = world.PartyMember("orin_s2");
            world.Place(skirmisher, new CellCoord(0, 0));
            world.Place(warrior, new CellCoord(1, 0));
            world.Place(mage, new CellCoord(-1, 0));
            world.Place(world.PartyMember("iona_s2"), new CellCoord(-2, 2));
            world.Place(world.PartyMember("vex_s2"), new CellCoord(-2, -2));
            world.Place(world.Enemies("skirmisher")[1], new CellCoord(3, 2));
            world.Place(world.Enemy("bruiser"), new CellCoord(3, -2));
            world.Ready(skirmisher);
            CellCoord liveCell = skirmisher.Cell;
            var planner = new EnemyPlanner(world.Session.Grid, world.Session.Actions, world.Session.Characters);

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
            var cleric = world.PartyMember("iona");
            cleric.SetHealth(cleric.MaxHealth - 5);
            int before = cleric.Health;

            // When
            bool began = cleric.BeginTurn(true);

            // Then
            Assert.IsTrue(began);
            Assert.AreEqual(before + 2, cleric.Health);
        }

        [Test]
        public void GivenBloodlustPassive_WhenEnemyIsDefeated_ThenActionPointsAreRestoredThroughSharedGainAP()
        {
            // Given
            var world = new CombatTestWorld("prototype");
            var warrior = world.PartyMember("brakka");
            var grunt = world.Enemies("grunt")[0];
            world.Place(warrior, new CellCoord(-2, 2));
            world.Place(grunt, new CellCoord(-1, 1));
            world.Ready(warrior);
            grunt.SetHealth(1);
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
        public void GivenSlice4Party_WhenBuilt_ThenCombatTestWorldStillAppliesTheBuild()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = Party.CreateSandbox(catalog);

            // When
            var world = new CombatTestWorld("slice4", catalog, loadout.Orbs, loadout);
            var warrior = world.PartyMember("brakka_s4");

            // Then
            Assert.IsNotNull(warrior);
            Assert.AreEqual("brakka_s4", warrior.TemplateId);
            Assert.Greater(warrior.Abilities.Count, 2);
            Assert.AreEqual("attack", warrior.Abilities[0].TemplateId);
            Assert.AreEqual("defend", warrior.Abilities[1].TemplateId);
        }
    }
}
