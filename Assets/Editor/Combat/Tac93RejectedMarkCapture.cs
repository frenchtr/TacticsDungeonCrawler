using System.IO;
using UnityEditor;
using UnityEngine;

namespace Tactics.Editor.Combat
{
    /// <summary>
    /// Captures TAC-93 before/after Game View stills from the real Combat HUD.
    /// Invoke with -executeMethod Tactics.Editor.Combat.Tac93RejectedMarkCapture.RunFromCli
    /// </summary>
    public static class Tac93RejectedMarkCapture
    {
        public static void RunFromCli()
        {
            string output = GetArg("-tac93Output") ?? "/tmp/tac93-captures";
            string phase = GetArg("-tac93Phase") ?? "after";
            bool assertMarks = GetArg("-tac93AssertMarks") != "0";
            Directory.CreateDirectory(output);
            Random.InitState(93);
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
                    SetGameViewSize(1920, 1080);
                }

                if (started || frames < 8)
                {
                    return;
                }

                started = true;
                var driver = new Tac93CaptureDriver
                {
                    Output = output,
                    Phase = phase,
                    AssertMarks = assertMarks && phase == "after"
                };
                var stack = new System.Collections.Generic.Stack<System.Collections.IEnumerator>();
                stack.Push(driver.Run());
                EditorApplication.update += () =>
                {
                    try
                    {
                        while (stack.Count > 0)
                        {
                            System.Collections.IEnumerator current = stack.Peek();
                            if (!current.MoveNext())
                            {
                                stack.Pop();
                                continue;
                            }

                            if (current.Current is System.Collections.IEnumerator nested)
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

        [MenuItem("Tactics/Capture TAC-93 Rejected Marks")]
        public static void RunFromMenu()
        {
            RunFromCli();
        }

        public static void SetGameViewSize(int width, int height)
        {
            System.Type playModeWindow = typeof(EditorWindow).Assembly.GetType("UnityEditor.PlayModeWindow");
            if (playModeWindow != null)
            {
                var method = playModeWindow.GetMethod(
                    "SetCustomRenderingResolution",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (method != null)
                {
                    method.Invoke(null, new object[] { (uint)width, (uint)height, "TAC-93" });
                    return;
                }
            }

            System.Type gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (gameViewType != null)
            {
                EditorWindow gameView = EditorWindow.GetWindow(gameViewType);
                gameView.Show();
                gameView.Focus();
            }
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
}
