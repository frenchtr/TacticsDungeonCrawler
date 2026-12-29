using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Combat
{
    public class ActionAndEffectTests
    {
        [Test]
        public void GivenWarriorWithoutEnoughAp_WhenCheckingStrike_ThenActionIsRejected()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character warrior = world.SelectActingPartyMember("rowan");
            CharacterSnapshot bruiser = world.EnemySnapshot("skirmish_bruiser");
            world.Place(warrior.Uid, new CellCoord(4, 4));
            world.Place(bruiser.Uid, new CellCoord(5, 4));
            world.Ready(warrior.Uid);
            world.SetActionPoints(warrior.Uid, 1);
            int strike = world.AbilityIndex(warrior.Uid, "attack");

            // When
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();
            CombatLegalAction legal = snapshot.LegalActions[strike];

            // Then
            Assert.AreEqual("Not enough AP for Attack (needs 2)", legal.RejectionReason);
        }

        [Test]
        public void GivenAdjacentEnemy_WhenWarriorStrikes_ThenDamageResolvesAndApIsSpent()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character warrior = world.SelectActingPartyMember("rowan");
            CharacterSnapshot bruiser = world.EnemySnapshot("skirmish_bruiser");
            world.Place(warrior.Uid, new CellCoord(4, 4));
            world.Place(bruiser.Uid, new CellCoord(5, 4));
            world.Ready(warrior.Uid);
            CharacterSnapshot hpBefore = world.Session.Snapshot(bruiser.Uid);
            CharacterSnapshot warriorBefore = world.Session.Snapshot(warrior.Uid);
            int strike = world.AbilityIndex(warrior.Uid, "attack");

            // When
            CombatCommandResult result = ConfirmTargeted(world, strike, hpBefore.Cell);
            CharacterSnapshot hpAfter = world.Session.Snapshot(bruiser.Uid);
            CharacterSnapshot warriorAfter = world.Session.Snapshot(warrior.Uid);

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.Less(hpAfter.Health, hpBefore.Health);
            Assert.AreEqual(warriorBefore.MaxAp - 2, warriorAfter.Ap);
        }

        [Test]
        public void GivenWoundedAlly_WhenClericHeals_ThenHealthIsRestored()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character cleric = world.SelectActingPartyMember("sera");
            CharacterSnapshot warrior = world.PartySnapshot("rowan");
            world.Place(cleric.Uid, new CellCoord(4, 4));
            world.Place(warrior.Uid, new CellCoord(5, 4));
            world.Ready(cleric.Uid);
            world.SetHealth(warrior.Uid, 10);
            int heal = world.AbilityIndex(cleric.Uid, "s3_healing_light");

            // When
            CombatCommandResult result = ConfirmTargeted(world, heal, world.Session.Snapshot(warrior.Uid).Cell);

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.Greater(world.Session.Snapshot(warrior.Uid).Health, 10);
        }

        [Test]
        public void GivenWarrior_WhenGuarding_ThenArmorIncreasesUntilTheConditionExpires()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character warrior = world.SelectActingPartyMember("rowan");
            world.Ready(warrior.Uid);
            CharacterSnapshot before = world.Session.Snapshot(warrior.Uid);
            int guard = world.AbilityIndex(warrior.Uid, "defend");

            // When
            world.Session.Submit(CombatCommand.ChooseAbility(guard));
            world.Session.FinishResolve();
            CharacterSnapshot after = world.Session.Snapshot(warrior.Uid);

            // Then
            Assert.IsTrue(CombatTestWorld.HasCondition(after, "guard"));
            Assert.Greater(after.ArmorValue, before.ArmorValue);
        }

        [Test]
        public void GivenAdjacentEnemy_WhenRogueHamstrings_ThenTheEnemyIsRooted()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character rogue = world.SelectActingPartyMember("nyx");
            CharacterSnapshot skirmisher = world.EnemySnapshot("skirmish_skirmisher");
            world.Place(rogue.Uid, new CellCoord(4, 4));
            world.Place(skirmisher.Uid, new CellCoord(5, 4));
            world.Ready(rogue.Uid);
            int hamstring = world.AbilityIndex(rogue.Uid, "s2_hamstring");

            // When
            CombatCommandResult result = ConfirmTargeted(world, hamstring, world.Session.Snapshot(skirmisher.Uid).Cell);

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.IsTrue(CombatTestWorld.HasCondition(world.Session.Snapshot(skirmisher.Uid), "root"));
        }

        [Test]
        public void GivenClusteredEnemies_WhenMageBursts_ThenEachEnemyInTheAreaTakesDamage()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character mage = world.SelectActingPartyMember("alden");
            CharacterSnapshot first = world.EnemiesSnapshots("skirmish_skirmisher")[0];
            CharacterSnapshot second = world.EnemiesSnapshots("skirmish_skirmisher")[1];
            world.Place(mage.Uid, new CellCoord(2, 4));
            world.Place(first.Uid, new CellCoord(5, 4));
            world.Place(second.Uid, new CellCoord(5, 5));
            world.Ready(mage.Uid);
            int firstHp = world.Session.Snapshot(first.Uid).Health;
            int secondHp = world.Session.Snapshot(second.Uid).Health;
            int burst = world.AbilityIndex(mage.Uid, "s3_fireball");

            // When
            CombatCommandResult result = ConfirmTargeted(world, burst, world.Session.Snapshot(first.Uid).Cell);

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.Less(world.Session.Snapshot(first.Uid).Health, firstHp);
            Assert.Less(world.Session.Snapshot(second.Uid).Health, secondHp);
        }

        [Test]
        public void GivenEmptyCellInRange_WhenRogueShadowsteps_ThenTheRogueOccupiesThatCell()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character rogue = world.SelectActingPartyMember("nyx");
            world.Place(rogue.Uid, new CellCoord(2, 4));
            world.Ready(rogue.Uid);
            var destination = new CellCoord(4, 4);
            int step = world.AbilityIndex(rogue.Uid, "s3_shadowstep");

            // When
            CombatCommandResult result = ConfirmTargeted(world, step, destination);

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.AreEqual(destination, world.Session.Snapshot(rogue.Uid).Cell);
        }

        private static CombatCommandResult ConfirmTargeted(CombatTestWorld world, int abilityIndex, CellCoord cell)
        {
            world.Session.Submit(CombatCommand.ChooseAbility(abilityIndex));
            world.Session.Submit(CombatCommand.Hover(cell));
            CombatCommandResult result = world.Session.Submit(CombatCommand.Confirm());
            world.Session.FinishResolve();
            return result;
        }
    }
}
