using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;

namespace Tactics.Tests.EditMode.Combat
{
    public class CombatPlaytestCaptureTests
    {
        [Test]
        public void GivenANamedCombatBeatAndAnEncounterSnapshot_WhenCapturePairingIsRecorded_ThenTheStillNameAndSnapshotBelongToThatBeat()
        {
            // Given
            CombatPlaytestSession session = new CombatPlaytestSession();
            session.Start(7);
            CombatEncounterSnapshot snapshot = session.Snapshot();

            // When
            CombatPlaytestCapturePair pair = CombatPlaytestCapturePair.Record(CombatNamedBeat.CombatStart, snapshot);

            // Then
            Assert.AreEqual(CombatNamedBeat.CombatStart, pair.BeatName);
            Assert.AreEqual("combat-start.png", pair.StillFileName);
            Assert.AreEqual("combat-start.snapshot.json", pair.SnapshotFileName);
            Assert.AreSame(snapshot, pair.Snapshot);
        }

        [Test]
        public void GivenFramesHaveNotAdvanced_WhenCaptureIsEvaluated_ThenTheCaptureIsRejected()
        {
            // Given
            int startFrame = 12;

            // When
            CombatPlaytestCaptureResult result = CombatPlaytestFrameProof.Evaluate(startFrame, startFrame);

            // Then
            Assert.IsFalse(result.IsTrusted);
            Assert.AreEqual(CombatPlaytestFrameProof.FramesNotAdvancingReason, result.Reason);
            Assert.AreEqual(string.Empty, result.StillPath);
        }
    }
}
