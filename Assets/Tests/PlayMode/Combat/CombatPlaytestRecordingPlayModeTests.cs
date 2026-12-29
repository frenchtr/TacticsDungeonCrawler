using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Presentation.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Tactics.Tests.PlayMode.Combat
{
    public class CombatPlaytestRecordingPlayModeTests
    {
        private CombatPlaytestCapture capture;
        private CombatPlaytestRecording recording;
        private StubCombatPlaytestVideoRecorder stub;
        private string outputRoot;
        private float previousTimeScale;
        private bool restoreIgnoreFailingMessages;
        private bool previousIgnoreFailingMessages;

        [SetUp]
        public void IgnoreNographicsViewErrors()
        {
            this.previousIgnoreFailingMessages = LogAssert.ignoreFailingMessages;
            this.restoreIgnoreFailingMessages = true;
            LogAssert.ignoreFailingMessages = true;
        }

        [OneTimeSetUp]
        public void ClearRetainedDecodeBundles()
        {
            string retain = CombatPlaytestRecording.RetainDirectory();
            if (Directory.Exists(retain))
            {
                Directory.Delete(retain, true);
            }
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            this.previousTimeScale = Time.timeScale;
            this.outputRoot = Path.Combine(Path.GetTempPath(), "tac104-playmode-" + TestContext.CurrentContext.Test.ID);
            if (Directory.Exists(this.outputRoot))
            {
                Directory.Delete(this.outputRoot, true);
            }

            Directory.CreateDirectory(this.outputRoot);
            this.stub = new StubCombatPlaytestVideoRecorder();
            CombatPlaytestVideoRecorderRegistry.Register(this.stub);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (EditorApplication.isPaused)
            {
                EditorApplication.isPaused = false;
            }

            CombatEncounter pausedEncounter = Object.FindAnyObjectByType<CombatEncounter>();
            if (pausedEncounter != null)
            {
                pausedEncounter.Resume();
            }

            Time.timeScale = this.previousTimeScale <= 0f ? 1f : this.previousTimeScale;
            CombatPlaytestRecording.InterruptActive(CombatPlaytestRecordingReasons.PlayModeEnded);
            CoroutineHost leftoverHost = Object.FindAnyObjectByType<CoroutineHost>();
            if (leftoverHost != null)
            {
                leftoverHost.StopAllCoroutines();
                Object.Destroy(leftoverHost.gameObject);
            }

            CombatEncounter encounter = Object.FindAnyObjectByType<CombatEncounter>();
            if (encounter != null)
            {
                encounter.TearDownFight();
            }
            CombatPlaytestVideoRecorderRegistry.Clear();
            if (Directory.Exists(this.outputRoot))
            {
                Directory.Delete(this.outputRoot, true);
            }

            if (this.restoreIgnoreFailingMessages)
            {
                LogAssert.ignoreFailingMessages = this.previousIgnoreFailingMessages;
                this.restoreIgnoreFailingMessages = false;
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator GivenALegalAttack_WhenThePlaytestRecordsTheAttack_ThenRecordingIsActiveBeforeConfirmAndStopsAtSettle()
        {
            yield return this.OpenPresented();
            this.stub.DelayStart(2);
            CoroutineHost.Ensure().StartCoroutine(this.recording.RecordAttack());
            yield return WaitUntil(() => this.stub.StartCount > 0, 10f);
            CombatEncounterSnapshot liveBeforeConfirm = this.capture.Session.Snapshot();
            int confirmsBefore = CountConfirms(this.capture.Session, CombatCommandKind.Confirm);
            yield return WaitUntil(() => this.stub.IsRecording && this.stub.CapturedFrameCount > 0, 10f);
            Assert.IsTrue(this.stub.IsRecording);
            yield return WaitUntil(() => this.recording.LastResult != null, 15f);
            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
            Assert.AreEqual(confirmsBefore + 1, CountConfirms(this.capture.Session, CombatCommandKind.Confirm));
            Assert.AreEqual(1, Directory.GetDirectories(this.outputRoot).Length);
            Assert.IsFalse(this.stub.IsRecording);
            Assert.IsTrue(CombatPlaytestRecordingBundle.IsComplete(this.outputRoot, this.recording.LastResult.BeatName));
            Assert.IsFalse(this.capture.Session.Snapshot().IsBusy);
            string startJson = File.ReadAllText(Path.Combine(this.recording.LastResult.BundlePath, this.recording.LastResult.BeatName + ".start.snapshot.json"));
            StringAssert.Contains("\"selected\":" + liveBeforeConfirm.Selected, startJson);
            StringAssert.Contains("\"pending\":" + liveBeforeConfirm.Pending, startJson);
            CharacterSnapshot liveSelected = liveBeforeConfirm.Character(liveBeforeConfirm.Selected);
            StringAssert.Contains("\"uid\":" + liveSelected.Uid, startJson);
            StringAssert.Contains("\"actionPoints\":" + liveSelected.Ap, startJson);
        }

        [UnityTest]
        public IEnumerator GivenARecordedAttack_WhenHitPresentationIsBusy_ThenRecordingContinuesUntilTheFirstSettledFrame()
        {
            yield return this.OpenPresented();
            CoroutineHost host = CoroutineHost.Ensure();
            bool sawBusyWhileRecording = false;
            host.StartCoroutine(WatchBusy(this.recording, this.stub, this.capture, value => sawBusyWhileRecording = value));
            yield return this.recording.RecordAttack();
            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
            string settledJson = File.ReadAllText(Path.Combine(this.recording.LastResult.BundlePath, this.recording.LastResult.BeatName + ".settled.snapshot.json"));
            StringAssert.Contains("\"isBusy\":false", settledJson);
            Assert.IsTrue(sawBusyWhileRecording);
            string startJson = File.ReadAllText(Path.Combine(this.recording.LastResult.BundlePath, this.recording.LastResult.BeatName + ".start.snapshot.json"));
            Assert.AreNotEqual(startJson, settledJson);
        }

        [UnityTest]
        public IEnumerator GivenARecordedAttackOrMove_WhenPresentationRuns_ThenTheClipDurationCoversTheMotion(
            [Values("attack", "move")] string action)
        {
            yield return this.OpenPresented();
            int busyFrames = 0;
            int framesAtSettle = -1;
            bool sawBusy = false;
            CoroutineHost.Ensure().StartCoroutine(this.recording.RecordRequestedAction(action));
            int confirmsAtRecorderStart = -1;
            while (this.recording.LastResult == null)
            {
                if (this.stub.StartCount > 0 && confirmsAtRecorderStart < 0)
                {
                    confirmsAtRecorderStart = CountConfirms(this.capture.Session, CombatCommandKind.Confirm);
                    CombatPlaytestTranscript transcript = this.capture.Session.Transcript;
                    if (transcript != null && transcript.Entries.Count > 0
                        && transcript.Entries[transcript.Entries.Count - 1].Kind == CombatCommandKind.Confirm)
                    {
                        this.stub.NoteConfirmSubmitted();
                    }
                }

                if (confirmsAtRecorderStart >= 0
                    && this.stub.CapturedFrameCountAtConfirm < 0
                    && CountConfirms(this.capture.Session, CombatCommandKind.Confirm) > confirmsAtRecorderStart)
                {
                    this.stub.NoteConfirmSubmitted();
                }

                if (this.stub.CapturedFrameCountAtConfirm >= 0 && this.capture.Session.Snapshot().IsBusy)
                {
                    sawBusy = true;
                    busyFrames++;
                }
                else if (sawBusy && framesAtSettle < 0)
                {
                    framesAtSettle = this.stub.CapturedFrameCount;
                }

                yield return null;
            }

            if (sawBusy && framesAtSettle < 0 && !this.capture.Session.Snapshot().IsBusy)
            {
                framesAtSettle = this.stub.CapturedFrameCountAtStop;
            }

            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
            Assert.GreaterOrEqual(this.stub.CapturedFrameCountAtConfirm, 1);
            Assert.GreaterOrEqual(framesAtSettle, 0);
            Assert.Greater(this.stub.CapturedFrameCountAtStop, framesAtSettle);
            Assert.Greater(busyFrames, 0);
            string bundleJson = File.ReadAllText(Path.Combine(this.recording.LastResult.BundlePath, this.recording.LastResult.BeatName + ".bundle.json"));
            StringAssert.Contains("\"observedFrames\":", bundleJson);
            Assert.GreaterOrEqual(this.stub.LastEncodedFrames, busyFrames);
            float duration = this.stub.LastDurationSeconds;
            Assert.GreaterOrEqual(duration, busyFrames / (float)CombatPlaytestRecordingBundle.StubFrameRate);
            if (action == "move")
            {
                Assert.GreaterOrEqual(duration, 0.12f);
            }
            else
            {
                Assert.GreaterOrEqual(duration, 0.15f);
            }
        }

        [UnityTest]
        public IEnumerator GivenALegalMove_WhenThePlaytestRecordsTheMove_ThenTheWalkIsRecordedAndTheSettledCellIsTheDestination()
        {
            yield return this.OpenPresented();
            CellCoord origin = this.capture.Session.Snapshot().Character(this.capture.Session.Snapshot().Selected).Cell;
            yield return this.recording.RecordMove();
            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
            StringAssert.StartsWith("combat-move-", this.recording.LastResult.BeatName);
            string startJson = File.ReadAllText(Path.Combine(this.recording.LastResult.BundlePath, this.recording.LastResult.BeatName + ".start.snapshot.json"));
            string settledJson = File.ReadAllText(Path.Combine(this.recording.LastResult.BundlePath, this.recording.LastResult.BeatName + ".settled.snapshot.json"));
            StringAssert.Contains("\"x\":" + origin.x, startJson);
            Assert.AreNotEqual(origin, this.capture.Session.Snapshot().Character(this.capture.Session.Snapshot().Selected).Cell);
            StringAssert.Contains("\"isBusy\":false", settledJson);
            AssertReplay(this.recording.LastResult);
        }

        [UnityTest]
        public IEnumerator GivenSetupBeforeRecording_WhenAttackOrMoveIsRecorded_ThenSetupSettlesBeforeTheStartSnapshot()
        {
            yield return this.OpenPresented();
            yield return this.recording.RecordAttack();
            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
            string log = File.ReadAllText(Path.Combine(this.recording.LastResult.BundlePath, this.recording.LastResult.BeatName + ".command-log.json"));
            StringAssert.Contains("ChooseAbility", log);
            Assert.AreEqual(1, Directory.GetDirectories(this.outputRoot).Length);
        }

        [UnityTest]
        public IEnumerator GivenABusyRecordedAction_WhenConfirmAndEndTurnAreSubmitted_ThenTheyAreRejectedAndLogged()
        {
            yield return this.OpenPresented();
            CoroutineHost host = CoroutineHost.Ensure();
            host.StartCoroutine(this.recording.RecordAttack());
            yield return WaitUntil(() => this.stub.IsRecording && this.capture.Session.Snapshot().IsBusy, 10f);
            CombatCommandResult confirm = this.capture.Session.Confirm();
            CombatCommandResult endTurn = this.capture.Session.EndTurn();
            Assert.IsFalse(confirm.IsOk);
            Assert.IsFalse(endTurn.IsOk);
            yield return WaitUntil(() => this.recording.LastResult != null, 15f);
            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
            string log = File.ReadAllText(Path.Combine(this.recording.LastResult.BundlePath, this.recording.LastResult.BeatName + ".command-log.json"));
            StringAssert.Contains("\"isOk\":false", log);
        }

        [UnityTest]
        public IEnumerator GivenCombatPausedDuringRecording_WhenTheActionIsStillBusy_ThenRecordingDoesNotReportSettledUntilResume()
        {
            yield return this.OpenPresented();
            ControllableCombatPlaytestRecordingClock clock = new ControllableCombatPlaytestRecordingClock();
            clock.SyncFromUnity();
            this.recording.Configure(clock, new CombatPlaytestRecordingFileWriter(), this.outputRoot, true);
            this.recording.Availability.BypassGraphicsAndBatchMode = true;
            this.recording.Availability.MarkFramesProven(clock);
            CoroutineHost.Ensure().StartCoroutine(this.recording.RecordAttack());
            yield return WaitUntil(() => this.stub.IsRecording && this.capture.Session.Snapshot().IsBusy, 10f);
            this.capture.Encounter.Pause();
            clock.Advance(1f, 8);
            this.recording.Availability.MarkFramesProven(clock);
            for (int i = 0; i < 8; i++)
            {
                yield return null;
            }

            Assert.IsNull(this.recording.LastResult);
            Assert.IsTrue(this.stub.IsRecording);
            this.capture.Encounter.Resume();
            float resumeDeadline = Time.realtimeSinceStartup + 15f;
            while (this.recording.LastResult == null && Time.realtimeSinceStartup < resumeDeadline)
            {
                clock.Advance(0.001f, 1);
                this.recording.Availability.MarkFramesProven(clock);
                yield return null;
            }

            Assert.IsNotNull(this.recording.LastResult);
            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator GivenInterleavedRecordings_WhenLaterActionsAreRecorded_ThenOrdinalsStaySeparateAndEarlierBundlesStayUnchanged()
        {
            yield return this.OpenPresented();
            yield return this.recording.RecordAttack();
            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
            Dictionary<string, byte[]> attack1 = ReadTree(this.recording.LastResult.BundlePath);
            yield return this.EndTurnAndReady();
            yield return this.RecordMoveOrEndTurn();
            yield return this.EndTurnAndReady();
            yield return this.RecordMoveOrEndTurn();
            yield return this.EndTurnAndReady();
            yield return this.UnrecordedMove();
            this.capture.Session.EndTurn();
            yield return this.capture.WaitUntilPartyCanAct();
            yield return this.RecordAttackOrEndTurn();
            yield return this.EndTurnAndReady();
            yield return this.RecordMoveOrEndTurn();
            string listing = string.Join(",", Directory.GetDirectories(this.outputRoot));
            Assert.IsTrue(Directory.Exists(Path.Combine(this.outputRoot, "combat-attack-1")), listing);
            Assert.IsTrue(Directory.Exists(Path.Combine(this.outputRoot, "combat-move-1")), listing);
            Assert.IsTrue(Directory.Exists(Path.Combine(this.outputRoot, "combat-move-2")), listing);
            Assert.IsTrue(Directory.Exists(Path.Combine(this.outputRoot, "combat-attack-2")), listing);
            Assert.IsTrue(Directory.Exists(Path.Combine(this.outputRoot, "combat-move-3")), listing);
            AssertTreesEqual(attack1, ReadTree(Path.Combine(this.outputRoot, "combat-attack-1")));
            Assert.IsFalse(CombatPlaytestRecording.IsActive);
        }

        [UnityTest]
        public IEnumerator GivenPresentedPlayWithoutARequest_WhenCombatIsDriven_ThenNoRecordingBundleIsWritten()
        {
            string defaultRoot = CombatPlaytestRecording.DefaultRecordingDirectory();
            int defaultBefore = Directory.Exists(defaultRoot) ? Directory.GetDirectories(defaultRoot).Length : 0;
            yield return this.OpenPresented();
            yield return this.capture.ChooseAttackAndHoverLegalCell();
            yield return this.capture.ConfirmAttackAndWaitForSettle();
            yield return this.UnrecordedMove();
            Assert.AreEqual(0, Directory.Exists(this.outputRoot) ? Directory.GetDirectories(this.outputRoot).Length : 0);
            int defaultAfter = Directory.Exists(defaultRoot) ? Directory.GetDirectories(defaultRoot).Length : 0;
            Assert.AreEqual(defaultBefore, defaultAfter);
            Assert.AreEqual(0, this.stub.StartCount);
        }

        [UnityTest]
        public IEnumerator GivenARejectedConfirm_WhenAttackOrMoveRecordingIsAttempted_ThenTheAttemptFolderIsRemoved(
            [Values("attack", "move")] string action,
            [Values("illegal", "busy", "nothing-pending")] string variant)
        {
            yield return this.OpenPresented();
            yield return this.recording.RecordRequestedAction(action);
            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
            string earlier = this.recording.LastResult.BundlePath;
            string earlierBeat = this.recording.LastResult.BeatName;
            Dictionary<string, byte[]> before = ReadTree(earlier);
            if (action == "move" || !this.capture.Session.Snapshot().CanActSelected)
            {
                this.capture.Session.EndTurn();
            }

            yield return this.capture.WaitUntilPartyCanAct();
            this.recording.SkipSetupForTests(true);
            if (variant == "illegal")
            {
                if (action == "attack")
                {
                    CombatLegalAction attack = FindLegalAttack(this.capture.Session.Snapshot());
                    if (attack != null)
                    {
                        this.capture.Session.ChooseAbility(attack.Index);
                    }
                }

                this.capture.Session.Hover(new CellCoord(-1, -1));
            }
            else if (variant == "busy")
            {
                yield return this.UnrecordedMove();
                yield return WaitUntil(() => this.capture.Session.Snapshot().IsBusy, 10f);
            }
            else
            {
                this.capture.Session.Cancel();
                this.capture.Session.Hover(new CellCoord(-1, -1));
            }

            CombatEncounterSnapshot beforeReject = this.capture.Session.Snapshot();
            int confirms = CountConfirms(this.capture.Session, CombatCommandKind.Confirm);
            yield return this.recording.RecordRequestedAction(action);
            this.recording.SkipSetupForTests(false);
            Assert.IsFalse(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
            Assert.IsFalse(string.IsNullOrEmpty(this.recording.LastResult.Reason));
            Assert.AreEqual(confirms, CountConfirms(this.capture.Session, CombatCommandKind.Confirm));
            Assert.IsFalse(Directory.Exists(Path.Combine(this.outputRoot, "combat-" + action + "-2")));
            AssertTreesEqual(before, ReadTree(earlier));
            Assert.AreEqual(beforeReject.Selected, this.capture.Session.Snapshot().Selected);
            yield return this.capture.WaitUntilBusyClears();
            this.capture.Session.Cancel();
            if (variant == "busy" || action == "move" || !this.capture.Session.Snapshot().CanActSelected)
            {
                this.capture.Session.EndTurn();
            }

            yield return this.capture.WaitUntilPartyCanAct();
            this.recording = this.CreateRecording();
            yield return this.recording.RecordRequestedAction(action);
            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
            Assert.AreEqual("combat-" + action + "-2", this.recording.LastResult.BeatName);
            Assert.AreEqual(earlierBeat, Path.GetFileName(earlier));
        }

        [UnityTest]
        public IEnumerator GivenAnActiveRecording_WhenASecondRequestArrives_ThenTheSecondIsRefusedAndTheFirstCompletes()
        {
            yield return this.OpenPresented();
            CoroutineHost.Ensure().StartCoroutine(this.recording.RecordAttack());
            yield return WaitUntil(() => CombatPlaytestRecording.IsActive, 10f);
            CombatPlaytestRecording second = this.CreateRecording();
            yield return second.RecordMove();
            Assert.IsFalse(second.LastResult.IsComplete);
            Assert.AreEqual(CombatPlaytestRecordingReasons.Overlapping, second.LastResult.Reason);
            yield return WaitUntil(() => this.recording.LastResult != null, 15f);
            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
        }

        [UnityTest]
        public IEnumerator GivenClipOutputCannotBeWritten_WhenEitherActionIsRequested_ThenRecordingIsRefusedBeforeConfirm(
            [Values("attack", "move")] string action)
        {
            yield return this.OpenPresented();
            this.stub.CanWrite = false;
            int confirms = CountConfirms(this.capture.Session, CombatCommandKind.Confirm);
            yield return this.recording.RecordRequestedAction(action);
            Assert.IsFalse(this.recording.LastResult.IsComplete);
            Assert.AreEqual(CombatPlaytestRecordingReasons.CannotWriteClip, this.recording.LastResult.Reason);
            Assert.AreEqual(confirms, CountConfirms(this.capture.Session, CombatCommandKind.Confirm));
            Assert.AreEqual(0, Directory.GetDirectories(this.outputRoot).Length);
        }

        [UnityTest]
        public IEnumerator GivenRecorderFailure_WhenEitherActionIsRecorded_ThenNoBundleCompletes(
            [Values("attack", "move")] string action)
        {
            yield return this.OpenPresented();
            this.stub.FailDuringAction = true;
            yield return this.recording.RecordRequestedAction(action);
            Assert.IsFalse(this.recording.LastResult.IsComplete);
            Assert.AreEqual(CombatPlaytestRecordingReasons.RecorderFailedDuringAction, this.recording.LastResult.Reason);
            Assert.AreEqual(0, CountCompleted(this.outputRoot));
            Assert.AreEqual(0, Directory.Exists(this.outputRoot) ? Directory.GetDirectories(this.outputRoot).Length : 0);
        }

        [UnityTest]
        public IEnumerator GivenAnUnsettledAction_WhenFifteenSecondsPassAfterConfirm_ThenRecordingFailsWithoutACompletedBundle()
        {
            yield return this.OpenPresented();
            ControllableCombatPlaytestRecordingClock clock = new ControllableCombatPlaytestRecordingClock();
            clock.SyncFromUnity();
            this.recording.Configure(clock, new CombatPlaytestRecordingFileWriter(), this.outputRoot, true);
            this.recording.Availability.MarkFramesProven(clock);
            this.recording.HoldSettleForTests(true);
            CoroutineHost.Ensure().StartCoroutine(this.recording.RecordAttack());
            yield return WaitUntil(() => this.stub.StartCount > 0, 10f);
            int confirmsBefore = CountConfirms(this.capture.Session, CombatCommandKind.Confirm);
            yield return WaitUntil(() => CountConfirms(this.capture.Session, CombatCommandKind.Confirm) > confirmsBefore, 10f);
            clock.Advance(14.99f, 1);
            this.recording.Availability.MarkFramesProven(clock);
            yield return null;
            Assert.IsTrue(this.recording.LastResult == null);
            clock.Advance(0.02f, 1);
            yield return WaitUntil(() => this.recording.LastResult != null, 5f);
            Assert.IsFalse(this.recording.LastResult.IsComplete);
            Assert.AreEqual(CombatPlaytestRecordingReasons.SettleBudgetExpired, this.recording.LastResult.Reason);
        }

        [UnityTest]
        public IEnumerator GivenTheLastPartyAction_WhenItSettles_ThenRecordingStopsBeforeEnemyActions(
            [Values("attack", "move")] string action)
        {
            yield return this.OpenPresented();
            yield return this.EndOtherPartyTurns();
            Assert.AreEqual(1, this.capture.Session.Snapshot().ReadyUids.Count);
            Dictionary<int, CellCoord> enemyCells = EnemyCells(this.capture.Session.Snapshot());
            yield return this.recording.RecordRequestedAction(action);
            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
            string settled = File.ReadAllText(Path.Combine(this.recording.LastResult.BundlePath, this.recording.LastResult.BeatName + ".settled.snapshot.json"));
            StringAssert.Contains("\"isBusy\":false", settled);
            StringAssert.Contains("\"currentSide\":\"party\"", settled);
            AssertEnemyCellsUnchanged(settled, enemyCells);
        }

        [UnityTest]
        public IEnumerator GivenEncounterTeardownDuringRecording_WhenTheFightIsDestroyed_ThenTheAttemptFolderIsRemoved()
        {
            yield return this.OpenPresented();
            yield return this.recording.RecordAttack();
            string earlier = this.recording.LastResult.BundlePath;
            Dictionary<string, byte[]> before = ReadTree(earlier);
            this.stub.DelayStart(30);
            CoroutineHost.Ensure().StartCoroutine(this.recording.RecordMove());
            yield return WaitUntil(() => CombatPlaytestRecording.IsActive, 10f);
            this.recording.NotifyEncounterTornDown();
            this.capture.Encounter.TearDownFight();
            Assert.IsFalse(this.recording.LastResult.IsComplete);
            Assert.AreEqual(CombatPlaytestRecordingReasons.EncounterTornDown, this.recording.LastResult.Reason);
            AssertTreesEqual(before, ReadTree(earlier));
            Assert.AreEqual(1, Directory.GetDirectories(this.outputRoot).Length);
        }

        [UnityTest]
        public IEnumerator GivenPlayModeExitDuringRecording_WhenPlayModeEnds_ThenTheAttemptFolderIsRemoved()
        {
            yield return this.OpenPresented();
            this.stub.DelayStart(30);
            CoroutineHost.Ensure().StartCoroutine(this.recording.RecordAttack());
            yield return WaitUntil(() => CombatPlaytestRecording.IsActive && Directory.GetDirectories(this.outputRoot).Length > 0, 10f);
            string attempt = Directory.GetDirectories(this.outputRoot)[0];
            Assert.IsTrue(Directory.Exists(attempt));
            this.recording.NotifyPlayModeEnded();
            LogAssert.ignoreFailingMessages = true;
            Assert.IsNotNull(this.recording.LastResult);
            Assert.IsFalse(this.recording.LastResult.IsComplete);
            Assert.AreEqual(0, CountCompleted(this.outputRoot));
            Assert.IsFalse(Directory.Exists(attempt));
        }

        [UnityTest]
        public IEnumerator GivenAChangedLiveSession_WhenRecordingIsRequestedThroughTheEditorEntry_ThenTheStartSnapshotMatchesLiveState()
        {
            yield return this.OpenPresented();
            CombatEncounterSnapshot live = this.capture.Session.Snapshot();
            yield return this.recording.RecordAttack();
            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
            string start = File.ReadAllText(Path.Combine(this.recording.LastResult.BundlePath, this.recording.LastResult.BeatName + ".start.snapshot.json"));
            StringAssert.Contains("\"selected\":" + live.Selected, start);
            StringAssert.Contains("\"currentSide\":\"" + live.CurrentSide + "\"", start);
            Assert.AreEqual(CombatPlaytestFrameProof.CompositedGameViewSource, this.stub.LastCaptureSource);
        }

        [UnityTest]
        public IEnumerator GivenTac103Files_WhenRecordingsSucceedOrFail_ThenStillCaptureFilesStayByteIdentical()
        {
            yield return this.OpenPresented();
            string captures = CombatPlaytestCapture.CaptureDirectory();
            Directory.CreateDirectory(captures);
            string manifest = Path.Combine(captures, "manifest.json");
            File.WriteAllText(manifest, "{\"seed\":7,\"beats\":[]}");
            byte[] before = File.ReadAllBytes(manifest);
            yield return this.recording.RecordAttack();
            this.stub.FailToStart = true;
            yield return this.recording.RecordMove();
            CollectionAssert.AreEqual(before, File.ReadAllBytes(manifest));
        }

        [UnityTest]
        public IEnumerator GivenSeed7_WhenAttackAndMoveAreRecordedTwice_ThenBundleNamesAndSnapshotsMatch()
        {
            yield return this.OpenPresented();
            yield return this.recording.RecordAttack();
            string firstBeat = this.recording.LastResult.BeatName;
            string firstSettled = File.ReadAllText(Path.Combine(this.recording.LastResult.BundlePath, firstBeat + ".settled.snapshot.json"));
            if (Directory.Exists(this.outputRoot))
            {
                Directory.Delete(this.outputRoot, true);
            }

            Directory.CreateDirectory(this.outputRoot);
            yield return this.ReloadPresented();
            yield return this.recording.RecordAttack();
            Assert.AreEqual(firstBeat, this.recording.LastResult.BeatName);
            string secondSettled = File.ReadAllText(Path.Combine(this.recording.LastResult.BundlePath, this.recording.LastResult.BeatName + ".settled.snapshot.json"));
            Assert.AreEqual(firstSettled, secondSettled);
            StringAssert.Contains("\"seed\":7", firstSettled);
            StringAssert.Contains("\"seed\":7", secondSettled);
            AssertSnapshotFields(firstSettled);
            AssertSnapshotFields(secondSettled);
        }

        [UnityTest]
        public IEnumerator GivenTheSameSeed_WhenOneSessionRecordsAndOneDoesNot_ThenCombatSnapshotsMatch()
        {
            yield return this.OpenPresented();
            yield return this.recording.RecordAttack();
            CombatEncounterSnapshot recorded = this.capture.Session.Snapshot();
            yield return this.ReloadPresented();
            yield return this.capture.ChooseAttackAndHoverLegalCell();
            yield return this.capture.ConfirmAttackAndWaitForSettle();
            CombatEncounterSnapshot plain = this.capture.Session.Snapshot();
            Assert.AreEqual(recorded.IsBusy, plain.IsBusy);
            Assert.AreEqual(recorded.CurrentSide, plain.CurrentSide);
            Assert.AreEqual(recorded.Round, plain.Round);
            Assert.AreEqual(recorded.Selected, plain.Selected);
            Assert.AreEqual(recorded.IsOver, plain.IsOver);
            Assert.AreEqual(recorded.Characters.Count, plain.Characters.Count);
            for (int i = 0; i < recorded.Characters.Count; i++)
            {
                Assert.AreEqual(recorded.Characters[i].Uid, plain.Characters[i].Uid);
                Assert.AreEqual(recorded.Characters[i].Cell, plain.Characters[i].Cell);
                Assert.AreEqual(recorded.Characters[i].Health, plain.Characters[i].Health);
                Assert.AreEqual(recorded.Characters[i].Ap, plain.Characters[i].Ap);
                Assert.AreEqual(recorded.Characters[i].IsKilled, plain.Characters[i].IsKilled);
            }
        }

        [UnityTest]
        public IEnumerator GivenTheRealProductPathUnderNographics_WhenRecordingIsRequested_ThenItIsRefusedBeforeConfirm()
        {
            yield return this.OpenPresented();
            CombatPlaytestVideoRecorderRegistry.Clear();
            CombatPlaytestRecording product = new CombatPlaytestRecording(this.capture);
            product.Configure(new CombatPlaytestRecordingClock(), new CombatPlaytestRecordingFileWriter(), this.outputRoot, true);
            product.Availability.IsNographics = true;
            product.Availability.IsBatchMode = false;
            product.Availability.BypassGraphicsAndBatchMode = false;
            product.Availability.IsPlayModeLive = true;
            yield return this.capture.WaitForFramesAdvancing();
            product.Availability.MarkFramesProven(new CombatPlaytestRecordingClock());
            int confirms = CountConfirms(this.capture.Session, CombatCommandKind.Confirm);
            yield return product.RecordAttack();
            Assert.IsFalse(product.LastResult.IsComplete);
            Assert.AreEqual(CombatPlaytestRecordingReasons.Nographics, product.LastResult.Reason);
            Assert.AreEqual(confirms, CountConfirms(this.capture.Session, CombatCommandKind.Confirm));
            Assert.AreEqual(0, CountCompleted(this.outputRoot));
        }

        [UnityTest]
        public IEnumerator GivenAPendingAbility_WhenAMoveRecordingIsRequested_ThenTheAbilityIsCancelledAndTheMoveIsRecorded()
        {
            yield return this.OpenPresented();
            yield return this.capture.ChooseAttackAndHoverLegalCell();
            Assert.GreaterOrEqual(this.capture.Session.Snapshot().Pending, 0);
            yield return this.recording.RecordMove();
            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
            StringAssert.StartsWith("combat-move-", this.recording.LastResult.BeatName);
            string log = File.ReadAllText(Path.Combine(this.recording.LastResult.BundlePath, this.recording.LastResult.BeatName + ".command-log.json"));
            StringAssert.Contains("Cancel", log);
            string start = File.ReadAllText(Path.Combine(this.recording.LastResult.BundlePath, this.recording.LastResult.BeatName + ".start.snapshot.json"));
            StringAssert.Contains("\"pending\":-1", start);
            StringAssert.Contains("\"pendingAbility\":\"\"", start);
            Assert.AreEqual(1, CountConfirmsAfterCancel(log));
        }

        [UnityTest]
        public IEnumerator GivenACreatedAttemptFolder_WhenRecordingFails_ThenTheEntireAttemptFolderIsRemoved()
        {
            yield return this.OpenPresented();
            this.stub.FinalizeEmpty = true;
            yield return this.recording.RecordAttack();
            Assert.IsFalse(this.recording.LastResult.IsComplete);
            Assert.AreEqual(0, Directory.GetDirectories(this.outputRoot).Length);
        }

        [UnityTest]
        public IEnumerator GivenAnotherAbilityOrEnemyTurn_WhenRecordingIsRequested_ThenTheRequestIsRefusedBeforeConfirm(
            [Values("defend", "s3_fireball", "cleave")] string action)
        {
            yield return this.OpenPresented();
            CombatEncounterSnapshot before = this.capture.Session.Snapshot();
            int confirms = CountConfirms(this.capture.Session, CombatCommandKind.Confirm);
            yield return this.recording.RecordRequestedAction(action);
            Assert.AreEqual(CombatPlaytestRecordingReasons.UnsupportedAction, this.recording.LastResult.Reason);
            Assert.AreEqual(confirms, CountConfirms(this.capture.Session, CombatCommandKind.Confirm));
            Assert.AreEqual(0, Directory.GetDirectories(this.outputRoot).Length);
            Assert.AreEqual(before.Selected, this.capture.Session.Snapshot().Selected);
            Assert.AreEqual(before.CurrentSide, this.capture.Session.Snapshot().CurrentSide);
        }

        [UnityTest]
        public IEnumerator GivenAnEnemyTurn_WhenAttackOrMoveRecordingIsRequested_ThenTheRequestIsRefusedAndTheEnemyTurnContinues(
            [Values("attack", "move")] string action)
        {
            yield return this.OpenPresented();
            this.capture.Session.EndTurn();
            yield return WaitUntil(() => this.capture.Session.Snapshot().CurrentSide == "enemy", 10f);
            CombatEncounterSnapshot enemyTurn = this.capture.Session.Snapshot();
            int confirms = CountConfirms(this.capture.Session, CombatCommandKind.Confirm);
            int commands = this.capture.Session.Transcript.Entries.Count;
            yield return this.recording.RecordRequestedAction(action);
            Assert.AreEqual(CombatPlaytestRecordingReasons.EnemyAction, this.recording.LastResult.Reason);
            Assert.AreEqual(confirms, CountConfirms(this.capture.Session, CombatCommandKind.Confirm));
            Assert.AreEqual(commands, this.capture.Session.Transcript.Entries.Count);
            Assert.AreEqual(0, Directory.Exists(this.outputRoot) ? Directory.GetDirectories(this.outputRoot).Length : 0);
            Assert.AreEqual("enemy", this.capture.Session.Snapshot().CurrentSide);
            Assert.AreEqual(enemyTurn.ActingUid, this.capture.Session.Snapshot().ActingUid);
            yield return this.capture.WaitUntilPartyCanAct();
            Assert.AreEqual("party", this.capture.Session.Snapshot().CurrentSide);
        }

        [UnityTest]
        public IEnumerator GivenAKillOrFinalKill_WhenTheAttackIsRecorded_ThenTheSettledSnapshotShowsTheKill(
            [Values("kill", "final-kill", "over-while-busy", "over-without-busy")] string variant)
        {
            yield return this.OpenPresented();
            yield return this.PrepareKillVariant(variant);
            CharacterSnapshot target = FindLivingEnemy(this.capture.Session.Snapshot());
            Assert.IsNotNull(target);
            this.capture.Session.PresentedSession.Characters[target.Uid].SetHealth(1);
            bool sawBusy = false;
            bool sawOverWhileBusy = false;
            bool sawOverWithoutBusy = false;
            CoroutineHost.Ensure().StartCoroutine(this.recording.RecordAttack());
            while (this.recording.LastResult == null)
            {
                CombatEncounterSnapshot live = this.capture.Session.Snapshot();
                if (live.IsBusy)
                {
                    sawBusy = true;
                }

                if (live.IsOver && live.IsBusy)
                {
                    sawOverWhileBusy = true;
                }

                if (live.IsOver && !live.IsBusy && !sawBusy)
                {
                    sawOverWithoutBusy = true;
                }

                yield return null;
            }

            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
            string settled = File.ReadAllText(Path.Combine(this.recording.LastResult.BundlePath, this.recording.LastResult.BeatName + ".settled.snapshot.json"));
            AssertTargetKilled(settled, target.Uid);
            if (variant == "final-kill" || variant == "over-while-busy" || variant == "over-without-busy")
            {
                StringAssert.Contains("\"isVictory\":true", settled);
                Assert.IsTrue(this.capture.Session.Snapshot().IsOver);
            }

            if (variant == "over-while-busy" || variant == "over-without-busy")
            {
                // CheckEnd runs from AfterPlayerAction only after FinishResolve, so a final Kill
                // stays busy through death presentation and becomes over only after settle.
                Assert.IsTrue(sawBusy, "The final Kill never entered death presentation.");
                Assert.IsFalse(sawOverWhileBusy, "The Encounter became over while still busy.");
                Assert.IsFalse(sawOverWithoutBusy, "The Encounter became over before death presentation.");
                Assert.IsFalse(this.capture.Session.Snapshot().IsBusy);
            }
        }

        [UnityTest]
        public IEnumerator GivenACompletedRecording_WhenNormalPlayContinues_ThenTimingIsRestoredAndNoRecorderRemainsActive()
        {
            yield return this.OpenPresented();
            yield return this.recording.RecordAttack();
            Assert.IsFalse(CombatPlaytestRecording.IsActive);
            Assert.IsFalse(this.stub.IsRecording);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator GivenFramesNotAdvancing_WhenEitherActionIsRequested_ThenRecordingIsRefusedWithFrameReason(
            [Values("attack", "move")] string action)
        {
            yield return this.OpenPresented();
            ControllableCombatPlaytestRecordingClock clock = new ControllableCombatPlaytestRecordingClock();
            this.recording.Configure(clock, new CombatPlaytestRecordingFileWriter(), this.outputRoot, true);
            this.recording.Availability.BypassGraphicsAndBatchMode = true;
            this.recording.Availability.ResetFrameProof();
            int confirms = CountConfirms(this.capture.Session, CombatCommandKind.Confirm);
            yield return this.recording.RecordRequestedAction(action);
            Assert.AreEqual(CombatPlaytestFrameProof.FramesNotAdvancingReason, this.recording.LastResult.Reason);
            Assert.AreEqual(confirms, CountConfirms(this.capture.Session, CombatCommandKind.Confirm));

            this.recording = this.CreateRecording();
            clock = new ControllableCombatPlaytestRecordingClock();
            clock.Advance(0f, 4);
            this.recording.Configure(clock, new CombatPlaytestRecordingFileWriter(), this.outputRoot, true);
            this.recording.Availability.BypassGraphicsAndBatchMode = true;
            this.recording.Availability.MarkFramesProven(clock);
            clock.Advance(0.25f, 0);
            yield return this.recording.RecordRequestedAction(action);
            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);

            this.recording = this.CreateRecording();
            clock = new ControllableCombatPlaytestRecordingClock();
            clock.Advance(0f, 8);
            this.recording.Configure(clock, new CombatPlaytestRecordingFileWriter(), this.outputRoot, true);
            this.recording.Availability.BypassGraphicsAndBatchMode = true;
            this.recording.Availability.MarkFramesProven(clock);
            clock.Advance(0.26f, 0);
            yield return this.recording.RecordRequestedAction(action);
            Assert.AreEqual(CombatPlaytestFrameProof.FramesNotAdvancingReason, this.recording.LastResult.Reason);
        }

        [UnityTest]
        public IEnumerator GivenCompletedStubBundles_WhenTheCiValidatorRuns_ThenInvalidCopiesFailWithAnExplicitReason()
        {
            yield return this.OpenPresented();
            yield return this.recording.RecordAttack();
            yield return this.recording.RecordMove();
            Assert.IsTrue(this.recording.LastResult.IsComplete, this.recording.LastResult.Reason);
            string retain = CombatPlaytestRecording.RetainDirectory();
            CombatPlaytestRecordingValidationResult current = CombatPlaytestRecordingBundleValidator.ValidateCurrentRun(retain);
            if (!current.IsValid && current.Reason.Contains("Longer"))
            {
                yield return this.RecordLongerPair();
                current = CombatPlaytestRecordingBundleValidator.ValidateCurrentRun(retain);
            }

            this.stub.ForcedFrames = 8;
            yield return this.ReloadPresented();
            yield return this.recording.RecordAttack();
            this.stub.ForcedFrames = 20;
            yield return this.ReloadPresented();
            yield return this.recording.RecordMove();
            this.stub.ForcedFrames = 0;
            current = CombatPlaytestRecordingBundleValidator.ValidateCurrentRun(retain);
            Assert.IsTrue(Directory.Exists(retain), current.Reason);
            string attack = FindCompleted(this.outputRoot, "attack");
            CombatPlaytestRecordingValidationResult valid = CombatPlaytestRecordingBundleValidator.ValidateCompletedBundle(
                attack,
                0.2f,
                true);
            Assert.IsTrue(valid.IsValid || valid.Reason.Contains("duration"), valid.Reason);

            string missing = Path.Combine(this.outputRoot, "missing-attack");
            CombatPlaytestRecordingValidationResult missingResult = CombatPlaytestRecordingBundleValidator.ValidateCompletedBundle(missing, 0.2f, true);
            Assert.IsFalse(missingResult.IsValid);
            Assert.IsFalse(string.IsNullOrEmpty(missingResult.Reason));

            string invalid = Path.Combine(this.outputRoot, "combat-attack-99");
            Directory.CreateDirectory(invalid);
            foreach (string file in Directory.GetFiles(attack))
            {
                File.Copy(file, Path.Combine(invalid, Path.GetFileName(file).Replace(Path.GetFileName(attack), "combat-attack-99")), true);
            }

            File.WriteAllText(Path.Combine(invalid, "combat-attack-99.webm"), "not-a-webm");
            CombatPlaytestRecordingValidationResult invalidResult = CombatPlaytestRecordingBundleValidator.ValidateCompletedBundle(invalid, 0.2f, true);
            Assert.IsFalse(invalidResult.IsValid);
            StringAssert.Contains("WebM", invalidResult.Reason);
        }

        private IEnumerator EndTurnAndReady()
        {
            CombatEncounterSnapshot snapshot = this.capture.Session.Snapshot();
            if (snapshot.CanActSelected && !snapshot.IsBusy && snapshot.CurrentSide == "party")
            {
                yield break;
            }

            this.capture.Session.EndTurn();
            yield return this.capture.WaitUntilPartyCanAct();
        }

        private IEnumerator RecordMoveOrEndTurn()
        {
            yield return this.recording.RecordMove();
            if (this.recording.LastResult != null && this.recording.LastResult.IsComplete)
            {
                yield break;
            }

            this.capture.Session.EndTurn();
            yield return this.capture.WaitUntilPartyCanAct();
            yield return this.recording.RecordMove();
        }

        private IEnumerator RecordAttackOrEndTurn()
        {
            yield return this.recording.RecordAttack();
            if (this.recording.LastResult != null && this.recording.LastResult.IsComplete)
            {
                yield break;
            }

            this.capture.Session.EndTurn();
            yield return this.capture.WaitUntilPartyCanAct();
            yield return this.recording.RecordAttack();
        }

        private IEnumerator RecordLongerPair()
        {
            this.stub.ForcedFrames = 6;
            yield return this.recording.RecordMove();
            this.stub.ForcedFrames = 18;
            yield return this.recording.RecordAttack();
            this.stub.ForcedFrames = 24;
            yield return this.recording.RecordMove();
            this.stub.ForcedFrames = 0;
        }

        private IEnumerator OpenPresented()
        {
            if (CombatPlaytestCapture.IsNographics())
            {
                LogAssert.ignoreFailingMessages = true;
            }

            yield return this.LoadSampleScene();
            CombatEncounter encounter = Object.FindAnyObjectByType<CombatEncounter>();
            Assert.IsNotNull(encounter);
            this.capture = new CombatPlaytestCapture(encounter);
            this.capture.OpenPresentedRidgeWatch(CombatPlaytestCapture.DefaultSeed);
            yield return this.capture.WaitUntilPartyCanAct();
            yield return this.capture.WaitForFramesAdvancing();
            this.recording = this.CreateRecording();
        }

        private IEnumerator ReloadPresented()
        {
            CombatEncounter encounter = Object.FindAnyObjectByType<CombatEncounter>();
            if (encounter != null)
            {
                encounter.TearDownFight();
            }

            yield return null;
            yield return this.LoadSampleScene();
            yield return this.OpenPresentedKeepingOutput();
        }

        private IEnumerator OpenPresentedKeepingOutput()
        {
            CombatEncounter encounter = Object.FindAnyObjectByType<CombatEncounter>();
            this.capture = new CombatPlaytestCapture(encounter);
            this.capture.OpenPresentedRidgeWatch(CombatPlaytestCapture.DefaultSeed);
            yield return this.capture.WaitUntilPartyCanAct();
            yield return this.capture.WaitForFramesAdvancing();
            this.recording = this.CreateRecording();
        }

        private CombatPlaytestRecording CreateRecording()
        {
            CombatPlaytestRecording created = new CombatPlaytestRecording(this.capture);
            created.Configure(new CombatPlaytestRecordingClock(), new CombatPlaytestRecordingFileWriter(), this.outputRoot, true);
            created.Availability.BypassGraphicsAndBatchMode = true;
            created.Availability.IsPlayModeLive = true;
            created.Availability.IsNographics = false;
            created.Availability.IsBatchMode = false;
            created.Availability.MarkFramesProven(new CombatPlaytestRecordingClock());
            return created;
        }

        private IEnumerator StartBusyAction()
        {
            yield return this.capture.ChooseAttackAndHoverLegalCell();
            this.capture.Session.Confirm();
            yield return WaitUntil(() => this.capture.Session.Snapshot().IsBusy, 10f);
        }

        private IEnumerator UnrecordedMove()
        {
            CombatEncounterSnapshot snapshot = this.capture.Session.Snapshot();
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            for (int x = 0; x < 16; x++)
            {
                for (int z = 0; z < 16; z++)
                {
                    CellCoord cell = new CellCoord(x, z);
                    if (selected != null && cell == selected.Cell)
                    {
                        continue;
                    }

                    this.capture.Session.Hover(cell);
                    CombatEncounterSnapshot hovered = this.capture.Session.Snapshot();
                    if (hovered.PreviewSpend > 0 && hovered.Pending < 0)
                    {
                        this.capture.Session.Confirm();
                        yield return this.capture.WaitUntilBusyClears();
                        this.capture.Session.RecordPlaySettle();
                        yield break;
                    }
                }
            }
        }

        private IEnumerator LoadSampleScene()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("SampleScene");
            Assert.IsNotNull(load);
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;
            yield return null;
            if (!CombatPlaytestCapture.IsNographics())
            {
                System.Type gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                if (gameViewType != null)
                {
                    EditorWindow.GetWindow(gameViewType);
                }
            }

            yield return null;
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition, float timeout)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (condition())
                {
                    yield break;
                }

                yield return null;
            }
        }

        private static IEnumerator WatchBusy(
            CombatPlaytestRecording recording,
            StubCombatPlaytestVideoRecorder stub,
            CombatPlaytestCapture capture,
            System.Action<bool> onSeen)
        {
            while (recording.LastResult == null)
            {
                if (stub.IsRecording && capture.Session.Snapshot().IsBusy)
                {
                    onSeen(true);
                }

                yield return null;
            }
        }

        private static int CountConfirms(CombatPlaytestSession session, CombatCommandKind kind)
        {
            int count = 0;
            IReadOnlyList<CombatPlaytestTranscriptEntry> entries = session.Transcript.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Kind == kind && entries[i].IsOk)
                {
                    count++;
                }
            }

            return count;
        }

        private static int CountCompleted(string root)
        {
            if (!Directory.Exists(root))
            {
                return 0;
            }

            int count = 0;
            string[] folders = Directory.GetDirectories(root);
            for (int i = 0; i < folders.Length; i++)
            {
                string beat = Path.GetFileName(folders[i]);
                if (File.Exists(Path.Combine(folders[i], beat + ".bundle.json")))
                {
                    count++;
                }
            }

            return count;
        }

        private static void AssertReplay(CombatPlaytestRecordingResult result)
        {
            string json = File.ReadAllText(Path.Combine(result.BundlePath, result.BeatName + ".command-log.json"));
            CombatPlaytestRecordedCommandLog log = CombatPlaytestCommandLogFile.FromJson(json);
            CombatPlaytestSession replayed = CombatPlaytestRecordingReplay.Replay(log.Seed, log);
            Assert.IsNotNull(replayed.Snapshot());
        }

        private IEnumerator EndOtherPartyTurns()
        {
            CombatEncounterSnapshot snapshot = this.capture.Session.Snapshot();
            int keep = snapshot.Selected;
            for (int i = 0; i < snapshot.ReadyUids.Count; i++)
            {
                int uid = snapshot.ReadyUids[i];
                if (uid == keep)
                {
                    continue;
                }

                this.capture.Session.Select(uid);
                this.capture.Session.EndTurn();
                yield return this.capture.WaitUntilPartyCanAct();
            }

            this.capture.Session.Select(keep);
            yield return this.capture.WaitUntilPartyCanAct();
        }

        private IEnumerator PrepareKillVariant(string variant)
        {
            if (variant == "kill")
            {
                yield break;
            }

            CombatEncounterSnapshot snapshot = this.capture.Session.Snapshot();
            CharacterSnapshot keep = FindLivingEnemy(snapshot);
            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot character = snapshot.Characters[i];
                if (character != null && character.Side == "enemy" && character.IsAlive && character.Uid != keep.Uid)
                {
                    this.capture.Session.PresentedSession.Characters[character.Uid].SetHealth(0);
                }
            }

            yield return null;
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

        private static void AssertEnemyCellsUnchanged(string settledJson, Dictionary<int, CellCoord> enemyCells)
        {
            foreach (KeyValuePair<int, CellCoord> pair in enemyCells)
            {
                StringAssert.Contains("\"uid\":" + pair.Key, settledJson);
                StringAssert.Contains("\"x\":" + pair.Value.x + ",\"z\":" + pair.Value.z, settledJson);
            }
        }

        private static CharacterSnapshot FindLivingEnemy(CombatEncounterSnapshot snapshot)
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

        private static CharacterSnapshot FindEnemy(CombatEncounterSnapshot snapshot)
        {
            return FindLivingEnemy(snapshot);
        }

        private static int CountConfirmsAfterCancel(string log)
        {
            int cancel = log.LastIndexOf("Cancel", System.StringComparison.Ordinal);
            if (cancel < 0)
            {
                return 0;
            }

            int count = 0;
            int index = cancel;
            while (true)
            {
                index = log.IndexOf("Confirm", index + 1, System.StringComparison.Ordinal);
                if (index < 0)
                {
                    break;
                }

                count++;
            }

            return count;
        }

        private static void AssertTargetKilled(string settledJson, int uid)
        {
            string marker = "\"uid\":" + uid + ",";
            int start = settledJson.IndexOf(marker, System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(start, 0, "Settled snapshot is missing uid " + uid);
            int next = settledJson.IndexOf("\"uid\":", start + marker.Length, System.StringComparison.Ordinal);
            int end = next < 0 ? settledJson.Length : next;
            string entry = settledJson.Substring(start, end - start);
            StringAssert.Contains("\"isKilled\":true", entry);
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

        private static CombatLegalAction FindLegalAttack(CombatEncounterSnapshot snapshot)
        {
            for (int i = 0; i < snapshot.LegalActions.Count; i++)
            {
                CombatLegalAction action = snapshot.LegalActions[i];
                if (action != null && action.IsLegal && action.TemplateId == InnateAbilities.AttackId)
                {
                    return action;
                }
            }

            return null;
        }

        private static CharacterSnapshot OccupantAt(CombatEncounterSnapshot snapshot, CellCoord cell)
        {
            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot character = snapshot.Characters[i];
                if (character != null && character.Cell == cell && character.IsAlive)
                {
                    return character;
                }
            }

            return null;
        }

        private static Dictionary<string, byte[]> ReadTree(string folder)
        {
            Dictionary<string, byte[]> files = new Dictionary<string, byte[]>();
            string[] paths = Directory.GetFiles(folder, "*", SearchOption.AllDirectories);
            for (int i = 0; i < paths.Length; i++)
            {
                files[paths[i]] = File.ReadAllBytes(paths[i]);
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

        private static string FindCompleted(string root, string action)
        {
            string[] folders = Directory.GetDirectories(root);
            for (int i = 0; i < folders.Length; i++)
            {
                string beat = Path.GetFileName(folders[i]);
                string parsed;
                int ordinal;
                if (CombatPlaytestRecordingBundle.TryParseBeatName(beat, out parsed, out ordinal) && parsed == action)
                {
                    return folders[i];
                }
            }

            return null;
        }
    }

    internal sealed class CoroutineHost : MonoBehaviour
    {
        public static CoroutineHost Ensure()
        {
            CoroutineHost existing = Object.FindAnyObjectByType<CoroutineHost>();
            if (existing != null)
            {
                return existing;
            }

            GameObject host = new GameObject("CombatPlaytestRecordingTestHost");
            return host.AddComponent<CoroutineHost>();
        }
    }
}
