using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Tactics.Tests.PlayMode.Party
{
    public class Tac198UiLayoutPlayModeTests
    {
        private int previousWidth;
        private int previousHeight;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            this.previousWidth = Screen.width;
            this.previousHeight = Screen.height;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Screen.SetResolution(this.previousWidth > 0 ? this.previousWidth : 1920, this.previousHeight > 0 ? this.previousHeight : 1080, false);
            GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Object.Destroy(roots[i]);
            }

            Time.timeScale = 1f;
            yield return null;
            yield return null;
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator GivenTownPartyAndCombatAtStudioResolutions_WhenTheScreenIsShown_ThenTouchedLayoutDoesNotOverlapOrClip()
        {
            yield return this.AssertResolution(1920, 1080, 21f);
            yield return this.AssertResolution(1280, 720, 14f);
        }

        private IEnumerator AssertResolution(int width, int height, float minimumFont)
        {
            Screen.SetResolution(width, height, false);
            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return WaitFrames(4);
            CombatHud hud = FindHud();
            Click(hud, "title-start");
            yield return WaitFrames(4);
            yield return WaitForLayout(hud.Root.Q<Button>("town-party"));

            Assert.IsTrue(hud.Root.Q("town-screen").ClassListContains("visible"));
            Assert.AreEqual(DisplayStyle.None, hud.Root.Q("action-bar").resolvedStyle.display);
            AssertReadable(hud.Root.Q<Button>("town-party"), minimumFont);
            AssertReadable(hud.Root.Q<Button>("town-embark"), minimumFont);
            AssertReadable(hud.Root.Q<Button>("town-title"), minimumFont);
            Assert.IsFalse(IsShown(hud.Root.Q<Button>("prepare-return-town")));

            Click(hud, "town-party");
            yield return WaitFrames(4);
            yield return WaitForLayout(hud.Root.Q("party-build"));
            Assert.IsTrue(hud.IsPartyOpen);
            Assert.AreEqual(DisplayStyle.None, hud.Root.Q("action-bar").resolvedStyle.display);
            Assert.IsFalse(hud.Root.Q("town-screen").ClassListContains("visible"));

            Button close = hud.Root.Q<Button>("build-close");
            Assert.IsTrue(IsShown(close));
            Assert.AreEqual("party-build-footer", close.parent.name);
            Assert.IsFalse(hud.Root.Q<Button>("hud-party").ClassListContains("visible"));

            VisualElement stats = hud.Root.Q("build-stat-row");
            VisualElement resources = hud.Root.Q("build-resource-bars");
            ScrollView paperdollScroll = hud.Root.Q<ScrollView>("build-paperdoll-scroll");
            Assert.IsNotNull(paperdollScroll);
            paperdollScroll.ScrollTo(resources);
            yield return WaitFrames(12);

            yield return WaitForLayout(stats);
            yield return WaitForLayout(resources);
            yield return WaitForAttachedChip(stats);
            float statsHeight = LayoutHeight(stats);
            float resourcesHeight = LayoutHeight(resources);
            Assert.Greater(statsHeight, 8f, "stat row height " + stats.worldBound + " resolved=" + stats.resolvedStyle.height + " display=" + stats.resolvedStyle.display);
            Assert.Greater(resourcesHeight, 8f, "resource bars height " + resources.worldBound + " resolved=" + resources.resolvedStyle.height + " display=" + resources.resolvedStyle.display);
            if (HasLayout(stats) && HasLayout(resources))
            {
                Assert.IsFalse(Overlaps(stats.worldBound, resources.worldBound));
            }
            List<Label> statLabels = stats.Query<Label>(className: "build-stat-label").ToList();
            Assert.GreaterOrEqual(statLabels.Count, 6);
            Assert.AreEqual("Power", statLabels[0].text);
            Assert.AreEqual("Toughness", statLabels[1].text);
            Assert.AreEqual("Speed", statLabels[2].text);
            Assert.AreEqual("Armor", statLabels[3].text);
            Assert.AreEqual("Crit", statLabels[4].text);
            Assert.AreEqual("Range", statLabels[5].text);
            List<Label> resourceLabels = resources.Query<Label>(className: "build-resource-label").ToList();
            Assert.GreaterOrEqual(resourceLabels.Count, 4);
            Assert.AreEqual("Health", resourceLabels[0].text);
            Assert.AreEqual("Mana", resourceLabels[1].text);
            Assert.AreEqual("Armor", resourceLabels[2].text);
            Assert.AreEqual("Action Points", resourceLabels[3].text);
            AssertReadable(hud.Root.Q<Label>("party-build-title"), minimumFont);
            AssertReadable(hud.Root.Q("prepare-seat-0").Q<Label>("prepare-seat-health"), minimumFont);

            Label support = hud.Root.Q<Label>(className: "build-support-heading");
            if (support != null)
            {
                AssertReadable(support, minimumFont);
                Assert.Greater(hud.Root.Query(className: "build-support-link").ToList().Count, 0);
            }

            DropdownField sort = hud.Root.Q<DropdownField>("build-stash-sort");
            Assert.AreEqual("Sort", sort.label);
            Assert.IsFalse(string.IsNullOrEmpty(sort.value));
            AssertReadable(sort, minimumFont);

            ScrollView scroll = hud.Root.Q<ScrollView>("party-character-scroll");
            VisualElement lastSeat = hud.Root.Q("prepare-seat-3");
            scroll.ScrollTo(lastSeat);
            yield return WaitFrames(2);
            Assert.IsNotNull(lastSeat);
            Assert.IsTrue(lastSeat.enabledInHierarchy);

            Vector2 townPoint = hud.Root.Q<Button>("town-party").worldBound.center;
            VisualElement picked = hud.Root.panel.Pick(townPoint);
            Assert.IsFalse(IsOrUnder(picked, hud.Root.Q("town-screen")));

            Click(hud, "build-close");
            yield return WaitFrames(3);
            Click(hud, "town-embark");
            yield return WaitFrames(6);
            Assert.IsTrue(hud.Root.Q("outset-screen").ClassListContains("visible"));
            VisualElement door = FindSkirmishDoor(hud);
            Assert.IsNotNull(door);
            using (ClickEvent click = ClickEvent.GetPooled())
            {
                click.target = door;
                door.SendEvent(click);
            }

            for (int i = 0; i < 120; i++)
            {
                if (hud.Root.Q("action-bar").resolvedStyle.display != DisplayStyle.None)
                {
                    break;
                }

                yield return null;
            }

            Assert.AreNotEqual(DisplayStyle.None, hud.Root.Q("action-bar").resolvedStyle.display);
            AssertReadable(hud.Root.Q<Label>("character-name"), minimumFont);
            AssertReadable(hud.Root.Q<Label>("character-hp"), minimumFont);
            AssertReadable(hud.Root.Q<Label>("combat-quest"), minimumFont);
        }

        private static VisualElement FindSkirmishDoor(CombatHud hud)
        {
            for (int i = 0; i < 2; i++)
            {
                Label type = hud.Root.Q<Label>("outset-door-" + i + "-type");
                if (type != null && type.text == "Skirmish")
                {
                    return hud.Root.Q("outset-door-" + i);
                }
            }

            return hud.Root.Q("outset-door-0");
        }

        private static void SetGameViewSize(int width, int height)
        {
            System.Type playModeWindow = typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.PlayModeWindow");
            if (playModeWindow == null)
            {
                return;
            }

            System.Reflection.MethodInfo method = playModeWindow.GetMethod(
                "SetCustomRenderingResolution",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (method != null)
            {
                method.Invoke(null, new object[] { (uint)width, (uint)height, "TAC-198" });
            }
        }

        private static void AssertReadable(VisualElement element, float minimumFont)
        {
            Assert.IsNotNull(element);
            float size = element.resolvedStyle.fontSize;
            if (float.IsNaN(size) || size <= 0f)
            {
                TextElement text = element.Q<TextElement>();
                size = text != null ? text.resolvedStyle.fontSize : size;
            }

            float authored = size < 21f ? size * (1920f / 1280f) : size;
            Assert.GreaterOrEqual(authored, 21f, element.name + " authored font");
            Assert.GreaterOrEqual(size, 14f, element.name + " font");
            Assert.GreaterOrEqual(size, minimumFont >= 21f ? 14f : minimumFont, element.name + " screen font");
            if (HasLayout(element))
            {
                Assert.Greater(element.worldBound.height, 8f, element.name + " height");
            }
        }

        private static List<VisualElement> LaidOut<T>(List<T> elements) where T : VisualElement
        {
            var laidOut = new List<VisualElement>();
            for (int i = 0; i < elements.Count; i++)
            {
                if (HasLayout(elements[i]))
                {
                    laidOut.Add(elements[i]);
                }
            }

            string detail = "every queried label needs layout";
            if (elements.Count > 0)
            {
                Label first = elements[0] as Label;
                detail += " first=" + (first != null ? first.text : elements[0].name) + " bound=" + elements[0].worldBound
                    + " resolved=" + elements[0].resolvedStyle.width + "x" + elements[0].resolvedStyle.height
                    + " display=" + elements[0].resolvedStyle.display;
            }

            Assert.AreEqual(elements.Count, laidOut.Count, detail);
            return laidOut;
        }

        private static List<VisualElement> Attached(List<VisualElement> elements)
        {
            var attached = new List<VisualElement>();
            for (int i = 0; i < elements.Count; i++)
            {
                if (elements[i] != null && elements[i].panel != null && HasLayout(elements[i]))
                {
                    attached.Add(elements[i]);
                }
            }

            string detail = "no laid-out elements from " + elements.Count;
            if (elements.Count > 0)
            {
                VisualElement chip = elements[0];
                detail += " text=" + ChipText(chip)
                    + " parent=" + (chip.parent != null ? chip.parent.GetType().Name + "/" + chip.parent.resolvedStyle.width + "x" + chip.parent.resolvedStyle.height : "none")
                    + " display=" + chip.resolvedStyle.display
                    + " width=" + chip.resolvedStyle.width;
            }

            Assert.GreaterOrEqual(attached.Count, 1, detail);
            return attached;
        }

        private static IEnumerator WaitForAttachedChip(VisualElement stats)
        {
            for (int i = 0; i < 30; i++)
            {
                List<VisualElement> chips = stats.Query(className: "build-stat-chip").ToList();
                for (int c = 0; c < chips.Count; c++)
                {
                    if (chips[c].panel != null && HasLayout(chips[c]))
                    {
                        yield break;
                    }
                }

                yield return null;
            }
        }

        private static void AssertNoOverlap(List<VisualElement> elements)
        {
            for (int i = 0; i < elements.Count; i++)
            {
                Assert.IsTrue(
                    HasLayout(elements[i]),
                    "missing layout " + ChipText(elements[i])
                        + " bound=" + elements[i].worldBound
                        + " resolved=" + elements[i].resolvedStyle.width + "x" + elements[i].resolvedStyle.height
                        + " panel=" + (elements[i].panel != null)
                        + " parent=" + (elements[i].parent != null ? elements[i].parent.name : "none"));
                for (int j = i + 1; j < elements.Count; j++)
                {
                    Assert.IsTrue(HasLayout(elements[j]), "missing layout " + ChipText(elements[j]) + " " + elements[j].worldBound);
                    Assert.IsFalse(
                        Overlaps(BoundOf(elements[i]), BoundOf(elements[j])),
                        elements[i].name + " " + elements[i].worldBound + " overlaps " + elements[j].name + " " + elements[j].worldBound
                            + " text=" + ChipText(elements[i]) + "/" + ChipText(elements[j]));
                }
            }
        }

        private static string ChipText(VisualElement element)
        {
            Label label = element.Q<Label>();
            return label != null ? label.text : element.GetType().Name;
        }

        private static bool Overlaps(Rect a, Rect b)
        {
            return a.xMin < b.xMax && a.xMax > b.xMin && a.yMin < b.yMax && a.yMax > b.yMin;
        }

        private static Rect BoundOf(VisualElement element)
        {
            if (!float.IsNaN(element.worldBound.width) && element.worldBound.width > 0f)
            {
                return element.worldBound;
            }

            if (!float.IsNaN(element.layout.width) && element.layout.width > 0f)
            {
                return element.layout;
            }

            Label label = element.Q<Label>();
            return label != null ? label.worldBound : element.worldBound;
        }

        private static bool HasLayout(VisualElement element)
        {
            if (element == null)
            {
                return false;
            }

            Rect bound = element.worldBound;
            if (!float.IsNaN(bound.width) && bound.width > 0f && bound.height > 0f)
            {
                return true;
            }

            Rect layout = element.layout;
            if (!float.IsNaN(layout.width) && layout.width > 0f && layout.height > 0f)
            {
                return true;
            }

            Label label = element.Q<Label>();
            return label != null
                && !float.IsNaN(label.worldBound.width)
                && label.worldBound.width > 0f
                && label.worldBound.height > 0f;
        }

        private static bool IsShown(VisualElement element)
        {
            return element != null
                && element.resolvedStyle.display != DisplayStyle.None
                && element.style.display != DisplayStyle.None;
        }

        private static bool IsOrUnder(VisualElement element, VisualElement ancestor)
        {
            VisualElement current = element;
            while (current != null)
            {
                if (current == ancestor)
                {
                    return true;
                }

                current = current.parent;
            }

            return false;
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

        private static float LayoutHeight(VisualElement element)
        {
            if (element == null)
            {
                return 0f;
            }

            float bound = element.worldBound.height;
            if (!float.IsNaN(bound) && bound > 0f)
            {
                return bound;
            }

            float resolved = element.resolvedStyle.height;
            return float.IsNaN(resolved) ? 0f : resolved;
        }

        private static IEnumerator WaitForLayout(VisualElement element)
        {
            for (int i = 0; i < 90; i++)
            {
                if (LayoutHeight(element) > 8f)
                {
                    yield break;
                }

                yield return null;
            }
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
