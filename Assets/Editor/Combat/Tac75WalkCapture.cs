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

            session.Submit(CombatCommand.Hover(destination));
            yield return this.ClickConfirm();
            AssertMoveStarted(session);

            int capturedMid = 0;
            int frameIndex = 0;
            string framesDir = Path.Combine(this.Output, this.Phase + "-frames");
            Directory.CreateDirectory(framesDir);
            float walkDeadline = Time.realtimeSinceStartup + 4f;
            while (session.IsBusy && Time.realtimeSinceStartup < walkDeadline)
            {
                yield return this.CaptureStillTo(Path.Combine(framesDir, "frame-" + frameIndex.ToString("D3") + ".png"));
                frameIndex++;
                CharacterView view = FindView(walker.Uid);
                if (view != null && capturedMid < 3 && frameIndex % 2 == 0)
                {
                    yield return this.CaptureStill("mid-" + capturedMid, log);
                    capturedMid++;
                }

                yield return null;
            }

            log.Add("frames=" + frameIndex);

            yield return this.CaptureStill("arrived", log);

            session.Submit(CombatCommand.Hover(FindLongMove(session, session.Selected, 2)));
            yield return this.ClickConfirm();
            yield return null;
            yield return null;
            this.PressEscape();
            yield return null;
            yield return this.CaptureStill("paused", log);
            yield return null;
            yield return this.CaptureStill("paused-later", log);
            this.PressEscape();
            deadline = Time.realtimeSinceStartup + 4f;
            while (session.IsBusy && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            yield return this.CaptureStill("resumed", log);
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

        private IEnumerator ClickConfirm()
        {
            Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            var state = new MouseState { position = mouse.position.ReadValue(), buttons = 1 };
            InputSystem.QueueStateEvent(mouse, state);
            InputSystem.Update();
            yield return null;
            state.buttons = 0;
            InputSystem.QueueStateEvent(mouse, state);
            InputSystem.Update();
            yield return null;
        }

        private void PressEscape()
        {
            Keyboard keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            InputSystem.Update();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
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

        private static void AssertMoveStarted(CombatSession session)
        {
            if (!session.IsBusy)
            {
                throw new System.InvalidOperationException("Party Move did not start a walk.");
            }
        }
    }
}
