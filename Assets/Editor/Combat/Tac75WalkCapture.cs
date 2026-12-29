using System.Collections;
using System.Collections.Generic;
using System.IO;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Shell;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Editor.Combat
{
    /// <summary>
    /// Captures TAC-75 before/after Combat walks from SampleScene with the real HUD.
    /// Invoke with -executeMethod Tactics.Editor.Combat.Tac75WalkCapture.RunFromCli
    /// </summary>
    public static class Tac75WalkCapture
    {
        public static void RunFromCli()
        {
            string output = GetArg("-tac75Output") ?? "/tmp/tac75-captures";
            string phase = GetArg("-tac75Phase") ?? "after";
            Directory.CreateDirectory(output);
            int frames = 0;
            bool started = false;
            EditorApplication.update += () =>
            {
                if (!EditorApplication.isPlaying)
                {
                    EditorApplication.EnterPlaymode();
                    return;
                }

                frames++;
                if (frames == 2)
                {
                    Tac93RejectedMarkCapture.SetGameViewSize(1920, 1080);
                }

                if (started || frames < 8)
                {
                    return;
                }

                started = true;
                var driver = new Tac75WalkCaptureDriver
                {
                    Output = output,
                    Phase = phase
                };
                var stack = new Stack<IEnumerator>();
                stack.Push(driver.Run());
                EditorApplication.update += () =>
                {
                    try
                    {
                        while (stack.Count > 0)
                        {
                            IEnumerator current = stack.Peek();
                            if (!current.MoveNext())
                            {
                                stack.Pop();
                                continue;
                            }

                            if (current.Current is IEnumerator nested)
                            {
                                stack.Push(nested);
                            }

                            return;
                        }

                        EditorApplication.Exit(0);
                    }
                    catch (System.Exception exception)
                    {
                        Debug.LogException(exception);
                        EditorApplication.Exit(1);
                    }
                };
            };
        }

        private static string GetArg(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name)
                {
                    return args[i + 1];
                }
            }

            return null;
        }
    }

    public sealed class Tac75WalkCaptureDriver
    {
        public string Output;
        public string Phase;

        public IEnumerator Run()
        {
            Directory.CreateDirectory(this.Output);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Time.captureDeltaTime = 1f / 30f;
            var log = new List<string>();
            log.Add("phase=" + this.Phase);
            log.Add("resolution=1920x1080");
            log.Add("platform=" + SystemInfo.operatingSystem);
            yield return this.LoadCombatScene();
            CombatEncounter encounter = Object.FindAnyObjectByType<CombatEncounter>();
            if (encounter == null)
            {
                throw new System.InvalidOperationException("SampleScene is missing CombatEncounter.");
            }

            encounter.Hud.HideAllShellScreens();
            GameCatalog catalog = encounter.CatalogAsset.Create();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            var session = new CombatSession(
                CatalogFind.Encounter(catalog, "ridge_watch"),
                new CombatRules(),
                0f,
                catalog,
                new CombatRandom((minInclusive, maxExclusive) => minInclusive),
                party);
            session.Build();
            encounter.Begin(catalog, party, session);

            float deadline = Time.realtimeSinceStartup + 8f;
            while ((!session.isReady || session.Selected <= 0 || session.CurrentSide != "party") && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            for (int i = 0; i < 12; i++)
            {
                yield return null;
            }

            Character walker = session.Characters[session.Selected];
            CellCoord destination = FindLongMove(session, walker.Uid, 3);
            log.Add("walker=" + walker.Uid);
            log.Add("destination=" + destination.x + "," + destination.z);
            yield return this.CaptureStill("start", log);

            yield return this.ClickCell(destination);
            if (!session.IsBusy)
            {
                session.Submit(CombatCommand.Hover(destination));
                session.Submit(CombatCommand.Confirm());
            }

            AssertMoveStarted(session);

            int frameIndex = 0;
            string framesDir = Path.Combine(this.Output, this.Phase + "-frames");
            Directory.CreateDirectory(framesDir);
            float walkDeadline = Time.realtimeSinceStartup + 8f;
            while (session.IsBusy && Time.realtimeSinceStartup < walkDeadline)
            {
                yield return this.CaptureStillTo(Path.Combine(framesDir, "frame-" + frameIndex.ToString("D3") + ".png"));
                frameIndex++;
            }

            log.Add("frames=" + frameIndex);
            this.CopyMidStills(framesDir, frameIndex, log);

            yield return this.CaptureStill("arrived", log);
            this.LogWalkerState(session, walker.Uid, "arrived", log);

            CellCoord pauseDestination = FindLongMove(session, session.Selected, 3);
            log.Add("pauseDestination=" + pauseDestination.x + "," + pauseDestination.z);
            yield return this.ClickCell(pauseDestination);
            if (!session.IsBusy)
            {
                session.Submit(CombatCommand.Hover(pauseDestination));
                session.Submit(CombatCommand.Confirm());
            }

            AssertMoveStarted(session);
            CharacterView pauseView = FindView(walker.Uid);
            if (pauseView == null)
            {
                throw new System.InvalidOperationException("Pause walk is missing the Character view.");
            }

            float betweenDeadline = Time.realtimeSinceStartup + 4f;
            while (session.IsBusy && !IsBetweenCellCenters(pauseView.transform.position) && Time.realtimeSinceStartup < betweenDeadline)
            {
                yield return null;
            }

            if (!session.IsBusy || !IsBetweenCellCenters(pauseView.transform.position))
            {
                throw new System.InvalidOperationException("Escape did not land while the Character was between Cell centers.");
            }

            yield return this.PressEscape(encounter);
            this.LogWalkerState(session, walker.Uid, "afterPause", log);
            log.Add("pausedTimeScale=" + Time.timeScale);
            if (Time.timeScale != 0f || !session.IsBusy || !IsBetweenCellCenters(pauseView.transform.position))
            {
                throw new System.InvalidOperationException("Pause did not freeze the walk between Cell centers.");
            }

            Vector3 pausedPosition = pauseView.transform.position;
            log.Add("pausedView=" + pausedPosition.x.ToString("0.00") + "," + pausedPosition.z.ToString("0.00"));
            yield return this.CaptureStill("paused", log);
            yield return null;
            yield return null;
            if (Vector3.Distance(pauseView.transform.position, pausedPosition) > 0.001f)
            {
                throw new System.InvalidOperationException("Paused walk moved between paused stills.");
            }

            yield return this.CaptureStill("paused-later", log);
            yield return this.PressEscape(encounter);
            log.Add("resumedTimeScale=" + Time.timeScale);
            float resumeDeadline = Time.realtimeSinceStartup + 4f;
            while (session.IsBusy
                && Vector3.Distance(pauseView.transform.position, pausedPosition) < 0.04f
                && Time.realtimeSinceStartup < resumeDeadline)
            {
                yield return null;
            }

            if (!session.IsBusy || Vector3.Distance(pauseView.transform.position, pausedPosition) < 0.04f)
            {
                throw new System.InvalidOperationException("Resumed walk did not continue from the paused position.");
            }

            yield return this.CaptureStill("resumed-mid", log);
            this.LogWalkerState(session, walker.Uid, "resumed-mid", log);
            deadline = Time.realtimeSinceStartup + 8f;
            while (session.IsBusy && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            yield return this.CaptureStill("resumed", log);
            this.LogWalkerState(session, walker.Uid, "resumed", log);
            Tac93RejectedMarkCapture.SetGameViewSize(1280, 720);
            yield return null;
            yield return null;
            yield return this.CaptureStill("hud-1280", log);
            File.WriteAllLines(Path.Combine(this.Output, this.Phase + "-run-log.txt"), log.ToArray());
        }

        private IEnumerator LoadCombatScene()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("SampleScene");
            while (load != null && !load.isDone)
            {
                yield return null;
            }

            for (int i = 0; i < 8; i++)
            {
                yield return null;
            }
        }

        private IEnumerator CaptureStill(string name, List<string> log)
        {
            string path = Path.Combine(this.Output, this.Phase + "-" + name + ".png");
            yield return this.CaptureStillTo(path);
            log.Add(name + "=" + path);
        }

        private IEnumerator CaptureStillTo(string path)
        {
            yield return new WaitForEndOfFrame();
            Texture2D still = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(path, still.EncodeToPNG());
            Object.Destroy(still);
        }

        private IEnumerator ClickCell(CellCoord cell)
        {
            Camera camera = Camera.main ?? Object.FindAnyObjectByType<Camera>();
            if (camera == null)
            {
                throw new System.InvalidOperationException("Combat camera is missing.");
            }

            Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            mouse.MakeCurrent();
            Vector3 screen = camera.WorldToScreenPoint(GridWorld.ToWorld(cell));
            var state = new MouseState { position = new Vector2(screen.x, screen.y) };
            InputSystem.QueueStateEvent(mouse, state);
            InputSystem.Update();
            yield return null;
            state.buttons = 1;
            InputSystem.QueueStateEvent(mouse, state);
            InputSystem.Update();
            yield return null;
            state.buttons = 0;
            InputSystem.QueueStateEvent(mouse, state);
            InputSystem.Update();
            yield return null;
        }

        private IEnumerator PressEscape(CombatEncounter encounter)
        {
            Keyboard keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            InputSystem.Update();
            this.TickEncounter(encounter);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
            yield return null;
            yield return null;
        }

        private void TickEncounter(CombatEncounter encounter)
        {
            System.Reflection.FieldInfo field = typeof(CombatEncounter).GetField(
                "fight",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            CombatFight fight = field != null ? field.GetValue(encounter) as CombatFight : null;
            if (fight == null)
            {
                throw new System.InvalidOperationException("Combat Encounter has no fight to tick.");
            }

            fight.Tick();
        }

        private void CopyMidStills(string framesDir, int frameCount, List<string> log)
        {
            if (frameCount <= 0)
            {
                return;
            }

            int[] indexes = { frameCount / 4, frameCount / 2, (frameCount * 3) / 4 };
            for (int i = 0; i < indexes.Length; i++)
            {
                int index = indexes[i];
                if (index < 0)
                {
                    index = 0;
                }

                if (index >= frameCount)
                {
                    index = frameCount - 1;
                }

                string source = Path.Combine(framesDir, "frame-" + index.ToString("D3") + ".png");
                string dest = Path.Combine(this.Output, this.Phase + "-mid-" + i + ".png");
                if (File.Exists(source))
                {
                    File.Copy(source, dest, true);
                    log.Add("mid-" + i + "=" + dest);
                }
            }
        }

        private static CellCoord FindLongMove(CombatSession session, int uid, int minLength)
        {
            foreach (KeyValuePair<CellCoord, int> reachable in session.Grid.Reachable(uid))
            {
                List<CellCoord> path = session.Grid.PathCells(uid, reachable.Key);
                if (path.Count >= minLength)
                {
                    return reachable.Key;
                }
            }

            throw new System.InvalidOperationException("No walk of length " + minLength + ".");
        }

        private static CharacterView FindView(int uid)
        {
            CharacterView[] views = Object.FindObjectsByType<CharacterView>();
            for (int i = 0; i < views.Length; i++)
            {
                if (views[i] != null && views[i].CharacterId == uid)
                {
                    return views[i];
                }
            }

            return null;
        }

        private void LogWalkerState(CombatSession session, int uid, string label, List<string> log)
        {
            Character walker = session.Characters[uid];
            CharacterView view = FindView(uid);
            Vector3 position = view != null ? view.transform.position : Vector3.zero;
            string line = label
                + " ap=" + walker.Ap
                + " cell=" + walker.Cell.x + "," + walker.Cell.z
                + " busy=" + session.IsBusy
                + " walking=" + session.isWalking
                + " view=" + position.x.ToString("0.00") + "," + position.z.ToString("0.00")
                + " hover=" + session.Hover.x + "," + session.Hover.z;
            log.Add(line);
            Debug.Log("TAC75DIAG " + line);
        }

        private static bool IsBetweenCellCenters(Vector3 position)
        {
            CellCoord nearest = GridWorld.FromWorld(position);
            Vector3 center = GridWorld.ToWorld(nearest);
            Vector3 flat = position;
            flat.y = center.y;
            return Vector3.Distance(flat, center) > 0.08f;
        }

        private static void AssertMoveStarted(CombatSession session)
        {
            if (!session.IsBusy)
            {
                throw new System.InvalidOperationException("Party Move did not start a walk.");
            }
        }
    }
}
