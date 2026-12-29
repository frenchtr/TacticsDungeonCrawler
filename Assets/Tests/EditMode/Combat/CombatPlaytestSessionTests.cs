using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Combat
{
    public class CombatPlaytestSessionTests
    {
        private const int PlaytestSeed = 7;
        private const int GridSize = 16;
        private const string WaitReason = "Wait for the current action";

        [Test]
        public void GivenASeed_WhenThePlaytestSessionStartsRidgeWatch_ThenTheEncounterSnapshotIsReadyAndTheTranscriptNamesThatSeed()
        {
            // Given
            var session = new CombatPlaytestSession();

            // When
            session.Start(PlaytestSeed);
            CombatEncounterSnapshot snapshot = session.Snapshot();
            CombatPlaytestTranscript transcript = session.Transcript;

            // Then
            Assert.IsTrue(snapshot.IsReady);
            Assert.IsFalse(snapshot.IsOver);
            Assert.AreEqual("party", snapshot.CurrentSide);
            Assert.Greater(snapshot.Selected, 0);
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            Assert.IsNotNull(selected);
            Assert.AreEqual("party", selected.Side);
            Assert.IsTrue(snapshot.CanAct(snapshot.Selected));
            Assert.AreEqual(PlaytestSeed, transcript.Seed);
            Assert.IsNotNull(transcript.OpeningSnapshot);
            Assert.AreEqual(snapshot.Selected, transcript.OpeningSnapshot.Selected);
            Assert.AreEqual(0, transcript.Entries.Count);
        }

        [Test]
        public void GivenTheSameSeed_WhenTwoPlaytestSessionsStartRidgeWatch_ThenTheOpeningEncounterSnapshotsMatch()
        {
            // Given
            var first = new CombatPlaytestSession();
            var second = new CombatPlaytestSession();

            // When
            first.Start(PlaytestSeed);
            second.Start(PlaytestSeed);

            // Then
            AssertOpeningSnapshotsMatch(first.Transcript.OpeningSnapshot, second.Transcript.OpeningSnapshot);
        }

        [Test]
        public void GivenAStartedPartyTurn_WhenThePlaytestSessionSelectsAnotherReadyPartyMember_ThenSnapshotSelectedIsThatMember()
        {
            // Given
            CombatPlaytestSession session = StartUntilTwoPartyMembersAreReady();
            CombatEncounterSnapshot before = session.Snapshot();
            int other = OtherReadyUid(before, before.Selected);
            Assert.Greater(other, 0);

            // When
            CombatCommandResult result = session.Select(other);
            CombatEncounterSnapshot after = session.Snapshot();

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.AreEqual(other, after.Selected);
            CollectionAssert.Contains(after.ReadyUids, other);
        }

        [Test]
        public void GivenASelectedCharacterAndALegalAbility_WhenThePlaytestSessionChoosesThatAbility_ThenSnapshotPendingOrResolvedStateFollowsThatAbility()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            CombatEncounterSnapshot before = session.Snapshot();
            CombatLegalAction ability = FirstLegalAbility(before);
            Assert.IsNotNull(ability);
            CharacterSnapshot selectedBefore = before.Character(before.Selected);

            // When
            CombatCommandResult result = session.ChooseAbility(ability.Index);
            CombatEncounterSnapshot after = session.Snapshot();

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            if (ability.Target == TargetKind.Self)
            {
                Assert.IsTrue(after.IsBusy);
                session.Settle();
                CombatEncounterSnapshot settled = session.Snapshot();
                Assert.AreEqual(-1, settled.Pending);
                Assert.Less(settled.Character(selectedBefore.Uid).Ap, selectedBefore.Ap);
            }
            else
            {
                Assert.AreEqual(ability.Index, after.Pending);
            }
        }

        [Test]
        public void GivenASelectedCharacter_WhenThePlaytestSessionHoversACell_ThenSnapshotHoverIsThatCell()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            CellCoord hover = new CellCoord(4, 4);

            // When
            CombatCommandResult result = session.Hover(hover);
            CombatEncounterSnapshot snapshot = session.Snapshot();

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.AreEqual(hover, snapshot.Hover);
        }

        [Test]
        public void GivenAHoveredReachableCell_WhenThePlaytestSessionConfirms_ThenTheMoveStartsAndTheEncounterIsBusy()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            CellCoord destination = FirstReachableCell(session);
            session.Hover(destination);

            // When
            CombatCommandResult result = session.Confirm();
            CombatEncounterSnapshot snapshot = session.Snapshot();

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.IsTrue(snapshot.IsBusy);
        }

        [Test]
        public void GivenAChosenTargetedAbilityOverALegalCell_WhenThePlaytestSessionConfirms_ThenTheAbilityStartsAndTheEncounterIsBusy()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            CharacterSnapshot target = PrepareLegalTargetedAbility(session);
            CombatEncounterSnapshot ready = session.Snapshot();
            CombatLegalAction ability = FirstLegalTargetedAbility(ready);
            session.ChooseAbility(ability.Index);
            session.Hover(target.Cell);

            // When
            CombatCommandResult result = session.Confirm();
            CombatEncounterSnapshot snapshot = session.Snapshot();

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.IsTrue(snapshot.IsBusy);
        }

        [Test]
        public void GivenAChosenAbility_WhenThePlaytestSessionCancels_ThenSnapshotPendingIsClearAndActionPointsAndManaStayUnspent()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            CombatEncounterSnapshot before = session.Snapshot();
            CombatLegalAction ability = FirstLegalTargetedAbility(before);
            Assert.IsNotNull(ability);
            CharacterSnapshot selectedBefore = before.Character(before.Selected);
            session.ChooseAbility(ability.Index);
            Assert.AreEqual(ability.Index, session.Snapshot().Pending);

            // When
            CombatCommandResult result = session.Cancel();
            CombatEncounterSnapshot after = session.Snapshot();
            CharacterSnapshot selectedAfter = after.Character(selectedBefore.Uid);

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.AreEqual(-1, after.Pending);
            Assert.AreEqual(selectedBefore.Ap, selectedAfter.Ap);
            Assert.AreEqual(selectedBefore.Mana, selectedAfter.Mana);
        }

        [Test]
        public void GivenALegalCombatConsumable_WhenThePlaytestSessionUsesThatItem_ThenSnapshotHealthChangesAndTheItemIsSpent()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            CharacterSnapshot wounded = WaitUntilAReadyPartyMemberCanDrinkAHealthPotion(session);
            session.Select(wounded.Uid);
            CombatEncounterSnapshot before = session.Snapshot();
            CharacterSnapshot selectedBefore = before.Character(before.Selected);
            Assert.Less(selectedBefore.Health, selectedBefore.MaxHealth);
            int potionsBefore = HealthPotionCount(before);
            Assert.Greater(potionsBefore, 0);

            // When
            CombatCommandResult result = session.UseItem("health_potion");
            CombatEncounterSnapshot after = session.Snapshot();

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.Greater(after.Character(selectedBefore.Uid).Health, selectedBefore.Health);
            Assert.AreEqual(potionsBefore - 1, HealthPotionCount(after));
        }

        [Test]
        public void GivenAReadySelectedCharacter_WhenThePlaytestSessionEndsTurn_ThenThatCharacterIsNoLongerReady()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            int selected = session.Snapshot().Selected;
            Assert.IsTrue(session.Snapshot().CanAct(selected));

            // When
            CombatCommandResult result = session.EndTurn();
            CombatEncounterSnapshot after = session.Snapshot();

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.IsFalse(after.CanAct(selected));
        }

        [Test]
        public void GivenALegalMove_WhenThePlaytestSessionSettles_ThenBusyIsClearBeforeTheNextPlayerCommand()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            session.Hover(FirstReachableCell(session));
            CombatCommandResult moved = session.Confirm();
            Assert.IsTrue(moved.IsOk, moved.Reason);
            Assert.IsTrue(session.Snapshot().IsBusy);

            // When
            session.Settle();
            CombatEncounterSnapshot snapshot = session.Snapshot();

            // Then
            Assert.IsFalse(snapshot.IsBusy);
            Assert.IsTrue(snapshot.CanActSelected);
        }

        [Test]
        public void GivenALegalAbility_WhenThePlaytestSessionSettles_ThenBusyIsClearBeforeTheNextPlayerCommand()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            CharacterSnapshot target = PrepareLegalTargetedAbility(session);
            CombatLegalAction ability = FirstLegalTargetedAbility(session.Snapshot());
            session.ChooseAbility(ability.Index);
            session.Hover(target.Cell);
            CombatCommandResult confirmed = session.Confirm();
            Assert.IsTrue(confirmed.IsOk, confirmed.Reason);
            Assert.IsTrue(session.Snapshot().IsBusy);

            // When
            session.Settle();
            CombatEncounterSnapshot snapshot = session.Snapshot();

            // Then
            Assert.IsFalse(snapshot.IsBusy);
            Assert.IsFalse(snapshot.IsOver);
        }

        [Test]
        public void GivenABusyEncounterAfterALegalMove_WhenThePlaytestSessionConfirms_ThenTheCommandIsRejectedWithWaitForTheCurrentActionAndTheEncounterStaysPlayableAfterSettle()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            session.Hover(FirstReachableCell(session));
            CombatCommandResult moved = session.Confirm();
            Assert.IsTrue(moved.IsOk, moved.Reason);
            Assert.IsTrue(session.Snapshot().IsBusy);
            CellCoord next = FirstReachableCellAllowingBusy(session);

            // When
            session.Hover(next);
            CombatCommandResult rejected = session.Confirm();

            // Then
            Assert.IsFalse(rejected.IsOk);
            Assert.AreEqual(WaitReason, rejected.Reason);
            session.Settle();
            CombatEncounterSnapshot after = session.Snapshot();
            Assert.IsFalse(after.IsBusy);
            Assert.IsTrue(after.CanActSelected);
            CombatCommandResult hover = session.Hover(after.Character(after.Selected).Cell);
            Assert.IsTrue(hover.IsOk, hover.Reason);
        }

        [Test]
        public void GivenABusyEncounter_WhenThePlaytestSessionEndsTurn_ThenTheTranscriptRecordsTheRejectionReasonAndTheEncounterStaysPlayableAfterSettle()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            int selected = session.Snapshot().Selected;
            session.Hover(FirstReachableCell(session));
            session.Confirm();
            Assert.IsTrue(session.Snapshot().IsBusy);

            // When
            CombatCommandResult rejected = session.EndTurn();
            CombatPlaytestTranscriptEntry entry = LastEntry(session);

            // Then
            Assert.IsFalse(rejected.IsOk);
            Assert.AreEqual(WaitReason, rejected.Reason);
            Assert.AreEqual(CombatCommandKind.EndTurn, entry.Kind);
            Assert.IsFalse(entry.IsOk);
            Assert.AreEqual(WaitReason, entry.Reason);
            session.Settle();
            CombatEncounterSnapshot after = session.Snapshot();
            Assert.IsFalse(after.IsBusy);
            Assert.IsTrue(after.CanAct(selected));
        }

        [Test]
        public void GivenAChosenAbilityAndAnIllegalHoverCell_WhenThePlaytestSessionConfirms_ThenTheTranscriptRecordsTheRejectionReasonAndTheEncounterStaysPlayable()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            CombatLegalAction ability = FirstLegalTargetedAbility(session.Snapshot());
            session.ChooseAbility(ability.Index);
            session.Hover(new CellCoord(0, 0));

            // When
            CombatCommandResult rejected = session.Confirm();
            CombatPlaytestTranscriptEntry entry = LastEntry(session);
            CombatEncounterSnapshot snapshot = session.Snapshot();

            // Then
            Assert.IsFalse(rejected.IsOk);
            Assert.IsFalse(string.IsNullOrEmpty(rejected.Reason));
            Assert.AreEqual(CombatCommandKind.Confirm, entry.Kind);
            Assert.AreEqual(rejected.Reason, entry.Reason);
            Assert.IsFalse(snapshot.IsOver);
            Assert.AreEqual("party", snapshot.CurrentSide);
            Assert.IsTrue(snapshot.CanActSelected);
        }

        [Test]
        public void GivenAnOffGridHover_WhenThePlaytestSessionConfirms_ThenConfirmIsRejectedAndTheEncounterStaysPlayable()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            session.Hover(new CellCoord(-1, -1));

            // When
            CombatCommandResult rejected = session.Confirm();
            CombatEncounterSnapshot snapshot = session.Snapshot();

            // Then
            Assert.IsFalse(rejected.IsOk);
            Assert.IsFalse(snapshot.IsOver);
            Assert.AreEqual("party", snapshot.CurrentSide);
            Assert.IsTrue(snapshot.CanActSelected);
        }

        [Test]
        public void GivenAStartedPartyTurn_WhenThePlaytestSessionSelectsAnEnemy_ThenSelectedStaysAReadyPartyMemberAndTheEncounterStaysPlayable()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            CombatEncounterSnapshot before = session.Snapshot();
            CharacterSnapshot enemy = FirstEnemy(before);
            Assert.IsNotNull(enemy);

            // When
            CombatCommandResult result = session.Select(enemy.Uid);
            CombatEncounterSnapshot after = session.Snapshot();

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.AreEqual(before.Selected, after.Selected);
            Assert.AreEqual("party", after.Character(after.Selected).Side);
            Assert.IsTrue(after.CanAct(after.Selected));
            Assert.IsFalse(after.IsOver);
        }

        [Test]
        public void GivenAReadySelectedCharacterWithNoLegalPotionUse_WhenThePlaytestSessionUsesAMissingOrIllegalItem_ThenTheTranscriptRecordsTheRejectionReasonAndTheEncounterStaysPlayable()
        {
            // Given
            CombatPlaytestSession session = StartSession();

            // When
            CombatCommandResult rejected = session.UseItem("missing_playtest_item");
            CombatPlaytestTranscriptEntry entry = LastEntry(session);
            CombatEncounterSnapshot snapshot = session.Snapshot();

            // Then
            Assert.IsFalse(rejected.IsOk);
            Assert.IsFalse(string.IsNullOrEmpty(rejected.Reason));
            Assert.AreEqual(CombatCommandKind.UseItem, entry.Kind);
            Assert.AreEqual("missing_playtest_item", entry.ItemId);
            Assert.AreEqual(rejected.Reason, entry.Reason);
            Assert.IsFalse(snapshot.IsOver);
            Assert.IsTrue(snapshot.CanActSelected);
        }

        [Test]
        public void GivenASeededPlaytestSession_WhenItSubmitsHoverThenConfirmThenSettle_ThenTheTranscriptNamesTheSeedEachCommandEachResultAndTheSnapshotAfterSettle()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            CellCoord destination = FirstReachableCell(session);

            // When
            CombatCommandResult hovered = session.Hover(destination);
            CombatCommandResult confirmed = session.Confirm();
            session.Settle();
            CombatPlaytestTranscript transcript = session.Transcript;

            // Then
            Assert.AreEqual(PlaytestSeed, transcript.Seed);
            Assert.GreaterOrEqual(transcript.Entries.Count, 2);
            CombatPlaytestTranscriptEntry hoverEntry = transcript.Entries[transcript.Entries.Count - 2];
            CombatPlaytestTranscriptEntry confirmEntry = LastEntry(session);
            Assert.AreEqual(CombatCommandKind.Hover, hoverEntry.Kind);
            Assert.AreEqual(destination, hoverEntry.Cell);
            Assert.AreEqual(hovered.IsOk, hoverEntry.IsOk);
            Assert.IsNotNull(hoverEntry.Snapshot);
            Assert.AreEqual(CombatCommandKind.Confirm, confirmEntry.Kind);
            Assert.AreEqual(confirmed.IsOk, confirmEntry.IsOk);
            Assert.IsTrue(confirmEntry.DidSettle);
            Assert.IsNotNull(confirmEntry.Snapshot);
            Assert.IsFalse(confirmEntry.Snapshot.IsBusy);
            Assert.AreEqual(destination, confirmEntry.Snapshot.Character(transcript.OpeningSnapshot.Selected).Cell);
        }

        [Test]
        public void GivenABusyMove_WhenALaterBusyCommandIsSettled_ThenTheConfirmEntryKeepsTheSnapshotAfterSettle()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            session.Hover(FirstReachableCell(session));
            CombatCommandResult moved = session.Confirm();
            Assert.IsTrue(moved.IsOk, moved.Reason);
            Assert.IsTrue(session.Snapshot().IsBusy);
            CombatPlaytestTranscriptEntry confirmEntry = LastEntry(session);
            session.Hover(session.Snapshot().Character(session.Snapshot().Selected).Cell);
            session.Confirm();

            // When
            session.Settle();

            // Then
            Assert.AreEqual(CombatCommandKind.Confirm, confirmEntry.Kind);
            Assert.IsTrue(confirmEntry.DidSettle);
            Assert.IsNotNull(confirmEntry.Snapshot);
            Assert.IsFalse(confirmEntry.Snapshot.IsBusy);
        }

        [Test]
        public void GivenARejectedConfirm_WhenTheTranscriptIsRead_ThenThatEntryNamesTheCommandTheRejectionReasonAndTheUnchangedPlayableSnapshot()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            CombatEncounterSnapshot before = session.Snapshot();
            session.Hover(new CellCoord(-1, -1));

            // When
            CombatCommandResult rejected = session.Confirm();
            CombatPlaytestTranscriptEntry entry = LastEntry(session);

            // Then
            Assert.IsFalse(rejected.IsOk);
            Assert.AreEqual(CombatCommandKind.Confirm, entry.Kind);
            Assert.AreEqual(rejected.Reason, entry.Reason);
            Assert.IsNotNull(entry.Snapshot);
            Assert.AreEqual(before.Selected, entry.Snapshot.Selected);
            Assert.IsFalse(entry.Snapshot.IsBusy);
            Assert.IsTrue(entry.Snapshot.CanActSelected);
            Assert.AreEqual("party", entry.Snapshot.CurrentSide);
        }

        [Test]
        public void GivenTheLastReadyPartyMember_WhenThePlaytestSessionEndsTurn_ThenEnemyTurnsRunAndSettleAndTheNextPartySnapshotIsReadable()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            CombatEncounterSnapshot before = session.Snapshot();
            Dictionary<int, CellCoord> enemyCellsBefore = EnemyCells(before);
            int partyHealthBefore = PartyHealth(before);
            EndCurrentPartyInitiativeGroup(session);
            CombatEncounterSnapshot afterLast = session.Snapshot();

            // When
            CombatEncounterSnapshot snapshot = session.Snapshot();

            // Then
            Assert.IsFalse(snapshot.IsOver);
            Assert.IsFalse(snapshot.IsBusy);
            Assert.AreEqual("party", snapshot.CurrentSide);
            Assert.Greater(snapshot.Selected, 0);
            Assert.Greater(snapshot.ReadyUids.Count, 0);
            Assert.IsTrue(snapshot.CanActSelected);
            Assert.IsTrue(
                EnemyCellsChanged(enemyCellsBefore, snapshot) || PartyHealth(snapshot) < partyHealthBefore || snapshot.Round > before.Round,
                "Enemy Turns should act before the next Party snapshot is returned.");
            Assert.AreNotEqual(0, afterLast.Selected);
        }

        private static CombatPlaytestSession StartSession()
        {
            var session = new CombatPlaytestSession();
            session.Start(PlaytestSeed);
            return session;
        }

        private static CombatPlaytestSession StartUntilTwoPartyMembersAreReady()
        {
            CombatPlaytestSession session = StartSession();
            for (int step = 0; step < 16; step++)
            {
                CombatEncounterSnapshot snapshot = session.Snapshot();
                if (snapshot.ReadyUids.Count >= 2)
                {
                    return session;
                }

                if (snapshot.Selected > 0 && snapshot.CanAct(snapshot.Selected))
                {
                    session.EndTurn();
                    continue;
                }

                Assert.Fail("Two ready Party members were not available.");
            }

            Assert.Fail("Two ready Party members were not available.");
            return session;
        }

        private static CharacterSnapshot WaitUntilAReadyPartyMemberCanDrinkAHealthPotion(CombatPlaytestSession session)
        {
            for (int step = 0; step < 32; step++)
            {
                CombatEncounterSnapshot snapshot = session.Snapshot();
                for (int i = 0; i < snapshot.ReadyUids.Count; i++)
                {
                    CharacterSnapshot character = snapshot.Character(snapshot.ReadyUids[i]);
                    if (character == null || character.Health >= character.MaxHealth)
                    {
                        continue;
                    }

                    session.Select(character.Uid);
                    CombatEncounterSnapshot selected = session.Snapshot();
                    if (selected.CanActSelected
                        && selected.Character(selected.Selected).Health < selected.Character(selected.Selected).MaxHealth
                        && HealthPotionCount(selected) > 0)
                    {
                        return selected.Character(selected.Selected);
                    }
                }

                EndCurrentPartyInitiativeGroup(session);
            }

            Assert.Fail("No ready Party member could drink a Health Potion after taking damage.");
            return null;
        }

        private static void EndCurrentPartyInitiativeGroup(CombatPlaytestSession session)
        {
            CombatEncounterSnapshot opening = session.Snapshot();
            var group = new List<int>(opening.ReadyUids);
            for (int step = 0; step < 8; step++)
            {
                CombatEncounterSnapshot snapshot = session.Snapshot();
                if (snapshot.IsOver)
                {
                    return;
                }

                if (snapshot.IsBusy)
                {
                    session.Settle();
                    continue;
                }

                bool groupStillReady = false;
                for (int i = 0; i < group.Count; i++)
                {
                    if (snapshot.CanAct(group[i]))
                    {
                        groupStillReady = true;
                        break;
                    }
                }

                if (!groupStillReady)
                {
                    return;
                }

                session.EndTurn();
            }
        }

        private static CharacterSnapshot PrepareLegalTargetedAbility(CombatPlaytestSession session)
        {
            for (int step = 0; step < 24; step++)
            {
                CombatEncounterSnapshot snapshot = session.Snapshot();
                CombatLegalAction ability = FirstLegalTargetedAbility(snapshot);
                if (ability != null)
                {
                    CharacterSnapshot target = EnemyInAbilityRange(session, snapshot, ability);
                    if (target != null)
                    {
                        return target;
                    }
                }

                CharacterSnapshot enemy = FirstEnemy(snapshot);
                if (enemy == null)
                {
                    break;
                }

                CellCoord stepCell = ReachableCellToward(session, snapshot, enemy.Cell);
                if (stepCell == CellCoord.None)
                {
                    session.EndTurn();
                    continue;
                }

                session.Hover(stepCell);
                CombatCommandResult moved = session.Confirm();
                Assert.IsTrue(moved.IsOk, moved.Reason);
                session.Settle();
            }

            Assert.Fail("A legal targeted Ability never reached an enemy Cell.");
            return null;
        }

        private static CharacterSnapshot EnemyInAbilityRange(CombatPlaytestSession session, CombatEncounterSnapshot snapshot, CombatLegalAction ability)
        {
            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot character = snapshot.Characters[i];
                if (character == null || character.Side != "enemy" || !character.IsAlive)
                {
                    continue;
                }

                session.ChooseAbility(ability.Index);
                session.Hover(character.Cell);
                session.HoverAction(ability.Index);
                CombatForecast forecast = session.Snapshot().ForecastFor(character.Uid);
                session.Cancel();
                session.HoverAction(-1);
                if (forecast.DamageMax > 0 || forecast.Heal > 0)
                {
                    return character;
                }
            }

            return null;
        }

        private static CellCoord FirstReachableCell(CombatPlaytestSession session)
        {
            CellCoord cell = FirstReachableCellAllowingBusy(session);
            Assert.AreNotEqual(CellCoord.None, cell);
            return cell;
        }

        private static CellCoord FirstReachableCellAllowingBusy(CombatPlaytestSession session)
        {
            CombatEncounterSnapshot snapshot = session.Snapshot();
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            Assert.IsNotNull(selected);
            for (int x = 0; x < GridSize; x++)
            {
                for (int z = 0; z < GridSize; z++)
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

            return CellCoord.None;
        }

        private static CellCoord ReachableCellToward(CombatPlaytestSession session, CombatEncounterSnapshot snapshot, CellCoord target)
        {
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            CellCoord best = CellCoord.None;
            int bestDistance = Distance(selected.Cell, target);
            for (int x = 0; x < GridSize; x++)
            {
                for (int z = 0; z < GridSize; z++)
                {
                    CellCoord cell = new CellCoord(x, z);
                    if (cell == selected.Cell)
                    {
                        continue;
                    }

                    session.Hover(cell);
                    CombatEncounterSnapshot hovered = session.Snapshot();
                    if (hovered.PreviewSpend <= 0 || hovered.Pending >= 0)
                    {
                        continue;
                    }

                    int distance = Distance(cell, target);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = cell;
                    }
                }
            }

            return best;
        }

        private static CombatLegalAction FirstLegalAbility(CombatEncounterSnapshot snapshot)
        {
            for (int i = 0; i < snapshot.LegalActions.Count; i++)
            {
                if (snapshot.LegalActions[i].IsLegal)
                {
                    return snapshot.LegalActions[i];
                }
            }

            return null;
        }

        private static CombatLegalAction FirstLegalTargetedAbility(CombatEncounterSnapshot snapshot)
        {
            for (int i = 0; i < snapshot.LegalActions.Count; i++)
            {
                CombatLegalAction action = snapshot.LegalActions[i];
                if (action.IsLegal && action.Target != TargetKind.Self)
                {
                    return action;
                }
            }

            return null;
        }

        private static CharacterSnapshot FirstEnemy(CombatEncounterSnapshot snapshot)
        {
            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot character = snapshot.Characters[i];
                if (character != null && character.Side == "enemy" && character.IsAlive)
                {
                    return character;
                }
            }

            return null;
        }

        private static int HealthPotionCount(CombatEncounterSnapshot snapshot)
        {
            for (int i = 0; i < snapshot.LegalItems.Count; i++)
            {
                CombatLegalItem item = snapshot.LegalItems[i];
                if (item != null && item.Item != null && item.Item.Id == "health_potion")
                {
                    return item.Count;
                }
            }

            return 0;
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

        private static CombatPlaytestTranscriptEntry LastEntry(CombatPlaytestSession session)
        {
            IReadOnlyList<CombatPlaytestTranscriptEntry> entries = session.Transcript.Entries;
            Assert.Greater(entries.Count, 0);
            return entries[entries.Count - 1];
        }

        private static void AssertOpeningSnapshotsMatch(CombatEncounterSnapshot first, CombatEncounterSnapshot second)
        {
            Assert.AreEqual(first.Selected, second.Selected);
            Assert.AreEqual(first.CurrentSide, second.CurrentSide);
            Assert.AreEqual(first.Round, second.Round);
            Assert.AreEqual(first.IsBusy, second.IsBusy);
            Assert.AreEqual(first.Characters.Count, second.Characters.Count);
            CollectionAssert.AreEqual(first.ReadyUids, second.ReadyUids);
            for (int i = 0; i < first.Characters.Count; i++)
            {
                CharacterSnapshot left = first.Characters[i];
                CharacterSnapshot right = second.Character(left.Uid);
                Assert.IsNotNull(right);
                Assert.AreEqual(left.Cell, right.Cell);
                Assert.AreEqual(left.Health, right.Health);
                Assert.AreEqual(left.Ap, right.Ap);
                Assert.AreEqual(left.Initiative, right.Initiative);
            }
        }

        private static Dictionary<int, CellCoord> EnemyCells(CombatEncounterSnapshot snapshot)
        {
            var cells = new Dictionary<int, CellCoord>();
            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot character = snapshot.Characters[i];
                if (character != null && character.Side == "enemy")
                {
                    cells[character.Uid] = character.Cell;
                }
            }

            return cells;
        }

        private static bool EnemyCellsChanged(Dictionary<int, CellCoord> before, CombatEncounterSnapshot after)
        {
            foreach (KeyValuePair<int, CellCoord> pair in before)
            {
                CharacterSnapshot character = after.Character(pair.Key);
                if (character == null || character.Cell != pair.Value)
                {
                    return true;
                }
            }

            return false;
        }

        private static int PartyHealth(CombatEncounterSnapshot snapshot)
        {
            int health = 0;
            for (int i = 0; i < snapshot.PartyMemberUids.Count; i++)
            {
                CharacterSnapshot character = snapshot.Character(snapshot.PartyMemberUids[i]);
                if (character != null)
                {
                    health += character.Health;
                }
            }

            return health;
        }

        private static int Distance(CellCoord from, CellCoord to)
        {
            int dx = from.x - to.x;
            int dz = from.z - to.z;
            if (dx < 0)
            {
                dx = -dx;
            }

            if (dz < 0)
            {
                dz = -dz;
            }

            return dx + dz;
        }
    }
}
