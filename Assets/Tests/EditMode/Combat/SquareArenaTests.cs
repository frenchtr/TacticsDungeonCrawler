using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Combat
{
    public class SquareArenaTests
    {
        [Test]
        public void GivenRidgeWatch_WhenCombatStarts_ThenGridIs16By16AndCastOccupiesValidCells()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");

            // When
            CombatBoardSnapshot board = world.Session.Board();

            // Then
            Assert.AreEqual(16, world.Session.Encounter.Width);
            Assert.AreEqual(16, world.Session.Encounter.Height);
            Assert.AreEqual(16, board.Width);
            Assert.AreEqual(16, board.Height);
            Assert.AreEqual("rowan", world.PartySnapshot("rowan").TemplateId);
            Assert.AreEqual("sera", world.PartySnapshot("sera").TemplateId);
            Assert.AreEqual("nyx", world.PartySnapshot("nyx").TemplateId);
            Assert.AreEqual("alden", world.PartySnapshot("alden").TemplateId);
            Assert.AreEqual("skirmish_bruiser", world.EnemySnapshot("skirmish_bruiser").TemplateId);
            Assert.AreEqual(2, world.EnemiesSnapshots("skirmish_skirmisher").Count);

            var occupied = new HashSet<CellCoord>();
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                Assert.IsTrue(Square.InBounds(snapshot.Cell, 16, 16), snapshot.TemplateId + " is off the Grid.");
                Assert.IsFalse(Contains(board.Rocks, snapshot.Cell), snapshot.TemplateId + " stands on a rock.");
                Assert.IsTrue(occupied.Add(snapshot.Cell), snapshot.TemplateId + " shares a Cell.");
            }
        }

        [Test]
        public void GivenRidgeWatch_WhenCombatStarts_ThenPartyIsLeftEnemiesAreRightAndRocksArePresent()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");

            // When
            CombatBoardSnapshot board = world.Session.Board();

            // Then
            int partyRightmost = int.MinValue;
            int enemyLeftmost = int.MaxValue;
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot.Side == "party")
                {
                    partyRightmost = snapshot.Cell.x > partyRightmost ? snapshot.Cell.x : partyRightmost;
                }
                else if (snapshot.Side == "enemy")
                {
                    enemyLeftmost = snapshot.Cell.x < enemyLeftmost ? snapshot.Cell.x : enemyLeftmost;
                }
            }

            Assert.Less(partyRightmost, enemyLeftmost);
            Assert.GreaterOrEqual(board.Rocks.Count, 3);
            Assert.IsTrue(Contains(board.Rocks, new CellCoord(6, 7)));
            Assert.IsTrue(Contains(board.Rocks, new CellCoord(7, 8)));
            Assert.IsTrue(Contains(board.Rocks, new CellCoord(9, 6)));
        }

        [Test]
        public void GivenPrototype_WhenCombatStarts_ThenGridIs20By20()
        {
            // Given
            var world = new CombatTestWorld("prototype");

            // When
            CombatBoardSnapshot board = world.Session.Board();

            // Then
            Assert.AreEqual(20, world.Session.Encounter.Width);
            Assert.AreEqual(20, world.Session.Encounter.Height);
            Assert.AreEqual(20, board.Width);
            Assert.AreEqual(20, board.Height);
        }

        [Test]
        public void GivenPrototype_WhenCombatStarts_ThenCurrentCastOccupiesValidFreeCells()
        {
            // Given
            var world = new CombatTestWorld("prototype");

            // When
            IReadOnlyList<int> present = world.Session.PresentUids;
            CombatBoardSnapshot board = world.Session.Board();

            // Then
            Assert.AreEqual("rowan", world.PartySnapshot("rowan").TemplateId);
            Assert.AreEqual("sera", world.PartySnapshot("sera").TemplateId);
            Assert.AreEqual("nyx", world.PartySnapshot("nyx").TemplateId);
            Assert.AreEqual("alden", world.PartySnapshot("alden").TemplateId);
            Assert.AreEqual("bruiser", world.EnemySnapshot("bruiser").TemplateId);
            Assert.AreEqual(2, world.EnemiesSnapshots("skirmisher").Count);

            var occupied = new HashSet<CellCoord>();
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                Assert.IsTrue(Square.InBounds(snapshot.Cell, 20, 20), snapshot.TemplateId + " is off the Grid.");
                Assert.IsFalse(Contains(board.Rocks, snapshot.Cell), snapshot.TemplateId + " stands on a rock.");
                Assert.IsTrue(occupied.Add(snapshot.Cell), snapshot.TemplateId + " shares a Cell.");
            }
        }

        [Test]
        public void GivenPrototype_WhenCombatStarts_ThenPartyIsLeftEnemiesAreRightAndRocksArePresent()
        {
            // Given
            var world = new CombatTestWorld("prototype");

            // When
            CombatBoardSnapshot board = world.Session.Board();

            // Then
            int partyRightmost = int.MinValue;
            int enemyLeftmost = int.MaxValue;
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot.Side == "party")
                {
                    partyRightmost = snapshot.Cell.x > partyRightmost ? snapshot.Cell.x : partyRightmost;
                }
                else if (snapshot.Side == "enemy")
                {
                    enemyLeftmost = snapshot.Cell.x < enemyLeftmost ? snapshot.Cell.x : enemyLeftmost;
                }
            }

            Assert.Less(partyRightmost, enemyLeftmost);
            Assert.GreaterOrEqual(board.Rocks.Count, 3);
            Assert.IsTrue(Contains(board.Rocks, new CellCoord(9, 9)));
            Assert.IsTrue(Contains(board.Rocks, new CellCoord(10, 8)));
            Assert.IsTrue(Contains(board.Rocks, new CellCoord(10, 11)));
        }

        [Test]
        public void GivenCharacterWithMovementRemaining_WhenNeighboringDiagonalIsFree_ThenStepCostsOneMovement()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character warrior = world.SelectActingPartyMember("rowan");
            this.ClearCastFrom(world, warrior.Uid);
            world.Place(warrior.Uid, new CellCoord(4, 4));
            world.Ready(warrior.Uid);
            CharacterSnapshot before = world.Session.Snapshot(warrior.Uid);

            // When
            CombatCommandResult diagonal = ConfirmMove(world, new CellCoord(5, 5));
            CharacterSnapshot after = world.Session.Snapshot(warrior.Uid);

            // Then
            Assert.IsTrue(diagonal.IsOk, diagonal.Reason);
            Assert.AreEqual(new CellCoord(5, 5), after.Cell);
            Assert.AreEqual(before.Ap - 1, after.Ap);
        }

        [Test]
        public void GivenBothOrthogonalCellsBlocked_WhenSteppingDiagonallyThroughTheCorner_ThenTheStepIsRejected()
        {
            // Given
            var rockWorld = new CombatTestWorld("ridge_watch");
            rockWorld.OpenCombat();
            Character rockWarrior = rockWorld.SelectActingPartyMember("rowan");
            this.ClearCastFrom(rockWorld, rockWarrior.Uid);
            rockWorld.Place(rockWarrior.Uid, new CellCoord(5, 5));
            rockWorld.Ready(rockWarrior.Uid);
            rockWorld.SetMovedThisTurn(rockWarrior.Uid, rockWorld.Session.Snapshot(rockWarrior.Uid).MoveRange - 1);
            rockWorld.Grid.AddRock(new CellCoord(6, 5));
            rockWorld.Grid.AddRock(new CellCoord(5, 6));

            var occupiedWorld = new CombatTestWorld("ridge_watch");
            occupiedWorld.OpenCombat();
            Character occupiedWarrior = occupiedWorld.SelectActingPartyMember("rowan");
            CharacterSnapshot cleric = occupiedWorld.PartySnapshot("sera");
            CharacterSnapshot rogue = occupiedWorld.PartySnapshot("nyx");
            this.ClearCastFrom(occupiedWorld, occupiedWarrior.Uid, cleric.Uid, rogue.Uid);
            occupiedWorld.Place(occupiedWarrior.Uid, new CellCoord(5, 5));
            occupiedWorld.Place(cleric.Uid, new CellCoord(6, 5));
            occupiedWorld.Place(rogue.Uid, new CellCoord(5, 6));
            occupiedWorld.Ready(occupiedWarrior.Uid);
            occupiedWorld.SetMovedThisTurn(occupiedWarrior.Uid, occupiedWorld.Session.Snapshot(occupiedWarrior.Uid).MoveRange - 1);

            var edgeWorld = new CombatTestWorld("ridge_watch");
            edgeWorld.OpenCombat();
            Character edgeWarrior = edgeWorld.SelectActingPartyMember("rowan");
            this.ClearCastFrom(edgeWorld, edgeWarrior.Uid);
            edgeWorld.Place(edgeWarrior.Uid, new CellCoord(0, 0));
            edgeWorld.Ready(edgeWarrior.Uid);
            edgeWorld.SetMovedThisTurn(edgeWarrior.Uid, edgeWorld.Session.Snapshot(edgeWarrior.Uid).MoveRange - 1);

            // When
            CombatCommandResult rockCorner = ConfirmMove(rockWorld, new CellCoord(6, 6));
            CombatCommandResult occupiedCorner = ConfirmMove(occupiedWorld, new CellCoord(6, 6));
            CombatCommandResult gridEdge = ConfirmMove(edgeWorld, new CellCoord(-1, 1));

            // Then
            Assert.IsFalse(rockCorner.IsOk, rockCorner.Reason);
            Assert.AreEqual(new CellCoord(5, 5), rockWorld.Session.Snapshot(rockWarrior.Uid).Cell);
            Assert.IsFalse(occupiedCorner.IsOk, occupiedCorner.Reason);
            Assert.AreEqual(new CellCoord(5, 5), occupiedWorld.Session.Snapshot(occupiedWarrior.Uid).Cell);
            Assert.IsFalse(gridEdge.IsOk, gridEdge.Reason);
            Assert.AreEqual(new CellCoord(0, 0), edgeWorld.Session.Snapshot(edgeWarrior.Uid).Cell);
        }

        [Test]
        public void GivenOnlyOneOrthogonalCellBlocked_WhenSteppingDiagonallyPastTheCorner_ThenTheStepIsAllowed()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character warrior = world.SelectActingPartyMember("rowan");
            this.ClearCastFrom(world, warrior.Uid);
            world.Place(warrior.Uid, new CellCoord(5, 5));
            world.Ready(warrior.Uid);
            world.Grid.AddRock(new CellCoord(6, 5));

            // When
            CombatCommandResult result = ConfirmMove(world, new CellCoord(6, 6));

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.AreEqual(new CellCoord(6, 6), world.Session.Snapshot(warrior.Uid).Cell);
        }

        [Test]
        public void GivenAbilityWithRangeOrArea_WhenPlayerPreviewsATarget_ThenCellsFollowChebyshevDistance()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character mage = world.SelectActingPartyMember("alden");
            this.ClearCastFrom(world, mage.Uid);
            world.Place(mage.Uid, new CellCoord(4, 4));
            world.Ready(mage.Uid);
            int fireball = world.AbilityIndex(mage.Uid, "s3_fireball");
            AbilitySnapshot spec = world.Session.Snapshot(mage.Uid).Abilities[fireball];
            world.Session.Submit(CombatCommand.HoverAction(fireball));

            CellCoord inRange = new CellCoord(4 + spec.Range, 4 + spec.Range);
            CellCoord outOfRange = new CellCoord(4 + spec.Range + 1, 4);
            CellCoord hover = new CellCoord(8, 4);
            CellCoord areaCorner = new CellCoord(hover.x + spec.AreaRadius, hover.z + spec.AreaRadius);
            CellCoord outsideArea = new CellCoord(hover.x + spec.AreaRadius + 1, hover.z);
            CharacterSnapshot mageSnapshot = world.Session.Snapshot(mage.Uid);

            // When
            CombatBoardSnapshot rangeBoard = world.Session.Board();
            world.Session.Submit(CombatCommand.Hover(hover));
            CombatBoardSnapshot areaBoard = world.Session.Board();

            // Then
            Assert.Greater(spec.Range, 0);
            Assert.Greater(spec.AreaRadius, 0);
            Assert.IsTrue(rangeBoard.IsAbilityPaint);
            Assert.IsTrue(Contains(rangeBoard.Range, inRange));
            Assert.IsFalse(Contains(rangeBoard.Range, outOfRange));
            Assert.AreEqual(spec.Range, Square.Distance(mageSnapshot.Cell, inRange));
            Assert.IsTrue(Contains(areaBoard.Area, areaCorner));
            Assert.IsFalse(Contains(areaBoard.Area, outsideArea));
            Assert.AreEqual(spec.AreaRadius, Square.Distance(hover, areaCorner));
        }

        [Test]
        public void GivenRockBetweenAttackerAndTarget_WhenLineOfSightIsChecked_ThenTheSquareLineIsBlocked()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            this.ClearCastFrom(world, mage.Uid, bruiser.Uid);
            world.Place(mage, new CellCoord(4, 4));
            world.Place(bruiser, new CellCoord(6, 4));
            world.Ready(mage);
            world.Grid.AddRock(new CellCoord(5, 4));
            int attack = world.AbilityIndex(mage, "attack");

            // When
            bool hasLineOfSight = world.Grid.LineOfSight(mage.Cell, bruiser.Cell);
            AbilityResult result = world.Session.TryAbility(mage.Uid, attack, bruiser.Cell);

            // Then
            Assert.AreEqual(2, world.Session.Snapshot(mage.Uid).AttackRange);
            Assert.IsFalse(hasLineOfSight);
            Assert.IsFalse(result.isOk);
            Assert.AreEqual("No line of sight", result.fail);
        }

        [Test]
        public void GivenOccupiedCharacterBetweenAttackerAndTarget_WhenLineOfSightIsChecked_ThenTheLineStaysOpen()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            Character blocker = world.PartyMember("rowan");
            this.ClearCastFrom(world, mage.Uid, bruiser.Uid, blocker.Uid);
            world.Place(mage, new CellCoord(4, 4));
            world.Place(blocker, new CellCoord(5, 4));
            world.Place(bruiser, new CellCoord(6, 4));
            world.Ready(mage);
            int attack = world.AbilityIndex(mage, "attack");
            int healthBefore = bruiser.Health;

            // When
            bool hasLineOfSight = world.Grid.LineOfSight(mage.Cell, bruiser.Cell);
            AbilityResult result = world.Session.TryAbility(mage.Uid, attack, bruiser.Cell);

            // Then
            Assert.IsTrue(hasLineOfSight);
            Assert.IsTrue(result.isOk, result.fail);
            Assert.Less(bruiser.Health, healthBefore);
        }

        private void ClearCastFrom(CombatTestWorld world, params int[] keep)
        {
            var kept = new HashSet<int>();
            for (int i = 0; i < keep.Length; i++)
            {
                kept.Add(keep[i]);
            }

            int slot = 0;
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                if (kept.Contains(present[i]))
                {
                    continue;
                }

                world.Place(present[i], new CellCoord(15, slot));
                slot++;
            }
        }

        private static CombatCommandResult ConfirmMove(CombatTestWorld world, CellCoord destination)
        {
            world.Session.Submit(CombatCommand.Hover(destination));
            CombatCommandResult result = world.Session.Submit(CombatCommand.Confirm());
            if (result.IsOk)
            {
                world.Session.FinishWalk();
            }

            return result;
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
