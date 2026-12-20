using NUnit.Framework;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Catalog;

namespace Tactics.Tests.EditMode.Combat
{
    public class ActionAndEffectTests
    {
        [Test]
        public void GivenWarriorWithoutEnoughAp_WhenCheckingStrike_ThenActionIsRejected()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var warrior = world.Hero("brakka_s2");
            var bruiser = world.Enemy("bruiser");
            world.Place(warrior, new HexCoord(0, 0));
            world.Place(bruiser, new HexCoord(1, 0));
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
            var warrior = world.Hero("brakka_s2");
            var bruiser = world.Enemy("bruiser");
            world.Place(warrior, new HexCoord(0, 0));
            world.Place(bruiser, new HexCoord(1, 0));
            world.Ready(warrior);
            int hpBefore = bruiser.Hp;
            int strike = world.AbilityIndex(warrior, "attack");

            // When
            var result = world.Session.Actions.Perform(warrior.Uid, strike, bruiser.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.Less(bruiser.Hp, hpBefore);
            Assert.AreEqual(warrior.MaxAp - 2, warrior.Ap);
        }

        [Test]
        public void GivenWoundedAlly_WhenClericHeals_ThenHealthIsRestored()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var cleric = world.Hero("iona_s2");
            var warrior = world.Hero("brakka_s2");
            world.Place(cleric, new HexCoord(0, 0));
            world.Place(warrior, new HexCoord(1, 0));
            world.Ready(cleric);
            warrior.SetHp(10);
            int heal = world.AbilityIndex(cleric, "s2_heal");

            // When
            var result = world.Session.Actions.Perform(cleric.Uid, heal, warrior.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.Greater(warrior.Hp, 10);
        }

        [Test]
        public void GivenWarrior_WhenGuarding_ThenArmorIncreasesUntilTheStatusExpires()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var warrior = world.Hero("brakka_s2");
            world.Ready(warrior);
            int armorBefore = warrior.ArmorValue();
            int guard = world.AbilityIndex(warrior, "defend");

            // When
            var result = world.Session.Actions.Perform(warrior.Uid, guard, warrior.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(warrior.HasStatus(CatalogFind.Status(world.Session.Catalog, "guard")));
            Assert.Greater(warrior.ArmorValue(), armorBefore);
        }

        [Test]
        public void GivenAdjacentEnemy_WhenRogueHamstrings_ThenTheEnemyIsRooted()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var rogue = world.Hero("vex_s2");
            var skirmisher = world.Enemy("skirmisher");
            world.Place(rogue, new HexCoord(0, 0));
            world.Place(skirmisher, new HexCoord(1, 0));
            world.Ready(rogue);
            int hamstring = world.AbilityIndex(rogue, "s2_hamstring");

            // When
            var result = world.Session.Actions.Perform(rogue.Uid, hamstring, skirmisher.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(skirmisher.HasStatus(CatalogFind.Status(world.Session.Catalog, "root")));
        }

        [Test]
        public void GivenClusteredEnemies_WhenMageBursts_ThenEachEnemyInTheAreaTakesDamage()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var mage = world.Hero("orin_s2");
            var first = world.Enemies("skirmisher")[0];
            var second = world.Enemies("skirmisher")[1];
            world.Place(mage, new HexCoord(-2, 0));
            world.Place(first, new HexCoord(1, 0));
            world.Place(second, new HexCoord(1, 1));
            world.Ready(mage);
            int firstHp = first.Hp;
            int secondHp = second.Hp;
            int burst = world.AbilityIndex(mage, "s2_burst");

            // When
            var result = world.Session.Actions.Perform(mage.Uid, burst, first.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.Less(first.Hp, firstHp);
            Assert.Less(second.Hp, secondHp);
        }

        [Test]
        public void GivenEmptyTileInRange_WhenRogueShadowsteps_ThenTheRogueOccupiesThatTile()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var rogue = world.Hero("vex_s2");
            world.Place(rogue, new HexCoord(-2, 0));
            world.Ready(rogue);
            var destination = new HexCoord(0, 0);
            int step = world.AbilityIndex(rogue, "s2_step");

            // When
            var result = world.Session.Actions.Perform(rogue.Uid, step, destination);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(result.hasTeleported);
            Assert.AreEqual(destination, rogue.Cell);
        }

        [Test]
        public void GivenSlice1Encounter_WhenGuardWouldApply_ThenStatusesStayDisabled()
        {
            // Given
            var world = new CombatTestWorld("slice1");

            // When
            bool statusesEnabled = world.Session.Encounter.Statuses;

            // Then
            Assert.IsFalse(statusesEnabled);
            Assert.AreEqual(2, world.Session.HeroUids.Count);
        }
    }
}
