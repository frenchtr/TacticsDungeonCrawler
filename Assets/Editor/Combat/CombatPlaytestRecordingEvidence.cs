using System;
using System.Collections;
using System.IO;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Presentation.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Tactics.Editor.Combat
{
    /// <summary>
    /// Scripted TC-01 run through the product recording menu and CLI, driven by Input System events.
    /// </summary>
    public static class CombatPlaytestRecordingEvidence
    {
        private const int CaptureWidth = 1920;
        private const int CaptureHeight = 1080;

        [MenuItem("Tactics/Playtest/Run TAC-104 Evidence Capture")]
        public static void RunFromMenu()
        {
            EditorApplication.update -= WaitForPlayModeThenStart;
            EditorApplication.update += WaitForPlayModeThenStart;
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = true;
            }
        }

        public static void Run()
        {
            RunFromMenu();
        }

        private static void WaitForPlayModeThenStart()
        {
            if (!EditorApplication.isPlaying)
            {
                return;
            }

            EditorApplication.update -= WaitForPlayModeThenStart;
            string output = Environment.GetEnvironmentVariable("TAC104_EVIDENCE_DIR");
            if (string.IsNullOrEmpty(output))
            {
                output = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "PlaytestCaptures", "tac-104-evidence"));
            }

            Directory.CreateDirectory(output);
            Screen.SetResolution(CaptureWidth, CaptureHeight, false);
            PlayModeWindow.SetCustomRenderingResolution((uint)CaptureWidth, (uint)CaptureHeight, "TAC-104");
            GameObject host = new GameObject("Tac104EvidenceHost");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.AddComponent<CombatPlaytestRecordingEvidenceRunner>().Begin(output);
        }
    }

    public sealed class CombatPlaytestRecordingEvidenceRunner : MonoBehaviour
    {
        private string output;
        private CombatEncounter encounter;

        public void Begin(string outputDirectory)
        {
            this.output = outputDirectory;
            this.StartCoroutine(this.Run());
        }

        private IEnumerator Run()
        {
            string sha = Environment.GetEnvironmentVariable("TAC104_SOURCE_SHA") ?? "unknown";
            this.WriteLog("sourceSha=" + sha);
            this.WriteLog("resolution=1920x1080");
            this.WriteLog("platform=" + SystemInfo.operatingSystem);
            this.WriteLog("unity=" + UnityEngine.Application.unityVersion);

            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "SampleScene")
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("SampleScene");
                yield return null;
                yield return null;
            }

            float deadline = Time.realtimeSinceStartup + 10f;
            while (this.encounter == null && Time.realtimeSinceStartup < deadline)
            {
                this.encounter = FindAnyObjectByType<CombatEncounter>(FindObjectsInactive.Include);
                yield return null;
            }

            if (this.encounter == null)
            {
                this.Fail("CombatEncounter was not found.");
                yield break;
            }

            CombatPlaytestCaptureMenu.OpenPresentedRidgeWatch();
            this.encounter.SetPlaytestOwnsCommands(false);
            yield return this.WaitUntilPartyCanAct();
            int startFrame = Time.frameCount;
            float frameDeadline = Time.realtimeSinceStartup + 5f;
            while (Time.frameCount == startFrame && Time.realtimeSinceStartup < frameDeadline)
            {
                yield return null;
            }

            this.WriteLog("presented ridge_watch ready frames=" + Time.frameCount);

            yield return this.RecordProductMove();
            yield return this.DrivePointerTowardEnemy();
            CombatPlaytestSession session = CombatPlaytestCaptureMenu.CurrentSession;
            if (session != null)
            {
                session.EndTurn();
            }

            yield return this.WaitUntilPartyCanAct();
            yield return this.RecordProductAttack();
            this.CopyProductBundles();
            this.WriteLog("evidence capture finished");
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(0);
        }

        private IEnumerator RecordProductMove()
        {
            System.Threading.Tasks.Task<string> task = CombatPlaytestCaptureMenu.RecordCombatMove();
            while (!task.IsCompleted)
            {
                yield return null;
            }

            this.WriteLog("record_move " + task.Result);
            if (task.IsFaulted || string.IsNullOrEmpty(task.Result) || !Directory.Exists(task.Result))
            {
                this.Fail("Product Move recording failed.");
            }
        }

        private IEnumerator RecordProductAttack()
        {
            System.Threading.Tasks.Task<string> task = CombatPlaytestCaptureMenu.RecordCombatAttack();
            while (!task.IsCompleted)
            {
                yield return null;
            }

            this.WriteLog("record_attack " + task.Result);
            if (task.IsFaulted || string.IsNullOrEmpty(task.Result) || !Directory.Exists(task.Result))
            {
                this.Fail("Product Attack recording failed.");
            }
        }

        private IEnumerator DrivePointerTowardEnemy()
        {
            yield return this.WaitUntilPartyCanAct();
            CombatEncounterSnapshot snapshot = this.Snapshot();
            if (snapshot == null)
            {
                yield break;
            }

            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            CharacterSnapshot enemy = selected == null ? null : this.FindNearestEnemy(snapshot, selected.Cell);
            if (enemy != null)
            {
                yield return this.MovePointerToCell(enemy.Cell);
                this.WriteLog("input system pointer moved toward enemy " + enemy.Uid);
            }
        }

        private IEnumerator ApproachUntilAttackIsLegal()
        {
            this.encounter.SetPlaytestOwnsCommands(false);
            for (int step = 0; step < 12; step++)
            {
                yield return this.WaitUntilPartyCanAct();
                CombatEncounterSnapshot snapshot = this.Snapshot();
                CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
                CharacterSnapshot enemy = this.FindNearestEnemy(snapshot, selected.Cell);
                int distance = Math.Abs(selected.Cell.x - enemy.Cell.x) + Math.Abs(selected.Cell.z - enemy.Cell.z);
                if (distance <= selected.AttackRange)
                {
                    this.WriteLog("in attack range distance=" + distance);
                    yield break;
                }

                CellCoord destination = CellCoord.None;
                int bestDistance = distance;
                CellCoord[] candidates =
                {
                    new CellCoord(selected.Cell.x + 1, selected.Cell.z),
                    new CellCoord(selected.Cell.x - 1, selected.Cell.z),
                    new CellCoord(selected.Cell.x, selected.Cell.z + 1),
                    new CellCoord(selected.Cell.x, selected.Cell.z - 1)
                };
                for (int i = 0; i < candidates.Length; i++)
                {
                    yield return this.MovePointerToCell(candidates[i]);
                    CombatEncounterSnapshot hovered = this.Snapshot();
                    int candidateDistance = Math.Abs(candidates[i].x - enemy.Cell.x) + Math.Abs(candidates[i].z - enemy.Cell.z);
                    if (hovered.PreviewSpend > 0 && candidateDistance < bestDistance)
                    {
                        bestDistance = candidateDistance;
                        destination = candidates[i];
                    }
                }

                if (destination == CellCoord.None)
                {
                    this.Fail("Could not approach the enemy.");
                    yield break;
                }

                yield return this.MovePointerToCell(destination);
                CombatEncounterSnapshot start = this.Snapshot();
                yield return this.Click();
                yield return this.WaitUntilSettled(start);
            }
        }

        private void CopyProductBundles()
        {
            string root = CombatPlaytestRecording.DefaultRecordingDirectory();
            if (!Directory.Exists(root))
            {
                this.Fail("Product recording directory is missing.");
                return;
            }

            string[] folders = Directory.GetDirectories(root);
            for (int i = 0; i < folders.Length; i++)
            {
                string beat = Path.GetFileName(folders[i]);
                string destination = Path.Combine(this.output, beat);
                Directory.CreateDirectory(destination);
                string[] files = Directory.GetFiles(folders[i]);
                for (int f = 0; f < files.Length; f++)
                {
                    File.Copy(files[f], Path.Combine(destination, Path.GetFileName(files[f])), true);
                }

                this.WriteLog("copied " + beat + " files=" + files.Length);
            }
        }

        private IEnumerator WaitUntilPartyCanAct()
        {
            float deadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < deadline)
            {
                CombatEncounterSnapshot snapshot = this.Snapshot();
                if (snapshot != null && snapshot.CanActSelected && !snapshot.IsBusy && snapshot.CurrentSide == "party")
                {
                    yield break;
                }

                yield return null;
            }
        }

        private IEnumerator WaitUntilSettled(CombatEncounterSnapshot start)
        {
            float deadline = Time.realtimeSinceStartup + 15f;
            bool sawBusy = start.IsBusy;
            bool sawChange = false;
            while (Time.realtimeSinceStartup < deadline)
            {
                CombatEncounterSnapshot snapshot = this.Snapshot();
                if (snapshot.IsBusy)
                {
                    sawBusy = true;
                }

                if (this.HasBoardChanged(start, snapshot))
                {
                    sawChange = true;
                }

                if (snapshot.IsOver || ((sawBusy || sawChange) && !snapshot.IsBusy))
                {
                    yield break;
                }

                yield return null;
            }

            this.Fail("Action did not settle after Input System Confirm.");
        }

        private IEnumerator MovePointerToCell(CellCoord cell)
        {
            Camera cam = Camera.main;
            Vector3 world = GridWorld.ToWorld(cell, 0.5f);
            Vector3 screen = cam != null ? cam.WorldToScreenPoint(world) : new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
            this.QueueMouse(screen, false);
            yield return null;
            yield return null;
            yield return null;
        }

        private IEnumerator Click()
        {
            Vector2 position = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
            this.QueueMouse(position, true);
            yield return null;
            yield return null;
            this.QueueMouse(position, false);
            yield return null;
        }

        private void QueueMouse(Vector2 position, bool pressed)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                InputSystem.AddDevice<Mouse>();
                mouse = Mouse.current;
            }

            MouseState state = new MouseState { position = position };
            if (pressed)
            {
                state = state.WithButton(MouseButton.Left);
            }

            InputSystem.QueueStateEvent(mouse, state);
        }

        private CombatEncounterSnapshot Snapshot()
        {
            CombatPlaytestSession session = CombatPlaytestCaptureMenu.CurrentSession;
            return session == null ? null : session.Snapshot();
        }

        private bool HasBoardChanged(CombatEncounterSnapshot start, CombatEncounterSnapshot current)
        {
            if (start.Characters.Count != current.Characters.Count)
            {
                return true;
            }

            for (int i = 0; i < start.Characters.Count; i++)
            {
                CharacterSnapshot before = start.Characters[i];
                CharacterSnapshot after = current.Character(before.Uid);
                if (after == null || after.Cell != before.Cell || after.Health != before.Health || after.Ap != before.Ap)
                {
                    return true;
                }
            }

            return false;
        }

        private CharacterSnapshot FindNearestEnemy(CombatEncounterSnapshot snapshot, CellCoord origin)
        {
            CharacterSnapshot best = null;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot character = snapshot.Characters[i];
                if (character == null || character.Side != "enemy" || !character.IsAlive)
                {
                    continue;
                }

                int distance = Math.Abs(character.Cell.x - origin.x) + Math.Abs(character.Cell.z - origin.z);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = character;
                }
            }

            return best;
        }

        private void WriteLog(string line)
        {
            string path = Path.Combine(this.output, "run-log.txt");
            if (!File.Exists(path))
            {
                File.WriteAllText(path, line + "\n");
            }
            else
            {
                File.AppendAllText(path, line + "\n");
            }

            Debug.Log(line);
        }

        private void Fail(string reason)
        {
            this.WriteLog("FAIL " + reason);
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(1);
        }
    }
}
