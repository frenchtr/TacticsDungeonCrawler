using System;
using System.Collections;
using System.IO;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Records one confirmed Attack or Move from before Confirm through presentation settle.
    /// </summary>
    public sealed class CombatPlaytestRecording
    {
        public const string RetainFolderName = "ci-decode-bundles";

        private static CombatPlaytestRecording active;
        private static int nextGeneration = 1;

        private readonly CombatPlaytestCapture capture;
        private readonly CombatPlaytestSession headlessSession;
        private readonly CombatPlaytestRecordingAvailability availability;
        private ICombatPlaytestRecordingClock clock;
        private ICombatPlaytestRecordingFileWriter fileWriter;
        private string outputRoot;
        private bool presented;
        private bool holdSettle;
        private bool skipSetup;
        private int generation;
        private string attemptFolder;
        private string attemptBeat;
        private bool finished;

        public CombatPlaytestRecording(CombatPlaytestCapture capture)
        {
            this.capture = capture ?? throw new ArgumentNullException(nameof(capture));
            this.availability = new CombatPlaytestRecordingAvailability();
            this.clock = new CombatPlaytestRecordingClock();
            this.fileWriter = new CombatPlaytestRecordingFileWriter();
            this.outputRoot = DefaultRecordingDirectory();
            this.presented = true;
        }

        public CombatPlaytestRecording(CombatPlaytestSession session)
        {
            this.headlessSession = session ?? throw new ArgumentNullException(nameof(session));
            this.availability = new CombatPlaytestRecordingAvailability();
            this.clock = new CombatPlaytestRecordingClock();
            this.fileWriter = new CombatPlaytestRecordingFileWriter();
            this.outputRoot = DefaultRecordingDirectory();
            this.presented = false;
        }

        private CombatPlaytestSession Session
        {
            get
            {
                if (this.capture != null)
                {
                    return this.capture.Session;
                }

                return this.headlessSession;
            }
        }

        public CombatPlaytestRecordingResult LastResult { get; private set; }

        public CombatPlaytestRecordingAvailability Availability => this.availability;

        public string OutputRoot => this.outputRoot;

        public static bool IsActive => active != null && !active.finished;

        public static string DefaultRecordingDirectory()
        {
            return Path.GetFullPath(Path.Combine(CombatPlaytestCapture.CaptureDirectory(), CombatPlaytestRecordingBundle.RecordingsFolderName));
        }

        public static string RetainDirectory()
        {
            return Path.GetFullPath(Path.Combine(CombatPlaytestCapture.CaptureDirectory(), RetainFolderName));
        }

        public void Configure(
            ICombatPlaytestRecordingClock recordingClock,
            ICombatPlaytestRecordingFileWriter writer,
            string recordingRoot,
            bool presentedSession)
        {
            if (recordingClock != null)
            {
                this.clock = recordingClock;
            }

            if (writer != null)
            {
                this.fileWriter = writer;
            }

            if (!string.IsNullOrEmpty(recordingRoot))
            {
                this.outputRoot = recordingRoot;
            }

            this.presented = presentedSession;
        }

        public void HoldSettleForTests(bool hold)
        {
            this.holdSettle = hold;
        }

        public void SkipSetupForTests(bool skip)
        {
            this.skipSetup = skip;
        }

        public IEnumerator RecordAttack()
        {
            yield return this.RecordBeat(CombatPlaytestRecordingBundle.AttackAction);
        }

        public IEnumerator RecordMove()
        {
            yield return this.RecordBeat(CombatPlaytestRecordingBundle.MoveAction);
        }

        public IEnumerator RecordRequestedAction(string action)
        {
            if (!CombatPlaytestRecordingBundle.IsSupportedAction(action))
            {
                this.LastResult = CombatPlaytestRecordingResult.Failed(CombatPlaytestRecordingReasons.UnsupportedAction);
                yield break;
            }

            yield return this.RecordBeat(action);
        }

        public IEnumerator RecordBeat(string action)
        {
            this.LastResult = null;
            this.finished = false;
            this.attemptFolder = null;
            this.attemptBeat = null;

            if (IsActive)
            {
                this.LastResult = CombatPlaytestRecordingResult.Failed(CombatPlaytestRecordingReasons.Overlapping);
                yield break;
            }

            if (this.Session == null)
            {
                this.LastResult = CombatPlaytestRecordingResult.Failed(CombatPlaytestRecordingReasons.SessionNotOpen);
                yield break;
            }

            CombatEncounterSnapshot live = this.Session.Snapshot();
            if (live.CurrentSide == "enemy")
            {
                this.LastResult = CombatPlaytestRecordingResult.Failed(CombatPlaytestRecordingReasons.EnemyAction);
                yield break;
            }

            if (!CombatPlaytestRecordingBundle.IsSupportedAction(action))
            {
                this.LastResult = CombatPlaytestRecordingResult.Failed(CombatPlaytestRecordingReasons.UnsupportedAction);
                yield break;
            }

            if (!this.availability.BypassGraphicsAndBatchMode)
            {
                this.availability.IsNographics = CombatPlaytestCapture.IsNographics();
                this.availability.IsBatchMode = UnityEngine.Application.isBatchMode;
            }

            int proofGuard = 0;
            while (!this.availability.FramesProven && proofGuard < 300)
            {
                this.availability.Observe(this.clock);
                proofGuard++;
                yield return null;
            }

            this.generation = nextGeneration;
            nextGeneration++;
            active = this;

            Directory.CreateDirectory(this.outputRoot);
            int ordinal = CombatPlaytestRecordingBundle.NextOrdinal(this.outputRoot, action);
            string beatName = CombatPlaytestRecordingBundle.BeatName(action, ordinal);
            CombatPlaytestRecordingBundle.RemoveIncompleteFolder(this.outputRoot, beatName);
            string folder = CombatPlaytestRecordingBundle.FolderPath(this.outputRoot, beatName);
            string clipPath = CombatPlaytestRecordingBundle.ClipPath(this.outputRoot, beatName);
            this.attemptFolder = folder;
            this.attemptBeat = beatName;

            ICombatPlaytestVideoRecorder recorder = CombatPlaytestVideoRecorderRegistry.Current;
            string refuseReason;
            if (this.availability.TryRefuse(this.clock, recorder, clipPath, out refuseReason))
            {
                this.FailAndCleanup(refuseReason);
                yield break;
            }

            string setupFailure = null;
            if (this.skipSetup)
            {
                setupFailure = null;
            }
            else if (this.presented)
            {
                IEnumerator setup = action == CombatPlaytestRecordingBundle.AttackAction
                    ? this.SetupAttack()
                    : this.SetupMove();
                while (true)
                {
                    bool moved;
                    try
                    {
                        moved = setup.MoveNext();
                    }
                    catch (Exception ex)
                    {
                        setupFailure = ex.Message;
                        break;
                    }

                    if (!moved)
                    {
                        break;
                    }

                    if (this.WasInterrupted())
                    {
                        yield break;
                    }

                    IEnumerator nested = setup.Current as IEnumerator;
                    if (nested != null)
                    {
                        while (true)
                        {
                            bool nestedMoved;
                            try
                            {
                                nestedMoved = nested.MoveNext();
                            }
                            catch (Exception ex)
                            {
                                setupFailure = ex.Message;
                                nestedMoved = false;
                                moved = false;
                            }

                            if (!nestedMoved)
                            {
                                break;
                            }

                            if (this.WasInterrupted())
                            {
                                yield break;
                            }

                            yield return nested.Current;
                        }

                        if (!string.IsNullOrEmpty(setupFailure))
                        {
                            break;
                        }

                        continue;
                    }

                    yield return setup.Current;
                }
            }
            else
            {
                setupFailure = action == CombatPlaytestRecordingBundle.AttackAction
                    ? this.SetupAttackHeadless()
                    : this.SetupMoveHeadless();
            }

            if (!string.IsNullOrEmpty(setupFailure))
            {
                this.FailAndCleanup(setupFailure);
                yield break;
            }

            CombatEncounterSnapshot startSnapshot = this.Session.Snapshot();
            Directory.CreateDirectory(folder);

            float previousTimeScale = Time.timeScale;
            bool previousPaused = false;
#if UNITY_EDITOR
            previousPaused = UnityEditor.EditorApplication.isPaused;
#endif
            try
            {
                recorder.Start(clipPath);
            }
            catch (Exception)
            {
                this.RestoreTiming(previousTimeScale, previousPaused);
                this.FailAndCleanup(CombatPlaytestRecordingReasons.RecorderFailedToStart);
                yield break;
            }

            int startWaitGuard = 0;
            while (!recorder.IsRecording)
            {
                if (this.WasInterrupted())
                {
                    this.RestoreTiming(previousTimeScale, previousPaused);
                    yield break;
                }

                startWaitGuard++;
                if (startWaitGuard > 600)
                {
                    this.RestoreTiming(previousTimeScale, previousPaused);
                    this.FailAndCleanup(CombatPlaytestRecordingReasons.RecorderFailedToStart);
                    yield break;
                }

                yield return null;
            }

            this.RestoreTiming(previousTimeScale, previousPaused);

            if (!recorder.IsRecording)
            {
                this.FailAndCleanup(CombatPlaytestRecordingReasons.RecorderFailedToStart);
                yield break;
            }

            int captureGuard = 0;
            while (recorder.CapturedFrameCount < 1 && captureGuard < 300)
            {
                if (this.WasInterrupted())
                {
                    yield break;
                }

                captureGuard++;
                yield return null;
            }

            if (recorder.CapturedFrameCount < 1)
            {
                this.FailAndCleanup(CombatPlaytestRecordingReasons.RecorderFailedToStart);
                yield break;
            }

            this.Session.Hover(startSnapshot.Hover);

            CombatCommandResult confirmed = this.Session.Confirm();
            if (!confirmed.IsOk)
            {
                this.FailAndCleanup(string.IsNullOrEmpty(confirmed.Reason)
                    ? CombatPlaytestRecordingReasons.ConfirmRejected
                    : confirmed.Reason);
                yield break;
            }

            float confirmTime = this.clock.Now;
            int confirmFrame = this.clock.FrameCount;
            int recordStartFrame = this.clock.FrameCount;
            bool observedBusy = this.Session.Snapshot().IsBusy;
            bool settled = false;
            CombatEncounterSnapshot settledSnapshot = null;

            if (!this.presented && !this.holdSettle)
            {
                this.Session.Settle();
                this.Session.RecordPlaySettle();
            }

            int settleGuard = 0;
            while (true)
            {
                settleGuard++;
                if (settleGuard > 20000)
                {
                    this.FailAndCleanup(CombatPlaytestRecordingReasons.SettleBudgetExpired);
                    yield break;
                }

                if (this.WasInterrupted())
                {
                    yield break;
                }

                if (!recorder.IsRecording && !recorder.IsFinalized)
                {
                    this.FailAndCleanup(CombatPlaytestRecordingReasons.RecorderFailedDuringAction);
                    yield break;
                }

                CombatEncounterSnapshot snapshot = this.Session.Snapshot();
                if (snapshot.IsBusy)
                {
                    observedBusy = true;
                }

                if (!this.holdSettle && (snapshot.IsOver || (!snapshot.IsBusy && (observedBusy || snapshot.IsOver))))
                {
                    settledSnapshot = snapshot;
                    settled = true;
                    break;
                }

                if (!this.holdSettle && !snapshot.IsBusy && !observedBusy && this.clock.FrameCount != confirmFrame)
                {
                    settledSnapshot = snapshot;
                    settled = true;
                    break;
                }

                if (this.clock.Now - confirmTime >= CombatPlaytestCapture.SettleWaitSeconds)
                {
                    this.FailAndCleanup(CombatPlaytestRecordingReasons.SettleBudgetExpired);
                    yield break;
                }

                if (!this.presented && this.holdSettle)
                {
                    yield return null;
                    continue;
                }

                yield return null;
            }

            if (!settled || settledSnapshot == null)
            {
                this.FailAndCleanup(CombatPlaytestRecordingReasons.SettleBudgetExpired);
                yield break;
            }

            this.Session.RecordPlaySettle();
            int framesAtSettle = recorder.CapturedFrameCount;
            int settleCaptureGuard = 0;
            while (recorder.CapturedFrameCount <= framesAtSettle && settleCaptureGuard < 30)
            {
                if (this.WasInterrupted())
                {
                    yield break;
                }

                settleCaptureGuard++;
                yield return null;
            }

            recorder.Stop();

            int finalizeGuard = 0;
            while (!recorder.IsFinalized)
            {
                if (this.WasInterrupted())
                {
                    yield break;
                }

                finalizeGuard++;
                if (finalizeGuard > 600)
                {
                    this.FailAndCleanup(CombatPlaytestRecordingReasons.EmptyFinalization);
                    yield break;
                }

                yield return null;
            }

            if (!File.Exists(clipPath) || new FileInfo(clipPath).Length <= 0)
            {
                this.FailAndCleanup(CombatPlaytestRecordingReasons.EmptyFinalization);
                yield break;
            }

            int observedFrames = recorder.LastEncodedFrames > 0
                ? recorder.LastEncodedFrames
                : this.clock.FrameCount - recordStartFrame;
            if (observedFrames < 1)
            {
                observedFrames = 1;
            }

            float duration = observedFrames / (float)CombatPlaytestRecordingBundle.StubFrameRate;

            try
            {
                this.fileWriter.WriteAllText(
                    CombatPlaytestRecordingBundle.StartSnapshotPath(this.outputRoot, beatName),
                    CombatPlaytestSnapshotFile.ToJson(beatName, this.Session.Seed, startSnapshot));
                this.fileWriter.WriteAllText(
                    CombatPlaytestRecordingBundle.SettledSnapshotPath(this.outputRoot, beatName),
                    CombatPlaytestSnapshotFile.ToJson(beatName, this.Session.Seed, settledSnapshot));
                this.fileWriter.WriteAllText(
                    CombatPlaytestRecordingBundle.CommandLogPath(this.outputRoot, beatName),
                    CombatPlaytestCommandLogFile.ToJson(this.Session.Seed, this.Session.Transcript));
                this.fileWriter.WriteAllText(
                    CombatPlaytestRecordingBundle.BundleManifestPath(this.outputRoot, beatName),
                    CombatPlaytestRecordingBundle.ManifestJson(beatName, action, ordinal, duration, observedFrames));
            }
            catch (Exception)
            {
                this.FailAndCleanup(CombatPlaytestRecordingReasons.BundleWriteFailed);
                yield break;
            }

            this.finished = true;
            if (active == this)
            {
                active = null;
            }

            this.LastResult = CombatPlaytestRecordingResult.Completed(beatName, folder);
            this.TryRetain(folder, beatName);
        }

        public void NotifyEncounterTornDown()
        {
            this.Interrupt(CombatPlaytestRecordingReasons.EncounterTornDown);
        }

        public void NotifyPlayModeEnded()
        {
            this.Interrupt(CombatPlaytestRecordingReasons.PlayModeEnded);
        }

        public void NotifyDomainReload()
        {
            this.Interrupt(CombatPlaytestRecordingReasons.DomainReload);
        }

        public static void InterruptActive(string reason)
        {
            if (active != null)
            {
                active.Interrupt(reason);
            }
        }

        private void Interrupt(string reason)
        {
            if (this.finished)
            {
                return;
            }

            if (this.generation != 0 && active != null && active != this)
            {
                return;
            }

            this.FailAndCleanup(reason);
        }

        private bool WasInterrupted()
        {
            return this.finished && this.LastResult != null && !this.LastResult.IsComplete;
        }

        private IEnumerator SetupAttack()
        {
            yield return this.capture.WaitUntilPartyCanAct();
            yield return this.capture.ChooseAttackAndHoverLegalCell();
        }

        private IEnumerator SetupMove()
        {
            yield return this.capture.WaitUntilPartyCanAct();
            CombatEncounterSnapshot snapshot = this.Session.Snapshot();
            if (snapshot.Pending >= 0)
            {
                this.Session.Cancel();
            }

            if (this.Session.Snapshot().Pending >= 0)
            {
                throw new InvalidOperationException("A pending Ability must be cancelled before a Move can be recorded.");
            }

            CellCoord destination = FindLegalMoveCell(this.Session);
            if (destination == CellCoord.None)
            {
                CombatEncounterSnapshot ready = this.Session.Snapshot();
                for (int i = 0; i < ready.ReadyUids.Count; i++)
                {
                    this.Session.Select(ready.ReadyUids[i]);
                    destination = FindLegalMoveCell(this.Session);
                    if (destination != CellCoord.None)
                    {
                        break;
                    }
                }
            }

            if (destination == CellCoord.None)
            {
                throw new InvalidOperationException("No legal Move Cell was available for recording.");
            }

            this.Session.Hover(destination);
        }

        private string SetupAttackHeadless()
        {
            CombatPlaytestSession session = this.Session;
            for (int step = 0; step < 24; step++)
            {
                CombatEncounterSnapshot snapshot = session.Snapshot();
                CombatLegalAction attack = FindLegalAttack(snapshot);
                CharacterSnapshot target = attack == null ? null : FindLegalAttackTarget(session, snapshot, attack);
                if (target != null)
                {
                    session.ChooseAbility(attack.Index);
                    session.Hover(target.Cell);
                    return null;
                }

                CharacterSnapshot enemy = FirstEnemy(snapshot);
                if (enemy == null)
                {
                    break;
                }

                CellCoord stepCell = ReachableCellToward(session, snapshot, enemy.Cell);
                if (stepCell == CellCoord.None)
                {
                    break;
                }

                session.Hover(stepCell);
                CombatCommandResult moved = session.Confirm();
                if (!moved.IsOk)
                {
                    return moved.Reason;
                }

                session.Settle();
                session.RecordPlaySettle();
            }

            return "No legal Attack Cell was available for recording.";
        }

        private string SetupMoveHeadless()
        {
            CombatPlaytestSession session = this.Session;
            CombatEncounterSnapshot snapshot = session.Snapshot();
            if (snapshot.Pending >= 0)
            {
                session.Cancel();
            }

            CellCoord destination = FindLegalMoveCell(session);
            if (destination == CellCoord.None)
            {
                CombatEncounterSnapshot snapshotNow = session.Snapshot();
                for (int i = 0; i < snapshotNow.ReadyUids.Count; i++)
                {
                    session.Select(snapshotNow.ReadyUids[i]);
                    destination = FindLegalMoveCell(session);
                    if (destination != CellCoord.None)
                    {
                        break;
                    }
                }
            }

            if (destination == CellCoord.None)
            {
                return "No legal Move Cell was available for recording.";
            }

            session.Hover(destination);
            return null;
        }

        private void FailWithoutFolder(string reason)
        {
            this.finished = true;
            if (active == this)
            {
                active = null;
            }

            this.LastResult = CombatPlaytestRecordingResult.Failed(reason);
        }

        private void FailAndCleanup(string reason)
        {
            ICombatPlaytestVideoRecorder recorder = CombatPlaytestVideoRecorderRegistry.Current;
            if (recorder != null && (recorder.IsRecording || !recorder.IsFinalized))
            {
                try
                {
                    recorder.Stop();
                }
                catch (Exception)
                {
                }
            }

            if (!string.IsNullOrEmpty(this.attemptFolder) && Directory.Exists(this.attemptFolder))
            {
                try
                {
                    Directory.Delete(this.attemptFolder, true);
                }
                catch (Exception)
                {
                }
            }

            this.finished = true;
            if (active == this)
            {
                active = null;
            }

            this.LastResult = CombatPlaytestRecordingResult.Failed(reason);
            this.attemptFolder = null;
        }

        private void RestoreTiming(float previousTimeScale, bool previousPaused)
        {
            Time.timeScale = previousTimeScale;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPaused = previousPaused;
#endif
        }

        private void TryRetain(string folder, string beatName)
        {
            try
            {
                string retain = RetainDirectory();
                Directory.CreateDirectory(retain);
                string action;
                int ordinal;
                CombatPlaytestRecordingBundle.TryParseBeatName(beatName, out action, out ordinal);
                int retainOrdinal = CombatPlaytestRecordingBundle.NextOrdinal(retain, action);
                string retainBeat = CombatPlaytestRecordingBundle.BeatName(action, retainOrdinal);
                string destination = Path.Combine(retain, retainBeat);
                Directory.CreateDirectory(destination);
                string[] sourceFiles = Directory.GetFiles(folder);
                for (int i = 0; i < sourceFiles.Length; i++)
                {
                    string fileName = Path.GetFileName(sourceFiles[i]);
                    string renamed = retainBeat + fileName.Substring(beatName.Length);
                    File.Copy(sourceFiles[i], Path.Combine(destination, renamed), true);
                }

            }
            catch (Exception)
            {
            }
        }

        private static CellCoord FindLegalMoveCell(CombatPlaytestSession session)
        {
            CombatEncounterSnapshot snapshot = session.Snapshot();
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            if (selected == null)
            {
                return CellCoord.None;
            }

            CellCoord best = CellCoord.None;
            int bestDistance = -1;
            for (int x = 0; x < 16; x++)
            {
                for (int z = 0; z < 16; z++)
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

                    int distance = Distance(selected.Cell, cell);
                    if (distance > bestDistance)
                    {
                        bestDistance = distance;
                        best = cell;
                    }
                }
            }

            return best;
        }

        private static CombatLegalAction FindLegalAttack(CombatEncounterSnapshot snapshot)
        {
            if (snapshot.LegalActions == null)
            {
                return null;
            }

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

        private static CharacterSnapshot FindLegalAttackTarget(
            CombatPlaytestSession session,
            CombatEncounterSnapshot snapshot,
            CombatLegalAction attack)
        {
            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot character = snapshot.Characters[i];
                if (character == null || character.Side != "enemy" || !character.IsAlive)
                {
                    continue;
                }

                session.ChooseAbility(attack.Index);
                session.Hover(character.Cell);
                CombatForecast forecast = session.Snapshot().ForecastFor(character.Uid);
                session.Cancel();
                if (forecast.DamageMax > 0)
                {
                    return character;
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

        private static CellCoord ReachableCellToward(CombatPlaytestSession session, CombatEncounterSnapshot snapshot, CellCoord target)
        {
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            if (selected == null)
            {
                return CellCoord.None;
            }

            CellCoord best = CellCoord.None;
            int bestDistance = Distance(selected.Cell, target);
            for (int x = 0; x < 16; x++)
            {
                for (int z = 0; z < 16; z++)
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
