using System.Collections;
using System.IO;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Presentation.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Tactics.Tests.PlayMode.Combat
{
    public class CombatPlaytestCapturePlayModeTests
    {
        private CombatPlaytestCapture capture;
        private bool restoreIgnoreFailingMessages;
        private bool previousIgnoreFailingMessages;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            bool previousIgnore = LogAssert.ignoreFailingMessages;
            if (CombatPlaytestCapture.IsNographics())
            {
                LogAssert.ignoreFailingMessages = true;
            }

            if (EditorApplication.isPaused)
            {
                EditorApplication.isPaused = false;
            }

            CombatEncounter encounter = Object.FindAnyObjectByType<CombatEncounter>();
            if (encounter != null)
            {
                encounter.TearDownFight();
            }

            this.capture = null;
            yield return null;
            if (this.restoreIgnoreFailingMessages)
            {
                LogAssert.ignoreFailingMessages = this.previousIgnoreFailingMessages;
                this.restoreIgnoreFailingMessages = false;
            }

            LogAssert.ignoreFailingMessages = previousIgnore;
        }

        [UnityTest]
        public IEnumerator GivenPlayMode_WhenThePlaytestOpensPresentedRidgeWatch_ThenTheEncounterSnapshotIsReadyAndCombatHudChromeIsVisible()
        {
            // Given
            yield return this.LoadSampleScene();

            // When
            yield return this.OpenPresentedCombat();
            CombatEncounterSnapshot snapshot = this.capture.Session.Snapshot();

            // Then
            Assert.IsTrue(snapshot.IsReady);
            Assert.AreEqual("party", snapshot.CurrentSide);
            Assert.IsTrue(snapshot.CanActSelected);
            CombatEncounter encounter = Object.FindAnyObjectByType<CombatEncounter>();
            Assert.IsNotNull(encounter);
            Assert.IsTrue(encounter.Hud.IsCombatChromeVisible);
        }

        [UnityTest]
        public IEnumerator GivenPresentedCombat_WhenThePlaytestWaitsForFrames_ThenTimeFrameCountHasAdvanced()
        {
            // Given
            yield return this.LoadSampleScene();
            yield return this.OpenPresentedCombat();
            int startFrame = Time.frameCount;

            // When
            yield return this.capture.WaitForFramesAdvancing();

            // Then
            Assert.AreNotEqual(startFrame, Time.frameCount);
        }

        [UnityTest]
        public IEnumerator GivenPresentedCombatStartAndAdvancingFrames_WhenThePlaytestCapturesCombatStart_ThenACompositedGameViewStillAndTheOpeningEncounterSnapshotAreWritten()
        {
            // Given
            yield return this.LoadSampleScene();
            yield return this.OpenPresentedCombat();
            yield return this.capture.WaitForFramesAdvancing();
            yield return null;

            // When
            CombatPlaytestCaptureResult result = this.capture.Capture(CombatNamedBeat.CombatStart);

            // Then
            if (CombatPlaytestCapture.IsNographics())
            {
                Assert.IsFalse(result.IsTrusted);
                Assert.AreEqual(CombatPlaytestFrameProof.NographicsReason, result.Reason);
                yield break;
            }

            Assert.IsTrue(result.IsTrusted, result.Reason);
            Assert.AreEqual(CombatPlaytestFrameProof.CompositedGameViewSource, result.CaptureSource);
            Assert.IsTrue(File.Exists(result.StillPath));
            Assert.IsTrue(File.Exists(result.SnapshotPath));
        }

        [UnityTest]
        public IEnumerator GivenACombatStartCapture_WhenTheStillAndSnapshotAreRead_ThenTheyNameTheSameBeatAndTheSnapshotIsTheOpeningPlayableEncounter()
        {
            // Given
            yield return this.LoadSampleScene();
            yield return this.OpenPresentedCombat();
            yield return this.capture.WaitForFramesAdvancing();
            yield return null;
            CombatPlaytestCaptureResult result = this.capture.Capture(CombatNamedBeat.CombatStart);
            if (CombatPlaytestCapture.IsNographics())
            {
                Assert.IsFalse(result.IsTrusted);
                yield break;
            }

            // When
            string snapshotJson = File.ReadAllText(result.SnapshotPath);
            byte[] stillBytes = File.ReadAllBytes(result.StillPath);

            // Then
            Assert.AreEqual(CombatNamedBeat.CombatStart, result.BeatName);
            Assert.Greater(stillBytes.Length, 0);
            StringAssert.EndsWith("combat-start.png", result.StillPath);
            StringAssert.Contains("\"beat\":\"combat-start\"", snapshotJson);
            StringAssert.Contains("\"isReady\":true", snapshotJson);
            StringAssert.Contains("\"currentSide\":\"party\"", snapshotJson);
        }

        [UnityTest]
        public IEnumerator GivenAReadyPartyTurn_WhenThePlaytestChoosesAttackAndHoversALegalCell_ThenTheEncounterSnapshotPendingIsAttackAndHoverIsThatCell()
        {
            // Given
            yield return this.LoadSampleScene();
            yield return this.OpenPresentedCombat();

            // When
            yield return this.capture.ChooseAttackAndHoverLegalCell();
            CombatEncounterSnapshot snapshot = this.capture.Session.Snapshot();

            // Then
            CombatLegalAction attack = FindLegalAttack(snapshot);
            Assert.IsNotNull(attack);
            Assert.AreEqual(attack.Index, snapshot.Pending);
            Assert.AreEqual(InnateAbilities.AttackId, attack.TemplateId);
            Assert.AreNotEqual(-1, snapshot.Hover.x);
            CharacterSnapshot hovered = OccupantAt(snapshot, snapshot.Hover);
            Assert.IsNotNull(hovered);
            Assert.AreEqual("enemy", hovered.Side);
        }

        [UnityTest]
        public IEnumerator GivenAttackChosenAndALegalCellHovered_WhenThePlaytestCapturesTargeting_ThenAStillAndTheTargetingEncounterSnapshotAreWrittenForThatBeat()
        {
            // Given
            yield return this.LoadSampleScene();
            yield return this.OpenPresentedCombat();
            yield return this.capture.ChooseAttackAndHoverLegalCell();
            yield return this.capture.WaitForFramesAdvancing();
            yield return null;

            // When
            CombatPlaytestCaptureResult result = this.capture.Capture(CombatNamedBeat.CombatTargeting);

            // Then
            if (CombatPlaytestCapture.IsNographics())
            {
                Assert.IsFalse(result.IsTrusted);
                yield break;
            }

            Assert.IsTrue(result.IsTrusted, result.Reason);
            Assert.IsTrue(File.Exists(result.StillPath));
            string snapshotJson = File.ReadAllText(result.SnapshotPath);
            StringAssert.Contains("\"beat\":\"combat-targeting\"", snapshotJson);
            StringAssert.Contains("\"pendingAbility\":\"" + InnateAbilities.AttackId + "\"", snapshotJson);
            Assert.AreEqual(CombatPlaytestFrameProof.CompositedGameViewSource, result.CaptureSource);
        }

        [UnityTest]
        public IEnumerator GivenAHoveredLegalAttack_WhenThePlaytestConfirmsAndPresentationSettles_ThenBusyIsClearAndTheSettledEncounterSnapshotShowsTheAttackResult()
        {
            // Given
            yield return this.LoadSampleScene();
            yield return this.OpenPresentedCombat();
            yield return this.capture.ChooseAttackAndHoverLegalCell();
            CombatEncounterSnapshot before = this.capture.Session.Snapshot();
            CharacterSnapshot targetBefore = OccupantAt(before, before.Hover);
            Assert.IsNotNull(targetBefore);
            int healthBefore = targetBefore.Health;

            // When
            yield return this.capture.ConfirmAttackAndWaitForSettle();
            CombatEncounterSnapshot after = this.capture.Session.Snapshot();
            CharacterSnapshot targetAfter = after.Character(targetBefore.Uid);

            // Then
            Assert.IsFalse(after.IsBusy);
            Assert.IsNotNull(targetAfter);
            Assert.IsTrue(targetAfter.Health < healthBefore || targetAfter.IsKilled);
        }

        [UnityTest]
        public IEnumerator GivenASettledAttack_WhenThePlaytestCapturesTheAttackResult_ThenAStillAndTheSettledEncounterSnapshotAreWrittenForThatBeat()
        {
            // Given
            yield return this.LoadSampleScene();
            yield return this.OpenPresentedCombat();
            yield return this.capture.ChooseAttackAndHoverLegalCell();
            yield return this.capture.ConfirmAttackAndWaitForSettle();
            yield return this.capture.WaitForFramesAdvancing();
            yield return null;

            // When
            CombatPlaytestCaptureResult result = this.capture.Capture(CombatNamedBeat.CombatAttackSettled);

            // Then
            if (CombatPlaytestCapture.IsNographics())
            {
                Assert.IsFalse(result.IsTrusted);
                yield break;
            }

            Assert.IsTrue(result.IsTrusted, result.Reason);
            Assert.AreEqual(CombatPlaytestFrameProof.CompositedGameViewSource, result.CaptureSource);
            Assert.IsFalse(this.capture.Session.Snapshot().IsBusy);
            Assert.IsTrue(File.Exists(result.StillPath));
            StringAssert.Contains("\"beat\":\"combat-attack-settled\"", File.ReadAllText(result.SnapshotPath));
        }

        [UnityTest]
        public IEnumerator GivenTheThreeNamedCombatBeats_WhenEachBeatIsCaptured_ThenEachStillIsPairedWithTheEncounterSnapshotFromThatSameBeat()
        {
            // Given
            yield return this.LoadSampleScene();
            yield return this.OpenPresentedCombat();
            yield return this.capture.WaitForFramesAdvancing();
            yield return null;
            CombatPlaytestCaptureResult start = this.capture.Capture(CombatNamedBeat.CombatStart);
            yield return this.capture.ChooseAttackAndHoverLegalCell();
            yield return this.capture.WaitForFramesAdvancing();
            yield return null;
            CombatPlaytestCaptureResult targeting = this.capture.Capture(CombatNamedBeat.CombatTargeting);
            yield return this.capture.ConfirmAttackAndWaitForSettle();
            yield return this.capture.WaitForFramesAdvancing();
            yield return null;
            CombatPlaytestCaptureResult settled = this.capture.Capture(CombatNamedBeat.CombatAttackSettled);

            // Then
            if (CombatPlaytestCapture.IsNographics())
            {
                Assert.IsFalse(start.IsTrusted);
                Assert.IsFalse(targeting.IsTrusted);
                Assert.IsFalse(settled.IsTrusted);
                yield break;
            }

            AssertPaired(start, CombatNamedBeat.CombatStart);
            AssertPaired(targeting, CombatNamedBeat.CombatTargeting);
            AssertPaired(settled, CombatNamedBeat.CombatAttackSettled);
            string manifest = File.ReadAllText(Path.Combine(CombatPlaytestCapture.CaptureDirectory(), "manifest.json"));
            StringAssert.Contains("combat-start.png", manifest);
            StringAssert.Contains("combat-start.snapshot.json", manifest);
            StringAssert.Contains("combat-targeting.png", manifest);
            StringAssert.Contains("combat-targeting.snapshot.json", manifest);
            StringAssert.Contains("combat-attack-settled.png", manifest);
            StringAssert.Contains("combat-attack-settled.snapshot.json", manifest);
        }

        [UnityTest]
        public IEnumerator GivenPresentedCombatWhoseFramesAreNotAdvancing_WhenACaptureIsRequested_ThenTheCaptureIsRejectedAndNoTrustedStillIsWritten()
        {
            // Given
            yield return this.LoadSampleScene();
            yield return this.OpenPresentedCombat();
            yield return this.capture.WaitForFramesAdvancing();
            if (CombatPlaytestCapture.IsNographics())
            {
                this.previousIgnoreFailingMessages = LogAssert.ignoreFailingMessages;
                this.restoreIgnoreFailingMessages = true;
                LogAssert.ignoreFailingMessages = true;
            }

            CombatPlaytestCaptureResult result = null;
            float pauseStarted = Time.realtimeSinceStartup;
            EditorApplication.CallbackFunction captureWhilePaused = null;
            captureWhilePaused = () =>
            {
                if (!EditorApplication.isPaused)
                {
                    return;
                }

                if (Time.realtimeSinceStartup - pauseStarted < 0.35f)
                {
                    return;
                }

                result = this.capture.Capture(CombatNamedBeat.CombatStart);
                EditorApplication.update -= captureWhilePaused;
                EditorApplication.isPaused = false;
            };
            EditorApplication.update += captureWhilePaused;
            EditorApplication.isPaused = true;
            while (result == null)
            {
                yield return null;
            }

            // When
            // Capture already ran while the Editor player loop was paused.

            // Then
            Assert.IsFalse(result.IsTrusted);
            Assert.AreEqual(CombatPlaytestFrameProof.FramesNotAdvancingReason, result.Reason);
            Assert.AreEqual(string.Empty, result.StillPath);
        }

        [UnityTest]
        public IEnumerator GivenANographicsPlayModeSession_WhenAPlayerFacingGameViewStillIsRequested_ThenTheCaptureIsRejected()
        {
            // Given
            yield return this.LoadSampleScene();
            yield return this.OpenPresentedCombat();
            yield return this.capture.WaitForFramesAdvancing();
            yield return null;

            // When
            CombatPlaytestCaptureResult result = this.capture.Capture(CombatNamedBeat.CombatStart);

            // Then
            if (!CombatPlaytestCapture.IsNographics())
            {
                Assert.Ignore("This case applies when Play Mode has no graphics Game View.");
            }

            Assert.IsFalse(result.IsTrusted);
            Assert.AreEqual(CombatPlaytestFrameProof.NographicsReason, result.Reason);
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

        private IEnumerator OpenPresentedCombat()
        {
            CombatEncounter encounter = Object.FindAnyObjectByType<CombatEncounter>();
            Assert.IsNotNull(encounter);
            this.capture = new CombatPlaytestCapture(encounter);
            this.capture.OpenPresentedRidgeWatch(CombatPlaytestCapture.DefaultSeed);
            yield return this.capture.WaitUntilPartyCanAct();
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

        private static CharacterSnapshot OccupantAt(CombatEncounterSnapshot snapshot, Tactics.Runtime.Domain.Grid.CellCoord cell)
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

        private static void AssertPaired(CombatPlaytestCaptureResult result, string beatName)
        {
            Assert.IsTrue(result.IsTrusted, result.Reason);
            Assert.AreEqual(beatName, result.BeatName);
            Assert.AreEqual(CombatPlaytestFrameProof.CompositedGameViewSource, result.CaptureSource);
            Assert.IsTrue(File.Exists(result.StillPath));
            StringAssert.Contains("\"beat\":\"" + beatName + "\"", File.ReadAllText(result.SnapshotPath));
        }
    }
}
