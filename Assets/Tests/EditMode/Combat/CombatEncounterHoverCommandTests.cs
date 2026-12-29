using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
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
            CharacterSnapshot bruiser = world.EnemySnapshot("skirmish_bruiser");
            world.Place(mage.Uid, new CellCoord(4, 4));
            world.Place(bruiser.Uid, new CellCoord(6, 4));
            world.Ready(mage.Uid);
            int fireball = world.AbilityIndex(mage.Uid, "s3_fireball");
            AbilitySnapshot spec = world.Session.Snapshot(mage.Uid).Abilities[fireball];
            CellCoord hover = world.Session.Snapshot(bruiser.Uid).Cell;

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
            world.Place(mage.Uid, new CellCoord(4, 4));
            world.Ready(mage.Uid);
            int fireball = world.AbilityIndex(mage.Uid, "s3_fireball");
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
            CharacterSnapshot bruiser = world.EnemySnapshot("skirmish_bruiser");
            world.Place(mage.Uid, new CellCoord(4, 4));
            world.Place(bruiser.Uid, new CellCoord(6, 4));
            world.Ready(mage.Uid);
            int fireball = world.AbilityIndex(mage.Uid, "s3_fireball");

            // When
            world.Session.Submit(CombatCommand.HoverAction(fireball));
            world.Session.Submit(CombatCommand.Hover(world.Session.Snapshot(bruiser.Uid).Cell));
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
            CharacterSnapshot bruiser = world.EnemySnapshot("skirmish_bruiser");
            world.Place(mage.Uid, new CellCoord(2, 4));
            world.Place(bruiser.Uid, new CellCoord(5, 4));
            world.Ready(mage.Uid);
            int fireball = world.AbilityIndex(mage.Uid, "s3_fireball");
            CharacterSnapshot bruiserBefore = world.Session.Snapshot(bruiser.Uid);
            CharacterSnapshot mageBefore = world.Session.Snapshot(mage.Uid);
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));
            world.Session.Submit(CombatCommand.Hover(bruiserBefore.Cell));
            Assert.AreEqual(fireball, world.Session.EncounterSnapshot().Pending);

            // When
            CombatCommandResult result = world.Session.Submit(CombatCommand.Confirm());
            world.Session.FinishResolve();

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.AreEqual(-1, world.Session.EncounterSnapshot().Pending);
            Assert.Less(world.Session.Snapshot(bruiser.Uid).Health, bruiserBefore.Health);
            Assert.Less(world.Session.Snapshot(mage.Uid).Mana, mageBefore.Mana);
        }

        [Test]
        public void GivenChosenAbility_WhenPlayerCancels_ThenControlReturnsAndActionIsNotSpent()
        {
            // Given
            CombatTestWorld world = OpenMageTurn();
            Character mage = world.PartyMember("alden");
            world.Ready(mage.Uid);
            int fireball = world.AbilityIndex(mage.Uid, "s3_fireball");
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));
            Assert.AreEqual(fireball, world.Session.EncounterSnapshot().Pending);

            // When
            world.Session.Submit(CombatCommand.Cancel());

            // Then
            Assert.AreEqual(-1, world.Session.EncounterSnapshot().Pending);
        }

        [Test]
        public void GivenChosenAbility_WhenPlayerCancels_ThenActionPointsAndManaStayUnspent()
        {
            // Given
            CombatTestWorld world = OpenMageTurn();
            Character mage = world.PartyMember("alden");
            world.Ready(mage.Uid);
            int fireball = world.AbilityIndex(mage.Uid, "s3_fireball");
            CharacterSnapshot before = world.Session.Snapshot(mage.Uid);
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));

            // When
            world.Session.Submit(CombatCommand.Cancel());
            CharacterSnapshot after = world.Session.Snapshot(mage.Uid);

            // Then
            Assert.AreEqual(before.Mana, after.Mana);
            Assert.AreEqual(before.Ap, after.Ap);
        }

        [Test]
        public void GivenChosenAbilityAndActiveHoverPreview_WhenPlayerConfirms_ThenConfirmResolvesChosenAbilityAndHoveredCell()
        {
            // Given
            CombatTestWorld world = OpenMageTurn();
            Character mage = world.PartyMember("alden");
            CharacterSnapshot bruiser = world.EnemySnapshot("skirmish_bruiser");
            world.Place(mage.Uid, new CellCoord(2, 4));
            world.Place(bruiser.Uid, new CellCoord(5, 4));
            world.Ready(mage.Uid);
            int fireball = world.AbilityIndex(mage.Uid, "s3_fireball");
            int attack = world.AbilityIndex(mage.Uid, "attack");
            CharacterSnapshot bruiserBefore = world.Session.Snapshot(bruiser.Uid);
            CharacterSnapshot mageBefore = world.Session.Snapshot(mage.Uid);
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));
            world.Session.Submit(CombatCommand.HoverAction(attack));
            world.Session.Submit(CombatCommand.Hover(bruiserBefore.Cell));
            Assert.AreEqual(fireball, world.Session.EncounterSnapshot().Pending);
            Assert.AreEqual(attack, world.Session.EncounterSnapshot().HoverAction);

            // When
            CombatCommandResult result = world.Session.Submit(CombatCommand.Confirm());
            world.Session.FinishResolve();

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.AreEqual(-1, world.Session.EncounterSnapshot().Pending);
            Assert.Less(world.Session.Snapshot(bruiser.Uid).Health, bruiserBefore.Health);
            Assert.AreEqual(mageBefore.Mana - 10, world.Session.Snapshot(mage.Uid).Mana);
        }

        [Test]
        public void GivenHoverPreviewWithoutChosenAbility_WhenPlayerConfirms_ThenAbilityDoesNotResolve()
        {
            // Given
            CombatTestWorld world = OpenMageTurn();
            Character mage = world.PartyMember("alden");
            CharacterSnapshot bruiser = world.EnemySnapshot("skirmish_bruiser");
            world.Place(mage.Uid, new CellCoord(2, 4));
            world.Place(bruiser.Uid, new CellCoord(5, 4));
            world.Ready(mage.Uid);
            int fireball = world.AbilityIndex(mage.Uid, "s3_fireball");
            CharacterSnapshot bruiserBefore = world.Session.Snapshot(bruiser.Uid);
            CharacterSnapshot mageBefore = world.Session.Snapshot(mage.Uid);
            world.Session.Submit(CombatCommand.HoverAction(fireball));
            world.Session.Submit(CombatCommand.Hover(bruiserBefore.Cell));
            Assert.AreEqual(-1, world.Session.EncounterSnapshot().Pending);

            // When
            world.Session.Submit(CombatCommand.Confirm());

            // Then
            Assert.AreEqual(bruiserBefore.Health, world.Session.Snapshot(bruiser.Uid).Health);
            Assert.AreEqual(mageBefore.Mana, world.Session.Snapshot(mage.Uid).Mana);
            Assert.AreEqual(-1, world.Session.EncounterSnapshot().Pending);
        }

        [Test]
        public void GivenHoveredAbility_WhenPlayerSelectsAnotherReadyPartyMember_ThenHoverActionClears()
        {
            // Given
            CombatTestWorld world = OpenPartyTurnWithTwoReadyMembers();
            CombatEncounterSnapshot before = world.Session.EncounterSnapshot();
            int other = OtherReadyUid(before, before.Selected);
            world.Ready(before.Selected);
            int attack = world.AbilityIndex(before.Selected, "attack");
            world.Session.Submit(CombatCommand.HoverAction(attack));
            Assert.AreEqual(attack, world.Session.EncounterSnapshot().HoverAction);
            Assert.Greater(other, 0);

            // When
            world.Session.Submit(CombatCommand.Select(other));

            // Then
            Assert.AreEqual(other, world.Session.EncounterSnapshot().Selected);
            Assert.AreEqual(-1, world.Session.EncounterSnapshot().HoverAction);
        }

        [Test]
        public void GivenHoveredAbility_WhenActingCharacterEndsTurn_ThenHoverActionClears()
        {
            // Given
            CombatTestWorld world = OpenPartyTurn();
            int acting = world.Session.EncounterSnapshot().Selected;
            world.Ready(acting);
            int attack = world.AbilityIndex(acting, "attack");
            world.Session.Submit(CombatCommand.HoverAction(attack));
            Assert.AreEqual(attack, world.Session.EncounterSnapshot().HoverAction);

            // When
            world.Session.Submit(CombatCommand.EndTurn());

            // Then
            Assert.AreEqual(-1, world.Session.EncounterSnapshot().HoverAction);
        }

        [Test]
        public void GivenHoveredAbility_WhenCombatEnds_ThenHoverActionClears()
        {
            // Given
            CombatTestWorld world = OpenPartyTurn();
            int acting = world.Session.EncounterSnapshot().Selected;
            world.Ready(acting);
            int attack = world.AbilityIndex(acting, "attack");
            world.Session.Submit(CombatCommand.HoverAction(attack));
            Assert.AreEqual(attack, world.Session.EncounterSnapshot().HoverAction);

            // When
            world.DefeatSide("enemy");
            world.Session.CheckEnd();

            // Then
            Assert.IsTrue(world.Session.EncounterSnapshot().IsOver);
            Assert.AreEqual(-1, world.Session.EncounterSnapshot().HoverAction);
        }

        [Test]
        public void GivenHoveredAbility_WhenSelectedPartyMemberIsDefeated_ThenHoverActionClears()
        {
            // Given
            CombatTestWorld world = OpenPartyTurn();
            int acting = world.Session.EncounterSnapshot().Selected;
            world.Ready(acting);
            int attack = world.AbilityIndex(acting, "attack");
            world.Session.Submit(CombatCommand.HoverAction(attack));
            Assert.AreEqual(attack, world.Session.EncounterSnapshot().HoverAction);

            // When
            world.SetHealth(acting, 0);
            world.Session.OnDefeated(acting);

            // Then
            Assert.AreEqual(-1, world.Session.EncounterSnapshot().HoverAction);
        }

        [Test]
        public void GivenHoveredAbilityAndHoveredCell_WhenPlayerConfirmsChosenAbility_ThenAbilityResolvesWithoutHudPaint()
        {
            // Given
            CombatTestWorld world = OpenMageTurn();
            Character mage = world.PartyMember("alden");
            CharacterSnapshot bruiser = world.EnemySnapshot("skirmish_bruiser");
            world.Place(mage.Uid, new CellCoord(2, 4));
            world.Place(bruiser.Uid, new CellCoord(5, 4));
            world.Ready(mage.Uid);
            int fireball = world.AbilityIndex(mage.Uid, "s3_fireball");

            // When
            world.Session.Submit(CombatCommand.HoverAction(fireball));
            world.Session.Submit(CombatCommand.Hover(world.Session.Snapshot(bruiser.Uid).Cell));
            CombatEncounterSnapshot preview = world.Session.EncounterSnapshot();
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));
            CombatCommandResult confirmed = world.Session.Submit(CombatCommand.Confirm());
            world.Session.FinishResolve();

            // Then
            Assert.AreEqual(fireball, preview.HoverAction);
            Assert.IsTrue(confirmed.IsOk, confirmed.Reason);
            Assert.AreEqual(-1, world.Session.EncounterSnapshot().Pending);
        }

        private static CombatTestWorld OpenPartyTurn()
        {
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Assert.Greater(world.Session.EncounterSnapshot().Selected, 0);
            return world;
        }

        private static CombatTestWorld OpenMageTurn()
        {
            CombatTestWorld world = OpenPartyTurn();
            world.SelectActingPartyMember("alden");
            return world;
        }

        private static CombatTestWorld OpenPartyTurnWithTwoReadyMembers()
        {
            CombatTestWorld world = OpenPartyTurn();
            for (int step = 0; step < 16; step++)
            {
                CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();
                int readyCount = 0;
                for (int i = 0; i < snapshot.ReadyUids.Count; i++)
                {
                    CharacterSnapshot member = snapshot.Character(snapshot.ReadyUids[i]);
                    if (member != null && member.Side == "party")
                    {
                        world.Ready(member.Uid);
                        readyCount++;
                    }
                }

                if (readyCount >= 2 && snapshot.Selected > 0)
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

            Assert.Fail("No other ready Party member was available.");
            return 0;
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
