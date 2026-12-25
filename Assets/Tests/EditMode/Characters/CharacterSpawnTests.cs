using NUnit.Framework;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;
using Tactics.Tests.EditMode.Combat;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Characters
{
    public class CharacterSpawnTests
    {
        [Test]
        public void GivenSliceEncounter_WhenBuilt_ThenCharactersAreSpawnedFromCharacterTemplates()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");

            // When
            var warrior = world.PartyMember("rowan");
            var bruiser = world.Enemy("skirmish_bruiser");

            // Then
            Assert.IsNotNull(warrior);
            Assert.IsNotNull(bruiser);
            Assert.AreEqual("rowan", warrior.TemplateId);
            Assert.AreEqual("skirmish_bruiser", bruiser.TemplateId);
            Assert.AreEqual(warrior.Uid, world.Session.Snapshot(warrior.Uid).Uid);
            Assert.AreEqual(bruiser.Uid, world.Session.Snapshot(bruiser.Uid).Uid);
            Assert.AreEqual("attack", warrior.Abilities[0].TemplateId);
            Assert.AreEqual("defend", warrior.Abilities[1].TemplateId);
        }

        [Test]
        public void GivenPrototypeCharacter_WhenSpawnedWithEquipment_ThenHealthStillIncludesEquipmentToughness()
        {
            // Given
            var catalog = new GameCatalog();
            var party = StartingPartyFixture.CreateOutfitted(catalog);
            var world = new CombatTestWorld("ridge_watch", catalog, party);
            var cleric = world.PartyMember("sera");
            var build = party.Evaluate(CatalogFind.Character(catalog, "sera"));
            int expectedHealth = CombatRules.RoundHalfUp(build.MaxHealth * new CombatRules().partyMemberHealthScale);

            // Then
            Assert.AreEqual(build.Toughness, cleric.Toughness);
            Assert.AreEqual(expectedHealth, cleric.MaxHealth);
            Assert.AreEqual("sera", cleric.TemplateId);
            Assert.AreEqual("silk_robe", party.EquippedItem(CatalogFind.Character(catalog, "sera"), Tactics.Runtime.Domain.Items.EquipmentSlot.Armor).Id);
        }

        [Test]
        public void GivenPlannerPrediction_WhenHitsArePredicted_ThenLiveCharacterCellIsUnchanged()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            var skirmisher = world.Enemy("skirmish_skirmisher");
            var warrior = world.PartyMember("rowan");
            var mage = world.PartyMember("alden");
            world.Place(skirmisher, new CellCoord(4, 4));
            world.Place(warrior, new CellCoord(5, 4));
            world.Place(mage, new CellCoord(3, 4));
            world.Place(world.PartyMember("sera"), new CellCoord(2, 6));
            world.Place(world.PartyMember("nyx"), new CellCoord(2, 2));
            world.Place(world.Enemies("skirmish_skirmisher")[1], new CellCoord(7, 6));
            world.Place(world.Enemy("skirmish_bruiser"), new CellCoord(7, 2));
            world.Ready(skirmisher);
            CellCoord liveCell = skirmisher.Cell;
            // When
            var plan = world.Session.PlanEnemy(skirmisher.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual(liveCell, skirmisher.Cell);
        }

        [Test]
        public void GivenRegenerationPassive_WhenTurnStarts_ThenHealthIsRestoredThroughSharedHeal()
        {
            // Given
            var catalog = new GameCatalog();
            var party = StartingPartyFixture.CreateOutfitted(catalog);
            var world = new CombatTestWorld("ridge_watch", catalog, party);
            var cleric = world.PartyMember("sera");
            var build = party.Evaluate(CatalogFind.Character(catalog, "sera"));
            build.GrantedConditions.Add(CatalogFind.Condition(catalog, "regen"));
            cleric.ApplyLoadout(build, world.Session.Rules);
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
            var catalog = new GameCatalog();
            var party = StartingPartyFixture.CreateOutfitted(catalog);
            var world = new CombatTestWorld("ridge_watch", catalog, party);
            var warrior = world.PartyMember("rowan");
            var grunt = world.Enemies("skirmish_bruiser")[0];
            var build = party.Evaluate(CatalogFind.Character(catalog, "rowan"));
            build.GrantedConditions.Add(CatalogFind.Condition(catalog, "bloodlust"));
            warrior.ApplyLoadout(build, world.Session.Rules);
            world.Place(warrior, new CellCoord(2, 6));
            world.Place(grunt, new CellCoord(3, 5));
            world.Ready(warrior);
            grunt.SetHealth(1);
            int attack = world.AbilityIndex(warrior, "attack");
            int apBefore = warrior.Ap;

            // When
            var result = world.Session.TryAbility(warrior.Uid, attack, grunt.Cell);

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
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);

            // When
            var world = new CombatTestWorld("ridge_watch", catalog, loadout);
            var warrior = world.PartyMember("rowan");

            // Then
            Assert.IsNotNull(warrior);
            Assert.AreEqual("rowan", warrior.TemplateId);
            Assert.Greater(warrior.Abilities.Count, 2);
            Assert.AreEqual("attack", warrior.Abilities[0].TemplateId);
            Assert.AreEqual("defend", warrior.Abilities[1].TemplateId);
        }
    }
}
