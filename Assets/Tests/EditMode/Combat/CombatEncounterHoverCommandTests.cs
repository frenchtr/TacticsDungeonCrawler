using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Combat
{
    public class CombatEncounterHoverCommandTests
    {
        [Test]
        public void GivenLegalAbilityOnActingCharacter_WhenPlayerHoversThatAbility_ThenPreviewShowsRangeAreaCostAndAffectedCharacters()
        {
            // Given
            CombatTestWorld world = OpenMageTurn();
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(4, 4));
            world.Place(bruiser, new CellCoord(6, 4));
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            AbilitySnapshot spec = world.Session.Snapshot(mage.Uid).Abilities[fireball];
            CellCoord hover = bruiser.Cell;

            // When
            world.Session.Submit(CombatCommand.HoverAction(fireball));
            world.Session.Submit(CombatCommand.Hover(hover));
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();
            CombatBoardSnapshot board = world.Session.Board();
            CombatForecast forecast = snapshot.ForecastFor(bruiser.Uid);

            // Then
            Assert.AreEqual(fireball, snapshot.HoverAction);
            Assert.Greater(spec.Range, 0);
            Assert.Greater(spec.AreaRadius, 0);
            Assert.Greater(snapshot.LegalActions[fireball].Cost, 0);
            Assert.Greater(snapshot.PreviewSpend, 0);
            Assert.IsTrue(board.IsAbilityPaint);
            Assert.Greater(board.Range.Count, 0);
            Assert.Greater(board.Area.Count, 0);
            Assert.IsTrue(forecast.DamageMax > 0 || forecast.Heal > 0);
        }

        [Test]
        public void GivenHoveredAbilityWithRangeOrArea_WhenBoardSnapshotIsRead_ThenRangeAndAreaCellsFollowThatAbility()
        {
            // Given
            CombatTestWorld world = OpenMageTurn();
            Character mage = world.PartyMember("alden");
            world.Place(mage, new CellCoord(4, 4));
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            AbilitySnapshot spec = world.Session.Snapshot(mage.Uid).Abilities[fireball];
            CellCoord inRange = new CellCoord(4 + spec.Range, 4 + spec.Range);
            CellCoord outOfRange = new CellCoord(4 + spec.Range + 1, 4);
            CellCoord hover = new CellCoord(8, 4);
            CellCoord areaCorner = new CellCoord(hover.x + spec.AreaRadius, hover.z + spec.AreaRadius);
            CellCoord outsideArea = new CellCoord(hover.x + spec.AreaRadius + 1, hover.z);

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
            Assert.IsFalse(Contains(areaBoard.Area, outsideArea));
        }

        [Test]
        public void GivenHoveredAbilityOverLegalTargetCell_WhenEncounterSnapshotIsRead_ThenAffectedCharacterHasForecast()
        {
            // Given
            CombatTestWorld world = OpenMageTurn();
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(4, 4));
            world.Place(bruiser, new CellCoord(6, 4));
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage, "s3_fireball");

            // When
            world.Session.Submit(CombatCommand.HoverAction(fireball));
            world.Session.Submit(CombatCommand.Hover(bruiser.Cell));
            CombatForecast forecast = world.Session.EncounterSnapshot().ForecastFor(bruiser.Uid);

            // Then
            Assert.IsTrue(forecast.DamageMax > 0 || forecast.Heal > 0);
        }

        [Test]
        public void GivenChosenAbilityAndLegalHoveredCell_WhenPlayerConfirms_ThenThatAbilityResolvesOnThatCell()
        {
            // Given
            CombatTestWorld world = OpenMageTurn();
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            int healthBefore = bruiser.Health;
            int manaBefore = mage.Mana;
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));
            world.Session.Submit(CombatCommand.Hover(bruiser.Cell));
            Assert.AreEqual(fireball, world.Session.Pending);

            // When
            CombatCommandResult result = world.Session.Submit(CombatCommand.Confirm());

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.AreEqual(-1, world.Session.Pending);
            Assert.Less(bruiser.Health, healthBefore);
            Assert.Less(mage.Mana, manaBefore);
        }

        [Test]
        public void GivenChosenAbility_WhenPlayerCancels_ThenControlReturnsAndActionIsNotSpent()
        {
            // Given
            CombatTestWorld world = OpenMageTurn();
            Character mage = world.PartyMember("alden");
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));
            Assert.AreEqual(fireball, world.Session.Pending);

            // When
            world.Session.Submit(CombatCommand.Cancel());

            // Then
            Assert.AreEqual(-1, world.Session.Pending);
        }

        [Test]
        public void GivenChosenAbility_WhenPlayerCancels_ThenActionPointsAndManaStayUnspent()
        {
            // Given
            CombatTestWorld world = OpenMageTurn();
            Character mage = world.PartyMember("alden");
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            int manaBefore = mage.Mana;
            int actionPointsBefore = mage.Ap;
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));

            // When
            world.Session.Submit(CombatCommand.Cancel());

            // Then
            Assert.AreEqual(manaBefore, mage.Mana);
            Assert.AreEqual(actionPointsBefore, mage.Ap);
        }

        [Test]
        public void GivenChosenAbilityAndActiveHoverPreview_WhenPlayerConfirms_ThenConfirmResolvesChosenAbilityAndHoveredCell()
        {
            // Given
            CombatTestWorld world = OpenMageTurn();
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            int attack = world.AbilityIndex(mage, "attack");
            int healthBefore = bruiser.Health;
            int manaBefore = mage.Mana;
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));
            world.Session.Submit(CombatCommand.HoverAction(attack));
            world.Session.Submit(CombatCommand.Hover(bruiser.Cell));
            Assert.AreEqual(fireball, world.Session.Pending);
            Assert.AreEqual(attack, world.Session.HoverAction);

            // When
            CombatCommandResult result = world.Session.Submit(CombatCommand.Confirm());

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.AreEqual(-1, world.Session.Pending);
            Assert.Less(bruiser.Health, healthBefore);
            Assert.AreEqual(manaBefore - 10, mage.Mana);
        }

        [Test]
        public void GivenHoverPreviewWithoutChosenAbility_WhenPlayerConfirms_ThenAbilityDoesNotResolve()
        {
            // Given
            CombatTestWorld world = OpenMageTurn();
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            int healthBefore = bruiser.Health;
            int manaBefore = mage.Mana;
            world.Session.Submit(CombatCommand.HoverAction(fireball));
            world.Session.Submit(CombatCommand.Hover(bruiser.Cell));
            Assert.AreEqual(-1, world.Session.Pending);

            // When
            world.Session.Submit(CombatCommand.Confirm());

            // Then
            Assert.AreEqual(healthBefore, bruiser.Health);
            Assert.AreEqual(manaBefore, mage.Mana);
            Assert.AreEqual(-1, world.Session.Pending);
        }

        [Test]
        public void GivenHoveredAbility_WhenPlayerSelectsAnotherReadyPartyMember_ThenHoverActionClears()
        {
            // Given
            CombatTestWorld world = OpenPartyTurnWithTwoReadyMembers();
            Character acting = world.SelectedCharacter();
            Character other = OtherReadyPartyMember(world, acting.Uid);
            world.Ready(acting);
            int attack = world.AbilityIndex(acting, "attack");
            world.Session.Submit(CombatCommand.HoverAction(attack));
            Assert.AreEqual(attack, world.Session.HoverAction);
            Assert.IsNotNull(other);

            // When
            world.Session.Submit(CombatCommand.Select(other.Uid));

            // Then
            Assert.AreEqual(other.Uid, world.Session.Selected);
            Assert.AreEqual(-1, world.Session.HoverAction);
        }

        [Test]
        public void GivenHoveredAbility_WhenActingCharacterEndsTurn_ThenHoverActionClears()
        {
            // Given
            CombatTestWorld world = OpenPartyTurn();
            Character acting = world.SelectedCharacter();
            world.Ready(acting);
            int attack = world.AbilityIndex(acting, "attack");
            world.Session.Submit(CombatCommand.HoverAction(attack));
            Assert.AreEqual(attack, world.Session.HoverAction);

            // When
            world.Session.Submit(CombatCommand.EndTurn());

            // Then
            Assert.AreEqual(-1, world.Session.HoverAction);
        }

        [Test]
        public void GivenHoveredAbility_WhenCombatEnds_ThenHoverActionClears()
        {
            // Given
            CombatTestWorld world = OpenPartyTurn();
            Character acting = world.SelectedCharacter();
            world.Ready(acting);
            int attack = world.AbilityIndex(acting, "attack");
            world.Session.Submit(CombatCommand.HoverAction(attack));
            Assert.AreEqual(attack, world.Session.HoverAction);

            // When
            world.DefeatSide("enemy");
            world.Session.CheckEnd();

            // Then
            Assert.IsTrue(world.Session.isOver);
            Assert.AreEqual(-1, world.Session.HoverAction);
        }

        [Test]
        public void GivenHoveredAbility_WhenSelectedPartyMemberIsDefeated_ThenHoverActionClears()
        {
            // Given
            CombatTestWorld world = OpenPartyTurn();
            Character acting = world.SelectedCharacter();
            world.Ready(acting);
            int attack = world.AbilityIndex(acting, "attack");
            world.Session.Submit(CombatCommand.HoverAction(attack));
            Assert.AreEqual(attack, world.Session.HoverAction);

            // When
            acting.SetHealth(0);
            world.Session.OnDefeated(acting.Uid);

            // Then
            Assert.AreEqual(-1, world.Session.HoverAction);
        }

        [Test]
        public void GivenHoveredAbilityAndHoveredCell_WhenPlayerConfirmsChosenAbility_ThenAbilityResolvesWithoutHudPaint()
        {
            // Given
            CombatTestWorld world = OpenMageTurn();
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage, "s3_fireball");

            // When
            world.Session.Submit(CombatCommand.HoverAction(fireball));
            world.Session.Submit(CombatCommand.Hover(bruiser.Cell));
            CombatEncounterSnapshot preview = world.Session.EncounterSnapshot();
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));
            CombatCommandResult confirmed = world.Session.Submit(CombatCommand.Confirm());

            // Then
            Assert.AreEqual(fireball, preview.HoverAction);
            Assert.IsTrue(confirmed.IsOk, confirmed.Reason);
            Assert.AreEqual(-1, world.Session.Pending);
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
            return world;
        }

        private static CombatTestWorld OpenMageTurn()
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

            Assert.Fail("Two ready Party members were not available.");
            return world;
        }

        private static Character OtherReadyPartyMember(CombatTestWorld world, int selectedUid)
        {
            for (int i = 0; i < world.Session.PartyMemberUids.Count; i++)
            {
                int uid = world.Session.PartyMemberUids[i];
                if (uid != selectedUid && world.Session.CanAct(uid))
                {
                    return world.Session.Characters[uid];
                }
            }

            Assert.Fail("No other ready Party member was available.");
            return null;
        }

        private static bool Contains(System.Collections.Generic.IReadOnlyCollection<CellCoord> cells, CellCoord cell)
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
