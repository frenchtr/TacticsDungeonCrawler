using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Combat
{
    public class CombatBusyPresentationTests
    {
        private const string WaitReason = "Wait for the current action";

        [Test]
        public void GivenPlayerMoveSucceeds_WhenWalkHasNotSettled_ThenEncounterStaysBusy()
        {
            // Given
            CombatTestWorld world = OpenReadyPartyTurn();
            Character acting = world.SelectedCharacter();
            CellCoord destination = FirstReachableCell(world, acting.Uid);

            // When
            MoveResult moved = world.Session.TryMove(acting.Uid, destination);

            // Then
            Assert.IsTrue(moved.isOk, moved.fail);
            Assert.IsTrue(world.Session.IsBusy);
        }

        [Test]
        public void GivenPlayerAbilitySucceeds_WhenResolveHasNotSettled_ThenEncounterStaysBusy()
        {
            // Given
            CombatTestWorld world = OpenReadyMageTurn();
            Character mage = world.SelectedCharacter();
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            int fireball = world.AbilityIndex(mage, "s3_fireball");

            // When
            AbilityResult result = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(world.Session.IsBusy);
        }

        [Test]
        public void GivenBusyEncounter_WhenPlayerConfirms_ThenConfirmIsRejected()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerMove();
            Character acting = world.SelectedCharacter();
            CellCoord nextCell = FirstReachableCell(world, acting.Uid);
            world.Session.Submit(CombatCommand.Hover(nextCell));

            // When
            CombatCommandResult result = world.Session.Submit(CombatCommand.Confirm());

            // Then
            Assert.IsFalse(result.IsOk);
            Assert.AreEqual(WaitReason, result.Reason);
        }

        [Test]
        public void GivenBusyEncounter_WhenPlayerEndsTurn_ThenEndTurnIsRejected()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerMove();
            Character acting = world.SelectedCharacter();

            // When
            CombatCommandResult result = world.Session.Submit(CombatCommand.EndTurn());

            // Then
            Assert.IsFalse(result.IsOk);
            Assert.AreEqual(WaitReason, result.Reason);
            Assert.IsTrue(world.Session.CanAct(acting.Uid));
        }

        [Test]
        public void GivenBusyEncounter_WhenPlayerChoosesAnotherAction_ThenSecondActionIsRejected()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerMove();
            Character acting = world.SelectedCharacter();
            int attack = world.AbilityIndex(acting, "attack");

            // When
            CombatCommandResult result = world.Session.Submit(CombatCommand.ChooseAbility(attack));

            // Then
            Assert.IsFalse(result.IsOk);
            Assert.AreEqual(WaitReason, result.Reason);
            Assert.AreEqual(-1, world.Session.Pending);
        }

        [Test]
        public void GivenSettledWalk_WhenPresentationFinishes_ThenTurnContinues()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerMove();
            Character acting = world.SelectedCharacter();
            Assert.IsTrue(world.Session.CanAct(acting.Uid));
            Assert.Less(acting.Ap, acting.MaxAp);

            // When
            world.Session.FinishWalk();

            // Then
            Assert.IsFalse(world.Session.IsBusy);
            Assert.AreEqual(acting.Uid, world.Session.Selected);
            Assert.IsTrue(world.Session.CanAct(acting.Uid));
            Assert.AreEqual("party", world.Session.CurrentSide);
            StringAssert.Contains(acting.Ap + " AP", world.Session.Banner);
        }

        [Test]
        public void GivenSettledAbility_WhenPresentationFinishes_ThenTurnContinues()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerAbility();
            Character mage = world.SelectedCharacter();
            Assert.Less(mage.Ap, mage.MaxAp);

            // When
            world.Session.FinishResolve();

            // Then
            Assert.IsFalse(world.Session.IsBusy);
            Assert.AreEqual(mage.Uid, world.Session.Selected);
            Assert.IsTrue(world.Session.CanAct(mage.Uid));
            StringAssert.Contains(mage.Ap + " AP", world.Session.Banner);
        }

        [Test]
        public void GivenLastEnemyAbility_WhenResolveSettles_ThenEncounterEnds()
        {
            // Given
            CombatTestWorld world = OpenReadyMageTurn();
            Character mage = world.SelectedCharacter();
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            DefeatOtherEnemies(world, bruiser.Uid);
            bruiser.SetHealth(1);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            AbilityResult result = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(world.Session.IsBusy);
            Assert.IsFalse(world.Session.isOver);

            // When
            world.Session.FinishResolve();

            // Then
            Assert.IsFalse(world.Session.IsBusy);
            Assert.IsTrue(world.Session.isOver);
            Assert.IsTrue(world.Session.Outcome().IsVictory);
        }

        [Test]
        public void GivenPartyInitiativeGroupDoneAfterSettle_WhenLastTurnEnds_ThenEnemyTurnsProceed()
        {
            // Given
            CombatTestWorld world = OpenReadyPartyTurn();
            Character last = world.SelectedCharacter();
            EndOtherReadyPartyMembers(world, last.Uid);
            world.Session.Select(last.Uid);
            MoveResult moved = world.Session.TryMove(last.Uid, FirstReachableCell(world, last.Uid));
            Assert.IsTrue(moved.isOk, moved.fail);
            Assert.IsTrue(world.Session.IsBusy);
            world.Session.FinishWalk();
            Assert.IsFalse(world.Session.IsBusy);
            if (world.Session.CanAct(last.Uid))
            {
                world.Session.Select(last.Uid);
                CombatCommandResult ended = world.Session.Submit(CombatCommand.EndTurn());
                Assert.IsTrue(ended.IsOk, ended.Reason);
            }

            Assert.AreEqual(0, world.Session.EncounterSnapshot().ReadyUids.Count);

            TurnEntry enemyEntry = AdvanceUntilSide(world, "enemy");
            IReadOnlyList<int> enemies = world.AliveIn(enemyEntry);
            Assert.Greater(enemies.Count, 0);
            int enemyUid = enemies[0];
            world.BeginTurnOf(enemyUid);
            world.Ready(world.Session.Characters[enemyUid]);
            CellCoord enemyCellBefore = world.Session.Snapshot(enemyUid).Cell;
            int enemyApBefore = world.Session.Snapshot(enemyUid).Ap;
            int partyHealthBefore = PartyHealth(world);

            // When
            PumpEnemyTurnSettlingBusy(world, enemyUid);

            // Then
            CharacterSnapshot enemyAfter = world.Session.Snapshot(enemyUid);
            Assert.IsTrue(
                enemyAfter.Cell != enemyCellBefore || enemyAfter.Ap < enemyApBefore || PartyHealth(world) < partyHealthBefore,
                "The enemy Turn should act after the Party Initiative Group is done.");
            Assert.IsFalse(world.Session.IsBusy);
        }

        [Test]
        public void GivenEditModeBusyContinuation_WhenTestSettlesWalkOrResolve_ThenContinuationCompletesWithoutCoroutine()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerMove();
            Character acting = world.SelectedCharacter();

            // When
            world.Session.FinishWalk();

            // Then
            Assert.IsFalse(world.Session.IsBusy);
            Assert.IsFalse(world.Session.IsPlayerLocked);
            Assert.IsTrue(world.Session.CanAct(acting.Uid));
            Assert.AreEqual(acting.Uid, world.Session.Selected);
        }

        [Test]
        public void GivenPlayerMoveSucceeds_WhenWalkHasNotSettled_ThenSnapshotBusyAndPlayerLockedAreTrue()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerMove();

            // When
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();

            // Then
            Assert.IsTrue(snapshot.IsBusy);
            Assert.IsTrue(snapshot.IsPlayerLocked);
        }

        [Test]
        public void GivenPlayerAbilitySucceeds_WhenResolveHasNotSettled_ThenSnapshotBusyAndPlayerLockedAreTrue()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerAbility();

            // When
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();

            // Then
            Assert.IsTrue(snapshot.IsBusy);
            Assert.IsTrue(snapshot.IsPlayerLocked);
        }

        [Test]
        public void GivenBusyEncounter_WhenConfirmEndTurnOrChooseAbilityIsSubmitted_ThenCommandResultIsRejected()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerMove();
            Character acting = world.SelectedCharacter();
            int attack = world.AbilityIndex(acting, "attack");
            world.Session.Submit(CombatCommand.Hover(FirstReachableCell(world, acting.Uid)));

            // When
            CombatCommandResult confirm = world.Session.Submit(CombatCommand.Confirm());
            CombatCommandResult endTurn = world.Session.Submit(CombatCommand.EndTurn());
            CombatCommandResult choose = world.Session.Submit(CombatCommand.ChooseAbility(attack));

            // Then
            Assert.IsFalse(confirm.IsOk);
            Assert.AreEqual(WaitReason, confirm.Reason);
            Assert.IsFalse(endTurn.IsOk);
            Assert.AreEqual(WaitReason, endTurn.Reason);
            Assert.IsFalse(choose.IsOk);
            Assert.AreEqual(WaitReason, choose.Reason);
        }

        [Test]
        public void GivenBusyEncounter_WhenHudEndTurnIsSubmitted_ThenTurnDoesNotEnd()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerMove();
            Character acting = world.SelectedCharacter();
            int selectedBefore = world.Session.Selected;

            // When
            world.Session.Submit(CombatCommand.EndTurn());

            // Then
            Assert.IsTrue(world.Session.CanAct(acting.Uid));
            Assert.IsFalse(acting.IsDone);
            Assert.AreEqual(selectedBefore, world.Session.Selected);
        }

        [Test]
        public void GivenBusyEncounter_WhenActionBarChoosesAbility_ThenTargetingDoesNotStart()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerMove();
            Character acting = world.SelectedCharacter();
            int attack = world.AbilityIndex(acting, "attack");

            // When
            world.Session.Submit(CombatCommand.ChooseAbility(attack));

            // Then
            Assert.AreEqual(-1, world.Session.EncounterSnapshot().Pending);
            Assert.IsTrue(world.Session.IsBusy);
        }

        [Test]
        public void GivenBusyEncounter_WhenSnapshotIsRead_ThenLegalAbilitiesReportWaitReason()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerMove();

            // When
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();

            // Then
            Assert.Greater(snapshot.LegalActions.Count, 0);
            for (int i = 0; i < snapshot.LegalActions.Count; i++)
            {
                Assert.AreEqual(WaitReason, snapshot.LegalActions[i].RejectionReason);
            }
        }

        [Test]
        public void GivenBusyEncounter_WhenBoardSnapshotIsRead_ThenReachAndTargetingAreNotOffered()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerMove();
            Character acting = world.SelectedCharacter();
            int attack = world.AbilityIndex(acting, "attack");
            world.Session.Submit(CombatCommand.HoverAction(attack));

            // When
            CombatBoardSnapshot board = world.Session.Board();

            // Then
            Assert.IsTrue(board.IsPlayerLocked);
            Assert.AreEqual(0, board.Reachable.Count);
            Assert.AreEqual(0, board.Range.Count);
            Assert.AreEqual(0, board.Valid.Count);
        }

        [Test]
        public void GivenWalkingCharacterWhoCanStillAct_WhenWalkSettles_ThenCharacterCanActAgain()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerMove();
            Character acting = world.SelectedCharacter();

            // When
            world.Session.FinishWalk();

            // Then
            Assert.IsTrue(world.Session.CanAct(acting.Uid));
            Assert.AreEqual(acting.Uid, world.Session.Selected);
            Assert.IsFalse(world.Session.IsPlayerLocked);
        }

        [Test]
        public void GivenResolvedAbilityAndReadyCharacter_WhenResolveSettles_ThenCharacterCanActAgain()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerAbility();
            Character mage = world.SelectedCharacter();

            // When
            world.Session.FinishResolve();

            // Then
            Assert.IsTrue(world.Session.CanAct(mage.Uid));
            Assert.AreEqual(mage.Uid, world.Session.Selected);
            Assert.IsFalse(world.Session.IsPlayerLocked);
        }

        [Test]
        public void GivenSettledPlayerAction_WhenEndTurnLeavesAnotherPartyMemberReady_ThenInitiativeGroupContinues()
        {
            // Given
            CombatTestWorld world = OpenPartyTurnWithTwoReadyMembers();
            Character acting = world.SelectedCharacter();
            Character other = OtherReadyPartyMember(world, acting.Uid);
            Assert.IsNotNull(other);
            CellCoord destination = FirstReachableCell(world, acting.Uid);
            MoveResult moved = world.Session.TryMove(acting.Uid, destination);
            Assert.IsTrue(moved.isOk, moved.fail);
            world.Session.FinishWalk();

            // When
            CombatCommandResult ended = world.Session.Submit(CombatCommand.EndTurn());

            // Then
            Assert.IsTrue(ended.IsOk, ended.Reason);
            Assert.IsFalse(world.Session.CanAct(acting.Uid));
            Assert.IsTrue(world.Session.CanAct(other.Uid));
            Assert.AreEqual(other.Uid, world.Session.Selected);
            Assert.AreEqual("party", world.Session.CurrentSide);
        }

        [Test]
        public void GivenEnemyMoveSucceeds_WhenWalkHasNotSettled_ThenEnemyTurnStaysWaiting()
        {
            // Given
            CombatTestWorld world = OpenEnemyTurnFarFromParty();
            Character enemy = world.Session.Characters[world.Session.ActingUid];
            List<IEnumerator> turn = StartEnemyTurn(world, enemy.Uid);
            PumpUntilWalkBusy(world, turn);
            Assert.IsTrue(world.Session.isWalking);
            CellCoord cellWhileBusy = world.Session.Snapshot(enemy.Uid).Cell;
            int apWhileBusy = world.Session.Snapshot(enemy.Uid).Ap;

            // When
            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(StepEnemyTurn(turn));
            }

            // Then
            Assert.IsTrue(world.Session.isWalking);
            Assert.IsTrue(world.Session.IsBusy);
            Assert.AreEqual(cellWhileBusy, world.Session.Snapshot(enemy.Uid).Cell);
            Assert.AreEqual(apWhileBusy, world.Session.Snapshot(enemy.Uid).Ap);
        }

        [Test]
        public void GivenEnemyAbilitySucceeds_WhenResolveHasNotSettled_ThenEnemyTurnStaysWaiting()
        {
            // Given
            CombatTestWorld world = OpenEnemyTurnNearParty();
            Character enemy = world.Session.Characters[world.Session.ActingUid];
            List<IEnumerator> turn = StartEnemyTurn(world, enemy.Uid);
            PumpUntilResolveBusy(world, turn);
            Assert.IsTrue(world.Session.isResolving);
            int partyHealthWhileBusy = PartyHealth(world);
            int apWhileBusy = world.Session.Snapshot(enemy.Uid).Ap;

            // When
            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(StepEnemyTurn(turn));
            }

            // Then
            Assert.IsTrue(world.Session.IsBusy);
            Assert.AreEqual(partyHealthWhileBusy, PartyHealth(world));
            Assert.AreEqual(apWhileBusy, world.Session.Snapshot(enemy.Uid).Ap);
        }

        [Test]
        public void GivenWaitingEnemyTurn_WhenWalkOrResolveSettles_ThenEnemyTurnContinues()
        {
            // Given
            CombatTestWorld world = OpenEnemyTurnNearParty();
            Character enemy = world.Session.Characters[world.Session.ActingUid];
            List<IEnumerator> turn = StartEnemyTurn(world, enemy.Uid);
            PumpUntilBusy(world, turn);
            Assert.IsTrue(world.Session.IsBusy);
            int apWhileBusy = world.Session.Snapshot(enemy.Uid).Ap;
            CellCoord cellWhileBusy = world.Session.Snapshot(enemy.Uid).Cell;
            int partyHealthWhileBusy = PartyHealth(world);

            // When
            SettleBusy(world);
            PumpUntilBusyOrDone(world, turn);

            // Then
            CharacterSnapshot after = world.Session.Snapshot(enemy.Uid);
            Assert.IsTrue(
                after.Ap < apWhileBusy || after.Cell != cellWhileBusy || PartyHealth(world) < partyHealthWhileBusy,
                "The enemy Turn should continue after settle.");
        }

        [Test]
        public void GivenChosenAbility_WhenPlayerCancels_ThenResourcesStayUnspentAndEncounterIsNotBusy()
        {
            // Given
            CombatTestWorld world = OpenReadyMageTurn();
            Character mage = world.SelectedCharacter();
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            int manaBefore = mage.Mana;
            int actionPointsBefore = mage.Ap;
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));
            Assert.AreEqual(fireball, world.Session.Pending);

            // When
            CombatCommandResult cancelled = world.Session.Submit(CombatCommand.Cancel());

            // Then
            Assert.IsTrue(cancelled.IsOk, cancelled.Reason);
            Assert.AreEqual(-1, world.Session.Pending);
            Assert.AreEqual(manaBefore, mage.Mana);
            Assert.AreEqual(actionPointsBefore, mage.Ap);
            Assert.IsFalse(world.Session.IsBusy);
            Assert.IsTrue(world.Session.CanAct(mage.Uid));
        }

        [Test]
        public void GivenSettledEncounter_WhenPlayerConfirmsLegalMoveOrAbility_ThenActionSucceeds()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerMove();
            Character acting = world.SelectedCharacter();
            world.Session.FinishWalk();
            CellCoord destination = FirstReachableCell(world, acting.Uid);
            world.Session.Submit(CombatCommand.Hover(destination));
            CellCoord cellBefore = acting.Cell;

            // When
            CombatCommandResult confirmed = world.Session.Submit(CombatCommand.Confirm());

            // Then
            Assert.IsTrue(confirmed.IsOk, confirmed.Reason);
            Assert.AreEqual(destination, acting.Cell);
            Assert.AreNotEqual(cellBefore, acting.Cell);
            Assert.IsTrue(world.Session.IsBusy);
        }

        private static CombatTestWorld OpenReadyPartyTurn()
        {
            CombatTestWorld world = OpenPartyTurn();
            Character acting = world.SelectedCharacter();
            world.Ready(acting);
            world.Session.Select(acting.Uid);
            return world;
        }

        private static CombatTestWorld OpenReadyMageTurn()
        {
            CombatTestWorld world = OpenPartyTurn();
            Character mage = world.PartyMember("alden");
            for (int step = 0; step < 16; step++)
            {
                if (world.Session.CanAct(mage.Uid))
                {
                    world.Ready(mage);
                    world.Session.Select(mage.Uid);
                    return world;
                }

                if (world.Session.Selected > 0 && world.Session.CanAct(world.Session.Selected))
                {
                    world.Session.EndTurn();
                }

                TurnEntry entry = world.AdvanceTurn();
                foreach (int uid in world.AliveIn(entry))
                {
                    world.BeginTurnOf(uid);
                }

                world.Session.OnPlayerTurn();
            }

            Assert.Fail("The Mage could not act.");
            return world;
        }

        private static CombatTestWorld OpenPartyTurn()
        {
            var world = new CombatTestWorld("ridge_watch");
            world.BeginTurns();
            TurnEntry entry = world.AdvanceTurn();
            foreach (int uid in world.AliveIn(entry))
            {
                world.BeginTurnOf(uid);
            }

            world.Session.OnPlayerTurn();
            Assert.Greater(world.Session.Selected, 0);
            Assert.AreEqual("party", world.Session.CurrentSide);
            return world;
        }

        private static CombatTestWorld OpenPartyTurnWithTwoReadyMembers()
        {
            CombatTestWorld world = OpenPartyTurn();
            for (int step = 0; step < 16; step++)
            {
                int readyCount = 0;
                for (int i = 0; i < world.Session.PartyMemberUids.Count; i++)
                {
                    int uid = world.Session.PartyMemberUids[i];
                    if (world.Session.CanAct(uid))
                    {
                        world.Ready(world.Session.Characters[uid]);
                        readyCount++;
                    }
                }

                if (readyCount >= 2 && world.Session.Selected > 0)
                {
                    return world;
                }

                if (world.Session.Selected > 0 && world.Session.CanAct(world.Session.Selected))
                {
                    world.Session.EndTurn();
                }

                TurnEntry entry = world.AdvanceTurn();
                foreach (int uid in world.AliveIn(entry))
                {
                    world.BeginTurnOf(uid);
                }

                world.Session.OnPlayerTurn();
            }

            Assert.Fail("Two Party members could not act.");
            return world;
        }

        private static CombatTestWorld OpenBusyAfterPlayerMove()
        {
            CombatTestWorld world = OpenReadyPartyTurn();
            Character acting = world.SelectedCharacter();
            MoveResult moved = world.Session.TryMove(acting.Uid, FirstReachableCell(world, acting.Uid));
            Assert.IsTrue(moved.isOk, moved.fail);
            Assert.IsTrue(world.Session.IsBusy);
            return world;
        }

        private static CombatTestWorld OpenBusyAfterPlayerAbility()
        {
            CombatTestWorld world = OpenReadyMageTurn();
            Character mage = world.SelectedCharacter();
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            AbilityResult result = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(world.Session.IsBusy);
            return world;
        }

        private static CombatTestWorld OpenEnemyTurnNearParty()
        {
            return OpenEnemyTurnAt(new CellCoord(6, 8), new CellCoord(7, 8));
        }

        private static CombatTestWorld OpenEnemyTurnFarFromParty()
        {
            return OpenEnemyTurnAt(new CellCoord(2, 2), new CellCoord(13, 13));
        }

        private static CombatTestWorld OpenEnemyTurnAt(CellCoord partyCell, CellCoord enemyCell)
        {
            CombatTestWorld world = OpenReadyPartyTurn();
            EndEveryReadyPartyMember(world);
            TurnEntry enemyEntry = AdvanceUntilSide(world, "enemy");
            IReadOnlyList<int> enemies = world.AliveIn(enemyEntry);
            Character party = world.PartyMember("rowan");
            world.Place(party, partyCell);
            for (int i = 0; i < enemies.Count; i++)
            {
                world.BeginTurnOf(enemies[i]);
                Character enemy = world.Session.Characters[enemies[i]];
                world.Ready(enemy);
                world.Place(enemy, new CellCoord(enemyCell.x, enemyCell.z + i));
            }

            world.Session.OnEnemyTurnStarted(enemies.Count);
            world.Session.Turns.ActingUid = enemies[0];
            return world;
        }

        private static void EndEveryReadyPartyMember(CombatTestWorld world)
        {
            for (int step = 0; step < 8; step++)
            {
                if (world.Session.Selected <= 0 || !world.Session.CanAct(world.Session.Selected))
                {
                    world.Session.OnPlayerTurn();
                }

                if (world.Session.Selected <= 0 || !world.Session.CanAct(world.Session.Selected))
                {
                    return;
                }

                world.Session.EndTurn();
            }
        }

        private static void EndOtherReadyPartyMembers(CombatTestWorld world, int keepUid)
        {
            for (int step = 0; step < 8; step++)
            {
                Character other = OtherReadyPartyMember(world, keepUid);
                if (other == null)
                {
                    return;
                }

                world.Session.Select(other.Uid);
                world.Session.EndTurn();
            }
        }

        private static TurnEntry AdvanceUntilSide(CombatTestWorld world, string side)
        {
            for (int step = 0; step < 8; step++)
            {
                TurnEntry entry = world.AdvanceTurn();
                Assert.IsNotNull(entry);
                if (entry.side == side)
                {
                    return entry;
                }

                foreach (int uid in world.AliveIn(entry))
                {
                    world.BeginTurnOf(uid);
                }
            }

            Assert.Fail("Could not advance to side " + side + ".");
            return null;
        }

        private static CellCoord FirstReachableCell(CombatTestWorld world, int uid)
        {
            foreach (KeyValuePair<CellCoord, int> reachable in world.Grid.Reachable(uid))
            {
                if (reachable.Value > 0)
                {
                    return reachable.Key;
                }
            }

            Assert.Fail("No reachable Cell.");
            return CellCoord.None;
        }

        private static Character OtherReadyPartyMember(CombatTestWorld world, int actingUid)
        {
            for (int i = 0; i < world.Session.PartyMemberUids.Count; i++)
            {
                int uid = world.Session.PartyMemberUids[i];
                if (uid != actingUid && world.Session.CanAct(uid))
                {
                    return world.Session.Characters[uid];
                }
            }

            return null;
        }

        private static void DefeatOtherEnemies(CombatTestWorld world, int keepUid)
        {
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == "enemy" && present[i] != keepUid)
                {
                    world.Session.Characters[present[i]].SetHealth(0);
                    world.Session.OnDefeated(present[i]);
                }
            }
        }

        private static int PartyHealth(CombatTestWorld world)
        {
            int health = 0;
            for (int i = 0; i < world.Session.PartyMemberUids.Count; i++)
            {
                health += world.Session.Snapshot(world.Session.PartyMemberUids[i]).Health;
            }

            return health;
        }

        private static void SettleBusy(CombatTestWorld world)
        {
            if (world.Session.isWalking)
            {
                world.Session.FinishWalk();
            }

            if (world.Session.isResolving)
            {
                world.Session.FinishResolve();
            }
        }

        private static List<IEnumerator> StartEnemyTurn(CombatTestWorld world, int uid)
        {
            return new List<IEnumerator> { world.Session.Ai.TakeTurn(uid) };
        }

        private static bool StepEnemyTurn(List<IEnumerator> stack)
        {
            while (stack.Count > 0)
            {
                IEnumerator current = stack[stack.Count - 1];
                if (!current.MoveNext())
                {
                    stack.RemoveAt(stack.Count - 1);
                    continue;
                }

                object yielded = current.Current;
                if (yielded is IEnumerator nested)
                {
                    stack.Add(nested);
                    continue;
                }

                if (yielded is UnityEngine.YieldInstruction)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private static void PumpUntilBusy(CombatTestWorld world, List<IEnumerator> turn)
        {
            for (int step = 0; step < 64; step++)
            {
                if (world.Session.IsBusy)
                {
                    ParkEnemyTurnOnBusyWait(world, turn);
                    return;
                }

                if (!StepEnemyTurn(turn))
                {
                    break;
                }
            }

            Assert.Fail("The enemy Turn did not become busy.");
        }

        private static void PumpUntilWalkBusy(CombatTestWorld world, List<IEnumerator> turn)
        {
            for (int step = 0; step < 64; step++)
            {
                if (world.Session.isWalking)
                {
                    ParkEnemyTurnOnBusyWait(world, turn);
                    return;
                }

                if (world.Session.isResolving)
                {
                    Assert.Fail("The enemy Turn started a resolve before a walk.");
                }

                if (!StepEnemyTurn(turn))
                {
                    break;
                }
            }

            Assert.Fail("The enemy Turn did not start a walk.");
        }

        private static void PumpUntilResolveBusy(CombatTestWorld world, List<IEnumerator> turn)
        {
            for (int step = 0; step < 64; step++)
            {
                if (world.Session.isResolving)
                {
                    ParkEnemyTurnOnBusyWait(world, turn);
                    return;
                }

                if (world.Session.isWalking)
                {
                    world.Session.FinishWalk();
                }

                if (!StepEnemyTurn(turn))
                {
                    break;
                }
            }

            Assert.Fail("The enemy Ability resolve did not start.");
        }

        private static void ParkEnemyTurnOnBusyWait(CombatTestWorld world, List<IEnumerator> turn)
        {
            for (int step = 0; step < 8; step++)
            {
                if (!world.Session.IsBusy)
                {
                    return;
                }

                if (!StepEnemyTurn(turn))
                {
                    return;
                }
            }
        }

        private static void PumpUntilBusyOrDone(CombatTestWorld world, List<IEnumerator> turn)
        {
            for (int step = 0; step < 64; step++)
            {
                if (world.Session.IsBusy || turn.Count == 0)
                {
                    return;
                }

                if (!StepEnemyTurn(turn))
                {
                    return;
                }
            }

            Assert.Fail("The enemy Turn did not continue after settle.");
        }

        private static void PumpEnemyTurnSettlingBusy(CombatTestWorld world, int uid)
        {
            List<IEnumerator> turn = StartEnemyTurn(world, uid);
            for (int step = 0; step < 128; step++)
            {
                if (world.Session.IsBusy)
                {
                    SettleBusy(world);
                }

                if (!StepEnemyTurn(turn))
                {
                    SettleBusy(world);
                    return;
                }
            }

            Assert.Fail("The enemy Turn did not finish.");
        }
    }
}
