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
