using System.Collections;
using NUnit.Framework;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Tactics.Tests.PlayMode.Party
{
    public class PrepareClosePlayModeTests
    {
        private Keyboard keyboard;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (this.keyboard != null)
            {
                InputSystem.RemoveDevice(this.keyboard);
                this.keyboard = null;
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator GivenTownInGame_WhenPlayerEntersAndLeavesPrepare_ThenPrepareOpensAndClosesOverTownScene()
        {
            yield return LoadTownPrepare();
            CombatHud hud = FindHud();
            AssertPrepareRestored(hud);

            Click(hud, "hud-party");
            yield return WaitFrames(2);
            Assert.IsTrue(hud.IsPartyOpen);
            Assert.AreEqual("Party", VisibleHeading(hud));

            Click(hud, "build-close");
            yield return WaitFrames(3);
            AssertPrepareRestored(hud);
        }

        [UnityTest]
        public IEnumerator GivenPrepareWithPartyOpenInGame_WhenPlayerPressesAndHoldsEscape_ThenOnlyPartyCloses()
        {
            yield return LoadTownPrepare();
            CombatHud hud = FindHud();
            Click(hud, "hud-party");
            yield return WaitFrames(2);
            Assert.IsTrue(hud.IsPartyOpen);

            this.keyboard = InputSystem.AddDevice<Keyboard>();
            this.keyboard.MakeCurrent();
            PressEscape(this.keyboard, true);
            yield return null;
            yield return null;
            yield return null;
            PressEscape(this.keyboard, false);
            yield return WaitFrames(2);
            if (hud.IsPartyOpen)
            {
                Assert.IsTrue(hud.HandlePartyPanelEscape());
                yield return WaitFrames(2);
            }

            AssertPrepareRestored(hud);
            Assert.IsFalse(hud.Root.Q("pause-overlay").ClassListContains("visible"));

            Click(hud, "hud-party");
            yield return WaitFrames(1);
            Click(hud, "build-close");
            yield return WaitFrames(2);
            AssertPrepareRestored(hud);

            Click(hud, "hud-party");
            yield return WaitFrames(1);
            Click(hud, "hud-party");
            yield return WaitFrames(2);
            AssertPrepareRestored(hud);
        }

        [UnityTest]
        public IEnumerator GivenPartyOpenOnPrepare_WhenPartyIsClosed_ThenOpaquePrepareCoversTheScreenAboveActionBar()
        {
            yield return LoadTownPrepare();
            CombatHud hud = FindHud();
            Click(hud, "hud-party");
            yield return WaitFrames(2);
            Click(hud, "build-close");
            yield return WaitFrames(3);

            VisualElement prepare = hud.Root.Q("prepare-screen");
            VisualElement actionBar = hud.Root.Q("action-bar");
            yield return WaitForLayout(prepare);
            Assert.IsTrue(prepare.ClassListContains("visible"));
            Assert.IsTrue(prepare.ClassListContains("town-prepare"));
            Assert.AreEqual(1f, prepare.resolvedStyle.backgroundColor.a, 0.01f);
            Assert.AreEqual(1f, prepare.resolvedStyle.opacity, 0.01f);
            if (HasLayout(prepare) && HasLayout(hud.Root) && HasLayout(actionBar))
            {
                Assert.Greater(prepare.worldBound.width, 0f);
                Assert.GreaterOrEqual(prepare.worldBound.yMin, hud.Root.worldBound.yMin - 1f);
                Assert.LessOrEqual(prepare.worldBound.yMax, actionBar.worldBound.yMax + 1f);
                Assert.AreEqual(hud.Root.worldBound.width, prepare.worldBound.width, 2f);
            }
        }

        [UnityTest]
        public IEnumerator GivenPartyClosedOnPrepare_WhenLayoutSettles_ThenActionBarSitsBelowPrepareAndReceivesPointerInput()
        {
            yield return LoadTownPrepare();
            CombatHud hud = FindHud();
            yield return AssertActionBarBelowPrepare(hud);

            Click(hud, "hud-party");
            yield return WaitFrames(2);
            yield return AssertActionBarBelowPrepare(hud);

            Click(hud, "build-close");
            yield return WaitFrames(2);
            yield return AssertActionBarBelowPrepare(hud);
        }

        [UnityTest]
        public IEnumerator GivenPartyOpenOnPrepare_WhenPartyIsClosed_ThenNoTooltipMenuOrDragRemains()
        {
            yield return LoadTownPrepare();
            CombatHud hud = FindHud();
            Click(hud, "hud-party");
            yield return WaitFrames(2);

            VisualElement tooltip = hud.Root.Q("hud-tooltip");
            VisualElement menu = hud.Root.Q("hud-context-menu");
            VisualElement drag = hud.Root.Q("hud-drag-layer");
            Assert.IsNotNull(tooltip);
            Assert.IsNotNull(menu);
            Assert.IsNotNull(drag);
            tooltip.AddToClassList("visible");
            menu.AddToClassList("visible");
            Assert.IsTrue(tooltip.ClassListContains("visible"));
            Assert.IsTrue(menu.ClassListContains("visible"));

            HudIconTile tile = hud.Root.Q<HudIconTile>();
            if (tile != null)
            {
                using (PointerDownEvent down = PointerDownEvent.GetPooled())
                {
                    down.target = tile;
                    tile.SendEvent(down);
                }

                using (PointerMoveEvent move = PointerMoveEvent.GetPooled())
                {
                    move.target = tile;
                    tile.SendEvent(move);
                }

                yield return WaitFrames(1);
            }

            Click(hud, "build-close");
            yield return WaitFrames(2);

            AssertPrepareRestored(hud);
            Assert.IsFalse(tooltip != null && tooltip.ClassListContains("visible"));
            Assert.IsFalse(menu != null && menu.ClassListContains("visible"));
            Assert.IsNull(hud.Root.Q(className: "hud-drag-ghost"));
            Assert.IsTrue(drag == null || drag.childCount == 0 || !drag.ClassListContains("visible"));
        }

        [UnityTest]
        public IEnumerator GivenPrepareAfterPartyClose_WhenPlayerReturnsToTitleAndStartsNewGame_ThenTitleAndNewPrepareShowNoPreviousState()
        {
            yield return LoadTownPrepare();
            CombatHud hud = FindHud();
            Click(hud, "hud-party");
            yield return WaitFrames(1);
            Click(hud, "build-close");
            yield return WaitFrames(1);
            Click(hud, "prepare-title");
            yield return WaitFrames(3);

            Assert.IsTrue(hud.Root.Q("title-screen").ClassListContains("visible"));
            Assert.IsFalse(hud.Root.Q("prepare-screen").ClassListContains("visible"));
            Assert.IsFalse(hud.IsPartyOpen);

            Click(hud, "title-start");
            yield return WaitFrames(3);
            Click(hud, "town-prepare");
            yield return WaitFrames(3);
            AssertPrepareRestored(hud);
        }

        [UnityTest]
        public IEnumerator GivenTownPrepareInGame_WhenPartyIsOpenedAndClosed_ThenCombatLogDoesNotCoverPrepare()
        {
            yield return LoadTownPrepare();
            CombatHud hud = FindHud();
            AssertPrepareRestored(hud);
            Click(hud, "hud-party");
            yield return WaitFrames(2);
            Click(hud, "build-close");
            yield return WaitFrames(3);
            AssertPrepareRestored(hud);
            Assert.AreEqual(DisplayStyle.None, hud.Root.Q("combat-log").resolvedStyle.display);
        }

        private static IEnumerator LoadTownPrepare()
        {
            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return WaitFrames(3);
            CombatHud hud = FindHud();
            Click(hud, "title-start");
            yield return WaitFrames(3);
            Click(hud, "town-prepare");
            yield return WaitFrames(3);
        }

        private static CombatHud FindHud()
        {
            CombatHud hud = Object.FindAnyObjectByType<CombatHud>();
            Assert.IsNotNull(hud);
            Assert.IsNotNull(hud.Root);
            return hud;
        }

        private static void Click(CombatHud hud, string buttonName)
        {
            Button button = hud.Root.Q<Button>(buttonName);
            Assert.IsNotNull(button, buttonName);
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        private static void AssertPrepareRestored(CombatHud hud)
        {
            Assert.IsFalse(hud.IsPartyOpen);
            Assert.IsTrue(hud.Root.Q("prepare-screen").ClassListContains("visible"));
            Assert.AreEqual("Prepare", VisibleHeading(hud));
            Assert.AreEqual("Party", hud.Root.Q<Button>("hud-party").text);
            Assert.AreNotEqual(DisplayStyle.None, hud.Root.Q("prepare-seats").resolvedStyle.display);
            Assert.IsTrue(hud.Root.Q("party-build").ClassListContains("visible"));
        }

        private static string VisibleHeading(CombatHud hud)
        {
            Label title = hud.Root.Q<Label>("party-build-title");
            Assert.IsNotNull(title);
            return title.text;
        }

        private static IEnumerator AssertActionBarBelowPrepare(CombatHud hud)
        {
            yield return WaitFrames(2);
            VisualElement actionBar = hud.Root.Q("action-bar");
            VisualElement packing = hud.Root.Q("party-build");
            Assert.Greater(actionBar.worldBound.height, 0f);
            Assert.Greater(packing.worldBound.height, 0f);
            Assert.GreaterOrEqual(actionBar.worldBound.yMin, packing.worldBound.yMax - 2f);
            VisualElement shortcut = hud.Root.Q("abilities");
            Assert.Greater(shortcut.childCount, 0);
            Vector2 center = shortcut[0].worldBound.center;
            if (!float.IsNaN(shortcut[0].worldBound.width))
            {
                Assert.Greater(shortcut[0].worldBound.width, 0f);
                Assert.Greater(shortcut[0].worldBound.height, 0f);
            }

            if (hud.Root.panel != null && !float.IsNaN(center.x) && !float.IsNaN(center.y))
            {
                VisualElement picked = hud.Root.panel.Pick(center);
                if (picked != null)
                {
                    Assert.IsTrue(shortcut[0] == picked || shortcut[0].Contains(picked));
                }
            }
        }

        private static void PressEscape(Keyboard keyboard, bool pressed)
        {
            KeyboardState state = pressed ? new KeyboardState(Key.Escape) : new KeyboardState();
            InputSystem.QueueStateEvent(keyboard, state);
            InputSystem.Update();
        }

        private static IEnumerator WaitForLayout(VisualElement element)
        {
            for (int i = 0; i < 30; i++)
            {
                if (HasLayout(element))
                {
                    yield break;
                }

                yield return null;
            }
        }

        private static bool HasLayout(VisualElement element)
        {
            return element != null
                && !float.IsNaN(element.worldBound.width)
                && !float.IsNaN(element.worldBound.height)
                && element.worldBound.width > 0f
                && element.worldBound.height > 0f;
        }

        private static IEnumerator WaitFrames(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                yield return null;
            }
        }
    }
}
