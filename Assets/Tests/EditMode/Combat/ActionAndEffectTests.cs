using NUnit.Framework;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Combat
{
    public class ActionAndEffectTests
    {
        [Test]
        public void GivenWarriorWithoutEnoughAp_WhenCheckingStrike_ThenActionIsRejected()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var warrior = world.PartyMember("brakka_s2");
            var bruiser = world.Enemy("bruiser");
            world.Place(warrior, new CellCoord(0, 0));
            world.Place(bruiser, new CellCoord(1, 0));
            world.Ready(warrior);
            warrior.SetActionPoints(1);
            int strike = world.AbilityIndex(warrior, "attack");

            // When
            string reason = world.Session.Actions.Check(warrior.Uid, strike);

            // Then
            Assert.AreEqual("Not enough AP for Attack (needs 2)", reason);
        }

        [Test]
        public void GivenAdjacentEnemy_WhenWarriorStrikes_ThenDamageResolvesAndApIsSpent()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var warrior = world.PartyMember("brakka_s2");
            var bruiser = world.Enemy("bruiser");
            world.Place(warrior, new CellCoord(0, 0));
            world.Place(bruiser, new CellCoord(1, 0));
            world.Ready(warrior);
            int hpBefore = bruiser.Health;
            int strike = world.AbilityIndex(warrior, "attack");

            // When
            var result = world.Session.Actions.Perform(warrior.Uid, strike, bruiser.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.Less(bruiser.Health, hpBefore);
            Assert.AreEqual(warrior.MaxAp - 2, warrior.Ap);
        }

        [Test]
        public void GivenWoundedAlly_WhenClericHeals_ThenHealthIsRestored()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var cleric = world.PartyMember("iona_s2");
            var warrior = world.PartyMember("brakka_s2");
            world.Place(cleric, new CellCoord(0, 0));
            world.Place(warrior, new CellCoord(1, 0));
            world.Ready(cleric);
            warrior.SetHealth(10);
            int heal = world.AbilityIndex(cleric, "s2_heal");

            // When
            var result = world.Session.Actions.Perform(cleric.Uid, heal, warrior.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.Greater(warrior.Health, 10);
        }

        [Test]
        public void GivenWarrior_WhenGuarding_ThenArmorIncreasesUntilTheConditionExpires()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var warrior = world.PartyMember("brakka_s2");
            world.Ready(warrior);
            int armorBefore = warrior.ArmorValue();
            int guard = world.AbilityIndex(warrior, "defend");

            // When
            var result = world.Session.Actions.Perform(warrior.Uid, guard, warrior.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(warrior.HasCondition(CatalogFind.Condition(world.Session.Catalog, "guard")));
            Assert.Greater(warrior.ArmorValue(), armorBefore);
        }

        [Test]
        public void GivenAdjacentEnemy_WhenRogueHamstrings_ThenTheEnemyIsRooted()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var rogue = world.PartyMember("vex_s2");
            var skirmisher = world.Enemy("skirmisher");
            world.Place(rogue, new CellCoord(0, 0));
            world.Place(skirmisher, new CellCoord(1, 0));
            world.Ready(rogue);
            int hamstring = world.AbilityIndex(rogue, "s2_hamstring");

            // When
            var result = world.Session.Actions.Perform(rogue.Uid, hamstring, skirmisher.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(skirmisher.HasCondition(CatalogFind.Condition(world.Session.Catalog, "root")));
        }

        [Test]
        public void GivenClusteredEnemies_WhenMageBursts_ThenEachEnemyInTheAreaTakesDamage()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var mage = world.PartyMember("orin_s2");
            var first = world.Enemies("skirmisher")[0];
            var second = world.Enemies("skirmisher")[1];
            world.Place(mage, new CellCoord(-2, 0));
            world.Place(first, new CellCoord(1, 0));
            world.Place(second, new CellCoord(1, 1));
            world.Ready(mage);
            int firstHp = first.Health;
            int secondHp = second.Health;
            int burst = world.AbilityIndex(mage, "s2_burst");

            // When
            var result = world.Session.Actions.Perform(mage.Uid, burst, first.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.Less(first.Health, firstHp);
            Assert.Less(second.Health, secondHp);
        }

        [Test]
        public void GivenEmptyCellInRange_WhenRogueShadowsteps_ThenTheRogueOccupiesThatCell()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var rogue = world.PartyMember("vex_s2");
            world.Place(rogue, new CellCoord(-2, 0));
            world.Ready(rogue);
            var destination = new CellCoord(0, 0);
            int step = world.AbilityIndex(rogue, "s2_step");

            // When
            var result = world.Session.Actions.Perform(rogue.Uid, step, destination);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(result.hasTeleported);
            Assert.AreEqual(destination, rogue.Cell);
        }

        [Test]
        public void GivenSlice1Encounter_WhenGuardWouldApply_ThenConditionsStayDisabled()
        {
            // Given
            var world = new CombatTestWorld("slice1");

            // When
            bool statusesEnabled = world.Session.Encounter.Conditions;

            // Then
            Assert.IsFalse(statusesEnabled);
            Assert.AreEqual(2, world.Session.PartyMemberUids.Count);
        }
    }
}
