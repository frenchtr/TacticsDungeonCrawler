using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Combat
{
    public class CombatPlaytestFinishTests
    {
        private const int PlaytestSeed = 7;

        [Test]
        public void GivenASeededRidgeWatchPlaytestSession_WhenTheAdvancePolicyPlays_ThenTheFightStopsOnVictoryDefeatOrTimeout()
        {
            // Given
            CombatPlaytestSession session = StartSession();

            // When
            CombatPlaytestFinishResult result = session.Play(new CombatPlaytestAdvancePolicy());

            // Then
            Assert.That(
                result.StopReason,
                Is.EqualTo(CombatPlaytestStopReason.Victory)
                    .Or.EqualTo(CombatPlaytestStopReason.Defeat)
                    .Or.EqualTo(CombatPlaytestStopReason.Timeout));
        }

        [Test]
        public void GivenTheAdvancePolicyOnRidgeWatch_WhenTheFightFinishes_ThenTheStopReasonIsVictory()
        {
            // Given
            CombatPlaytestSession session = StartSession();

            // When
            CombatPlaytestFinishResult result = session.Play(new CombatPlaytestAdvancePolicy());

            // Then
            Assert.AreEqual(CombatPlaytestStopReason.Victory, result.StopReason, result.StopDetail);
            Assert.IsTrue(session.Snapshot().IsOver);
            Assert.IsTrue(session.Snapshot().Outcome.IsVictory);
        }

        [Test]
        public void GivenTheAdvancePolicyPlay_WhenEnemyTurnsHaveRun_ThenPartyHealthOrEnemyCellsChangedBeforeTheNextPartySnapshot()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            CombatEncounterSnapshot opening = session.Snapshot();
            Dictionary<int, CellCoord> enemyCellsBefore = EnemyCells(opening);
            int partyHealthBefore = PartyHealth(opening);

            // When
            session.Play(new CombatPlaytestAdvancePolicy());
            CombatEncounterSnapshot afterEnemyTurns = SnapshotAfterFirstEnemyTurns(session.Transcript);

            // Then
            Assert.IsNotNull(afterEnemyTurns, "A finished Advance play should End Turn and continue into enemy Turns.");
            Assert.IsTrue(
                EnemyCellsChanged(enemyCellsBefore, afterEnemyTurns) || PartyHealth(afterEnemyTurns) < partyHealthBefore || afterEnemyTurns.Round > opening.Round,
                "Enemy Turns should run through the Encounter during a finished play.");
        }

        [Test]
        public void GivenAFinishedAdvancePlay_WhenTheTranscriptIsRead_ThenItRecordsPartyHealthManaKilledAndOutcome()
        {
            // Given
            CombatPlaytestSession session = StartSession();

            // When
            CombatPlaytestFinishResult result = session.Play(new CombatPlaytestAdvancePolicy());
            CombatPlaytestTranscript transcript = session.Transcript;
            CombatEncounterSnapshot last = LastSettledSnapshot(transcript);

            // Then
            Assert.Greater(result.Party.Count, 0);
            Assert.IsNotNull(result.Outcome);
            Assert.IsTrue(result.Outcome.IsOver);
            Assert.IsFalse(string.IsNullOrEmpty(result.Outcome.Title));
            Assert.IsTrue(transcript.HasFinish);
            Assert.AreEqual(result.StopReason, transcript.StopReason);
            Assert.AreEqual(result.Outcome.Title, transcript.Outcome.Title);
            AssertPartyFacts(result, last);
            AssertTranscriptHasPartyFacts(transcript);
            AssertTranscriptRecordsKilled(transcript);
        }

        [Test]
        public void GivenASeededRidgeWatchPlaytestSession_WhenThePassPolicyPlays_ThenTheFightStopsOnDefeat()
        {
            // Given
            CombatPlaytestSession session = StartSession();

            // When
            CombatPlaytestFinishResult result = session.Play(new CombatPlaytestPassPolicy());

            // Then
            Assert.AreEqual(
                CombatPlaytestStopReason.Defeat,
                result.StopReason,
                "Pass result: " + result.StopReason + " round=" + result.Round + " commands=" + result.CommandCount + " " + result.StopDetail);
            Assert.IsTrue(session.Snapshot().IsOver);
            Assert.IsFalse(session.Snapshot().Outcome.IsVictory);
        }

        [Test]
        public void GivenAStartedRidgeWatchPlay_WhenTheCommandOrRoundCapIsReachedBeforeTheEncounterIsOver_ThenThePlayStopsOnTimeoutAndTheTranscriptRecordsTimeout()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            CombatPlaytestCaps caps = new CombatPlaytestCaps(1, CombatPlaytestCaps.DefaultRoundCap);

            // When
            CombatPlaytestFinishResult result = session.Play(new CombatPlaytestPassPolicy(), caps);

            // Then
            Assert.AreEqual(CombatPlaytestStopReason.Timeout, result.StopReason);
            Assert.IsFalse(session.Snapshot().IsOver);
            Assert.AreEqual("Timeout", result.StopDetail);
            Assert.GreaterOrEqual(session.Transcript.Entries.Count, 1);
            Assert.IsTrue(session.Transcript.HasFinish);
            Assert.AreEqual(CombatPlaytestStopReason.Timeout, session.Transcript.StopReason);
            Assert.AreEqual("Timeout", session.Transcript.StopDetail);
        }

        [Test]
        public void GivenARejectPolicyThatNeverEndsTurn_WhenThePlaytestSessionFindsNoLegalProgress_ThenTheSessionStopsAndRecordsThatNoLegalProgressRemained()
        {
            // Given
            CombatPlaytestSession session = StartSession();

            // When
            CombatPlaytestFinishResult result = session.Play(new CombatPlaytestRejectPolicy());

            // Then
            Assert.AreEqual(CombatPlaytestStopReason.Stuck, result.StopReason);
            Assert.IsTrue(result.NoLegalProgressRemained);
            Assert.AreEqual("No legal progress remained.", result.StopDetail);
            Assert.IsFalse(session.Snapshot().IsOver);
        }

        [Test]
        public void GivenAFinishedAdvancePlay_WhenTheSameSeedAndCommandLogAreReplayed_ThenTheSnapshotsAndOutcomeMatch()
        {
            // Given
            CombatPlaytestSession played = StartSession();
            CombatPlaytestFinishResult playedResult = played.Play(new CombatPlaytestAdvancePolicy());
            CombatPlaytestCommandLog commandLog = played.CommandLog();

            // When
            CombatPlaytestSession replayed = CombatPlaytestSession.Replay(PlaytestSeed, commandLog);

            // Then
            Assert.AreEqual(playedResult.StopReason, replayed.LastFinish.StopReason);
            Assert.AreEqual(played.Snapshot().Outcome.IsVictory, replayed.Snapshot().Outcome.IsVictory);
            Assert.AreEqual(played.Snapshot().IsOver, replayed.Snapshot().IsOver);
            AssertSnapshotsMatch(played.Transcript.OpeningSnapshot, replayed.Transcript.OpeningSnapshot);
            Assert.AreEqual(played.Transcript.Entries.Count, replayed.Transcript.Entries.Count);
            for (int i = 0; i < played.Transcript.Entries.Count; i++)
            {
                AssertSnapshotsMatch(played.Transcript.Entries[i].Snapshot, replayed.Transcript.Entries[i].Snapshot);
            }

            AssertPartyFacts(playedResult, played.Snapshot());
            AssertPartyFacts(replayed.LastFinish, replayed.Snapshot());
            AssertPartyRecordsMatch(playedResult, replayed.LastFinish);
            Assert.AreEqual(played.Transcript.StopReason, replayed.Transcript.StopReason);
        }

        [Test]
        public void GivenTheSameSeed_WhenTheAdvancePolicyPlaysTwice_ThenTheCommandLogsSnapshotsAndOutcomeMatch()
        {
            // Given
            CombatPlaytestSession first = StartSession();
            CombatPlaytestSession second = StartSession();

            // When
            CombatPlaytestFinishResult firstResult = first.Play(new CombatPlaytestAdvancePolicy());
            CombatPlaytestFinishResult secondResult = second.Play(new CombatPlaytestAdvancePolicy());

            // Then
            Assert.AreEqual(firstResult.StopReason, secondResult.StopReason);
            Assert.AreEqual(first.Transcript.Entries.Count, second.Transcript.Entries.Count);
            AssertCommandLogsMatch(first.CommandLog(), second.CommandLog());
            AssertSnapshotsMatch(first.Transcript.OpeningSnapshot, second.Transcript.OpeningSnapshot);
            for (int i = 0; i < first.Transcript.Entries.Count; i++)
            {
                AssertSnapshotsMatch(first.Transcript.Entries[i].Snapshot, second.Transcript.Entries[i].Snapshot);
            }

            AssertSnapshotsMatch(first.Snapshot(), second.Snapshot());
        }

        [Test]
        public void GivenAPlaytestCommandThatSpendsManaOrKillsACharacter_WhenTheSettledSnapshotIsRecorded_ThenTheTranscriptShowsTheChangedManaOrKilledState()
        {
            // Given
            CombatPlaytestSession session = StartSession();
            CombatEncounterSnapshot opening = session.Snapshot();

            // When
            session.Play(new CombatPlaytestAdvancePolicy());

            // Then
            Assert.IsTrue(
                TranscriptShowsManaChangeOrKill(opening, session.Transcript),
                "The finished Transcript should show a Mana change or a Killed Character.");
        }

        private static CombatPlaytestSession StartSession()
        {
            CombatPlaytestSession session = new CombatPlaytestSession();
            session.Start(PlaytestSeed);
            return session;
        }

        private static CombatEncounterSnapshot LastSettledSnapshot(CombatPlaytestTranscript transcript)
        {
            Assert.Greater(transcript.Entries.Count, 0);
            return transcript.Entries[transcript.Entries.Count - 1].Snapshot;
        }

        private static void AssertPartyFacts(CombatPlaytestFinishResult result, CombatEncounterSnapshot snapshot)
        {
            Assert.AreEqual(snapshot.PartyMemberUids.Count, result.Party.Count);
            for (int i = 0; i < result.Party.Count; i++)
            {
                CombatPlaytestPartyRecord record = result.Party[i];
                CharacterSnapshot character = snapshot.Character(record.Uid);
                Assert.IsNotNull(character);
                Assert.AreEqual(character.Health, record.Health);
                Assert.AreEqual(character.Mana, record.Mana);
                Assert.AreEqual(character.IsKilled, record.IsKilled);
            }
        }

        private static void AssertTranscriptHasPartyFacts(CombatPlaytestTranscript transcript)
        {
            Assert.IsNotNull(transcript.OpeningSnapshot);
            AssertPartySnapshotFacts(transcript.OpeningSnapshot);
            for (int i = 0; i < transcript.Entries.Count; i++)
            {
                Assert.IsNotNull(transcript.Entries[i].Snapshot);
                AssertPartySnapshotFacts(transcript.Entries[i].Snapshot);
            }
        }

        private static void AssertPartySnapshotFacts(CombatEncounterSnapshot snapshot)
        {
            Assert.IsNotNull(snapshot.Outcome);
            for (int i = 0; i < snapshot.PartyMemberUids.Count; i++)
            {
                CharacterSnapshot character = snapshot.Character(snapshot.PartyMemberUids[i]);
                Assert.IsNotNull(character);
                Assert.GreaterOrEqual(character.Health, 0);
                Assert.GreaterOrEqual(character.Mana, 0);
            }
        }

        private static void AssertTranscriptRecordsKilled(CombatPlaytestTranscript transcript)
        {
            AssertPartyKilledFacts(transcript.OpeningSnapshot);
            for (int i = 0; i < transcript.Entries.Count; i++)
            {
                AssertPartyKilledFacts(transcript.Entries[i].Snapshot);
            }
        }

        private static void AssertPartyKilledFacts(CombatEncounterSnapshot snapshot)
        {
            for (int i = 0; i < snapshot.PartyMemberUids.Count; i++)
            {
                CharacterSnapshot character = snapshot.Character(snapshot.PartyMemberUids[i]);
                Assert.IsNotNull(character);
                Assert.AreEqual(!character.IsAlive, character.IsKilled);
            }
        }

        private static void AssertPartyRecordsMatch(CombatPlaytestFinishResult first, CombatPlaytestFinishResult second)
        {
            Assert.AreEqual(first.Party.Count, second.Party.Count);
            for (int i = 0; i < first.Party.Count; i++)
            {
                Assert.AreEqual(first.Party[i].Uid, second.Party[i].Uid);
                Assert.AreEqual(first.Party[i].Health, second.Party[i].Health);
                Assert.AreEqual(first.Party[i].Mana, second.Party[i].Mana);
                Assert.AreEqual(first.Party[i].IsKilled, second.Party[i].IsKilled);
            }
        }

        private static CombatEncounterSnapshot SnapshotAfterFirstEnemyTurns(CombatPlaytestTranscript transcript)
        {
            for (int i = 0; i < transcript.Entries.Count; i++)
            {
                CombatPlaytestTranscriptEntry entry = transcript.Entries[i];
                if (entry.Kind == CombatCommandKind.EndTurn && entry.IsOk && entry.Snapshot != null)
                {
                    return entry.Snapshot;
                }
            }

            return null;
        }

        private static void AssertSnapshotsMatch(CombatEncounterSnapshot first, CombatEncounterSnapshot second)
        {
            Assert.AreEqual(first.Round, second.Round);
            Assert.AreEqual(first.IsOver, second.IsOver);
            Assert.AreEqual(first.Selected, second.Selected);
            Assert.AreEqual(first.CurrentSide, second.CurrentSide);
            Assert.AreEqual(first.Outcome.IsVictory, second.Outcome.IsVictory);
            Assert.AreEqual(first.Characters.Count, second.Characters.Count);
            for (int i = 0; i < first.Characters.Count; i++)
            {
                CharacterSnapshot left = first.Characters[i];
                CharacterSnapshot right = second.Character(left.Uid);
                Assert.IsNotNull(right);
                Assert.AreEqual(left.Cell, right.Cell);
                Assert.AreEqual(left.Health, right.Health);
                Assert.AreEqual(left.Mana, right.Mana);
                Assert.AreEqual(left.Ap, right.Ap);
                Assert.AreEqual(left.IsKilled, right.IsKilled);
            }
        }

        private static void AssertCommandLogsMatch(CombatPlaytestCommandLog first, CombatPlaytestCommandLog second)
        {
            Assert.AreEqual(first.Commands.Count, second.Commands.Count);
            for (int i = 0; i < first.Commands.Count; i++)
            {
                Assert.AreEqual(first.Commands[i].Kind, second.Commands[i].Kind);
                Assert.AreEqual(first.Commands[i].Uid, second.Commands[i].Uid);
                Assert.AreEqual(first.Commands[i].Index, second.Commands[i].Index);
                Assert.AreEqual(first.Commands[i].Cell, second.Commands[i].Cell);
                Assert.AreEqual(first.Commands[i].ItemId, second.Commands[i].ItemId);
            }
        }

        private static bool TranscriptShowsManaChangeOrKill(
            CombatEncounterSnapshot opening,
            CombatPlaytestTranscript transcript)
        {
            for (int i = 0; i < transcript.Entries.Count; i++)
            {
                if (SnapshotShowsManaChangeOrKill(opening, transcript.Entries[i].Snapshot))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool SnapshotShowsManaChangeOrKill(
            CombatEncounterSnapshot opening,
            CombatEncounterSnapshot snapshot)
        {
            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot current = snapshot.Characters[i];
                CharacterSnapshot start = opening.Character(current.Uid);
                if (current.IsKilled && (start == null || !start.IsKilled))
                {
                    return true;
                }

                if (start != null && current.Mana != start.Mana)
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
                if (character != null && character.IsAlive)
                {
                    health += character.Health;
                }
            }

            return health;
        }

        private static Dictionary<int, CellCoord> EnemyCells(CombatEncounterSnapshot snapshot)
        {
            Dictionary<int, CellCoord> cells = new Dictionary<int, CellCoord>();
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
    }
}
