using System.Collections;
using System.Threading.Tasks;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Presentation.Combat;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEngine;

namespace Tactics.Editor.Combat
{
    /// <summary>
    /// Editor and Unity CLI entry for presented Combat still capture after Play Mode is live.
    /// </summary>
    public static class CombatPlaytestCaptureMenu
    {
        private static CombatPlaytestCapture capture;
        private static CombatPlaytestRecording recording;

        [MenuItem("Tactics/Playtest/Open Presented Ridge Watch")]
        [CliCommand("combat.playtest.open", "Open presented ridge_watch for Combat playtest capture", MainThreadRequired = true)]
        public static string OpenPresentedRidgeWatch()
        {
            EnsureOpened();
            return "opened ridge_watch seed " + CombatPlaytestCapture.DefaultSeed;
        }

        [MenuItem("Tactics/Playtest/Capture Combat Start Still")]
        public static void CaptureCombatStartMenu()
        {
            EnsureOpened();
            capture.Encounter.StartCoroutine(LogCapture(CombatNamedBeat.CombatStart));
        }

        [CliCommand("combat.playtest.capture_start", "Capture the Combat start Game View still and Encounter snapshot", MainThreadRequired = true)]
        public static async Task<string> CaptureCombatStart()
        {
            return await CaptureBeatAsync(CombatNamedBeat.CombatStart);
        }

        [CliCommand("combat.playtest.capture_targeting", "Capture the targeting Game View still and Encounter snapshot", MainThreadRequired = true)]
        public static async Task<string> CaptureCombatTargeting()
        {
            return await CaptureBeatAsync(CombatNamedBeat.CombatTargeting);
        }

        [CliCommand("combat.playtest.capture_attack_settled", "Capture the settled Attack Game View still and Encounter snapshot", MainThreadRequired = true)]
        public static async Task<string> CaptureCombatAttackSettled()
        {
            return await CaptureBeatAsync(CombatNamedBeat.CombatAttackSettled);
        }

        [MenuItem("Tactics/Playtest/Record Combat Attack")]
        public static void RecordCombatAttackMenu()
        {
            EnsureOpened();
            EnsureRecording();
            capture.Encounter.StartCoroutine(LogRecording(CombatPlaytestRecordingBundle.AttackAction));
        }

        [MenuItem("Tactics/Playtest/Record Combat Move")]
        public static void RecordCombatMoveMenu()
        {
            EnsureOpened();
            EnsureRecording();
            capture.Encounter.StartCoroutine(LogRecording(CombatPlaytestRecordingBundle.MoveAction));
        }

        [CliCommand("combat.playtest.record_attack", "Record one presented Combat Attack from Confirm through settle", MainThreadRequired = true)]
        public static async Task<string> RecordCombatAttack()
        {
            return await RecordActionAsync(CombatPlaytestRecordingBundle.AttackAction);
        }

        [CliCommand("combat.playtest.record_move", "Record one presented Combat Move from Confirm through settle", MainThreadRequired = true)]
        public static async Task<string> RecordCombatMove()
        {
            return await RecordActionAsync(CombatPlaytestRecordingBundle.MoveAction);
        }

        public static CombatPlaytestSession CurrentSession
        {
            get
            {
                return capture == null ? null : capture.Session;
            }
        }

        public static string RefuseRecordingOutsidePlayMode()
        {
            return CombatPlaytestRecordingReasons.PlayModeNotLive;
        }

        public static async Task<string> RecordActionAsync(string action)
        {
            if (!EditorApplication.isPlaying)
            {
                return RefuseRecordingOutsidePlayMode();
            }

            EnsureOpened();
            EnsureRecording();
            bool done = false;
            capture.Encounter.StartCoroutine(RunRecording(action, () => done = true));
            while (!done)
            {
                await Task.Yield();
            }

            return recording.LastResult == null
                ? "Recording returned no result."
                : recording.LastResult.IsComplete
                    ? recording.LastResult.BundlePath
                    : recording.LastResult.Reason;
        }

        public static async Task<string> CaptureBeatAsync(string beatName)
        {
            EnsureOpened();
            bool done = false;
            capture.Encounter.StartCoroutine(RunCapture(beatName, () => done = true));
            while (!done)
            {
                await Task.Yield();
            }

            return capture.LastResult.ReasonOrPaths();
        }

        private static IEnumerator RunCapture(string beatName, System.Action onDone)
        {
            yield return capture.CaptureNamedBeat(beatName);
            onDone();
        }

        private static IEnumerator LogCapture(string beatName)
        {
            yield return capture.CaptureNamedBeat(beatName);
            Debug.Log(capture.LastResult.ReasonOrPaths());
        }

        private static IEnumerator RunRecording(string action, System.Action onDone)
        {
            yield return recording.RecordRequestedAction(action);
            onDone();
        }

        private static IEnumerator LogRecording(string action)
        {
            yield return recording.RecordRequestedAction(action);
            if (recording.LastResult != null && recording.LastResult.IsComplete)
            {
                Debug.Log(recording.LastResult.BundlePath);
            }
            else
            {
                Debug.Log(recording.LastResult == null ? "Recording returned no result." : recording.LastResult.Reason);
            }
        }

        private static void EnsureRecording()
        {
            if (recording == null)
            {
                recording = new CombatPlaytestRecording(capture);
            }
        }

        private static void EnsureOpened()
        {
            if (!EditorApplication.isPlaying)
            {
                throw new System.InvalidOperationException("Play Mode must be live before presented Combat can open.");
            }

            if (capture != null && capture.Session != null)
            {
                return;
            }

            CombatEncounter encounter = Object.FindAnyObjectByType<CombatEncounter>();
            if (encounter == null)
            {
                throw new System.InvalidOperationException("Play Mode CombatEncounter was not found.");
            }

            capture = new CombatPlaytestCapture(encounter);
            capture.OpenPresentedRidgeWatch(CombatPlaytestCapture.DefaultSeed);
            recording = new CombatPlaytestRecording(capture);
        }
    }

    internal static class CombatPlaytestCaptureResultCli
    {
        public static string ReasonOrPaths(this CombatPlaytestCaptureResult result)
        {
            if (result == null)
            {
                return "Capture returned no result.";
            }

            if (!result.IsTrusted)
            {
                return result.Reason;
            }

            return result.StillPath + " | " + result.SnapshotPath;
        }
    }
}
