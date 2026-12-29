using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Tests.EditMode.Combat
{
    public class CombatEncounterCommandSnapshotTests
    {
        [Test]
        public void GivenBuiltCombatEncounter_WhenOpenCombatRunsAndTheFirstInitiativeGroupIsParty_ThenSnapshotSelectedIsAReadyPartyMemberAndPlayerCommandsAreAccepted()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");

            // When
            world.OpenCombat();
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();
            CombatCommandResult hover = world.Session.Submit(CombatCommand.Hover(new CellCoord(4, 4)));

            // Then
            Assert.IsTrue(snapshot.IsReady);
            Assert.AreEqual("party", snapshot.CurrentSide);
            Assert.Greater(snapshot.Selected, 0);
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            Assert.IsNotNull(selected);
            Assert.AreEqual("party", selected.Side);
            Assert.IsTrue(snapshot.CanAct(snapshot.Selected));
            Assert.IsTrue(snapshot.CanActSelected);
            Assert.IsTrue(hover.IsOk, hover.Reason);
            Assert.AreEqual(new CellCoord(4, 4), world.Session.EncounterSnapshot().Hover);
        }

        [Test]
        public void GivenACombatEditModeTest_WhenItStartsACombatEncounter_ThenItCanSubmitPlayerCommandsAndReadEncounterSnapshotState()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();

            // When
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();
            CombatCommandResult selected = world.Session.Submit(CombatCommand.Select(snapshot.Selected));

            // Then
            Assert.IsTrue(snapshot.IsReady);
            Assert.IsTrue(selected.IsOk, selected.Reason);
            Assert.AreEqual(snapshot.Selected, world.Session.EncounterSnapshot().Selected);
            Assert.Greater(world.Session.EncounterSnapshot().ReadyUids.Count, 0);
        }

        [Test]
        public void GivenAStartedPartyTurn_WhenTheTestSubmitsSelectForAnotherReadyPartyMember_ThenSnapshotSelectedIsThatMember()
        {
            // Given
            CombatTestWorld world = OpenPartyGroup();
            CombatEncounterSnapshot before = world.Session.EncounterSnapshot();
            int other = OtherReadyUid(before, before.Selected);
            Assert.Greater(other, 0);

            // When
            world.Session.Submit(CombatCommand.Select(other));
            CombatEncounterSnapshot after = world.Session.EncounterSnapshot();

            // Then
            Assert.AreEqual(other, after.Selected);
            CollectionAssert.Contains(after.ReadyUids, other);
        }

        [Test]
        public void GivenASelectedCharacterWithALegalReachableCell_WhenTheTestSubmitsHoverAndConfirm_ThenSnapshotCellIsTheDestinationAndActionPointsHaveFallen()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character warrior = world.SelectActingPartyMember("rowan");
            world.Place(warrior, new CellCoord(4, 4));
            world.Ready(warrior);
            CharacterSnapshot before = world.Session.Snapshot(warrior.Uid);
            CellCoord destination = FirstReachableStep(world.Session.Board(), before.Cell);

            // When
            world.Session.Submit(CombatCommand.Hover(destination));
            CombatCommandResult confirmed = world.Session.Submit(CombatCommand.Confirm());
            world.Session.FinishWalk();
            CharacterSnapshot after = world.Session.Snapshot(warrior.Uid);

            // Then
            Assert.IsTrue(confirmed.IsOk, confirmed.Reason);
            Assert.AreEqual(destination, after.Cell);
            Assert.Less(after.Ap, before.Ap);
        }

        [Test]
        public void GivenASelectedCharacterAndAChosenTargetedAbilityOverALegalCell_WhenTheTestSubmitsConfirm_ThenSnapshotHealthChangesAndActionPointsFallByThatAbilityCost()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character warrior = world.SelectActingPartyMember("rowan");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(warrior, new CellCoord(4, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(warrior);
            int attack = world.AbilityIndex(warrior.Uid, "attack");
            CharacterSnapshot bruiserBefore = world.Session.Snapshot(bruiser.Uid);
            CharacterSnapshot warriorBefore = world.Session.Snapshot(warrior.Uid);
            CombatLegalAction legal = LegalAction(world.Session.EncounterSnapshot(), "attack");

            // When
            world.Session.Submit(CombatCommand.ChooseAbility(attack));
            world.Session.Submit(CombatCommand.Hover(bruiserBefore.Cell));
            CombatCommandResult confirmed = world.Session.Submit(CombatCommand.Confirm());
            world.Session.FinishResolve();
            CharacterSnapshot bruiserAfter = world.Session.Snapshot(bruiser.Uid);
            CharacterSnapshot warriorAfter = world.Session.Snapshot(warrior.Uid);

            // Then
            Assert.IsTrue(confirmed.IsOk, confirmed.Reason);
            Assert.Less(bruiserAfter.Health, bruiserBefore.Health);
            Assert.AreEqual(warriorBefore.Ap - legal.Cost, warriorAfter.Ap);
        }

        [Test]
        public void GivenASelectedCharacterAndALegalSelfAbility_WhenTheTestSubmitsChooseAbility_ThenThatAbilityResolvesWithoutConfirm()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character warrior = world.SelectActingPartyMember("rowan");
            world.Ready(warrior);
            int defend = world.AbilityIndex(warrior.Uid, "defend");

            // When
            world.Session.Submit(CombatCommand.ChooseAbility(defend));
            world.Session.FinishResolve();
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();
            CharacterSnapshot after = snapshot.Character(warrior.Uid);

            // Then
            Assert.AreEqual(-1, snapshot.Pending);
            Assert.IsTrue(CombatTestWorld.HasCondition(after, "guard"));
        }

        [Test]
        public void GivenAChosenAbility_WhenTheTestSubmitsCancel_ThenSnapshotPendingIsClearAndActionPointsAndManaStayUnspent()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character mage = world.SelectActingPartyMember("alden");
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage.Uid, "s3_fireball");
            CharacterSnapshot before = world.Session.Snapshot(mage.Uid);
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));
            Assert.AreEqual(fireball, world.Session.EncounterSnapshot().Pending);

            // When
            world.Session.Submit(CombatCommand.Cancel());
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();
            CharacterSnapshot after = snapshot.Character(mage.Uid);

            // Then
            Assert.AreEqual(-1, snapshot.Pending);
            Assert.AreEqual(before.Ap, after.Ap);
            Assert.AreEqual(before.Mana, after.Mana);
        }

        [Test]
        public void GivenAHoveredAbilityWithRangeOrArea_WhenTheBoardSnapshotIsRead_ThenRangeAndAreaCellsFollowThatAbility()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character mage = world.SelectActingPartyMember("alden");
            world.Place(mage, new CellCoord(4, 4));
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage.Uid, "s3_fireball");
            AbilitySnapshot spec = world.Session.Snapshot(mage.Uid).Abilities[fireball];
            CellCoord inRange = new CellCoord(4 + spec.Range, 4);
            CellCoord outOfRange = new CellCoord(4 + spec.Range + 1, 4);
            CellCoord hover = new CellCoord(8, 4);
            CellCoord areaCorner = new CellCoord(hover.x + spec.AreaRadius, hover.z + spec.AreaRadius);

            // When
            world.Session.Submit(CombatCommand.HoverAction(fireball));
            CombatBoardSnapshot rangeBoard = world.Session.Board();
            world.Session.Submit(CombatCommand.Hover(hover));
            CombatBoardSnapshot areaBoard = world.Session.Board();

            // Then
            Assert.IsTrue(rangeBoard.IsAbilityPaint);
            Assert.IsTrue(Contains(rangeBoard.Range, inRange));
            Assert.IsFalse(Contains(rangeBoard.Range, outOfRange));
            Assert.IsTrue(Contains(areaBoard.Area, areaCorner));
        }

        [Test]
        public void GivenAHoveredAbilityOverALegalTargetCell_WhenTheEncounterSnapshotIsRead_ThenTheAffectedCharacterHasAForecast()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character mage = world.SelectActingPartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(4, 4));
            world.Place(bruiser, new CellCoord(6, 4));
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage.Uid, "s3_fireball");
            CellCoord target = world.Session.Snapshot(bruiser.Uid).Cell;

            // When
            world.Session.Submit(CombatCommand.HoverAction(fireball));
            world.Session.Submit(CombatCommand.Hover(target));
            CombatForecast forecast = world.Session.EncounterSnapshot().ForecastFor(bruiser.Uid);

            // Then
            Assert.IsTrue(forecast.DamageMax > 0 || forecast.Heal > 0);
        }

        [Test]
        public void GivenAReadySelectedCharacter_WhenLegalActionsIsReadFromTheSnapshot_ThenAnIllegalAbilityNamesTheRejectionOnThatSnapshotAction()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character warrior = world.SelectActingPartyMember("rowan");
            world.Ready(warrior);
            warrior.SetActionPoints(1);
            int attack = world.AbilityIndex(warrior.Uid, "attack");

            // When
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();
            CombatLegalAction legal = snapshot.LegalActions[attack];

            // Then
            Assert.IsFalse(legal.IsLegal);
            StringAssert.Contains("AP", legal.RejectionReason);
        }

        [Test]
        public void GivenALegalCombatConsumable_WhenTheTestSubmitsUseItem_ThenSnapshotHealthChangesAndTheItemIsSpent()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character acting = world.SelectedCharacter();
            world.Ready(acting);
            acting.SetHealth(acting.MaxHealth - 8);
            CharacterSnapshot before = world.Session.Snapshot(acting.Uid);
            IItemTemplate potion = CatalogFind.Item(world.Session.Catalog, "health_potion");
            int potionsBefore = world.Session.Party.InventoryCount(potion);
            Assert.Greater(potionsBefore, 0);

            // When
            CombatCommandResult used = world.Session.Submit(CombatCommand.UseItem(acting.Uid, potion));
            CharacterSnapshot after = world.Session.Snapshot(acting.Uid);

            // Then
            Assert.IsTrue(used.IsOk, used.Reason);
            Assert.Greater(after.Health, before.Health);
            Assert.AreEqual(potionsBefore - 1, world.Session.Party.InventoryCount(potion));
        }

        [Test]
        public void GivenAHoveredAbility_WhenTheActingCharacterEndsTheTurn_ThenSnapshotHoverActionClears()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character acting = world.SelectedCharacter();
            world.Ready(acting);
            int attack = world.AbilityIndex(acting.Uid, "attack");
            world.Session.Submit(CombatCommand.HoverAction(attack));
            Assert.AreEqual(attack, world.Session.EncounterSnapshot().HoverAction);

            // When
            world.Session.Submit(CombatCommand.EndTurn());

            // Then
            Assert.AreEqual(-1, world.Session.EncounterSnapshot().HoverAction);
        }

        [Test]
        public void GivenEveryEnemyKilledThroughTheSetupSeam_WhenTheEncounterChecksEnd_ThenSnapshotOutcomeIsVictory()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            world.DefeatSide("enemy");

            // When
            world.Session.CheckEnd();
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();

            // Then
            Assert.IsTrue(snapshot.IsOver);
            Assert.IsTrue(snapshot.Outcome.IsVictory);
            Assert.AreEqual("Victory", snapshot.Outcome.Title);
        }

        [Test]
        public void GivenEveryPartyMemberKilledThroughTheSetupSeam_WhenTheEncounterChecksEnd_ThenSnapshotOutcomeIsDefeat()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            world.DefeatSide("party");

            // When
            world.Session.CheckEnd();
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();

            // Then
            Assert.IsTrue(snapshot.IsOver);
            Assert.IsFalse(snapshot.Outcome.IsVictory);
            Assert.AreEqual("Defeat", snapshot.Outcome.Title);
        }

        [Test]
        public void GivenAPlaceReadyAndTurnSkipSetup_WhenThatSetupRuns_ThenTheSeamStaysInternalAndTheEncounterCanStillBeDrivenByCommands()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            Character warrior = world.PartyMember("rowan");
            world.Place(warrior, new CellCoord(4, 4));
            world.Ready(warrior);

            // When
            world.OpenCombat();
            world.SelectActingPartyMember("rowan");
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();

            // Then
            Assert.AreEqual(warrior.Uid, snapshot.Selected);
            Assert.AreEqual(new CellCoord(4, 4), snapshot.Character(warrior.Uid).Cell);
            Assert.IsTrue(snapshot.CanActSelected);
        }

        private static CombatTestWorld OpenPartyGroup()
        {
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            for (int step = 0; step < 16; step++)
            {
                CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();
                if (snapshot.ReadyUids.Count >= 2)
                {
                    return world;
                }

                if (snapshot.Selected > 0 && snapshot.CanAct(snapshot.Selected))
                {
                    world.Session.Submit(CombatCommand.EndTurn());
                    continue;
                }

                world.Session.AdvanceToNextGroup();
            }

            Assert.Fail("Two ready Party members were not available.");
            return world;
        }

        private static int OtherReadyUid(CombatEncounterSnapshot snapshot, int selectedUid)
        {
            for (int i = 0; i < snapshot.ReadyUids.Count; i++)
            {
                if (snapshot.ReadyUids[i] != selectedUid)
                {
                    return snapshot.ReadyUids[i];
                }
            }

            return 0;
        }

        private static CellCoord FirstReachableStep(CombatBoardSnapshot board, CellCoord origin)
        {
            foreach (KeyValuePair<CellCoord, int> reachable in board.Reachable)
            {
                if (reachable.Key != origin)
                {
                    return reachable.Key;
                }
            }

            Assert.Fail("No reachable Cell was available.");
            return origin;
        }

        private static CombatLegalAction LegalAction(CombatEncounterSnapshot snapshot, string abilityId)
        {
            for (int i = 0; i < snapshot.LegalActions.Count; i++)
            {
                if (snapshot.LegalActions[i] != null && snapshot.LegalActions[i].TemplateId == abilityId)
                {
                    return snapshot.LegalActions[i];
                }
            }

            Assert.Fail("Legal action " + abilityId + " was missing.");
            return null;
        }

        private static bool Contains(IReadOnlyCollection<CellCoord> cells, CellCoord cell)
        {
            foreach (CellCoord candidate in cells)
            {
                if (candidate == cell)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
