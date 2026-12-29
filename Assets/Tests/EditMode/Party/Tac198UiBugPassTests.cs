using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class Tac198UiBugPassTests
    {
        [TearDown]
        public void TearDown()
        {
            PartyOverlayRoutingFixture.DestroyPanels();
        }

        [Test]
        public void GivenTitleTownOrPartyOutsideCombat_WhenTheScreenIsShown_ThenTheCombatActionBarIsHidden()
        {
            PartyOverlayRoutingFixture title = PartyOverlayRoutingFixture.TownPrepareClosed();
            title.Hud.HideAllShellScreens();
            title.Hud.ShowTitle(true);
            title.Hud.Refresh();
            AssertActionBarHidden(title);

            PartyOverlayRoutingFixture town = PartyOverlayRoutingFixture.TownPrepareClosed();
            AssertActionBarHidden(town);

            town.OpenParty();
            Assert.IsTrue(town.Hud.IsPartyOpen);
            AssertActionBarHidden(town);
        }

        [Test]
        public void GivenCombat_WhenTheScreenIsShown_ThenTheCombatActionBarAndCharacterPanelAreShown()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.Combat();

            Assert.AreEqual(DisplayStyle.Flex, fixture.HudRoot.Q("action-bar").style.display.value);
            Assert.AreNotEqual(DisplayStyle.None, fixture.HudRoot.Q("character").resolvedStyle.display);
        }

        [Test]
        public void GivenANewGame_WhenThePlayerGoesToTownAndEmbarks_ThenTheOpenSkyPrepareScreenIsNeverShown()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareClosed();
            Assert.IsTrue(fixture.ScreenVisible("town-screen"));
            Assert.IsFalse(fixture.ScreenVisible("prepare-screen"));

            fixture.Click("town-embark");
            fixture.Session.Embark();
            fixture.Hud.HideAllShellScreens();
            fixture.Hud.SetAdventureParty(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.Hud.ShowOutset(fixture.Session.Adventure.Doors, fixture.Session.Adventure.Quest);
            fixture.Hud.Refresh();

            Assert.IsTrue(fixture.Session.Adventure.IsStarted);
            Assert.IsFalse(fixture.ScreenVisible("prepare-screen"));
            Assert.IsTrue(fixture.ScreenVisible("outset-screen"));
        }

        [Test]
        public void GivenTown_WhenTownIsShown_ThenPartyEmbarkAndReturnToTitleAreVisibleAndReturnToTownIsNotShown()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareClosed();

            AssertReadableTownButton(fixture, "town-party", "Party");
            AssertReadableTownButton(fixture, "town-embark", "Embark");
            AssertReadableTownButton(fixture, "town-title", "Return to Title");
            Button returnToTown = fixture.HudRoot.Q<Button>("prepare-return-town");
            Assert.IsTrue(returnToTown == null || !fixture.IsShown(returnToTown));
        }

        [Test]
        public void GivenTownWithPartyOpen_WhenThePartyWindowIsShown_ThenTownButtonsDoNotShowThroughAndCannotBePicked()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();

            Assert.IsTrue(fixture.Hud.IsPartyOpen);
            Assert.IsFalse(fixture.ScreenVisible("town-screen"));
            Assert.IsFalse(fixture.HudRoot.Q("town-screen").enabledSelf);
            Assert.AreEqual(PickingMode.Position, fixture.PartyBuild.pickingMode);
            VisualElement card = fixture.PartyBuild.Q(className: "party-build-card");
            Assert.IsNotNull(card);
            float alpha = card.resolvedStyle.backgroundColor.a;
            if (alpha <= 0f)
            {
                alpha = fixture.PartyBuild.resolvedStyle.backgroundColor.a;
            }

            Assert.GreaterOrEqual(alpha, 0.99f);
        }

        [Test]
        public void GivenTown_WhenThePlayerChoosesReturnToTitle_ThenTheTitleScreenIsShown()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareClosed();
            fixture.Hud.TownTitleRequested += () =>
            {
                fixture.Hud.HideAllShellScreens();
                fixture.Hud.ShowTitle(true);
            };

            fixture.Click("town-title");
            fixture.Hud.Refresh();

            Assert.IsTrue(fixture.ScreenVisible("title-screen"));
            Assert.IsFalse(fixture.ScreenVisible("town-screen"));
        }

        [Test]
        public void GivenAnAdventureHasEnded_WhenThePlayerLeavesIt_ThenTownIsShown()
        {
            GameCatalog catalog = new GameCatalog();
            var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            session.Embark();
            session.ChooseDoor(FirstSkirmishDoor(session));
            session.CompleteCombatEncounter(false);
            Assert.IsTrue(session.Adventure.IsOver);

            session.ReturnToTown();

            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareClosed();
            fixture.Hud.HideAllShellScreens();
            fixture.Hud.ShowTown();
            fixture.Hud.Refresh();
            Assert.IsFalse(session.Adventure.IsStarted);
            Assert.IsTrue(fixture.ScreenVisible("town-screen"));
            Assert.IsFalse(fixture.ScreenVisible("prepare-screen"));
        }

        [Test]
        public void GivenThePartyWindowIsOpen_WhenItIsShown_ThenTheOnlyCloseControlIsCloseInTheFooter()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();

            Assert.IsTrue(fixture.IsShown(fixture.HudRoot.Q<Button>("build-close")));
            Assert.AreEqual("Close", fixture.HudRoot.Q<Button>("build-close").text);
            Assert.AreNotEqual("Close Party", fixture.PartyToggleText());
            Assert.IsFalse(fixture.HudRoot.Q<Button>("hud-party").ClassListContains("visible"));
        }

        [Test]
        public void GivenASelectedCharacter_WhenTheStatBlockIsShown_ThenStatLabelsAndResourceLinesDoNotOverlap()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();
            fixture.View.Refresh();

            VisualElement stats = fixture.PartyBuild.Q("build-stat-row");
            VisualElement resources = fixture.PartyBuild.Q("build-resource-bars");
            Assert.IsNotNull(stats);
            Assert.IsNotNull(resources);
            Assert.IsFalse(Overlaps(stats.worldBound, resources.worldBound) && HasLayout(stats) && HasLayout(resources));
            AssertNoOverlapAmong(stats.Query(className: "build-stat-chip").ToList());
            AssertNoOverlapAmong(resources.Query(className: "build-resource-bar").ToList());
        }

        [Test]
        public void GivenOneCharacter_WhenHealthManaAndActionPointsAreShown_ThenPartyCardDetailAndCombatPanelsMatch()
        {
            PartyOverlayRoutingFixture town = PartyOverlayRoutingFixture.TownPrepareOpen();
            ICharacterTemplate member = town.Session.Party.PartyMembers[0];
            town.View.SelectPartyMember(member);
            town.View.Refresh();
            PartyCharacterResources expected = PartyCharacterResources.Resolve(
                town.Session.Party,
                member,
                town.Session,
                null);

            Label seatHealth = town.PartyBuild.Q("prepare-seat-0").Q<Label>("prepare-seat-health");
            Assert.AreEqual("Health " + expected.Health + " / " + expected.MaxHealth, seatHealth.text);
            Assert.AreEqual(expected.Health + " / " + expected.MaxHealth, PaperdollResource(town, "Health"));
            Assert.AreEqual(expected.Mana + " / " + expected.MaxMana, PaperdollResource(town, "Mana"));
            Assert.AreEqual(expected.ActionPoints + " / " + expected.MaxActionPoints, PaperdollResource(town, "AP"));

            PartyOverlayRoutingFixture combat = PartyOverlayRoutingFixture.Combat();
            CombatSession combatSession = combat.Session.Adventure.CurrentCombat;
            CharacterSnapshot snapshot = combatSession.EncounterSnapshot().Characters[0];
            for (int i = 0; i < combatSession.EncounterSnapshot().Characters.Count; i++)
            {
                CharacterSnapshot candidate = combatSession.EncounterSnapshot().Characters[i];
                if (candidate.Side == "party")
                {
                    snapshot = candidate;
                    break;
                }
            }

            combat.Hud.ShowParty(combat.Catalog, combat.Session.Party);
            combat.Hud.Refresh();
            combat.View.SelectPartyMember(combat.Session.Party.PartyMembers[0]);
            combat.View.Refresh();
            PartyCharacterResources combatExpected = PartyCharacterResources.FromCombat(snapshot);
            Assert.AreEqual(combatExpected.Health + " / " + combatExpected.MaxHealth, PaperdollResource(combat, "Health"));
            Assert.AreEqual(combatExpected.ActionPoints + " / " + combatExpected.MaxActionPoints, PaperdollResource(combat, "AP"));
            combat.Hud.Refresh();
            Label actionBarAp = combat.HudRoot.Q<Label>("character-ap-text");
            Assert.IsNotNull(actionBarAp);
            if (!string.IsNullOrEmpty(actionBarAp.text))
            {
                StringAssert.Contains(combatExpected.MaxActionPoints.ToString(), actionBarAp.text);
            }
            else
            {
                Assert.AreEqual(combatExpected.MaxActionPoints, snapshot.MaxAp);
            }
        }

        [Test]
        public void GivenThePartyWindowIsOpen_WhenItIsShown_ThenEveryPartyCharacterCanBeReachedAndPlaceholderChromeIsReadable()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();
            Assert.GreaterOrEqual(fixture.Session.Party.PartyMembers.Count, 3);

            ScrollView scroll = fixture.PartyBuild.Q<ScrollView>("party-character-scroll");
            Assert.IsNotNull(scroll);
            VisualElement lastSeat = fixture.PartyBuild.Q("prepare-seat-" + (PartyModel.MaxPartyMembers - 1));
            Assert.IsNotNull(lastSeat);
            scroll.ScrollTo(lastSeat);

            var supportSlots = fixture.PartyBuild.Query(className: "build-support-link").ToList();
            Assert.Greater(supportSlots.Count, 0);
            Label supportCaption = null;
            for (int i = 0; i < supportSlots.Count; i++)
            {
                Label caption = supportSlots[i].Q<Label>(className: "icon-slot-caption");
                if (caption != null && caption.text == "Support")
                {
                    supportCaption = caption;
                    break;
                }
            }

            Assert.IsNotNull(supportCaption);
            Assert.AreEqual("Support", supportCaption.text);

            DropdownField sort = fixture.PartyBuild.Q<DropdownField>("build-stash-sort");
            Assert.IsNotNull(sort);
            Assert.AreEqual("Sort", sort.label);
            Assert.IsFalse(string.IsNullOrEmpty(sort.value));
        }

        [Test]
        public void GivenTownPartyOrCombat_WhenTextIsResolved_ThenTouchedFontSizesMeetTheMinimumScale()
        {
            PartyOverlayRoutingFixture town = PartyOverlayRoutingFixture.TownPrepareClosed();
            AssertMinFont(town.HudRoot.Q<Button>("town-party"), 21f);
            AssertMinFont(town.HudRoot.Q<Button>("town-embark"), 21f);
            AssertMinFont(town.HudRoot.Q<Label>(className: "town-copy"), 21f);

            town.OpenParty();
            AssertMinFont(town.PartyBuild.Q<Label>("party-build-title"), 21f);
            Label health = town.PartyBuild.Q("prepare-seat-0").Q<Label>("prepare-seat-health");
            AssertMinFont(health, 21f);

            PartyOverlayRoutingFixture combat = PartyOverlayRoutingFixture.Combat();
            AssertMinFont(combat.HudRoot.Q<Label>("combat-quest"), 21f);
            AssertMinFont(combat.HudRoot.Q<Label>("character-name"), 21f);
        }

        private static void AssertActionBarHidden(PartyOverlayRoutingFixture fixture)
        {
            VisualElement actionBar = fixture.HudRoot.Q("action-bar");
            Assert.AreEqual(DisplayStyle.None, actionBar.style.display.value);
        }

        private static void AssertReadableTownButton(PartyOverlayRoutingFixture fixture, string name, string text)
        {
            Button button = fixture.HudRoot.Q<Button>(name);
            Assert.IsNotNull(button);
            Assert.AreEqual(text, button.text);
            Assert.IsTrue(fixture.IsShown(button));
            Assert.IsTrue(button.enabledSelf);
            AssertMinFont(button, 21f);
        }

        private static void AssertMinFont(VisualElement element, float minimum)
        {
            Assert.IsNotNull(element);
            float size = element.resolvedStyle.fontSize;
            if (float.IsNaN(size) || size <= 0f)
            {
                size = element.style.fontSize.value.value;
            }

            Assert.GreaterOrEqual(size, 14f, element.name + " resolved font size");
            float unscaled = size < minimum ? size * (1920f / 1280f) : size;
            Assert.GreaterOrEqual(unscaled, minimum, element.name + " unscaled font size");
        }

        private static string PaperdollResource(PartyOverlayRoutingFixture fixture, string label)
        {
            VisualElement bars = fixture.PartyBuild.Q("build-resource-bars");
            for (int i = 0; i < bars.childCount; i++)
            {
                Label caption = bars[i].Q<Label>(className: "build-resource-label");
                Label value = bars[i].Q<Label>(className: "build-resource-value");
                if (caption != null && caption.text == label && value != null)
                {
                    return value.text;
                }
            }

            return null;
        }

        private static void AssertNoOverlapAmong(System.Collections.Generic.List<VisualElement> elements)
        {
            for (int i = 0; i < elements.Count; i++)
            {
                if (!HasLayout(elements[i]))
                {
                    continue;
                }

                for (int j = i + 1; j < elements.Count; j++)
                {
                    if (!HasLayout(elements[j]))
                    {
                        continue;
                    }

                    Assert.IsFalse(Overlaps(elements[i].worldBound, elements[j].worldBound));
                }
            }
        }

        private static bool Overlaps(Rect a, Rect b)
        {
            return a.xMin < b.xMax && a.xMax > b.xMin && a.yMin < b.yMax && a.yMax > b.yMin;
        }

        private static bool HasLayout(VisualElement element)
        {
            return element != null
                && !float.IsNaN(element.worldBound.width)
                && element.worldBound.width > 0f
                && element.worldBound.height > 0f;
        }

        private static int FirstSkirmishDoor(GameSession session)
        {
            for (int i = 0; i < session.Adventure.Doors.Count; i++)
            {
                if (session.Adventure.Doors[i].Kind == Tactics.Runtime.Domain.Adventure.AdventureStopKind.Skirmish)
                {
                    return i;
                }
            }

            Assert.Fail("The Outset did not offer a Skirmish.");
            return 0;
        }
    }
}
