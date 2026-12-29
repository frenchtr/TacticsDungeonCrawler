using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Presentation.Combat;

namespace Tactics.Tests.EditMode.Combat
{
    public class CombatWalkSettleEditModeTests
    {
        private const string WaitReason = "Wait for the current action";

        [Test]
        public void GivenLegalMove_WhenWalkHasNotSettled_ThenEncounterStaysBusy()
        {
            CombatTestWorld world = OpenReadyPartyTurn();
            Character acting = world.SelectedCharacter();
            CellCoord start = acting.Cell;
            CellCoord destination = FirstReachableCell(world, acting.Uid);

            MoveResult moved = world.Session.TryMove(acting.Uid, destination);

            Assert.IsTrue(moved.isOk, moved.fail);
            Assert.AreEqual(destination, acting.Cell);
            Assert.AreNotEqual(start, acting.Cell);
            Assert.IsTrue(world.Session.IsBusy);
            Assert.IsTrue(world.Session.isWalking);
        }

        [Test]
        public void GivenWalkingEncounter_WhenFinishWalkOrSettlePresentationIsCalled_ThenBusyClearsAndTurnContinuesWithoutCoroutine()
        {
            CombatTestWorld finishWorld = OpenBusyAfterPlayerMove();
            Character finishActor = finishWorld.SelectedCharacter();
            int finishAp = finishActor.Ap;

            finishWorld.Session.FinishWalk();

            Assert.IsFalse(finishWorld.Session.IsBusy);
            Assert.AreEqual(finishActor.Uid, finishWorld.Session.Selected);
            Assert.IsTrue(finishWorld.Session.CanAct(finishActor.Uid));
            Assert.AreEqual(finishAp, finishActor.Ap);

            finishWorld.Session.FinishWalk();
            Assert.IsFalse(finishWorld.Session.IsBusy);
            Assert.AreEqual(finishAp, finishActor.Ap);

            CombatTestWorld settleWorld = OpenBusyAfterPlayerMove();
            Character settleActor = settleWorld.SelectedCharacter();
            int settleAp = settleActor.Ap;

            settleWorld.Session.SettlePresentation();

            Assert.IsFalse(settleWorld.Session.IsBusy);
            Assert.AreEqual(settleActor.Uid, settleWorld.Session.Selected);
            Assert.IsTrue(settleWorld.Session.CanAct(settleActor.Uid));
            Assert.AreEqual(settleAp, settleActor.Ap);

            settleWorld.Session.SettlePresentation();
            Assert.IsFalse(settleWorld.Session.IsBusy);
            Assert.AreEqual(settleAp, settleActor.Ap);
        }

        [Test]
        public void GivenEnemyMove_WhenWalkHasNotSettled_ThenEnemyTurnWaitsUntilWalkSettles()
        {
            CombatTestWorld world = OpenEnemyTurnFarFromParty();
            Character enemy = world.Session.Characters[world.Session.ActingUid];
            List<IEnumerator> turn = StartEnemyTurn(world, enemy.Uid);
            PumpUntilWalkBusy(world, turn);
            Assert.IsTrue(world.Session.isWalking);
            CellCoord cellWhileBusy = world.Session.Snapshot(enemy.Uid).Cell;
            int apWhileBusy = world.Session.Snapshot(enemy.Uid).Ap;

            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(StepEnemyTurn(turn));
            }

            Assert.IsTrue(world.Session.isWalking);
            Assert.IsTrue(world.Session.IsBusy);
            Assert.AreEqual(cellWhileBusy, world.Session.Snapshot(enemy.Uid).Cell);
            Assert.AreEqual(apWhileBusy, world.Session.Snapshot(enemy.Uid).Ap);

            world.Session.FinishWalk();
            PumpUntilBusyOrDone(world, turn);
            Assert.IsFalse(world.Session.isWalking);
        }

        [Test]
        public void GivenLegalMove_WhenAccepted_ThenLogicalOccupancyAndCostCommitOnce()
        {
            AssertLogicalMoveCommitsOnce(false);
            AssertLogicalMoveCommitsOnce(true);
        }

