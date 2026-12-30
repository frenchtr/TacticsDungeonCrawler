using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Presentation;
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
            PanelSettings settings = FindHudPanelSettings();
            if (settings != null)
            {
                settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                settings.scale = 1f;
            }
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

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator GivenANewGame_WhenTownEmbarkIsClicked_ThenAdventureStartsWithoutTheOpenSkyScreen()
        {
            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return WaitFrames(4);
            CombatHud hud = FindHud();
            Click(hud, "title-start");
            yield return WaitFrames(4);
            Assert.IsTrue(hud.Root.Q("town-screen").ClassListContains("visible"));
            Assert.IsFalse(hud.Root.Q("prepare-screen").ClassListContains("visible"));

            Click(hud, "town-embark");
            yield return WaitFrames(8);

            Assert.IsTrue(hud.Root.Q("outset-screen").ClassListContains("visible"));
            Assert.IsFalse(hud.Root.Q("prepare-screen").ClassListContains("visible"));
            Assert.IsFalse(hud.Root.Q("town-screen").ClassListContains("visible"));
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator GivenAnAdventureHasEnded_WhenReturnToTownIsClicked_ThenApplicationShowsTown()
        {
            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return WaitFrames(4);
            CombatHud hud = FindHud();
            Click(hud, "title-start");
            yield return WaitFrames(4);
            Click(hud, "town-embark");
            yield return WaitFrames(8);
            Assert.IsTrue(hud.Root.Q("outset-screen").ClassListContains("visible"));

            GameSession game = SceneGame();
            yield return this.ChooseSkirmishThroughApplication(game);
            yield return WaitFrames(8);
            game.CompleteCombatEncounter(false);
            for (int i = 0; i < 60; i++)
            {
                if (hud.Root.Q("summary-screen").ClassListContains("visible"))
                {
                    break;
                }

                yield return null;
            }

            Assert.IsTrue(hud.Root.Q("summary-screen").ClassListContains("visible"));
            Click(hud, "summary-town");
            yield return WaitFrames(8);
            Assert.IsTrue(hud.Root.Q("town-screen").ClassListContains("visible"));
            Assert.IsFalse(hud.Root.Q("prepare-screen").ClassListContains("visible"));
            Assert.IsFalse(hud.Root.Q("summary-screen").ClassListContains("visible"));
        }

        private static GameSession SceneGame()
        {
            Tactics.Runtime.Presentation.Application app = Object.FindAnyObjectByType<Tactics.Runtime.Presentation.Application>();
            Assert.IsNotNull(app);
            FieldInfo field = typeof(Tactics.Runtime.Presentation.Application).GetField("game", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            GameSession game = field.GetValue(app) as GameSession;
            Assert.IsNotNull(game);
            return game;
        }

        private IEnumerator ChooseSkirmishThroughApplication(GameSession game)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                for (int i = 0; i < 30 && (game.Adventure.Doors == null || game.Adventure.Doors.Count == 0); i++)
                {
                    yield return null;
                }

                int skirmish = FindDoorIndex(game, Tactics.Runtime.Domain.Adventure.AdventureStopKind.Skirmish);
                if (skirmish >= 0)
                {
                    game.ChooseDoor(skirmish);
                    yield break;
                }

                int campsite = FindDoorIndex(game, Tactics.Runtime.Domain.Adventure.AdventureStopKind.Campsite);
                Assert.GreaterOrEqual(campsite, 0, DoorDetail(game));
                game.ChooseDoor(campsite);
                yield return WaitFrames(4);
                Assert.IsTrue(game.IsAtCampsite, "Campsite door did not open a rest stop.");
                game.ContinueAfterRest();
                yield return WaitFrames(4);
            }

            Assert.Fail("The Outset never offered a Skirmish. " + DoorDetail(game));
        }

        private IEnumerator EnterSkirmishThroughOutset(CombatHud hud)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                yield return WaitForOutsetDoorLabels(hud);
                VisualElement skirmish = FindDoorByType(hud, "Skirmish");
                if (skirmish != null)
                {
                    using (ClickEvent click = ClickEvent.GetPooled())
                    {
                        click.target = skirmish;
                        skirmish.SendEvent(click);
                    }

                    yield break;
                }

                VisualElement campsite = FindDoorByType(hud, "Campsite");
                Assert.IsNotNull(campsite, "Outset showed neither a Skirmish nor a Campsite door.");
                using (ClickEvent click = ClickEvent.GetPooled())
                {
                    click.target = campsite;
                    campsite.SendEvent(click);
                }

                for (int i = 0; i < 60; i++)
                {
                    if (hud.Root.Q("campsite-screen").ClassListContains("visible"))
                    {
                        break;
                    }

                    yield return null;
                }

                Assert.IsTrue(hud.Root.Q("campsite-screen").ClassListContains("visible"));
                Click(hud, "campsite-continue");
                for (int i = 0; i < 60; i++)
                {
                    if (hud.Root.Q("outset-screen").ClassListContains("visible"))
                    {
                        break;
                    }

                    yield return null;
                }

                Assert.IsTrue(hud.Root.Q("outset-screen").ClassListContains("visible"));
            }

            Assert.Fail("The Outset never showed a Skirmish door.");
        }

        private static int FindDoorIndex(GameSession game, Tactics.Runtime.Domain.Adventure.AdventureStopKind kind)
        {
            if (game.Adventure == null || game.Adventure.Doors == null)
            {
                return -1;
            }

            for (int i = 0; i < game.Adventure.Doors.Count; i++)
            {
                if (game.Adventure.Doors[i].Kind == kind)
                {
                    return i;
                }
            }

            return -1;
        }

        private static string DoorDetail(GameSession game)
        {
            string detail = "doors=" + (game.Adventure == null || game.Adventure.Doors == null ? "null" : game.Adventure.Doors.Count.ToString());
            if (game.Adventure != null && game.Adventure.Doors != null)
            {
                for (int i = 0; i < game.Adventure.Doors.Count; i++)
                {
                    detail += " " + game.Adventure.Doors[i].Kind;
                }
            }

            return detail;
        }

        private IEnumerator AssertResolution(int width, int height, float minimumFont)
        {
            Screen.SetResolution(width, height, false);
            SetGameViewSize(width, height);
            yield return SceneManager.LoadSceneAsync("SampleScene");
            SetGameViewSize(width, height);
            yield return WaitFrames(4);
            ApplyPanelScale(width);
            yield return WaitFrames(2);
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
            Assert.IsTrue(HasLayout(stats), "stat row layout");
            Assert.IsTrue(HasLayout(resources), "resource bars layout");
            Assert.IsFalse(Overlaps(stats.worldBound, resources.worldBound));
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
            Label seatHealth = hud.Root.Q("prepare-seat-0").Q<Label>("prepare-seat-health");
            yield return WaitForLayout(seatHealth);
            AssertReadable(seatHealth, minimumFont);

            Label support = hud.Root.Q<Label>(className: "build-support-heading");
            if (support != null)
            {
                yield return WaitForLayout(support);
                AssertReadable(support, minimumFont);
                Assert.Greater(hud.Root.Query(className: "build-support-link").ToList().Count, 0);
            }

            DropdownField sort = hud.Root.Q<DropdownField>("build-stash-sort");
            Assert.AreEqual("Sort", sort.label);
            Assert.IsFalse(string.IsNullOrEmpty(sort.value));
            yield return WaitForLayout(sort);
            AssertReadable(sort, minimumFont);

            ScrollView scroll = hud.Root.Q<ScrollView>("party-character-scroll");
            VisualElement lastSeat = hud.Root.Q("prepare-seat-3");
            scroll.ScrollTo(lastSeat);
            yield return WaitFrames(2);
            Assert.IsNotNull(lastSeat);
            Assert.IsTrue(lastSeat.enabledInHierarchy);
            Assert.IsTrue(HasLayout(lastSeat), "last seat layout");
            Rect seat = lastSeat.worldBound;
            Rect viewport = scroll.contentViewport.worldBound;
            Assert.GreaterOrEqual(seat.yMin, viewport.yMin - 1f);
            Assert.LessOrEqual(seat.yMax, viewport.yMax + 1f);
            Assert.GreaterOrEqual(seat.xMin, viewport.xMin - 1f);
            Assert.LessOrEqual(seat.xMax, viewport.xMax + 1f);
            Label lastMana = lastSeat.Q<Label>("prepare-seat-mana");
            Assert.IsNotNull(lastMana);
            yield return WaitForLayout(lastMana);
            Assert.GreaterOrEqual(lastMana.worldBound.yMin, viewport.yMin - 1f);
            Assert.LessOrEqual(lastMana.worldBound.yMax, viewport.yMax + 1f);

            Vector2 townPoint = hud.Root.Q<Button>("town-party").worldBound.center;
            VisualElement picked = hud.Root.panel.Pick(townPoint);
            Assert.IsFalse(IsOrUnder(picked, hud.Root.Q("town-screen")));

            Click(hud, "build-close");
            yield return WaitFrames(3);
            Click(hud, "town-embark");
            yield return WaitFrames(6);
            Assert.IsTrue(hud.Root.Q("outset-screen").ClassListContains("visible"));
            yield return this.EnterSkirmishThroughOutset(hud);
            for (int i = 0; i < 60 && hud.Root.Q("party").childCount == 0; i++)
            {
                yield return null;
            }

            Time.timeScale = 0f;
            yield return DriveCombatToPartyTurn(hud);

            VisualElement lastCard = hud.Root.Q("party").childCount > 0
                ? hud.Root.Q("party")[hud.Root.Q("party").childCount - 1]
                : null;
            ForceLayout(hud.Root);
            yield return WaitForWorldLayout(lastCard);
            yield return WaitForWorldLayout(hud.Root.Q("action-bar"));
            yield return WaitForWorldLayout(hud.Root.Q("character"));
            AssertCombatPartyCardsShowReadouts(hud, minimumFont);
            AssertLastPartyCardClearOfActionBar(hud);
            Click(hud, "hud-party");
            yield return WaitFrames(6);
            Assert.IsTrue(hud.IsPartyOpen);
            VisualElement remaining = hud.Root.Q("build-partyMember-row");
            Assert.IsNotNull(remaining);
            Assert.Greater(remaining.childCount, 0);
            Label inspectName = hud.Root.Q<Label>("inspect-name");
            VisualElement selectedPick = FindRemainingPick(remaining, inspectName != null ? inspectName.text : null);
            Assert.IsNotNull(selectedPick);
            yield return WaitForLayout(selectedPick);
            AssertCombatPartyCardReadoutVisible(selectedPick);
            Label remainingNameWait = selectedPick.Q<Label>(className: "build-partyMember-name");
            Assert.IsNotNull(remainingNameWait);
            Assert.IsNotNull(hud.PartyLoadout);
            ICharacterTemplate selectedMember = FindPartyMemberNamed(remainingNameWait.text);
            Assert.IsNotNull(selectedMember);
            hud.PartyLoadout.SelectPartyMember(selectedMember);
            hud.Refresh();
            yield return WaitFrames(3);
            Label paperdollName = hud.Root.Q<Label>("build-partyMember-name");
            Assert.IsNotNull(paperdollName);
            Assert.AreEqual(remainingNameWait.text, paperdollName.text);
            ScrollView combatPaperdoll = hud.Root.Q<ScrollView>("build-paperdoll-scroll");
            VisualElement combatResources = hud.Root.Q("build-resource-bars");
            Assert.IsNotNull(combatPaperdoll);
            Assert.IsNotNull(combatResources);
            combatPaperdoll.ScrollTo(combatResources);
            yield return WaitFrames(4);
            yield return WaitForLayout(combatResources);
            Label inspectBody = hud.Root.Q<Label>("inspect-body");
            Label remainingHealth = selectedPick.Q<Label>("build-partyMember-health");
            Label detailHealth = combatResources[0].Q<Label>(className: "build-resource-value");
            Assert.IsNotNull(inspectBody);
            Assert.IsNotNull(remainingHealth);
            Assert.IsNotNull(detailHealth);
            string compactHealth = remainingHealth.text.Replace(" ", "");
            string compactDetail = detailHealth.text.Replace(" ", "");
            string compactInspect = inspectBody.text.Replace(" ", "");
            Label remainingName = selectedPick.Q<Label>(className: "build-partyMember-name");
            Label detailName = hud.Root.Q<Label>("build-partyMember-name");
            string detail = "inspect=" + (inspectName != null ? inspectName.text : "missing")
                + " remaining=" + (remainingName != null ? remainingName.text : "missing")
                + " paperdoll=" + (detailName != null ? detailName.text : "missing")
                + " remainingHealth=" + remainingHealth.text
                + " detailHealth=" + detailHealth.text
                + " inspectBody=" + inspectBody.text;
            StringAssert.Contains(compactHealth, compactInspect, detail);
            Assert.AreEqual(compactHealth, compactDetail, detail);
            Click(hud, "build-close");
            yield return WaitFrames(3);
            Time.timeScale = 1f;
            AssertReadable(hud.Root.Q<Label>("character-name"), minimumFont);
            AssertReadable(hud.Root.Q<Label>("character-hp"), minimumFont);
            AssertReadable(hud.Root.Q<Label>("combat-quest"), minimumFont);
        }

        private static IEnumerator DriveCombatToPartyTurn(CombatHud hud)
        {
            GameSession game = SceneGame();
            for (int i = 0; i < 60 && (game.Adventure == null || game.Adventure.CurrentCombat == null); i++)
            {
                yield return null;
            }

            CombatSession combat = game.Adventure != null ? game.Adventure.CurrentCombat : null;
            Assert.IsNotNull(combat, "Combat Encounter did not start.");
            if (!combat.isReady)
            {
                combat.StartTurns();
            }

            int guard = 0;
            while (!combat.isOver && !combat.EncounterSnapshot().CanActSelected && guard < 8)
            {
                combat.AdvanceToNextGroup();
                hud.Refresh();
                guard++;
                yield return null;
            }

            Assert.IsTrue(combat.EncounterSnapshot().CanActSelected, "Combat did not reach a Party turn.");
            hud.Refresh();
            ForceLayout(hud.Root);
            Assert.AreEqual(
                DisplayStyle.Flex,
                hud.Root.Q("action-bar").resolvedStyle.display,
                "Combat action bar stayed hidden on the Party turn.");
            Assert.Greater(hud.Root.Q("party").childCount, 0, "Combat Party cards");
        }

        private static void AssertCombatPartyCardsShowReadouts(CombatHud hud, float minimumFont)
        {
            VisualElement party = hud.Root.Q("party");
            Assert.IsNotNull(party);
            Assert.Greater(party.childCount, 0);
            for (int i = 0; i < party.childCount; i++)
            {
                VisualElement card = party[i];
                AssertCardLabelInside(card, "party-name", minimumFont);
                AssertCardLabelInside(card, "party-condition", minimumFont);
                AssertCardLabelInside(card, "party-ap", minimumFont);
            }
        }

        private static void AssertCardLabelInside(VisualElement card, string labelName, float minimumFont)
        {
            Label label = card.Q<Label>(labelName);
            Assert.IsNotNull(label, labelName);
            Assert.AreNotEqual(DisplayStyle.None, label.resolvedStyle.display, labelName + " hidden");
            Assert.IsFalse(string.IsNullOrEmpty(label.text), labelName + " empty");
            Assert.GreaterOrEqual(label.resolvedStyle.fontSize, minimumFont, labelName + " screen font");
            Assert.GreaterOrEqual(label.worldBound.height, minimumFont - 1f, labelName + " clipped height " + label.worldBound.height);
            Assert.IsTrue(
                label.worldBound.xMin >= card.worldBound.xMin - 1f
                    && label.worldBound.xMax <= card.worldBound.xMax + 1f
                    && label.worldBound.yMin >= card.worldBound.yMin - 1f
                    && label.worldBound.yMax <= card.worldBound.yMax + 1f,
                labelName + " " + label.worldBound + " outside card " + card.worldBound);
        }

        private static void AssertLastPartyCardClearOfActionBar(CombatHud hud)
        {
            VisualElement party = hud.Root.Q("party");
            VisualElement actionBar = hud.Root.Q("action-bar");
            Assert.IsNotNull(party);
            Assert.Greater(party.childCount, 0);
            VisualElement last = party[party.childCount - 1];
            Assert.IsTrue(HasWorldLayout(last), "last party card layout " + last.worldBound);
            Assert.IsTrue(
                IsActionBarShown(hud),
                "Combat action bar hid before the last Party card overlap check.");
            Assert.IsTrue(HasWorldLayout(actionBar), "action bar layout " + actionBar.worldBound);
            Assert.LessOrEqual(
                last.worldBound.yMax,
                actionBar.worldBound.yMin + 1f,
                "last party card " + last.worldBound + " overlaps action bar " + actionBar.worldBound);
            Assert.IsFalse(Overlaps(last.worldBound, actionBar.worldBound));
            VisualElement character = hud.Root.Q("character");
            Assert.IsNotNull(character);
            Assert.IsTrue(HasWorldLayout(character), "character panel layout " + character.worldBound);
            Assert.IsFalse(
                Overlaps(last.worldBound, character.worldBound),
                "last party card " + last.worldBound + " overlaps character panel " + character.worldBound);
        }

        private static ICharacterTemplate FindPartyMemberNamed(string displayName)
        {
            GameSession game = SceneGame();
            for (int i = 0; i < game.Party.PartyMembers.Count; i++)
            {
                if (game.Party.PartyMembers[i].DisplayName == displayName)
                {
                    return game.Party.PartyMembers[i];
                }
            }

            return null;
        }

        private static VisualElement FindRemainingPick(VisualElement remaining, string displayName)
        {
            if (remaining == null)
            {
                return null;
            }

            for (int i = 0; i < remaining.childCount; i++)
            {
                Label name = remaining[i].Q<Label>(className: "build-partyMember-name");
                if (name != null && (string.IsNullOrEmpty(displayName) || name.text == displayName))
                {
                    return remaining[i];
                }
            }

            return remaining.childCount > 0 ? remaining[0] : null;
        }

        private static void AssertCombatPartyCardReadoutVisible(VisualElement pick)
        {
            Label name = pick.Q<Label>(className: "build-partyMember-name");
            Label health = pick.Q<Label>("build-partyMember-health");
            Label mana = pick.Q<Label>("build-partyMember-mana");
            Assert.IsNotNull(name);
            Assert.IsNotNull(health);
            Assert.IsTrue(HasLayout(pick), "combat party card layout");
            Assert.IsTrue(HasLayout(name), "combat party card name layout");
            Assert.IsTrue(HasLayout(health), "combat party card health layout");
            Assert.GreaterOrEqual(name.worldBound.yMin, pick.worldBound.yMin - 1f);
            Assert.LessOrEqual(name.worldBound.yMax, pick.worldBound.yMax + 1f);
            Assert.GreaterOrEqual(health.worldBound.yMin, pick.worldBound.yMin - 1f);
            Assert.LessOrEqual(health.worldBound.yMax, pick.worldBound.yMax + 1f);
            Assert.GreaterOrEqual(name.worldBound.xMin, pick.worldBound.xMin - 1f);
            Assert.LessOrEqual(name.worldBound.xMax, pick.worldBound.xMax + 1f);
            if (mana != null && mana.resolvedStyle.display != DisplayStyle.None)
            {
                Assert.IsTrue(HasLayout(mana), "combat party card mana layout");
                Assert.LessOrEqual(mana.worldBound.yMax, pick.worldBound.yMax + 1f);
            }
        }

        private static IEnumerator WaitForOutsetDoorLabels(CombatHud hud)
        {
            for (int i = 0; i < 60; i++)
            {
                if (FindDoorByType(hud, "Skirmish") != null || FindDoorByType(hud, "Campsite") != null)
                {
                    Label first = hud.Root.Q<Label>("outset-door-0-type");
                    Label second = hud.Root.Q<Label>("outset-door-1-type");
                    if (first != null
                        && second != null
                        && IsDoorLabel(first.text)
                        && IsDoorLabel(second.text))
                    {
                        yield break;
                    }
                }

                yield return null;
            }
        }

        private static bool IsDoorLabel(string text)
        {
            return text == "Skirmish" || text == "Campsite";
        }

        private static VisualElement FindDoorByType(CombatHud hud, string doorType)
        {
            for (int i = 0; i < 2; i++)
            {
                Label type = hud.Root.Q<Label>("outset-door-" + i + "-type");
                if (type != null && type.text == doorType)
                {
                    return hud.Root.Q("outset-door-" + i);
                }
            }

            return null;
        }

        private static PanelSettings FindHudPanelSettings()
        {
            PanelSettings[] settings = Resources.FindObjectsOfTypeAll<PanelSettings>();
            for (int i = 0; i < settings.Length; i++)
            {
                if (settings[i] != null && settings[i].name == "PanelSettings")
                {
                    return settings[i];
                }
            }

            return settings.Length > 0 ? settings[0] : null;
        }

        private static void ApplyPanelScale(int width)
        {
            PanelSettings settings = Resources.FindObjectsOfTypeAll<PanelSettings>().Length > 0
                ? FindHudPanelSettings()
                : null;
            Assert.IsNotNull(settings);
            settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            settings.scale = width / 1920f;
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
                bool previousIgnore = LogAssert.ignoreFailingMessages;
                if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                {
                    LogAssert.ignoreFailingMessages = true;
                }

                method.Invoke(null, new object[] { (uint)width, (uint)height, "TAC-198" });
                LogAssert.ignoreFailingMessages = previousIgnore;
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

            Assert.GreaterOrEqual(size, minimumFont, (string.IsNullOrEmpty(element.name) ? element.GetType().Name : element.name) + " screen font");
            Assert.IsTrue(HasLayout(element), element.name + " layout");
            Assert.Greater(element.worldBound.height, 8f, element.name + " height");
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

        private static bool IsActionBarShown(CombatHud hud)
        {
            VisualElement actionBar = hud.Root.Q("action-bar");
            return actionBar != null && actionBar.resolvedStyle.display == DisplayStyle.Flex;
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

        private static void ForceLayout(VisualElement root)
        {
            if (root == null || root.panel == null)
            {
                return;
            }

            MethodInfo validate = root.panel.GetType().GetMethod(
                "ValidateLayout",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (validate != null)
            {
                validate.Invoke(root.panel, null);
            }
        }

        private static bool HasWorldLayout(VisualElement element)
        {
            if (element == null)
            {
                return false;
            }

            Rect bound = element.worldBound;
            return !float.IsNaN(bound.width)
                && bound.width > 0f
                && !float.IsNaN(bound.height)
                && bound.height > 0f;
        }

        private static IEnumerator WaitForWorldLayout(VisualElement element)
        {
            for (int i = 0; i < 90; i++)
            {
                if (HasWorldLayout(element))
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
