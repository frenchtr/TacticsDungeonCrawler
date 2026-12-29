using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Combat
{
    public class SkirmishCombatContactTests
    {
        [Test]
        public void GivenRidgeWatchHasStarted_WhenTheFirstPartyInitiativeGroupActs_ThenAtLeastOneCharacterCanAttackOrUseAnAbilityAfterAllowedMovement()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");

            // When
            ContactOpening opening = this.FindContactOpening(world);

            // Then
            Assert.IsNotNull(opening, "Ridge Watch should open in Combat contact for the first Party Initiative Group.");
            Assert.IsTrue(opening.StartedOnLegalCell);
            Assert.GreaterOrEqual(opening.RemainingActionPoints, opening.ActionCost);
        }

        [Test]
        public void GivenStoneFordHasStarted_WhenTheFirstPartyInitiativeGroupActs_ThenAtLeastOneCharacterCanAttackOrUseAnAbilityWithoutSpendingTheWholeTurnOnMovement()
        {
            // Given
            var world = new CombatTestWorld("stone_ford");

            // When
            ContactOpening opening = this.FindContactOpening(world);

            // Then
            Assert.IsNotNull(opening, "Stone Ford should open in Combat contact for the first Party Initiative Group.");
            Assert.GreaterOrEqual(opening.RemainingActionPoints, opening.ActionCost);
        }

        [Test]
        public void GivenCasterHollowHasStarted_WhenTheFirstPartyInitiativeGroupActs_ThenAtLeastOneCharacterCanAttackOrUseAnAbilityWithoutSpendingTheWholeTurnOnMovement()
        {
            // Given
            var world = new CombatTestWorld("caster_hollow");

            // When
            ContactOpening opening = this.FindContactOpening(world);

            // Then
            Assert.IsNotNull(opening, "Caster Hollow should open in Combat contact for the first Party Initiative Group.");
            Assert.GreaterOrEqual(opening.RemainingActionPoints, opening.ActionCost);
        }

        [Test]
        public void GivenRidgeWatchHasStarted_WhenTheFirstPartyTurnSelectsAttackOrAnAbilityAfterAllowedMovement_ThenTheGridShowsRangeAndALegalEnemyCell()
        {
            this.AssertBoardShowsContactAction("ridge_watch");
        }

        [Test]
        public void GivenStoneFordHasStarted_WhenTheFirstPartyTurnSelectsAttackOrAnAbilityAfterAllowedMovement_ThenTheGridShowsRangeAndALegalEnemyCell()
        {
            this.AssertBoardShowsContactAction("stone_ford");
        }

        [Test]
        public void GivenCasterHollowHasStarted_WhenTheFirstPartyTurnSelectsAttackOrAnAbilityAfterAllowedMovement_ThenTheGridShowsRangeAndALegalEnemyCell()
        {
            this.AssertBoardShowsContactAction("caster_hollow");
        }

        [Test]
        public void GivenRidgeWatchHasStarted_WhenTheEnemyCastIsRead_ThenItIsStillOneOgreBruiserAndTwoGoblinSkirmishers()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");

            // When
            int bruisers = this.CountDisplayName(world, "Ogre Bruiser");
            int skirmishers = this.CountDisplayName(world, "Goblin Skirmisher");
            int casters = this.CountDisplayName(world, "Goblin Hexer");

            // Then
            Assert.AreEqual(1, bruisers);
            Assert.AreEqual(2, skirmishers);
            Assert.AreEqual(0, casters);
            Assert.AreEqual(3, this.EnemyCount(world));
            Assert.AreEqual(1, world.Enemies("skirmish_bruiser").Count);
            Assert.AreEqual(2, world.Enemies("skirmish_skirmisher").Count);
        }

        [Test]
        public void GivenStoneFordHasStarted_WhenTheEnemyCastIsRead_ThenItIsStillThreeGoblinSkirmishersAndOneGoblinHexer()
        {
            // Given
            var world = new CombatTestWorld("stone_ford");

            // When
            int bruisers = this.CountDisplayName(world, "Ogre Bruiser");
            int skirmishers = this.CountDisplayName(world, "Goblin Skirmisher");
            int casters = this.CountDisplayName(world, "Goblin Hexer");

            // Then
            Assert.AreEqual(0, bruisers);
            Assert.AreEqual(3, skirmishers);
            Assert.AreEqual(1, casters);
            Assert.AreEqual(4, this.EnemyCount(world));
            Assert.AreEqual(3, world.Enemies("skirmish_skirmisher").Count);
            Assert.AreEqual(1, world.Enemies("skirmish_hexer").Count);
        }

        [Test]
        public void GivenCasterHollowHasStarted_WhenTheEnemyCastIsRead_ThenItIsStillOneOgreBruiserOneGoblinHexerAndOneGoblinSkirmisher()
        {
            // Given
            var world = new CombatTestWorld("caster_hollow");

            // When
            int bruisers = this.CountDisplayName(world, "Ogre Bruiser");
            int skirmishers = this.CountDisplayName(world, "Goblin Skirmisher");
            int casters = this.CountDisplayName(world, "Goblin Hexer");

            // Then
            Assert.AreEqual(1, bruisers);
            Assert.AreEqual(1, skirmishers);
            Assert.AreEqual(1, casters);
            Assert.AreEqual(3, this.EnemyCount(world));
            Assert.AreEqual(1, world.Enemies("skirmish_bruiser").Count);
            Assert.AreEqual(1, world.Enemies("skirmish_hexer").Count);
            Assert.AreEqual(1, world.Enemies("skirmish_skirmisher").Count);
        }

        [Test]
        public void GivenRidgeWatchStoneFordOrCasterHollowHasStarted_WhenTheGridIsRead_ThenItIsStill16By16PartyLeftOfEnemiesAndEveryCharacterOccupiesAFreeInBoundsCell()
        {
            this.AssertSquareArenaLayout("ridge_watch");
            this.AssertSquareArenaLayout("stone_ford");
            this.AssertSquareArenaLayout("caster_hollow");
        }

        [Test]
        public void GivenRidgeWatchHasStarted_WhenRocksAreRead_ThenTheRocksAreStillTheAuthoredCells()
        {
            this.AssertRocks("ridge_watch", new[] { new CellCoord(6, 7), new CellCoord(7, 8), new CellCoord(9, 6) });
        }

        [Test]
        public void GivenStoneFordHasStarted_WhenRocksAreRead_ThenTheRocksAreStillTheAuthoredCells()
        {
            this.AssertRocks("stone_ford", new[] { new CellCoord(5, 4), new CellCoord(8, 8), new CellCoord(10, 5), new CellCoord(7, 11) });
        }

        [Test]
        public void GivenCasterHollowHasStarted_WhenRocksAreRead_ThenTheRocksAreStillTheAuthoredCells()
        {
            this.AssertRocks("caster_hollow", new[] { new CellCoord(6, 5), new CellCoord(6, 10), new CellCoord(9, 7) });
        }

        [Test]
        public void GivenAnAdventureThatUsesThoseThreeSkirmishes_WhenTheQuestIsRead_ThenTheQuestIsStillCompleteThreeSkirmishes()
        {
            // Given
            var catalog = new GameCatalog();
            var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));

            // When
            session.Embark();

            // Then
            Assert.AreEqual(3, session.Adventure.Quest.RequiredSkirmishes);
            Assert.AreEqual(0, session.Adventure.Quest.CompletedSkirmishCount);
            Assert.IsFalse(session.Adventure.Quest.IsCompleted);
            Assert.AreEqual("ridge_watch", CatalogFind.Encounter(catalog, "ridge_watch").Id);
            Assert.AreEqual("stone_ford", CatalogFind.Encounter(catalog, "stone_ford").Id);
            Assert.AreEqual("caster_hollow", CatalogFind.Encounter(catalog, "caster_hollow").Id);
        }

        private void AssertBoardShowsContactAction(string encounterId)
        {
            // Given
            var world = new CombatTestWorld(encounterId);
            ContactOpening opening = this.FindContactOpening(world);
            Assert.IsNotNull(opening, encounterId + " should open in Combat contact for the first Party Initiative Group.");

            var paintWorld = new CombatTestWorld(encounterId);
            IReadOnlyList<int> group = this.OpenFirstPartyInitiativeGroup(paintWorld);
            int uid = this.FindPartyUid(paintWorld, opening.TemplateId, group);
            paintWorld.Session.Select(uid);
            CharacterSnapshot beforeMove = paintWorld.Session.Snapshot(uid);

            // When
            if (opening.Destination != beforeMove.Cell)
            {
                MoveResult moved = paintWorld.Session.TryMove(uid, opening.Destination);
                Assert.IsTrue(moved.isOk, moved.fail);
                paintWorld.Session.FinishWalk();
            }

            paintWorld.Session.Submit(CombatCommand.HoverAction(opening.AbilityIndex));
            CombatBoardSnapshot board = paintWorld.Session.Board();

            // Then
            Assert.IsTrue(board.IsAbilityPaint);
            Assert.Greater(board.Range.Count, 0);
            Assert.IsTrue(
                this.HasLegalEnemyCell(paintWorld, board),
                encounterId + " should show a legal enemy Cell for the opening Attack or Ability.");
        }

        private ContactOpening FindContactOpening(CombatTestWorld startWorld)
        {
            IReadOnlyList<int> group = this.OpenFirstPartyInitiativeGroup(startWorld);
            for (int i = 0; i < group.Count; i++)
            {
                CharacterSnapshot member = startWorld.Session.Snapshot(group[i]);
                ContactOpening opening = this.FindContactOpeningFor(startWorld.Session.Encounter.Id, member.TemplateId);
                if (opening != null)
                {
                    return opening;
                }
            }

            return null;
        }

        private ContactOpening FindContactOpeningFor(string encounterId, string templateId)
        {
            var probe = new CombatTestWorld(encounterId);
            IReadOnlyList<int> group = this.OpenFirstPartyInitiativeGroup(probe);
            int uid = this.FindPartyUid(probe, templateId, group);
            if (uid <= 0 || !probe.Session.CanAct(uid))
            {
                return null;
            }

            probe.Session.Select(uid);
            CharacterSnapshot start = probe.Session.Snapshot(uid);
            bool startedOnLegalCell = Square.InBounds(start.Cell, probe.Session.Encounter.Width, probe.Session.Encounter.Height)
                && !probe.Grid.IsRock(start.Cell);
            var destinations = new List<CellCoord>();
            destinations.Add(start.Cell);
            foreach (KeyValuePair<CellCoord, int> reachable in probe.Session.Board().Reachable)
            {
                if (reachable.Key != start.Cell)
                {
                    destinations.Add(reachable.Key);
                }
            }

            for (int i = 0; i < destinations.Count; i++)
            {
                ContactOpening opening = this.TryOpeningFrom(encounterId, templateId, destinations[i], startedOnLegalCell);
                if (opening != null)
                {
                    return opening;
                }
            }

            return null;
        }

        private ContactOpening TryOpeningFrom(string encounterId, string templateId, CellCoord destination, bool startedOnLegalCell)
        {
            var world = new CombatTestWorld(encounterId);
            IReadOnlyList<int> group = this.OpenFirstPartyInitiativeGroup(world);
            int uid = this.FindPartyUid(world, templateId, group);
            if (uid <= 0 || !world.Session.CanAct(uid))
            {
                return null;
            }

            world.Session.Select(uid);
            CharacterSnapshot start = world.Session.Snapshot(uid);
            if (destination != start.Cell)
            {
                MoveResult moved = world.Session.TryMove(uid, destination);
                if (!moved.isOk)
                {
                    return null;
                }

                world.Session.FinishWalk();
            }

            CharacterSnapshot afterMove = world.Session.Snapshot(uid);
            IReadOnlyList<CombatLegalAction> actions = world.Session.LegalActions();
            for (int i = 0; i < actions.Count; i++)
            {
                CombatLegalAction action = actions[i];
                if (!action.IsLegal || action.Cost > afterMove.Ap)
                {
                    continue;
                }

                AbilitySnapshot spec = afterMove.Abilities[action.Index];
                if (!this.CanAffectEnemy(spec))
                {
                    continue;
                }

                world.Session.Submit(CombatCommand.HoverAction(action.Index));
                CombatBoardSnapshot board = world.Session.Board();
                if (board.IsAbilityPaint && board.Range.Count > 0 && this.HasLegalEnemyCell(world, board))
                {
                    return new ContactOpening(
                        templateId,
                        destination,
                        action.Index,
                        action.Cost,
                        afterMove.Ap,
                        startedOnLegalCell);
                }
            }

            return null;
        }

        private IReadOnlyList<int> OpenFirstPartyInitiativeGroup(CombatTestWorld world)
        {
            world.BeginTurns();
            TurnEntry entry = world.AdvanceTurn();
            int guard = 0;
            while (entry != null && entry.side != "party" && guard < 16)
            {
                entry = world.AdvanceTurn();
                guard++;
            }

            Assert.IsNotNull(entry, "Combat should reach a Party Initiative Group.");
            Assert.AreEqual("party", entry.side);
            IReadOnlyList<int> alive = world.AliveIn(entry);
            for (int i = 0; i < alive.Count; i++)
            {
                world.BeginTurnOf(alive[i]);
            }

            world.Session.OnPlayerTurn();
            return alive;
        }

        private int FindPartyUid(CombatTestWorld world, string templateId, IReadOnlyList<int> group)
        {
            for (int i = 0; i < group.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(group[i]);
                if (snapshot != null && snapshot.Side == "party" && snapshot.TemplateId == templateId)
                {
                    return snapshot.Uid;
                }
            }

            return 0;
        }

        private bool CanAffectEnemy(AbilitySnapshot spec)
        {
            if (spec == null)
            {
                return false;
            }

            if (spec.Target == TargetKind.Enemy)
            {
                return true;
            }

            if (spec.Target == TargetKind.Area && spec.Affects == AffectsKind.Enemy)
            {
                return true;
            }

            return spec.Target == TargetKind.Self && spec.AreaRadius > 0 && spec.Affects == AffectsKind.Enemy;
        }

        private bool HasLegalEnemyCell(CombatTestWorld world, CombatBoardSnapshot board)
        {
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == "enemy" && snapshot.IsAlive && Contains(board.Valid, snapshot.Cell))
                {
                    return true;
                }
            }

            return false;
        }

        private void AssertSquareArenaLayout(string encounterId)
        {
            var world = new CombatTestWorld(encounterId);
            CombatBoardSnapshot board = world.Session.Board();
            Assert.AreEqual(16, world.Session.Encounter.Width);
            Assert.AreEqual(16, world.Session.Encounter.Height);
            Assert.AreEqual(16, board.Width);
            Assert.AreEqual(16, board.Height);

            int partyRightmost = int.MinValue;
            int enemyLeftmost = int.MaxValue;
            var occupied = new HashSet<CellCoord>();
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                Assert.IsTrue(Square.InBounds(snapshot.Cell, 16, 16), snapshot.TemplateId + " is off the Grid.");
                Assert.IsFalse(world.Grid.IsRock(snapshot.Cell), snapshot.TemplateId + " stands on a rock.");
                Assert.IsTrue(occupied.Add(snapshot.Cell), snapshot.TemplateId + " shares a Cell.");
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
        }

        private void AssertRocks(string encounterId, CellCoord[] expected)
        {
            var world = new CombatTestWorld(encounterId);
            CombatBoardSnapshot board = world.Session.Board();
            Assert.AreEqual(expected.Length, board.Rocks.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.IsTrue(world.Grid.IsRock(expected[i]));
                Assert.IsTrue(Contains(board.Rocks, expected[i]));
            }
        }

        private int CountDisplayName(CombatTestWorld world, string displayName)
        {
            int count = 0;
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot != null
                    && snapshot.Side == "enemy"
                    && (snapshot.DisplayName == displayName || snapshot.DisplayName.StartsWith(displayName + " ")))
                {
                    count++;
                }
            }

            return count;
        }

        private int EnemyCount(CombatTestWorld world)
        {
            int count = 0;
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == "enemy")
                {
                    count++;
                }
            }

            return count;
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

        private sealed class ContactOpening
        {
            public string TemplateId { get; }

            public CellCoord Destination { get; }

            public int AbilityIndex { get; }

            public int ActionCost { get; }

            public int RemainingActionPoints { get; }

            public bool StartedOnLegalCell { get; }

            public ContactOpening(
                string templateId,
                CellCoord destination,
                int abilityIndex,
                int actionCost,
                int remainingActionPoints,
                bool startedOnLegalCell)
            {
                this.TemplateId = templateId;
                this.Destination = destination;
                this.AbilityIndex = abilityIndex;
                this.ActionCost = actionCost;
                this.RemainingActionPoints = remainingActionPoints;
                this.StartedOnLegalCell = startedOnLegalCell;
            }
        }
    }
}