        [Test]
        public void GivenLastApMove_WhenWalkHasNotSettled_ThenEarlyEndTurnIsRejectedAndSettleDoesNotChargeAgain()
        {
            CombatTestWorld world = OpenPartyTurnWithTwoReadyMembers();
            Character acting = world.SelectedCharacter();
            Character other = OtherReadyPartyMember(world, acting.Uid);
            Assert.IsNotNull(other);
            world.Ready(acting);
            world.Ready(other);
            world.Session.Select(acting.Uid);
            CellCoord destination = CellAtMoveCost(world, acting, acting.Ap);
            int apBefore = acting.Ap;
            Assert.Greater(apBefore, 0);

            MoveResult moved = world.Session.TryMove(acting.Uid, destination);
            Assert.IsTrue(moved.isOk, moved.fail);
            Assert.AreEqual(0, acting.Ap);
            Assert.IsTrue(world.Session.IsBusy);

            CombatCommandResult earlyEnd = world.Session.Submit(CombatCommand.EndTurn());
            Assert.IsFalse(earlyEnd.IsOk);
            Assert.AreEqual(WaitReason, earlyEnd.Reason);
            Assert.AreEqual("party", world.Session.CurrentSide);

            world.Session.SettlePresentation();
            Assert.IsFalse(world.Session.IsBusy);
            Assert.AreEqual(0, acting.Ap);

            for (int step = 0; step < 8; step++)
            {
                if (world.Session.CurrentSide != "party")
                {
                    break;
                }

                if (world.Session.Selected <= 0 || !world.Session.CanAct(world.Session.Selected))
                {
                    world.Session.OnPlayerTurn();
                }

                if (world.Session.Selected <= 0 || !world.Session.CanAct(world.Session.Selected))
                {
                    break;
                }

                CombatCommandResult ended = world.Session.Submit(CombatCommand.EndTurn());
                Assert.IsTrue(ended.IsOk, ended.Reason);
            }

            if (world.Session.CurrentSide == "party")
            {
                world.Session.AdvanceToNextGroup();
            }

            Assert.AreNotEqual("party", world.Session.CurrentSide);
        }

        [Test]
        public void GivenHeadlessPlaytestMove_WhenSettleIsCalled_ThenEncounterIsIdleAndNextCommandIsAccepted()
        {
            var session = new CombatPlaytestSession();
            session.Start(7);
            CellCoord destination = FirstPlaytestReachableCell(session);
            session.Hover(destination);
            CombatCommandResult moved = session.Confirm();
            Assert.IsTrue(moved.IsOk, moved.Reason);
            Assert.IsTrue(session.Snapshot().IsBusy);

            session.Settle();

            CombatEncounterSnapshot settled = session.Snapshot();
            Assert.IsFalse(settled.IsBusy);
            Assert.IsTrue(settled.CanActSelected);
            CombatCommandResult hover = session.Hover(settled.Character(settled.Selected).Cell);
            Assert.IsTrue(hover.IsOk, hover.Reason);
        }

        [Test]
        public void GivenCompiledCombatAssemblies_WhenReferencesAreInspected_ThenDomainAndApplicationStayFreeOfPrimeTween()
        {
            AssertNoPrimeTween(typeof(CombatSession).Assembly);
            AssertNoPrimeTween(typeof(Grid).Assembly);
            Assert.IsTrue(ReferencesPrimeTween(typeof(CharacterView).Assembly));

            CombatTestWorld world = OpenBusyAfterPlayerMove();
            world.Session.SettlePresentation();
            Assert.IsFalse(world.Session.IsBusy);
        }

        private static void AssertLogicalMoveCommitsOnce(bool settlePresentation)
        {
            CombatTestWorld world = OpenReadyPartyTurn();
            Character acting = world.SelectedCharacter();
            CellCoord start = acting.Cell;
            CellCoord destination = CellWithPathLength(world, acting.Uid, 2);
            List<CellCoord> path = world.Session.Grid.PathCells(acting.Uid, destination);
            int apBefore = acting.Ap;
            int movedBefore = acting.MovedThisTurn;
            int cost = world.Session.Grid.PathLength(acting.Uid, destination);

            MoveResult moved = world.Session.TryMove(acting.Uid, destination);

            Assert.IsTrue(moved.isOk, moved.fail);
            Assert.AreEqual(destination, acting.Cell);
            Assert.AreEqual(0, world.Session.Grid.Occupant(start));
            Assert.AreEqual(acting.Uid, world.Session.Grid.Occupant(destination));
            Assert.AreEqual(apBefore - cost, acting.Ap);
            Assert.AreEqual(movedBefore + path.Count, acting.MovedThisTurn);
            Assert.IsTrue(world.Session.IsBusy);

            if (settlePresentation)
            {
                world.Session.SettlePresentation();
                world.Session.SettlePresentation();
            }
            else
            {
                world.Session.FinishWalk();
                world.Session.FinishWalk();
            }

            Assert.IsFalse(world.Session.IsBusy);
            Assert.AreEqual(apBefore - cost, acting.Ap);
            Assert.AreEqual(movedBefore + path.Count, acting.MovedThisTurn);
            Assert.AreEqual(destination, acting.Cell);
        }

