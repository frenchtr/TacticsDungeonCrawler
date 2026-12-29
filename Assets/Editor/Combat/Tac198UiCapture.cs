using System.IO;
using UnityEditor;
using UnityEngine;

namespace Tactics.Editor.Combat
{
    /// <summary>
    /// Captures TAC-198 Town, Party, and Combat stills from the real HUD.
    /// Invoke with -executeMethod Tactics.Editor.Combat.Tac198UiCapture.RunFromCli
    /// </summary>
    public static class Tac198UiCapture
    {
        public static void RunFromCli()
        {
            string output = GetArg("-tac198Output") ?? "/tmp/tac198-captures";
            string phase = GetArg("-tac198Phase") ?? "after";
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
                if (started || frames < 8)
                {
                    return;
                }

                started = true;
                var driver = new Tac198CaptureDriver
                {
                    Output = output,
                    Phase = phase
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
