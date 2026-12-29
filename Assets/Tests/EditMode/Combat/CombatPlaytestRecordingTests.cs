using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Tactics.Editor.Combat;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Presentation.Combat;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tactics.Tests.EditMode.Combat
{
    public class CombatPlaytestRecordingTests
    {
        private string outputRoot;
        private byte[] fixtureBytes;

        [SetUp]
        public void SetUp()
        {
            this.outputRoot = Path.Combine(Path.GetTempPath(), "tac104-editmode-" + TestContext.CurrentContext.Test.ID);
            if (Directory.Exists(this.outputRoot))
            {
                Directory.Delete(this.outputRoot, true);
            }

            Directory.CreateDirectory(this.outputRoot);
            this.fixtureBytes = File.ReadAllBytes(FixturePath());
            CombatPlaytestVideoRecorderRegistry.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            CombatPlaytestVideoRecorderRegistry.Clear();
            CombatPlaytestRecording.InterruptActive(CombatPlaytestRecordingReasons.PlayModeEnded);
            if (Directory.Exists(this.outputRoot))
            {
                Directory.Delete(this.outputRoot, true);
            }
        }

        [Test]
        public void GivenARecordingOrdinal_WhenTheBundleNamesAreBuilt_ThenEachFileNameIdentifiesTheBeatAndOrdinal()
        {
            // Given
            string beatNine = CombatPlaytestRecordingBundle.BeatName(CombatPlaytestRecordingBundle.AttackAction, 9);
            string beatTen = CombatPlaytestRecordingBundle.BeatName(CombatPlaytestRecordingBundle.AttackAction, 10);

            // When
            IReadOnlyList<string> names = CombatPlaytestRecordingBundle.RequiredFileNames(beatNine);

            // Then
            Assert.AreEqual("combat-attack-9", beatNine);
            Assert.AreEqual("combat-attack-10", beatTen);
            Assert.AreEqual(5, names.Count);
            Assert.AreEqual("combat-attack-9.webm", names[0]);
            Assert.AreEqual("combat-attack-9.start.snapshot.json", names[1]);
            Assert.AreEqual("combat-attack-9.settled.snapshot.json", names[2]);
            Assert.AreEqual("combat-attack-9.command-log.json", names[3]);
            Assert.AreEqual("combat-attack-9.bundle.json", names[4]);
            CollectionAssert.DoesNotContain(names, "combat-attack-9.mp4");
        }

        [Test]
        public void GivenTheDefaultRecordingRoot_WhenResolved_ThenItIsProjectRootPlaytestCapturesRecordings()
        {
            // Given
            string projectRoot = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, ".."));

            // When
            string resolved = CombatPlaytestRecording.DefaultRecordingDirectory();

            // Then
            Assert.AreEqual(Path.Combine(projectRoot, "PlaytestCaptures", "recordings"), resolved);
            Assert.IsFalse(resolved.Replace('\\', '/').Contains("/Assets/"));
        }

        [Test]
        public void GivenAnUnsafeBeatName_WhenABundleIsRequested_ThenItIsRejectedWithoutWritingOutsideTheRoot()
        {
            // Given
            string outside = Path.GetFullPath(Path.Combine(this.outputRoot, "..", "escaped-tac104"));

            // When
            TestDelegate empty = () => CombatPlaytestRecordingBundle.FolderPath(this.outputRoot, string.Empty);
            TestDelegate parent = () => CombatPlaytestRecordingBundle.FolderPath(this.outputRoot, "../escaped-tac104");
            TestDelegate rooted = () => CombatPlaytestRecordingBundle.FolderPath(this.outputRoot, outside);

            // Then
            Assert.Throws<System.ArgumentException>(empty);
            Assert.Throws<System.ArgumentException>(parent);
            Assert.Throws<System.ArgumentException>(rooted);
            Assert.IsFalse(Directory.Exists(outside));
            Assert.IsFalse(Directory.Exists(Path.Combine(UnityEngine.Application.dataPath, "escaped-tac104")));
        }

        [Test]
        public void GivenASessionTranscript_WhenTheCommandLogFileIsWrittenAndRead_ThenSeedAndCommandOrderArePreserved()
        {
            // Given
            CombatPlaytestSession session = StartHeadless();
            session.Cancel();
            CombatPlaytestTranscript transcript = session.Transcript;

            // When
            string json = CombatPlaytestCommandLogFile.ToJson(session.Seed, transcript);
            CombatPlaytestRecordedCommandLog log = CombatPlaytestCommandLogFile.FromJson(json);

            // Then
            Assert.AreEqual(7, log.Seed);
            Assert.AreEqual(transcript.Entries.Count, log.Commands.Count);
            Assert.AreEqual(CombatCommandKind.Cancel, log.Commands[0].Kind);
        }

        [Test]
        public void GivenASavedSeedAndCommandLog_WhenReplayed_ThenTheStartAndSettledSnapshotsMatchTheBundle()
        {
            // Given
            CombatPlaytestRecordingResult attack = RecordHeadless(CombatPlaytestRecordingBundle.AttackAction, this.outputRoot);
            CombatPlaytestRecordingResult move = RecordHeadless(CombatPlaytestRecordingBundle.MoveAction, this.outputRoot);
            Assert.IsTrue(attack.IsComplete, attack.Reason);
            Assert.IsTrue(move.IsComplete, move.Reason);

            // When
            AssertReplayMatches(attack);
            AssertReplayMatches(move);

            // Then
            Assert.IsFalse(Directory.Exists(Path.Combine(this.outputRoot, "replay-wrote-recording")));
        }

        [Test]
        public void GivenABundleWithoutAFinalizedVideo_WhenCompletionIsChecked_ThenItIsNotComplete()
        {
            // Given
            string beat = CombatPlaytestRecordingBundle.BeatName(CombatPlaytestRecordingBundle.AttackAction, 1);
            string folder = CombatPlaytestRecordingBundle.FolderPath(this.outputRoot, beat);
            Directory.CreateDirectory(folder);
            File.WriteAllText(CombatPlaytestRecordingBundle.StartSnapshotPath(this.outputRoot, beat), "{}");

            // When
            bool complete = CombatPlaytestRecordingBundle.IsComplete(this.outputRoot, beat);

            // Then
            Assert.IsFalse(complete);
            Assert.IsFalse(File.Exists(CombatPlaytestRecordingBundle.BundleManifestPath(this.outputRoot, beat)));
        }

        [Test]
        public void GivenTwoOutputRoots_WhenAttackAndMoveBundlesAreNamed_ThenEachActionAndRootHasSeparateOrdinals()
        {
            // Given
            string otherRoot = this.outputRoot + "-b";
            Directory.CreateDirectory(otherRoot);

            try
            {
                // When
                CombatPlaytestRecordingResult firstMove = RecordHeadless(CombatPlaytestRecordingBundle.MoveAction, this.outputRoot);
                CombatPlaytestRecordingResult firstAttack = RecordHeadless(CombatPlaytestRecordingBundle.AttackAction, this.outputRoot);
                CombatPlaytestRecordingResult otherAttack = RecordHeadless(CombatPlaytestRecordingBundle.AttackAction, otherRoot);
                CombatPlaytestRecordingResult secondMove = RecordHeadless(CombatPlaytestRecordingBundle.MoveAction, this.outputRoot);
                CombatPlaytestRecordingResult secondAttack = RecordHeadless(CombatPlaytestRecordingBundle.AttackAction, this.outputRoot);

                // Then
                Assert.AreEqual("combat-move-1", firstMove.BeatName);
                Assert.AreEqual("combat-attack-1", firstAttack.BeatName);
                Assert.AreEqual("combat-attack-1", otherAttack.BeatName);
                Assert.AreEqual("combat-move-2", secondMove.BeatName);
                Assert.AreEqual("combat-attack-2", secondAttack.BeatName);
            }
            finally
            {
                if (Directory.Exists(otherRoot))
                {
                    Directory.Delete(otherRoot, true);
                }
            }
        }

        [Test]
        public void GivenRenderedAttackAndMoveBundles_WhenSnapshotsAreSaved_ThenEveryFieldMatchesTheStartAndStopFrames()
        {
            // Given
            CombatPlaytestSession session = StartHeadless();
            CombatPlaytestRecording recording = PrepareHeadless(session, this.outputRoot, new StubCombatPlaytestVideoRecorder(this.fixtureBytes));

            // When
            Drain(recording.RecordAttack());
            CombatPlaytestRecordingResult attack = recording.LastResult;
            CombatEncounterSnapshot start = session.Snapshot();

            // Then
            Assert.IsTrue(attack.IsComplete, attack.Reason);
            AssertBundleShape(this.outputRoot, attack.BeatName);
            string startJson = File.ReadAllText(CombatPlaytestRecordingBundle.StartSnapshotPath(this.outputRoot, attack.BeatName));
            string settledJson = File.ReadAllText(CombatPlaytestRecordingBundle.SettledSnapshotPath(this.outputRoot, attack.BeatName));
            AssertSnapshotFields(startJson);
            AssertSnapshotFields(settledJson);
            StringAssert.Contains("\"isBusy\":false", settledJson);
            Assert.IsTrue(File.Exists(CombatPlaytestRecordingBundle.BundleManifestPath(this.outputRoot, attack.BeatName)));

            CombatPlaytestRecordingResult move = RecordHeadless(CombatPlaytestRecordingBundle.MoveAction, this.outputRoot);
            Assert.IsTrue(move.IsComplete, move.Reason);
            AssertReplayMatches(move);
            Assert.IsNotNull(start);
        }

        [Test]
        public void GivenRecorderPackageAndEditMode_WhenEitherActionIsRequested_ThenPackageIsLockedAndRequestIsRefused()
        {
            // Given
            string manifest = File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "..", "Packages", "manifest.json"));
            string lockFile = File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "..", "Packages", "packages-lock.json"));
            string editorAsmdef = File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "Editor", "Tactics.Editor.asmdef"));
            string presentationAsmdef = File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "Runtime", "Presentation", "Tactics.Presentation.asmdef"));

            // When
            string attack = CombatPlaytestCaptureMenu.RecordActionAsync(CombatPlaytestRecordingBundle.AttackAction).Result;
            string move = CombatPlaytestCaptureMenu.RecordActionAsync(CombatPlaytestRecordingBundle.MoveAction).Result;

            // Then
            StringAssert.Contains("\"com.unity.recorder\": \"5.1.", manifest);
            StringAssert.Contains("com.unity.recorder", lockFile);
            StringAssert.Contains("Unity.Recorder", editorAsmdef);
            Assert.IsFalse(presentationAsmdef.Contains("Unity.Recorder"));
            Assert.AreEqual(CombatPlaytestRecordingReasons.PlayModeNotLive, attack);
            Assert.AreEqual(CombatPlaytestRecordingReasons.PlayModeNotLive, move);
            Assert.AreEqual(0, Directory.GetDirectories(this.outputRoot).Length);

            CombatPlaytestVideoRecorderRegistry.Clear();
            CombatPlaytestSession session = StartHeadless();
            CombatPlaytestRecording recording = PrepareHeadless(session, this.outputRoot, null);
            Drain(recording.RecordAttack());
            CombatPlaytestRecordingResult refused = recording.LastResult;
            Assert.IsFalse(refused.IsComplete);
            Assert.AreEqual(CombatPlaytestRecordingReasons.NoRecorder, refused.Reason);
            Assert.AreEqual(0, Directory.GetDirectories(this.outputRoot).Length);
        }

        [Test]
        public void GivenOneOrMoreFailedAttempts_WhenSameActionSucceeds_ThenItReusesTheirNumber()
        {
            // Given
            RecordHeadless(CombatPlaytestRecordingBundle.AttackAction, this.outputRoot);
            RecordHeadless(CombatPlaytestRecordingBundle.MoveAction, this.outputRoot);
            Dictionary<string, byte[]> earlier = ReadTree(this.outputRoot);

            // When
            CombatPlaytestRecordingResult firstFail = FailHeadless(CombatPlaytestRecordingBundle.AttackAction, this.outputRoot);
            CombatPlaytestRecordingResult secondFail = FailHeadless(CombatPlaytestRecordingBundle.AttackAction, this.outputRoot);
            Directory.CreateDirectory(Path.Combine(this.outputRoot, "combat-attack-2"));
            File.WriteAllText(Path.Combine(this.outputRoot, "combat-attack-2", "partial.webm"), "partial");
            CombatPlaytestRecordingResult firstSuccess = RecordHeadless(CombatPlaytestRecordingBundle.AttackAction, this.outputRoot);
            CombatPlaytestRecordingResult secondSuccess = RecordHeadless(CombatPlaytestRecordingBundle.AttackAction, this.outputRoot);

            // Then
            Assert.IsFalse(firstFail.IsComplete);
            Assert.IsFalse(secondFail.IsComplete);
            Assert.AreEqual("combat-attack-2", firstSuccess.BeatName);
            Assert.AreEqual("combat-attack-3", secondSuccess.BeatName);
            Assert.AreEqual(2, CombatPlaytestRecordingBundle.NextOrdinal(this.outputRoot, CombatPlaytestRecordingBundle.MoveAction));
            AssertTreesEqual(earlier, ReadMatching(this.outputRoot, earlier.Keys));
            Assert.AreEqual(5, Directory.GetFiles(firstSuccess.BundlePath).Length);
        }

        [Test]
        public void GivenStrayFoldersWithoutCompletionFile_WhenEitherActionIsRecorded_ThenNumberingIgnoresThem()
        {
            // Given
            RecordHeadless(CombatPlaytestRecordingBundle.AttackAction, this.outputRoot);
            RecordHeadless(CombatPlaytestRecordingBundle.AttackAction, this.outputRoot);
            Directory.CreateDirectory(Path.Combine(this.outputRoot, "combat-attack-7"));
            File.WriteAllText(Path.Combine(this.outputRoot, "combat-attack-7", "partial.webm"), "partial");

            // When
            CombatPlaytestRecordingResult next = RecordHeadless(CombatPlaytestRecordingBundle.AttackAction, this.outputRoot);

            // Then
            Assert.AreEqual("combat-attack-3", next.BeatName);

            string emptyRoot = this.outputRoot + "-stray";
            Directory.CreateDirectory(emptyRoot);
            Directory.CreateDirectory(Path.Combine(emptyRoot, "combat-move-7"));
            Directory.CreateDirectory(Path.Combine(emptyRoot, "combat-move-9"));
            File.WriteAllText(Path.Combine(emptyRoot, "combat-move-9", "combat-move-9.webm"), "clip");
            try
            {
                CombatPlaytestRecordingResult first = RecordHeadless(CombatPlaytestRecordingBundle.MoveAction, emptyRoot);
                Assert.AreEqual("combat-move-1", first.BeatName);
            }
            finally
            {
                Directory.Delete(emptyRoot, true);
            }
        }

        [Test]
        public void GivenGapsBetweenCompletedBundles_WhenEitherActionIsRecorded_ThenNextNumberIsHighestCompletedPlusOne()
        {
            // Given
            SeedCompleted(this.outputRoot, "combat-attack-1");
            SeedCompleted(this.outputRoot, "combat-attack-2");
            SeedCompleted(this.outputRoot, "combat-attack-5");

            // When
            CombatPlaytestRecordingResult first = RecordHeadless(CombatPlaytestRecordingBundle.AttackAction, this.outputRoot);
            CombatPlaytestRecordingResult second = RecordHeadless(CombatPlaytestRecordingBundle.AttackAction, this.outputRoot);

            // Then
            Assert.AreEqual("combat-attack-6", first.BeatName);
            Assert.AreEqual("combat-attack-7", second.BeatName);
        }

        [Test]
        public void GivenAnActiveRecording_WhenAnOverlappingRequestArrives_ThenItIsRefusedWithoutConfirmingItsAction()
        {
            // Given
            CombatPlaytestSession session = StartHeadless();
            StubCombatPlaytestVideoRecorder stub = new StubCombatPlaytestVideoRecorder(this.fixtureBytes);
            CombatPlaytestRecording recording = PrepareHeadless(session, this.outputRoot, stub);
            recording.HoldSettleForTests(true);
            IEnumerator first = recording.RecordBeat(CombatPlaytestRecordingBundle.AttackAction);
            PumpUntil(first, () => CombatPlaytestRecording.IsActive && stub.StartCount > 0);
            int confirmsBefore = CountConfirms(session);

            // When
            CombatPlaytestRecording other = PrepareHeadless(session, this.outputRoot, stub);
            Drain(other.RecordMove());
            CombatPlaytestRecordingResult overlap = other.LastResult;

            // Then
            Assert.IsFalse(overlap.IsComplete);
            Assert.AreEqual(CombatPlaytestRecordingReasons.Overlapping, overlap.Reason);
            Assert.AreEqual(confirmsBefore, CountConfirms(session));
            recording.HoldSettleForTests(false);
            session.Settle();
            PumpUntil(first, () => recording.LastResult != null);
            CombatPlaytestRecordingResult completed = recording.LastResult;
            Assert.IsTrue(completed.IsComplete, completed.Reason);
        }

        [Test]
        public void GivenRecordingOrBundleWriteFails_WhenEitherActionIsRecorded_ThenNoBundleCompletesAndEarlierBundlesRemain()
        {
            // Given
            CombatPlaytestRecordingResult earlier = RecordHeadless(CombatPlaytestRecordingBundle.AttackAction, this.outputRoot);
            Dictionary<string, byte[]> before = ReadTree(earlier.BundlePath);

            // When
            StubCombatPlaytestVideoRecorder stub = new StubCombatPlaytestVideoRecorder(this.fixtureBytes);
            stub.FailToStart = true;
            CombatPlaytestSession session = StartHeadless();
            CombatPlaytestRecording recording = PrepareHeadless(session, this.outputRoot, stub);
            Drain(recording.RecordAttack());
            CombatPlaytestRecordingResult failed = recording.LastResult;

            // Then
            Assert.IsFalse(failed.IsComplete);
            Assert.IsFalse(Directory.Exists(Path.Combine(this.outputRoot, "combat-attack-2")));
            AssertTreesEqual(before, ReadTree(earlier.BundlePath));
        }

        private CombatPlaytestRecordingResult RecordHeadless(string action, string root)
        {
            CombatPlaytestSession session = StartHeadless();
            CombatPlaytestRecording recording = PrepareHeadless(session, root, new StubCombatPlaytestVideoRecorder(this.fixtureBytes));
            Drain(action == CombatPlaytestRecordingBundle.MoveAction ? recording.RecordMove() : recording.RecordAttack());
            return recording.LastResult;
        }

        private CombatPlaytestRecordingResult FailHeadless(string action, string root)
        {
            StubCombatPlaytestVideoRecorder stub = new StubCombatPlaytestVideoRecorder(this.fixtureBytes);
            stub.FailToStart = true;
            CombatPlaytestSession session = StartHeadless();
            CombatPlaytestRecording recording = PrepareHeadless(session, root, stub);
            Drain(action == CombatPlaytestRecordingBundle.MoveAction ? recording.RecordMove() : recording.RecordAttack());
            return recording.LastResult;
        }

        private CombatPlaytestRecording PrepareHeadless(
            CombatPlaytestSession session,
            string root,
            StubCombatPlaytestVideoRecorder stub)
        {
            if (stub != null)
            {
                CombatPlaytestVideoRecorderRegistry.Register(stub);
            }
            else
            {
                CombatPlaytestVideoRecorderRegistry.Clear();
            }

            CombatPlaytestRecording recording = new CombatPlaytestRecording(session);
            ControllableCombatPlaytestRecordingClock clock = new ControllableCombatPlaytestRecordingClock();
            clock.Advance(0.01f, 1);
            recording.Configure(clock, new CombatPlaytestRecordingFileWriter(), root, false);
            recording.Availability.BypassGraphicsAndBatchMode = true;
            recording.Availability.IsPlayModeLive = true;
            recording.Availability.MarkFramesProven(clock);
            return recording;
        }

        private static CombatPlaytestSession StartHeadless()
        {
            CombatPlaytestSession session = new CombatPlaytestSession();
            session.Start(7);
            return session;
        }

        private static void PumpUntil(IEnumerator routine, System.Func<bool> condition)
        {
            System.Collections.Generic.Stack<IEnumerator> stack = new System.Collections.Generic.Stack<IEnumerator>();
            stack.Push(routine);
            int guard = 0;
            while (stack.Count > 0 && !condition())
            {
                IEnumerator current = stack.Peek();
                if (!current.MoveNext())
                {
                    stack.Pop();
                    continue;
                }

                guard++;
                if (guard > 4000)
                {
                    Assert.Fail("Recording coroutine did not reach the expected state.");
                }

                IEnumerator nested = current.Current as IEnumerator;
                if (nested != null)
                {
                    stack.Push(nested);
                }
            }
        }

        private static void Drain(IEnumerator routine)
        {
            int guard = 0;
            System.Collections.Generic.Stack<IEnumerator> stack = new System.Collections.Generic.Stack<IEnumerator>();
            stack.Push(routine);
            while (stack.Count > 0)
            {
                IEnumerator current = stack.Peek();
                if (!current.MoveNext())
                {
                    stack.Pop();
                    continue;
                }

                guard++;
                if (guard > 4000)
                {
                    Assert.Fail("Recording coroutine did not finish.");
                }

                IEnumerator nested = current.Current as IEnumerator;
                if (nested != null)
                {
                    stack.Push(nested);
                }
            }
        }

        private static void AssertReplayMatches(CombatPlaytestRecordingResult result)
        {
            string logJson = File.ReadAllText(Path.Combine(result.BundlePath, result.BeatName + CombatPlaytestRecordingBundle.CommandLogSuffix));
            CombatPlaytestRecordedCommandLog log = CombatPlaytestCommandLogFile.FromJson(logJson);
            CombatPlaytestSession replayed = CombatPlaytestRecordingReplay.Replay(log.Seed, log);
            string settledJson = File.ReadAllText(Path.Combine(result.BundlePath, result.BeatName + CombatPlaytestRecordingBundle.SettledSnapshotSuffix));
            string replayedJson = CombatPlaytestSnapshotFile.ToJson(result.BeatName, replayed.Seed, replayed.Snapshot());
            Assert.AreEqual(settledJson, replayedJson);
        }

        private static void AssertBundleShape(string root, string beat)
        {
            string folder = Path.Combine(root, beat);
            Assert.AreEqual(5, Directory.GetFiles(folder).Length);
            IReadOnlyList<string> names = CombatPlaytestRecordingBundle.RequiredFileNames(beat);
            for (int i = 0; i < names.Count; i++)
            {
                Assert.IsTrue(File.Exists(Path.Combine(folder, names[i])), names[i]);
            }
        }

        private static void AssertSnapshotFields(string json)
        {
            StringAssert.Contains("\"beat\":", json);
            StringAssert.Contains("\"seed\":", json);
            StringAssert.Contains("\"isBusy\":", json);
            StringAssert.Contains("\"currentSide\":", json);
            StringAssert.Contains("\"round\":", json);
            StringAssert.Contains("\"outcome\":", json);
            StringAssert.Contains("\"uid\":", json);
            StringAssert.Contains("\"side\":", json);
            StringAssert.Contains("\"cell\":", json);
            StringAssert.Contains("\"health\":", json);
            StringAssert.Contains("\"actionPoints\":", json);
            StringAssert.Contains("\"isKilled\":", json);
        }

        private static int CountConfirms(CombatPlaytestSession session)
        {
            int count = 0;
            IReadOnlyList<CombatPlaytestTranscriptEntry> entries = session.Transcript.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Kind == CombatCommandKind.Confirm)
                {
                    count++;
                }
            }

            return count;
        }

        private void SeedCompleted(string root, string beat)
        {
            string folder = Path.Combine(root, beat);
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, beat + ".webm"), this.fixtureBytes);
            File.WriteAllText(Path.Combine(folder, beat + ".start.snapshot.json"), "{\"beat\":\"" + beat + "\"}");
            File.WriteAllText(Path.Combine(folder, beat + ".settled.snapshot.json"), "{\"beat\":\"" + beat + "\"}");
            File.WriteAllText(Path.Combine(folder, beat + ".command-log.json"), "{\"seed\":7,\"commands\":[]}");
            File.WriteAllText(Path.Combine(folder, beat + ".bundle.json"), "{\"complete\":true}");
        }

        private static Dictionary<string, byte[]> ReadTree(string folder)
        {
            Dictionary<string, byte[]> files = new Dictionary<string, byte[]>();
            if (!Directory.Exists(folder))
            {
                return files;
            }

            string[] paths = Directory.GetFiles(folder, "*", SearchOption.AllDirectories);
            for (int i = 0; i < paths.Length; i++)
            {
                files[paths[i]] = File.ReadAllBytes(paths[i]);
            }

            return files;
        }

        private static Dictionary<string, byte[]> ReadMatching(string root, IEnumerable<string> keys)
        {
            Dictionary<string, byte[]> files = new Dictionary<string, byte[]>();
            foreach (string key in keys)
            {
                if (File.Exists(key))
                {
                    files[key] = File.ReadAllBytes(key);
                }
            }

            return files;
        }

        private static void AssertTreesEqual(Dictionary<string, byte[]> expected, Dictionary<string, byte[]> actual)
        {
            Assert.AreEqual(expected.Count, actual.Count);
            foreach (KeyValuePair<string, byte[]> pair in expected)
            {
                CollectionAssert.AreEqual(pair.Value, actual[pair.Key]);
            }
        }

        [Test]
        public void GivenAMissingRecorderMember_WhenTheFrameCountLookupFails_ThenAnErrorNamesTheMemberAndTheReadFails()
        {
            LogAssert.Expect(LogType.Error, "Unity Recorder member 'm_RecordingSessions' was not found.");
            InvalidOperationException missingSessions = Assert.Throws<InvalidOperationException>(
                () => RecorderGameViewVideoRecorder.RequireRecorderMember(null, "m_RecordingSessions"));
            StringAssert.Contains("m_RecordingSessions", missingSessions.Message);

            LogAssert.Expect(LogType.Error, "Unity Recorder member 'RecordedFramesCount' was not found.");
            InvalidOperationException missingFrames = Assert.Throws<InvalidOperationException>(
                () => RecorderGameViewVideoRecorder.RequireRecorderMember(null, "RecordedFramesCount"));
            StringAssert.Contains("RecordedFramesCount", missingFrames.Message);
        }

        private static string FixturePath()
        {
            return Path.Combine(UnityEngine.Application.dataPath, "Tests", "EditMode", "Combat", "Fixtures", "combat-playtest-vp8.webm");
        }
    }
}