        private static void AssertNoPrimeTween(Assembly assembly)
        {
            AssemblyName[] references = assembly.GetReferencedAssemblies();
            for (int i = 0; i < references.Length; i++)
            {
                StringAssert.DoesNotContain("PrimeTween", references[i].Name);
            }
        }

        private static bool ReferencesPrimeTween(Assembly assembly)
        {
            AssemblyName[] references = assembly.GetReferencedAssemblies();
            for (int i = 0; i < references.Length; i++)
            {
                if (references[i].Name == "PrimeTween.Runtime")
                {
                    return true;
                }
            }

            return false;
        }

        private static CombatTestWorld OpenReadyPartyTurn()
        {
            CombatTestWorld world = OpenPartyTurn();
            Character acting = world.SelectedCharacter();
            world.Ready(acting);
            world.Session.Select(acting.Uid);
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

            Assert.Fail("Two Party members never became ready.");
            return world;
        }

        private static CombatTestWorld OpenEnemyTurnFarFromParty()
        {
            CombatTestWorld world = OpenReadyPartyTurn();
            EndEveryReadyPartyMember(world);
            TurnEntry enemyEntry = AdvanceUntilSide(world, "enemy");
            IReadOnlyList<int> enemies = world.AliveIn(enemyEntry);
            Character party = world.PartyMember("rowan");
            world.Place(party, new CellCoord(2, 2));
            for (int i = 0; i < enemies.Count; i++)
            {
                world.BeginTurnOf(enemies[i]);
                Character enemy = world.Session.Characters[enemies[i]];
                world.Ready(enemy);
                world.Place(enemy, new CellCoord(13, 13 - i));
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

        private static CellCoord CellWithPathLength(CombatTestWorld world, int uid, int length)
        {
            foreach (KeyValuePair<CellCoord, int> reachable in world.Grid.Reachable(uid))
            {
                if (reachable.Value == length)
                {
                    return reachable.Key;
                }
            }

            Assert.Fail("No Cell with path length " + length + ".");
            return CellCoord.None;
        }

        private static CellCoord CellAtMoveCost(CombatTestWorld world, Character acting, int ap)
        {
            CellCoord best = CellCoord.None;
            int bestCost = -1;
            foreach (KeyValuePair<CellCoord, int> reachable in world.Grid.Reachable(acting.Uid))
            {
                int cost = reachable.Value;
                if (cost > 0 && cost <= ap && cost > bestCost)
                {
                    best = reachable.Key;
                    bestCost = cost;
                }
            }

            Assert.AreNotEqual(CellCoord.None, best);
            if (bestCost < ap)
            {
                acting.SetActionPoints(bestCost);
            }

            return best;
        }

        private static CellCoord FirstPlaytestReachableCell(CombatPlaytestSession session)
        {
            CombatEncounterSnapshot snapshot = session.Snapshot();
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            for (int x = 0; x < 16; x++)
            {
                for (int z = 0; z < 16; z++)
                {
                    CellCoord cell = new CellCoord(x, z);
                    if (cell == selected.Cell)
                    {
                        continue;
                    }

                    session.Hover(cell);
                    if (session.Snapshot().PreviewSpend > 0 && session.Snapshot().Pending < 0)
                    {
                        return cell;
                    }
                }
            }

            Assert.Fail("No reachable Cell.");
            return CellCoord.None;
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

        private static void PumpUntilWalkBusy(CombatTestWorld world, List<IEnumerator> turn)
        {
            for (int step = 0; step < 64; step++)
            {
                if (world.Session.isWalking)
                {
                    return;
                }

                if (!StepEnemyTurn(turn))
                {
                    break;
                }
            }

            Assert.Fail("The enemy Turn did not start a walk.");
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
        }
    }
}
