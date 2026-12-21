using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Combat
{
    public class SquareArenaTests
    {
        [Test]
        public void GivenBuildcraftAmbush_WhenCombatStarts_ThenGridIs16By16AndCastOccupiesValidCells()
        {
            // Given
            var world = new CombatTestWorld("buildcraft_ambush");

            // When
            CombatBoardSnapshot board = world.Session.Board();

            // Then
            Assert.AreEqual(16, world.Session.Encounter.Width);
            Assert.AreEqual(16, world.Session.Encounter.Height);
            Assert.AreEqual(16, board.Width);
            Assert.AreEqual(16, board.Height);
            Assert.AreEqual("brakka_s4", world.PartyMember("brakka_s4").TemplateId);
            Assert.AreEqual("iona_s4", world.PartyMember("iona_s4").TemplateId);
            Assert.AreEqual("vex_s4", world.PartyMember("vex_s4").TemplateId);
            Assert.AreEqual("orin_s4", world.PartyMember("orin_s4").TemplateId);
            Assert.AreEqual("bruiser", world.Enemy("bruiser").TemplateId);
            Assert.AreEqual(2, world.Enemies("skirmisher").Count);

            var occupied = new HashSet<CellCoord>();
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                Assert.IsTrue(Square.InBounds(snapshot.Cell, 16, 16), snapshot.TemplateId + " is off the Grid.");
                Assert.IsFalse(world.Grid.IsRock(snapshot.Cell), snapshot.TemplateId + " stands on a rock.");
                Assert.IsTrue(occupied.Add(snapshot.Cell), snapshot.TemplateId + " shares a Cell.");
            }
        }

        [Test]
        public void GivenBuildcraftAmbush_WhenCombatStarts_ThenPartyIsLeftEnemiesAreRightAndRocksArePresent()
        {
            // Given
            var world = new CombatTestWorld("buildcraft_ambush");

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
            Assert.IsTrue(world.Grid.IsRock(new CellCoord(7, 7)));
            Assert.IsTrue(world.Grid.IsRock(new CellCoord(8, 6)));
            Assert.IsTrue(world.Grid.IsRock(new CellCoord(8, 9)));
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

            // Then
            Assert.AreEqual("brakka_s4", world.PartyMember("brakka_s4").TemplateId);
            Assert.AreEqual("iona_s4", world.PartyMember("iona_s4").TemplateId);
            Assert.AreEqual("vex_s4", world.PartyMember("vex_s4").TemplateId);
            Assert.AreEqual("orin_s4", world.PartyMember("orin_s4").TemplateId);
            Assert.AreEqual("bruiser", world.Enemy("bruiser").TemplateId);
            Assert.AreEqual(2, world.Enemies("skirmisher").Count);

            var occupied = new HashSet<CellCoord>();
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                Assert.IsTrue(Square.InBounds(snapshot.Cell, 20, 20), snapshot.TemplateId + " is off the Grid.");
                Assert.IsFalse(world.Grid.IsRock(snapshot.Cell), snapshot.TemplateId + " stands on a rock.");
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
            Assert.IsTrue(world.Grid.IsRock(new CellCoord(9, 9)));
            Assert.IsTrue(world.Grid.IsRock(new CellCoord(10, 8)));
            Assert.IsTrue(world.Grid.IsRock(new CellCoord(10, 11)));
        }

        [Test]
        public void GivenCharacterWithMovementRemaining_WhenNeighboringDiagonalIsFree_ThenStepCostsOneMovement()
        {
            // Given
            var world = new CombatTestWorld("buildcraft_ambush");
            Character warrior = world.PartyMember("brakka_s4");
            this.ClearCastFrom(world, warrior);
            world.Place(warrior, new CellCoord(4, 4));
            world.Ready(warrior);
            int apBefore = warrior.Ap;

            // When
            MoveResult diagonal = world.Session.TryMove(warrior.Uid, new CellCoord(5, 5));

            // Then
            Assert.IsTrue(diagonal.isOk, diagonal.fail);
            Assert.AreEqual(new CellCoord(5, 5), warrior.Cell);
            Assert.AreEqual(1, warrior.MovedThisTurn);
            Assert.AreEqual(apBefore - 1, warrior.Ap);
        }

        [Test]
        public void GivenBothOrthogonalCellsBlocked_WhenSteppingDiagonallyThroughTheCorner_ThenTheStepIsRejected()
        {
            // Given
            var rockWorld = new CombatTestWorld("buildcraft_ambush");
            Character rockWarrior = rockWorld.PartyMember("brakka_s4");
            this.ClearCastFrom(rockWorld, rockWarrior);
            rockWorld.Place(rockWarrior, new CellCoord(5, 5));
            rockWorld.Ready(rockWarrior);
            rockWarrior.MovedThisTurn = rockWarrior.MoveRange - 1;
            rockWorld.Grid.AddRock(new CellCoord(6, 5));
            rockWorld.Grid.AddRock(new CellCoord(5, 6));

            var occupiedWorld = new CombatTestWorld("buildcraft_ambush");
            Character occupiedWarrior = occupiedWorld.PartyMember("brakka_s4");
            Character cleric = occupiedWorld.PartyMember("iona_s4");
            Character rogue = occupiedWorld.PartyMember("vex_s4");
            this.ClearCastFrom(occupiedWorld, occupiedWarrior, cleric, rogue);
            occupiedWorld.Place(occupiedWarrior, new CellCoord(5, 5));
            occupiedWorld.Place(cleric, new CellCoord(6, 5));
            occupiedWorld.Place(rogue, new CellCoord(5, 6));
            occupiedWorld.Ready(occupiedWarrior);
            occupiedWarrior.MovedThisTurn = occupiedWarrior.MoveRange - 1;

            var edgeWorld = new CombatTestWorld("buildcraft_ambush");
            Character edgeWarrior = edgeWorld.PartyMember("brakka_s4");
            this.ClearCastFrom(edgeWorld, edgeWarrior);
            edgeWorld.Place(edgeWarrior, new CellCoord(0, 0));
            edgeWorld.Ready(edgeWarrior);
            edgeWarrior.MovedThisTurn = edgeWarrior.MoveRange - 1;

            // When
            MoveResult rockCorner = rockWorld.Session.TryMove(rockWarrior.Uid, new CellCoord(6, 6));
            MoveResult occupiedCorner = occupiedWorld.Session.TryMove(occupiedWarrior.Uid, new CellCoord(6, 6));
            MoveResult gridEdge = edgeWorld.Session.TryMove(edgeWarrior.Uid, new CellCoord(-1, 1));

            // Then
            Assert.IsFalse(rockCorner.isOk, rockCorner.fail);
            Assert.AreEqual(new CellCoord(5, 5), rockWarrior.Cell);
            Assert.IsFalse(occupiedCorner.isOk, occupiedCorner.fail);
            Assert.AreEqual(new CellCoord(5, 5), occupiedWarrior.Cell);
            Assert.IsFalse(gridEdge.isOk, gridEdge.fail);
            Assert.AreEqual(new CellCoord(0, 0), edgeWarrior.Cell);
        }

        [Test]
        public void GivenOnlyOneOrthogonalCellBlocked_WhenSteppingDiagonallyPastTheCorner_ThenTheStepIsAllowed()
        {
            // Given
            var world = new CombatTestWorld("buildcraft_ambush");
            Character warrior = world.PartyMember("brakka_s4");
            this.ClearCastFrom(world, warrior);
            world.Place(warrior, new CellCoord(5, 5));
            world.Ready(warrior);
            world.Grid.AddRock(new CellCoord(6, 5));

            // When
            MoveResult result = world.Session.TryMove(warrior.Uid, new CellCoord(6, 6));

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.AreEqual(new CellCoord(6, 6), warrior.Cell);
            Assert.AreEqual(1, warrior.MovedThisTurn);
        }

        [Test]
        public void GivenAbilityWithRangeOrArea_WhenPlayerPreviewsATarget_ThenCellsFollowChebyshevDistance()
        {
            // Given
            var world = new CombatTestWorld("buildcraft_ambush");
            Character mage = world.PartyMember("orin_s4");
            this.ClearCastFrom(world, mage);
            world.Place(mage, new CellCoord(4, 4));
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            AbilitySnapshot spec = world.Session.Snapshot(mage.Uid).Abilities[fireball];
            this.OpenPartyTurn(world, mage);
            world.Session.Submit(CombatCommand.HoverAction(fireball));

            CellCoord inRange = new CellCoord(4 + spec.Range, 4 + spec.Range);
            CellCoord outOfRange = new CellCoord(4 + spec.Range + 1, 4);
            CellCoord hover = new CellCoord(8, 4);
            CellCoord areaCorner = new CellCoord(hover.x + spec.AreaRadius, hover.z + spec.AreaRadius);
            CellCoord outsideArea = new CellCoord(hover.x + spec.AreaRadius + 1, hover.z);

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
            Assert.AreEqual(spec.Range, Square.Distance(mage.Cell, inRange));
            Assert.IsTrue(Contains(areaBoard.Area, areaCorner));
            Assert.IsFalse(Contains(areaBoard.Area, outsideArea));
            Assert.AreEqual(spec.AreaRadius, Square.Distance(hover, areaCorner));
        }

        [Test]
        public void GivenRockBetweenAttackerAndTarget_WhenLineOfSightIsChecked_ThenTheSquareLineIsBlocked()
        {
            // Given
            var world = new CombatTestWorld("buildcraft_ambush");
            Character mage = world.PartyMember("orin_s4");
            Character bruiser = world.Enemy("bruiser");
            this.ClearCastFrom(world, mage, bruiser);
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
            var world = new CombatTestWorld("buildcraft_ambush");
            Character mage = world.PartyMember("orin_s4");
            Character bruiser = world.Enemy("bruiser");
            Character blocker = world.PartyMember("brakka_s4");
            this.ClearCastFrom(world, mage, bruiser, blocker);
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

        private void ClearCastFrom(CombatTestWorld world, params Character[] keep)
        {
            var kept = new HashSet<int>();
            for (int i = 0; i < keep.Length; i++)
            {
                kept.Add(keep[i].Uid);
            }

            int slot = 0;
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                if (kept.Contains(present[i]))
                {
                    continue;
                }

                Character character = world.Session.Characters[present[i]];
                world.Place(character, new CellCoord(15, slot));
                slot++;
            }
        }

        private void OpenPartyTurn(CombatTestWorld world, Character character)
        {
            world.BeginTurns();
            TurnEntry entry = world.AdvanceTurn();
            int guard = 0;
            while (entry != null && guard < 16)
            {
                if (entry.side == "party")
                {
                    IReadOnlyList<int> alive = world.AliveIn(entry);
                    for (int i = 0; i < alive.Count; i++)
                    {
                        world.BeginTurnOf(alive[i]);
                    }

                    world.Session.OnPlayerTurn();
                    if (world.Session.CanAct(character.Uid))
                    {
                        world.Session.Select(character.Uid);
                        return;
                    }
                }

                entry = world.AdvanceTurn();
                guard++;
            }

            Assert.Fail(character.DisplayName + " never received a Party turn.");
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
