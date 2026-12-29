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
    /// Scripted TC-01 run: real Game View recording driven by Input System events.
    /// </summary>
    public static class CombatPlaytestRecordingEvidence
    {
        private const int CaptureWidth = 1920;
        private const int CaptureHeight = 1080;

        [MenuItem("Tactics/Playtest/Run TAC-104 Evidence Capture")]
        public static void RunFromMenu()
        {
            EditorApplication.delayCall += StartPlayModeCapture;
        }

        public static void Run()
        {
            StartPlayModeCapture();
        }

        private static void StartPlayModeCapture()
        {
            string output = Environment.GetEnvironmentVariable("TAC104_EVIDENCE_DIR");
            if (string.IsNullOrEmpty(output))
            {
                output = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "PlaytestCaptures", "tac-104-evidence"));
            }

            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, "run-log.txt"), "starting evidence capture\n");
            pendingOutput = output;
            Screen.SetResolution(CaptureWidth, CaptureHeight, false);
            PlayModeWindow.SetCustomRenderingResolution((uint)CaptureWidth, (uint)CaptureHeight, "TAC-104");
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = true;
            }

            EditorApplication.update -= WaitForPlayModeThenStart;
            EditorApplication.update += WaitForPlayModeThenStart;
        }

        private static string pendingOutput;

        private static void WaitForPlayModeThenStart()
        {
            if (!EditorApplication.isPlaying)
            {
                return;
            }

            EditorApplication.update -= WaitForPlayModeThenStart;
            string output = pendingOutput;
            GameObject host = new GameObject("Tac104EvidenceHost");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.AddComponent<CombatPlaytestRecordingEvidenceRunner>().Begin(output);
        }
    }

    public sealed class CombatPlaytestRecordingEvidenceRunner : MonoBehaviour
    {
        private string output;
        private CombatPlaytestCapture capture;
        private RecorderGameViewVideoRecorder recorder;
        private bool failed;

        public void Begin(string outputDirectory)
        {
            this.output = outputDirectory;
            this.StartCoroutine(this.Run());
        }

        private IEnumerator Run()
        {
            this.Log("play mode live scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "SampleScene")
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("SampleScene");
                yield return null;
                yield return null;
                this.Log("loaded SampleScene");
            }

            CombatEncounter encounter = null;
            float deadline = Time.realtimeSinceStartup + 10f;
            while (encounter == null && Time.realtimeSinceStartup < deadline)
            {
                encounter = FindAnyObjectByType<CombatEncounter>(FindObjectsInactive.Include);
                yield return null;
            }

            if (encounter == null)
            {
                this.Fail("CombatEncounter was not found.");
                yield break;
            }

            this.capture = new CombatPlaytestCapture(encounter);
            this.capture.OpenPresentedRidgeWatch(CombatPlaytestCapture.DefaultSeed);
            encounter.SetPlaytestOwnsCommands(false);
            yield return this.capture.WaitUntilPartyCanAct();
            yield return this.capture.WaitForFramesAdvancing();
            this.Log("presented ridge_watch ready");

            yield return this.RecordMove();
            if (this.failed)
            {
                yield break;
            }

            yield return this.ApproachUntilAttackIsLegal();
            if (this.failed)
            {
                yield break;
            }

            yield return this.RecordAttack();
            if (this.failed)
            {
                yield break;
            }

            this.Log("evidence capture finished");
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(0);
        }

        private IEnumerator RecordMove()
        {
            CombatEncounterSnapshot snapshot = this.capture.Session.Snapshot();
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            CellCoord destination = this.FindReachableCell(selected.Cell);
            if (destination == CellCoord.None)
            {
                this.Fail("No reachable Move Cell.");
                yield break;
            }

            string folder = Path.Combine(this.output, "combat-move-1");
            Directory.CreateDirectory(folder);
            string clip = Path.Combine(folder, "combat-move-1.webm");
            this.StartRecorder(clip);
            yield return this.WaitUntilRecording();
            yield return this.HoldFrames(12);
            this.WriteSnapshot(folder, "combat-move-1.start.snapshot.json", "combat-move-1", this.capture.Session.Snapshot());

            yield return this.MovePointerToCell(destination);
            CombatEncounterSnapshot moveStart = this.capture.Session.Snapshot();
            yield return this.Click();
            yield return this.WaitUntilSettled(moveStart);
            if (this.failed)
            {
                yield break;
            }

            yield return this.HoldFrames(12);
            this.StopRecorder();
            yield return this.WaitUntilFinalized();
            this.WriteSnapshot(folder, "combat-move-1.settled.snapshot.json", "combat-move-1", this.capture.Session.Snapshot());
            this.Log("move clip " + clip + " exists=" + File.Exists(clip));
        }

        private IEnumerator ApproachUntilAttackIsLegal()
        {
            yield return this.PressCancel();
            for (int step = 0; step < 12; step++)
            {
                yield return this.capture.WaitUntilPartyCanAct();
                CombatEncounterSnapshot snapshot = this.capture.Session.Snapshot();
                CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
                CharacterSnapshot enemy = this.FindNearestEnemy(snapshot, selected.Cell);
                if (enemy == null)
                {
                    this.Fail("No enemy remained for Attack.");
                    yield break;
                }

                int distance = Math.Abs(selected.Cell.x - enemy.Cell.x) + Math.Abs(selected.Cell.z - enemy.Cell.z);
                if (distance <= selected.AttackRange)
                {
                    this.Log("in attack range distance=" + distance);
                    yield break;
                }

                CellCoord destination = CellCoord.None;
                int bestDistance = distance;
                CellCoord[] candidates = new CellCoord[]
                {
                    new CellCoord(selected.Cell.x + 1, selected.Cell.z),
                    new CellCoord(selected.Cell.x - 1, selected.Cell.z),
                    new CellCoord(selected.Cell.x, selected.Cell.z + 1),
                    new CellCoord(selected.Cell.x, selected.Cell.z - 1)
                };
                for (int i = 0; i < candidates.Length; i++)
                {
                    yield return this.MovePointerToCell(candidates[i]);
                    CombatEncounterSnapshot hovered = this.capture.Session.Snapshot();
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

                this.Log("approach step=" + step + " from=" + selected.Cell.x + "," + selected.Cell.z + " to=" + destination.x + "," + destination.z + " distance=" + distance);
                yield return this.MovePointerToCell(destination);
                CombatEncounterSnapshot approachStart = this.capture.Session.Snapshot();
                this.Log("approach hover=" + approachStart.Hover.x + "," + approachStart.Hover.z + " preview=" + approachStart.PreviewSpend);
                yield return this.Click();
                yield return this.WaitUntilSettled(approachStart);
                if (this.failed)
                {
                    yield break;
                }
            }

            this.Fail("Attack never came into range.");
        }

        private IEnumerator RecordAttack()
        {
            yield return this.capture.WaitUntilPartyCanAct();
            CombatLegalAction attack = this.FindLegalAttack(this.capture.Session.Snapshot());
            if (attack == null)
            {
                this.Fail("No legal Attack Ability.");
                yield break;
            }

            yield return this.PressAbility(attack.Index);
            yield return null;
            CombatEncounterSnapshot snapshot = this.capture.Session.Snapshot();
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            CharacterSnapshot enemy = this.FindNearestEnemy(snapshot, selected.Cell);
            CellCoord target = enemy != null ? enemy.Cell : CellCoord.None;
            if (target == CellCoord.None)
            {
                this.Fail("No enemy Cell for Attack.");
                yield break;
            }

            string folder = Path.Combine(this.output, "combat-attack-1");
            Directory.CreateDirectory(folder);
            string clip = Path.Combine(folder, "combat-attack-1.webm");
            this.StartRecorder(clip);
            yield return this.WaitUntilRecording();
            yield return this.HoldFrames(12);
            this.WriteSnapshot(folder, "combat-attack-1.start.snapshot.json", "combat-attack-1", this.capture.Session.Snapshot());

            yield return this.MovePointerToCell(target);
            CombatEncounterSnapshot attackStart = this.capture.Session.Snapshot();
            yield return this.Click();
            yield return this.WaitUntilSettled(attackStart);
            if (this.failed)
            {
                yield break;
            }

            yield return this.HoldFrames(12);
            this.StopRecorder();
            yield return this.WaitUntilFinalized();
            this.WriteSnapshot(folder, "combat-attack-1.settled.snapshot.json", "combat-attack-1", this.capture.Session.Snapshot());
            this.Log("attack clip " + clip + " exists=" + File.Exists(clip));
        }

        private void StartRecorder(string clip)
        {
            this.recorder = new RecorderGameViewVideoRecorder();
            this.recorder.Start(clip);
        }

        private void StopRecorder()
        {
            if (this.recorder != null)
            {
                this.recorder.Stop();
            }
        }

        private IEnumerator HoldFrames(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                yield return null;
            }
        }

        private IEnumerator WaitUntilRecording()
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (this.recorder != null && !this.recorder.IsRecording && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
        }

        private IEnumerator WaitUntilFinalized()
        {
            float deadline = Time.realtimeSinceStartup + 15f;
            while (this.recorder != null && !this.recorder.IsFinalized && Time.realtimeSinceStartup < deadline)
            {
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
                CombatEncounterSnapshot snapshot = this.capture.Session.Snapshot();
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

        private IEnumerator PressCancel()
        {
            Vector2 position = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                InputSystem.AddDevice<Mouse>();
                mouse = Mouse.current;
            }

            MouseState pressed = new MouseState { position = position }.WithButton(MouseButton.Right);
            InputSystem.QueueStateEvent(mouse, pressed);
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            yield return null;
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

        private IEnumerator PressAbility(int index)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                InputSystem.AddDevice<Keyboard>();
                keyboard = Keyboard.current;
            }

            Key key = (Key)((int)Key.Digit1 + index);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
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

        private CellCoord FindReachableCell(CellCoord origin)
        {
            CombatEncounterSnapshot snapshot = this.capture.Session.Snapshot();
            CharacterSnapshot enemy = null;
            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot character = snapshot.Characters[i];
                if (character != null && character.Side == "enemy" && character.IsAlive)
                {
                    enemy = character;
                    break;
                }
            }

            CellCoord best = CellCoord.None;
            int bestDistance = int.MaxValue;
            for (int x = 0; x < 16; x++)
            {
                for (int z = 0; z < 16; z++)
                {
                    CellCoord cell = new CellCoord(x, z);
                    if (cell == origin)
                    {
                        continue;
                    }

                    int dx = Math.Abs(cell.x - origin.x);
                    int dz = Math.Abs(cell.z - origin.z);
                    if (dx + dz != 1)
                    {
                        continue;
                    }

                    int distance = enemy == null ? dx + dz : Math.Abs(cell.x - enemy.Cell.x) + Math.Abs(cell.z - enemy.Cell.z);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = cell;
                    }
                }
            }

            return best;
        }

        private CombatLegalAction FindLegalAttack(CombatEncounterSnapshot snapshot)
        {
            if (snapshot.LegalActions == null)
            {
                return null;
            }

            for (int i = 0; i < snapshot.LegalActions.Count; i++)
            {
                CombatLegalAction action = snapshot.LegalActions[i];
                if (action != null && action.IsLegal && action.TemplateId == Tactics.Runtime.Domain.Combat.InnateAbilities.AttackId)
                {
                    return action;
                }
            }

            return null;
        }

        private CellCoord FindEnemyCell(CombatEncounterSnapshot snapshot)
        {
            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot character = snapshot.Characters[i];
                if (character != null && character.Side == "enemy" && character.IsAlive)
                {
                    return character.Cell;
                }
            }

            return CellCoord.None;
        }

        private void WriteSnapshot(string folder, string fileName, string beat, CombatEncounterSnapshot snapshot)
        {
            File.WriteAllText(Path.Combine(folder, fileName), CombatPlaytestSnapshotFile.ToJson(beat, this.capture.Session.Seed, snapshot));
        }

        private void Log(string line)
        {
            File.AppendAllText(Path.Combine(this.output, "run-log.txt"), line + "\n");
            Debug.Log(line);
        }

        private void Fail(string reason)
        {
            this.failed = true;
            this.Log("FAIL " + reason);
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(1);
        }
    }
}
