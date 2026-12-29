using System.Collections;
using System.IO;
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Shell;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Tactics.Editor.Combat
{
    /// <summary>
    /// Play Mode driver that captures Town, Party, and Combat stills from the production HUD.
    /// </summary>
    public sealed class Tac198CaptureDriver
    {
        public string Output;
        public string Phase;

        public IEnumerator Run()
        {
            Directory.CreateDirectory(this.Output);
            yield return this.LoadScene();
            int[][] sizes = { new[] { 1280, 720 }, new[] { 1920, 1080 } };
            for (int i = 0; i < sizes.Length; i++)
            {
                int width = sizes[i][0];
                int height = sizes[i][1];
                yield return this.CaptureTown(width, height);
                yield return this.CaptureParty(width, height);
                yield return this.CaptureCombat(width, height);
            }

            EditorApplication.Exit(0);
        }

        private IEnumerator LoadScene()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("SampleScene");
            while (load != null && !load.isDone)
            {
                yield return null;
            }

            for (int i = 0; i < 12; i++)
            {
                yield return null;
            }
        }

        private IEnumerator CaptureTown(int width, int height)
        {
            Tac93RejectedMarkCapture.SetGameViewSize(width, height);
            CombatHud hud = this.FindHud();
            this.Click(hud, "title-start");
            yield return this.WaitFrames(8);
            yield return this.Capture("town", width, height);
        }

        private IEnumerator CaptureParty(int width, int height)
        {
            Tac93RejectedMarkCapture.SetGameViewSize(width, height);
            CombatHud hud = this.FindHud();
            if (!hud.Root.Q("town-screen").ClassListContains("visible"))
            {
                this.Click(hud, "title-start");
                yield return this.WaitFrames(6);
            }

            this.Click(hud, "town-party");
            yield return this.WaitFrames(8);
            yield return this.Capture("party", width, height);
            this.Click(hud, "build-close");
            yield return this.WaitFrames(4);
        }

        private IEnumerator CaptureCombat(int width, int height)
        {
            Tac93RejectedMarkCapture.SetGameViewSize(width, height);
            CombatHud hud = this.FindHud();
            this.Click(hud, "town-embark");
            yield return this.WaitFrames(8);
            VisualElement door = hud.Root.Q("outset-door-0");
            if (door != null)
            {
                using (ClickEvent click = ClickEvent.GetPooled())
                {
                    click.target = door;
                    door.SendEvent(click);
                }
            }

            yield return this.WaitFrames(20);
            yield return this.Capture("combat", width, height);
        }

        private IEnumerator Capture(string screen, int width, int height)
        {
            yield return this.WaitFrames(4);
            string path = Path.Combine(this.Output, this.Phase + "-" + screen + "-" + width + "x" + height + ".png");
            ScreenCapture.CaptureScreenshot(path);
            yield return this.WaitFrames(4);
        }

        private CombatHud FindHud()
        {
            CombatHud hud = Object.FindAnyObjectByType<CombatHud>();
            if (hud == null || hud.Root == null)
            {
                throw new System.InvalidOperationException("SampleScene is missing CombatHud.");
            }

            return hud;
        }

        private void Click(CombatHud hud, string buttonName)
        {
            Button button = hud.Root.Q<Button>(buttonName);
            if (button == null)
            {
                throw new System.InvalidOperationException("Missing button " + buttonName);
            }

            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        private IEnumerator WaitFrames(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                yield return null;
            }
        }
    }
}
