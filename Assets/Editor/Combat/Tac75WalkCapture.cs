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
            CellCoord rejectCell = FindAlternateMove(session, walker.Uid, destination);
            log.Add("walker=" + walker.Uid);
            log.Add("destination=" + destination.x + "," + destination.z);
            log.Add("rejectCell=" + rejectCell.x + "," + rejectCell.z);
            yield return this.CaptureStill("start", log);

            yield return this.ClickCell(destination);
            if (!session.IsBusy)
            {
                session.Submit(CombatCommand.Hover(destination));
                session.Submit(CombatCommand.Confirm());
            }

            AssertMoveStarted(session);
            int walkAp = walker.Ap;
            int busyRejected = 0;
            session.BusyRejected += () => busyRejected++;

            int frameIndex = 0;
            string framesDir = Path.Combine(this.Output, this.Phase + "-frames");
            Directory.CreateDirectory(framesDir);
            float walkDeadline = Time.realtimeSinceStartup + 8f;
            bool capturedRejectClick = false;
            CharacterView walkView = FindView(walker.Uid);
            while (session.IsBusy && Time.realtimeSinceStartup < walkDeadline)
            {
                yield return this.CaptureStillTo(Path.Combine(framesDir, "frame-" + frameIndex.ToString("D3") + ".png"));
                frameIndex++;
                if (!capturedRejectClick
                    && walkView != null
                    && IsBetweenCellCenters(walkView.transform.position))
                {
                    int rejectedBefore = busyRejected;
                    yield return this.ClickCell(rejectCell);
                    yield return null;
                    yield return null;
                    log.Add("busyClickRejectedBefore=" + rejectedBefore);
                    log.Add("busyClickRejectedAfter=" + busyRejected);
                    string flash = session.FlashText ?? "";
                    log.Add("busyClickFlash=" + flash);
                    if (busyRejected > rejectedBefore)
                    {
                        log.Add("busyClickReason=BusyRejected " + busyRejected + " flash=" + flash);
                    }
                    else
                    {
                        log.Add("busyClickReason=Cell click went through Input System and Tick while the walk was busy. Hover moved to "
                            + session.Hover.x + "," + session.Hover.z
                            + ". Tick returned because the player was locked, so Confirm was not submitted and BusyRejected stayed "
                            + busyRejected + ".");
                    }

                    log.Add("busyClickHover=" + session.Hover.x + "," + session.Hover.z);
                    this.LogWalkerState(session, walker.Uid, "busy-click", log);
                    if (!session.isWalking || walkView == null || !IsBetweenCellCenters(walkView.transform.position))
                    {
                        throw new System.InvalidOperationException("Busy Cell click did not leave Nyx mid-walk between Cell centers.");
                    }

                    if (walker.Cell != destination || walker.Ap != walkAp)
                    {
                        throw new System.InvalidOperationException("Busy Cell click started a second walk or spent AP.");
                    }

                    float previousTimeScale = Time.timeScale;
                    Time.timeScale = 0f;
                    Vector3 clickView = walkView.transform.position;
                    log.Add("busyClickTimeScale=" + Time.timeScale);
                    log.Add("busyClickView=" + clickView.x.ToString("0.00") + "," + clickView.z.ToString("0.00"));
                    yield return this.CaptureStill("busy-click", log);
                    if (!session.isWalking
                        || Time.timeScale != 0f
                        || !IsBetweenCellCenters(walkView.transform.position)
                        || Vector3.Distance(walkView.transform.position, clickView) > 0.001f)
                    {
                        Time.timeScale = previousTimeScale;
                        throw new System.InvalidOperationException("Busy-click still was not captured while Nyx was frozen between Cell centers.");
                    }

                    Time.timeScale = previousTimeScale;
                    capturedRejectClick = true;
                }
            }

            if (!capturedRejectClick)
            {
                throw new System.InvalidOperationException("Walk never reached a mid-step Cell click.");
            }

            log.Add("frames=" + frameIndex);
            this.CopyMidStills(framesDir, frameIndex, log);

            yield return this.CaptureStill("arrived", log);
            this.LogWalkerState(session, walker.Uid, "arrived", log);
            if (walker.Cell != destination || walker.Ap != walkAp || session.IsBusy)
            {
                throw new System.InvalidOperationException("Busy Cell click queued a second walk after the first walk settled.");
            }

            yield return this.MoveMouseOffBoard();
            yield return this.CaptureStill("busy-click-settled", log);
            this.LogWalkerState(session, walker.Uid, "busy-click-settled", log);
            yield return this.CaptureSettleGif(log);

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
            Tac93RejectedMarkCapture.SetGameViewSize(1920, 1080);
            yield return null;
            yield return null;
            yield return this.CaptureStill("hud", log);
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

        private IEnumerator MoveMouseOffBoard()
        {
            Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            mouse.MakeCurrent();
            var state = new MouseState { position = new Vector2(8f, 8f) };
            InputSystem.QueueStateEvent(mouse, state);
            InputSystem.Update();
            yield return null;
            yield return null;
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

        private IEnumerator CaptureSettleGif(List<string> log)
        {
            string framesDir = Path.Combine(this.Output, this.Phase + "-busy-click-settled-frames");
            Directory.CreateDirectory(framesDir);
            for (int i = 0; i < 6; i++)
            {
                yield return this.CaptureStillTo(Path.Combine(framesDir, "frame-" + i.ToString("D3") + ".png"));
            }

            log.Add("busy-click-settled-frames=" + framesDir);
        }

        private static CellCoord FindAlternateMove(CombatSession session, int uid, CellCoord avoid)
        {
            foreach (KeyValuePair<CellCoord, int> reachable in session.Grid.Reachable(uid))
            {
                if (reachable.Value > 0 && reachable.Key != avoid)
                {
                    return reachable.Key;
                }
            }

            throw new System.InvalidOperationException("No alternate Cell for the busy click.");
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
