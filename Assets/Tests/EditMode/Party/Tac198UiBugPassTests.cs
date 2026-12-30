using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Party;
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
            Assert.AreEqual(title.HudRoot.Q("action-bar"), title.HudRoot.Q("character").parent);

            PartyOverlayRoutingFixture town = PartyOverlayRoutingFixture.TownPrepareClosed();
            AssertActionBarHidden(town);
            Assert.AreEqual(town.HudRoot.Q("action-bar"), town.HudRoot.Q("character").parent);

            town.OpenParty();
            Assert.IsTrue(town.Hud.IsPartyOpen);
            AssertActionBarHidden(town);
            Assert.AreEqual(town.HudRoot.Q("action-bar"), town.HudRoot.Q("character").parent);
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

            bool embarkRequested = false;
            fixture.Hud.TownEmbarkRequested += () =>
            {
                embarkRequested = true;
                fixture.Session.Embark();
            };
            fixture.ClickOnce("town-embark");
            Assert.IsTrue(embarkRequested);
            Assert.IsTrue(fixture.Session.Adventure.IsStarted);
            Assert.IsFalse(fixture.ScreenVisible("prepare-screen"));
        }

        [Test]
        public void GivenTown_WhenTownIsShown_ThenPartyEmbarkAndReturnToTitleAreVisibleAndReturnToTownIsNotShown()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareClosed();
            LayoutAt(fixture, 1920f, 1080f);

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
            LayoutAt(fixture, 1920f, 1080f);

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

            Button townParty = fixture.HudRoot.Q<Button>("town-party");
            Assert.AreEqual(PickingMode.Ignore, fixture.HudRoot.Q("town-screen").pickingMode);
            Assert.IsFalse(townParty.enabledInHierarchy);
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

            fixture.ClickOnce("town-title");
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

            bool townRequested = false;
            session.TownRequested += () => townRequested = true;
            session.ReturnToTown();
            Assert.IsTrue(townRequested);
            Assert.IsFalse(session.Adventure.IsStarted);
        }

        [Test]
        public void GivenThePartyWindowIsOpen_WhenItIsShown_ThenTheOnlyCloseControlIsCloseInTheFooter()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();
            LayoutAt(fixture, 1920f, 1080f);

            Button close = fixture.HudRoot.Q<Button>("build-close");
            Assert.IsTrue(fixture.IsShown(close));
            Assert.AreEqual("Close", close.text);
            Assert.AreEqual("party-build-footer", close.parent.name);
            Assert.AreEqual("Party", fixture.PartyToggleText());
            Assert.IsFalse(fixture.HudRoot.Q<Button>("hud-party").ClassListContains("visible"));
            Assert.IsFalse(fixture.HudRoot.Q<Button>("hud-party").ClassListContains("visible"));

            List<Button> closeButtons = fixture.PartyBuild.Query<Button>().ToList();
            int visibleClose = 0;
            for (int i = 0; i < closeButtons.Count; i++)
            {
                if (fixture.IsShown(closeButtons[i]) && closeButtons[i].text == "Close")
                {
                    visibleClose++;
                }
            }

            Assert.AreEqual(1, visibleClose);
        }

        [Test]
        public void GivenASelectedCharacter_WhenTheStatBlockIsShown_ThenStatLabelsAndResourceLinesDoNotOverlap()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();
            LayoutAt(fixture, 1920f, 1080f);
            fixture.View.Refresh();
            ScrollView paperdoll = fixture.PartyBuild.Q<ScrollView>("build-paperdoll-scroll");
            VisualElement statsBeforeScroll = fixture.PartyBuild.Q("build-stat-row");
            if (paperdoll != null && statsBeforeScroll != null)
            {
                paperdoll.ScrollTo(statsBeforeScroll);
            }

            ForceLayout(fixture.HudRoot);

            VisualElement stats = fixture.PartyBuild.Q("build-stat-row");
            VisualElement resources = fixture.PartyBuild.Q("build-resource-bars");
            Assert.IsNotNull(stats);
            Assert.IsNotNull(resources);
            Assert.AreEqual("Power", StatLabel(stats, 0));
            Assert.AreEqual("Toughness", StatLabel(stats, 1));
            Assert.AreEqual("Speed", StatLabel(stats, 2));
            Assert.AreEqual("Armor", StatLabel(stats, 3));
            Assert.AreEqual("Crit", StatLabel(stats, 4));
            Assert.AreEqual("Range", StatLabel(stats, 5));
            Assert.AreEqual("Health", ResourceCaption(fixture, 0));
            Assert.AreEqual("Mana", ResourceCaption(fixture, 1));
            Assert.AreEqual("Armor", ResourceCaption(fixture, 2));
            Assert.AreEqual("Action Points", ResourceCaption(fixture, 3));
            Assert.IsTrue(HasLayout(stats), "stat row layout");
            Assert.IsTrue(HasLayout(resources), "resource bars layout");
            Assert.IsFalse(Overlaps(stats.worldBound, resources.worldBound));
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
            Label seatMana = town.PartyBuild.Q("prepare-seat-0").Q<Label>("prepare-seat-mana");
            Assert.AreEqual("Health " + expected.Health + " / " + expected.MaxHealth, seatHealth.text);
            Assert.AreEqual("Mana " + expected.Mana + " / " + expected.MaxMana, seatMana.text);
            Assert.AreEqual(expected.Health + " / " + expected.MaxHealth, PaperdollResource(town, "Health"));
            Assert.AreEqual(expected.Mana + " / " + expected.MaxMana, PaperdollResource(town, "Mana"));
            Assert.AreEqual(expected.ActionPoints + " / " + expected.MaxActionPoints, PaperdollResource(town, "Action Points"));

            PartyOverlayRoutingFixture combat = PartyOverlayRoutingFixture.Combat();
            CombatSession combatSession = combat.Session.Adventure.CurrentCombat;
            if (!combatSession.isReady)
            {
                combatSession.StartTurns();
            }

            int guard = 0;
            while (!combatSession.EncounterSnapshot().CanActSelected && !combatSession.isOver && guard < 8)
            {
                combatSession.AdvanceToNextGroup();
                guard++;
            }

            combat.Hud.Refresh();
            CharacterSnapshot snapshot = combatSession.EncounterSnapshot().Character(combatSession.Selected);
            Assert.IsNotNull(snapshot);
            Assert.AreEqual("party", snapshot.Side);

            Assert.IsNotNull(snapshot);
            PartyCharacterResources combatExpected = PartyCharacterResources.FromCombat(snapshot);
            VisualElement card = FindPartyCard(combat.HudRoot, snapshot.DisplayName);
            Assert.IsNotNull(card, "Combat Party list card");
            Label listHealth = card.Q<Label>("party-hp");
            Label listMana = card.Q<Label>("party-mana");
            Label listAp = card.Q<Label>("party-ap");
            Label actionHealth = combat.HudRoot.Q<Label>("character-hp");
            Label actionMana = combat.HudRoot.Q<Label>("character-mana");
            Label actionAp = combat.HudRoot.Q<Label>("character-ap-text");
            Assert.AreEqual(combatExpected.Health + "/" + combatExpected.MaxHealth, listHealth.text);
            Assert.AreEqual(combatExpected.Mana + "/" + combatExpected.MaxMana, listMana.text);
            Assert.AreEqual("AP " + combatExpected.ActionPoints + "/" + combatExpected.MaxActionPoints, listAp.text);
            Assert.AreEqual(combatExpected.Health + "/" + combatExpected.MaxHealth, actionHealth.text);
            Assert.AreEqual(combatExpected.Mana + "/" + combatExpected.MaxMana, actionMana.text);
            Assert.AreEqual(combatExpected.ActionPoints + " / " + combatExpected.MaxActionPoints + " AP", actionAp.text);
            Label inspectName = combat.HudRoot.Q<Label>("inspect-name");
            Label inspectBody = combat.HudRoot.Q<Label>("inspect-body");
            Assert.AreEqual(snapshot.DisplayName, inspectName.text);
            StringAssert.Contains("Health " + combatExpected.Health + "/" + combatExpected.MaxHealth, inspectBody.text);
            StringAssert.Contains("Mana " + combatExpected.Mana + "/" + combatExpected.MaxMana, inspectBody.text);
            StringAssert.Contains("AP " + combatExpected.ActionPoints + "/" + combatExpected.MaxActionPoints, inspectBody.text);

            ICharacterTemplate combatMember = FindMember(combat.Session.Party, snapshot.TemplateId);
            combat.Hud.ShowParty(combat.Catalog, combat.Session.Party);
            combat.Hud.Refresh();
            combat.View.SelectPartyMember(combatMember);
            combat.View.Refresh();
            LayoutAt(combat, 1920f, 1080f);
            Assert.AreEqual(combatExpected.Health + " / " + combatExpected.MaxHealth, PaperdollResource(combat, "Health"));
            Assert.AreEqual(combatExpected.Mana + " / " + combatExpected.MaxMana, PaperdollResource(combat, "Mana"));
            Assert.AreEqual(combatExpected.ActionPoints + " / " + combatExpected.MaxActionPoints, PaperdollResource(combat, "Action Points"));
            AssertCombatPartyCardReadoutVisible(combat, snapshot.DisplayName, combatExpected);

            combat.Hud.ClosePartyBuild();
            combat.Hud.Refresh();

            int hoverIndex = FirstAffordableAction(combatSession);
            Assert.GreaterOrEqual(hoverIndex, 0);
            combatSession.Submit(CombatCommand.HoverAction(hoverIndex));
            combat.Hud.Refresh();
            int spend = combatSession.EncounterSnapshot().PreviewSpend;
            Assert.Greater(spend, 0);
            Assert.AreEqual(
                Mathf.Max(0, combatExpected.ActionPoints - spend) + " / " + combatExpected.MaxActionPoints + " AP",
                actionAp.text);
            Assert.AreEqual(combatExpected.Health + " / " + combatExpected.MaxHealth, PaperdollResourceAfterOpen(combat, combatMember, "Health"));
        }

        [Test]
        public void GivenThePartyWindowIsOpen_WhenItIsShown_ThenEveryPartyCharacterCanBeReachedAndPlaceholderChromeIsReadable()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();
            LayoutAt(fixture, 1920f, 1080f);
            Assert.GreaterOrEqual(fixture.Session.Party.PartyMembers.Count, 3);

            ScrollView scroll = fixture.PartyBuild.Q<ScrollView>("party-character-scroll");
            Assert.IsNotNull(scroll);
            VisualElement lastSeat = fixture.PartyBuild.Q("prepare-seat-" + (fixture.Session.Party.PartyMembers.Count - 1));
            Assert.IsNotNull(lastSeat);
            scroll.ScrollTo(lastSeat);
            ForceLayout(fixture.HudRoot);
            Assert.IsTrue(fixture.IsShown(lastSeat));
            Assert.IsTrue(HasLayout(lastSeat), "last seat layout");
            Assert.IsTrue(HasLayout(scroll), "party scroll layout");
            Rect seat = lastSeat.worldBound;
            Rect viewport = scroll.contentViewport.worldBound;
            Assert.GreaterOrEqual(seat.yMin, viewport.yMin - 1f, "last seat top");
            Assert.LessOrEqual(seat.yMax, viewport.yMax + 1f, "last seat bottom");
            Assert.GreaterOrEqual(seat.xMin, viewport.xMin - 1f, "last seat left");
            Assert.LessOrEqual(seat.xMax, viewport.xMax + 1f, "last seat right");
            Label lastMana = lastSeat.Q<Label>("prepare-seat-mana");
            Assert.IsNotNull(lastMana);
            Assert.IsTrue(HasLayout(lastMana), "last seat mana layout");
            Assert.GreaterOrEqual(lastMana.worldBound.yMin, viewport.yMin - 1f, "last seat mana top");
            Assert.LessOrEqual(lastMana.worldBound.yMax, viewport.yMax + 1f, "last seat mana bottom");

            Label supportHeading = fixture.PartyBuild.Q<Label>(className: "build-support-heading");
            Assert.IsNotNull(supportHeading);
            Assert.AreEqual("Support", supportHeading.text);
            AssertMinFont(supportHeading, 21f);
            var supportSlots = fixture.PartyBuild.Query(className: "build-support-link").ToList();
            Assert.Greater(supportSlots.Count, 0);
            AssertNoOverlapAmong(supportSlots);
            for (int i = 0; i < supportSlots.Count; i++)
            {
                Label caption = supportSlots[i].Q<Label>(className: "icon-slot-caption");
                Assert.IsTrue(caption == null || caption.resolvedStyle.display == DisplayStyle.None);
            }

            DropdownField sort = fixture.PartyBuild.Q<DropdownField>("build-stash-sort");
            Assert.IsNotNull(sort);
            Assert.AreEqual("Sort", sort.label);
            Assert.IsFalse(string.IsNullOrEmpty(sort.value));
            AssertMinFont(sort, 21f);

            VisualElement stray = fixture.PartyBuild.Q("build-stash").Q(className: "unity-scroll-view__horizontal-scroller");
            if (stray != null)
            {
                Assert.AreEqual(DisplayStyle.None, stray.resolvedStyle.display);
            }
        }

        [Test]
        public void GivenCombatPartyCards_WhenTheScreenIsShown_ThenEachCardShowsNameConditionAndActionPointsInsideTheCard()
        {
            AssertCombatPartyCardReadoutsInsideCards(1920f, 1080f, 21f);
            PartyOverlayRoutingFixture.DestroyPanels();
            AssertCombatPartyCardReadoutsInsideCards(1280f, 720f, 14f);
        }

        [Test]
        public void GivenTownPartyOrCombat_WhenTextIsResolved_ThenTouchedFontSizesMeetTheMinimumScale()
        {
            AssertTouchedFonts(1920f, 1080f, 21f);
            PartyOverlayRoutingFixture.DestroyPanels();
            AssertTouchedFonts(1280f, 720f, 14f);
        }

        private static void AssertTouchedFonts(float width, float height, float minimumScreenSize)
        {
            PartyOverlayRoutingFixture town = PartyOverlayRoutingFixture.TownPrepareClosed();
            LayoutAt(town, width, height);
            AssertMinScreenFont(town.HudRoot.Q<Button>("town-party"), width, minimumScreenSize);
            AssertMinScreenFont(town.HudRoot.Q<Button>("town-embark"), width, minimumScreenSize);
            AssertMinScreenFont(town.HudRoot.Q<Label>(className: "town-copy"), width, minimumScreenSize);

            town.OpenParty();
            LayoutAt(town, width, height);
            AssertMinScreenFont(town.PartyBuild.Q<Label>("party-build-title"), width, minimumScreenSize);
            Label health = town.PartyBuild.Q("prepare-seat-0").Q<Label>("prepare-seat-health");
            AssertMinScreenFont(health, width, minimumScreenSize);
            Assert.IsTrue(HasLayout(town.HudRoot.Q<Button>("town-party")) || !town.ScreenVisible("town-screen"));

            PartyOverlayRoutingFixture combat = PartyOverlayRoutingFixture.Combat();
            LayoutAt(combat, width, height);
            AssertMinScreenFont(combat.HudRoot.Q<Label>("combat-quest"), width, minimumScreenSize);
            AssertMinScreenFont(combat.HudRoot.Q<Label>("character-name"), width, minimumScreenSize);
            AssertMinScreenFont(combat.HudRoot.Q<Label>("character-hp"), width, minimumScreenSize);
        }

        private static void AssertCombatPartyCardReadoutsInsideCards(float width, float height, float minimumScreenSize)
        {
            PartyOverlayRoutingFixture combat = PartyOverlayRoutingFixture.Combat();
            CombatSession combatSession = combat.Session.Adventure.CurrentCombat;
            if (!combatSession.isReady)
            {
                combatSession.StartTurns();
            }

            int guard = 0;
            while (!combatSession.EncounterSnapshot().CanActSelected && !combatSession.isOver && guard < 8)
            {
                combatSession.AdvanceToNextGroup();
                guard++;
            }

            combat.Hud.Refresh();
            LayoutAt(combat, width, height);
            VisualElement party = combat.HudRoot.Q("party");
            Assert.IsNotNull(party);
            Assert.Greater(party.childCount, 0);
            for (int i = 0; i < party.childCount; i++)
            {
                VisualElement card = party[i];
                AssertCardLabelInside(card, "party-name", width, minimumScreenSize);
                AssertCardLabelInside(card, "party-condition", width, minimumScreenSize);
                AssertCardLabelInside(card, "party-ap", width, minimumScreenSize);
                Label classLabel = card.Q<Label>("party-class");
                Assert.IsNotNull(classLabel);
                Assert.IsFalse(string.IsNullOrEmpty(classLabel.text), "party-class");
                Assert.IsTrue(RectInside(card.worldBound, classLabel.worldBound), "party-class outside card " + classLabel.worldBound + " card " + card.worldBound);
                Label health = card.Q<Label>("party-hp");
                Assert.IsNotNull(health);
                Assert.IsFalse(string.IsNullOrEmpty(health.text), "party-hp");
                Assert.IsTrue(RectInside(card.worldBound, health.worldBound), "party-hp outside card " + health.worldBound + " card " + card.worldBound);
                Label mana = card.Q<Label>("party-mana");
                if (mana != null && mana.resolvedStyle.display != DisplayStyle.None)
                {
                    Assert.IsTrue(RectInside(card.worldBound, mana.worldBound), "party-mana outside card " + mana.worldBound + " card " + card.worldBound);
                }
            }

            VisualElement last = party[party.childCount - 1];
            VisualElement actionBar = combat.HudRoot.Q("action-bar");
            VisualElement character = combat.HudRoot.Q("character");
            Assert.AreEqual(DisplayStyle.Flex, actionBar.resolvedStyle.display);
            Assert.LessOrEqual(last.worldBound.yMax, actionBar.worldBound.yMin + 1f, "last party card overlaps action bar");
            Assert.IsFalse(Overlaps(last.worldBound, character.worldBound), "last party card overlaps character panel");
        }

        private static void AssertCardLabelInside(VisualElement card, string labelName, float layoutWidth, float minimumScreenSize)
        {
            Label label = card.Q<Label>(labelName);
            Assert.IsNotNull(label, labelName);
            Assert.AreNotEqual(DisplayStyle.None, label.resolvedStyle.display, labelName + " hidden");
            Assert.IsFalse(string.IsNullOrEmpty(label.text), labelName + " empty");
            Assert.Greater(label.worldBound.width, 0f, labelName + " width");
            Assert.GreaterOrEqual(label.worldBound.height, minimumScreenSize - 1f, labelName + " clipped height " + label.worldBound.height);
            Assert.IsTrue(
                RectInside(card.worldBound, label.worldBound),
                labelName + " " + label.worldBound + " outside card " + card.worldBound);
            AssertMinScreenFont(label, layoutWidth, minimumScreenSize);
        }

        private static bool RectInside(Rect outer, Rect inner)
        {
            return inner.xMin >= outer.xMin - 1f
                && inner.xMax <= outer.xMax + 1f
                && inner.yMin >= outer.yMin - 1f
                && inner.yMax <= outer.yMax + 1f;
        }

        private static void LayoutAt(PartyOverlayRoutingFixture fixture, float width, float height)
        {
            fixture.HudRoot.style.width = width;
            fixture.HudRoot.style.height = height;
            fixture.Hud.Refresh();
            ForceLayout(fixture.HudRoot);
        }

        private static void ForceLayout(VisualElement root)
        {
            if (root == null || root.panel == null)
            {
                return;
            }

            System.Reflection.MethodInfo validate = root.panel.GetType().GetMethod(
                "ValidateLayout",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            if (validate != null)
            {
                validate.Invoke(root.panel, null);
            }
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
            AssertMinScreenFont(button, 1920f, 21f);
        }

        private static void AssertMinFont(VisualElement element, float minimum)
        {
            AssertMinScreenFont(element, 1920f, minimum);
        }

        private static void AssertMinScreenFont(VisualElement element, float layoutWidth, float minimumScreenSize)
        {
            Assert.IsNotNull(element);
            float rendered = ResolvedFontSize(element);
            Assert.IsFalse(float.IsNaN(rendered));
            Assert.Greater(rendered, 0f, element.name + " resolved font size");
            float scale = element.panel != null && element.panel.scaledPixelsPerPoint > 0f
                ? element.panel.scaledPixelsPerPoint
                : 1f;
            float authored = rendered / scale;
            Assert.GreaterOrEqual(authored, 21f, element.name + " authored font size");
            if (layoutWidth < 1920f)
            {
                Assert.GreaterOrEqual(rendered, 14f, element.name + " rendered font size");
            }
            else
            {
                Assert.GreaterOrEqual(authored, minimumScreenSize, element.name + " authored font size");
            }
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

        private static string PaperdollResourceAfterOpen(
            PartyOverlayRoutingFixture fixture,
            ICharacterTemplate member,
            string label)
        {
            fixture.Hud.ShowParty(fixture.Catalog, fixture.Session.Party);
            fixture.Hud.Refresh();
            fixture.View.SelectPartyMember(member);
            fixture.View.Refresh();
            return PaperdollResource(fixture, label);
        }

        private static string ResourceCaption(PartyOverlayRoutingFixture fixture, int index)
        {
            VisualElement bars = fixture.PartyBuild.Q("build-resource-bars");
            Label caption = bars[index].Q<Label>(className: "build-resource-label");
            return caption != null ? caption.text : null;
        }

        private static CharacterSnapshot FirstPartySnapshot(CombatSession combatSession)
        {
            CombatEncounterSnapshot encounter = combatSession.EncounterSnapshot();
            for (int i = 0; i < encounter.Characters.Count; i++)
            {
                CharacterSnapshot candidate = encounter.Characters[i];
                if (candidate != null && candidate.Side == "party")
                {
                    return candidate;
                }
            }

            Assert.Fail("Combat had no Party Character.");
            return null;
        }

        private static float ResolvedFontSize(VisualElement element)
        {
            float size = element.resolvedStyle.fontSize;
            if (!float.IsNaN(size) && size > 0f)
            {
                return size;
            }

            Label label = element.Q<Label>();
            if (label != null)
            {
                return label.resolvedStyle.fontSize;
            }

            TextElement text = element.Q<TextElement>();
            return text != null ? text.resolvedStyle.fontSize : size;
        }

        private static string StatLabel(VisualElement stats, int index)
        {
            List<VisualElement> chips = stats.Query(className: "build-stat-chip").ToList();
            Assert.Greater(chips.Count, index);
            Label label = chips[index].Q<Label>(className: "build-stat-label");
            return label != null ? label.text : null;
        }

        private static ICharacterTemplate FindMember(PartyModel party, string templateId)
        {
            for (int i = 0; i < party.PartyMembers.Count; i++)
            {
                if (party.PartyMembers[i].Id == templateId)
                {
                    return party.PartyMembers[i];
                }
            }

            Assert.Fail("Party had no Character " + templateId);
            return null;
        }

        private static VisualElement FindPartyCard(VisualElement root, string displayName)
        {
            List<Label> names = root.Query<Label>("party-name").ToList();
            for (int i = 0; i < names.Count; i++)
            {
                if (names[i].text == displayName)
                {
                    return names[i].parent != null ? names[i].parent.parent : names[i];
                }
            }

            return root.Q("party-card-0");
        }

        private static int FirstAffordableAction(CombatSession combatSession)
        {
            int selected = combatSession.Selected;
            CombatEncounterSnapshot snapshot = combatSession.EncounterSnapshot();
            IReadOnlyList<ActionBarShortcut> slots = snapshot.ActionBarSlots;
            for (int i = 0; i < slots.Count; i++)
            {
                if (combatSession.Actions.Check(selected, i) == "" && combatSession.Actions.Cost(selected, i) > 0)
                {
                    return i;
                }
            }

            return -1;
        }

        private static void AssertCombatPartyCardReadoutVisible(
            PartyOverlayRoutingFixture combat,
            string displayName,
            PartyCharacterResources expected)
        {
            VisualElement row = combat.PartyBuild.Q("build-partyMember-row");
            Assert.IsNotNull(row);
            Assert.AreEqual(DisplayStyle.Flex, row.resolvedStyle.display);
            VisualElement pick = null;
            for (int i = 0; i < row.childCount; i++)
            {
                Label name = row[i].Q<Label>(className: "build-partyMember-name");
                if (name != null && name.text == displayName)
                {
                    pick = row[i];
                    break;
                }
            }

            Assert.IsNotNull(pick, "Combat Party card for " + displayName);
            Label cardName = pick.Q<Label>(className: "build-partyMember-name");
            Label cardHealth = pick.Q<Label>("build-partyMember-health");
            Label cardMana = pick.Q<Label>("build-partyMember-mana");
            Assert.AreEqual(expected.Health + " / " + expected.MaxHealth, cardHealth.text);
            if (expected.MaxMana > 0)
            {
                Assert.IsNotNull(cardMana);
                Assert.AreEqual(expected.Mana + " / " + expected.MaxMana, cardMana.text);
            }

            Assert.IsTrue(HasLayout(pick), "combat party card layout");
            Assert.IsTrue(HasLayout(cardName), "combat party card name layout");
            Assert.IsTrue(HasLayout(cardHealth), "combat party card health layout");
            Assert.GreaterOrEqual(cardName.worldBound.xMin, pick.worldBound.xMin - 1f, "combat party name left");
            Assert.LessOrEqual(cardName.worldBound.xMax, pick.worldBound.xMax + 1f, "combat party name right");
            Assert.GreaterOrEqual(cardName.worldBound.yMin, pick.worldBound.yMin - 1f, "combat party name top");
            Assert.LessOrEqual(cardName.worldBound.yMax, pick.worldBound.yMax + 1f, "combat party name bottom");
            Assert.GreaterOrEqual(cardHealth.worldBound.yMin, pick.worldBound.yMin - 1f, "combat party health top");
            Assert.LessOrEqual(cardHealth.worldBound.yMax, pick.worldBound.yMax + 1f, "combat party health bottom");
            if (cardMana != null)
            {
                Assert.IsTrue(HasLayout(cardMana), "combat party card mana layout");
                Assert.LessOrEqual(cardMana.worldBound.yMax, pick.worldBound.yMax + 1f, "combat party mana bottom");
            }
        }

        private static void AssertNoOverlapAmong(List<VisualElement> elements)
        {
            for (int i = 0; i < elements.Count; i++)
            {
                Assert.IsTrue(HasLayout(elements[i]), "missing layout " + elements[i].name);
                for (int j = i + 1; j < elements.Count; j++)
                {
                    Assert.IsTrue(HasLayout(elements[j]), "missing layout " + elements[j].name);
                    Assert.IsFalse(
                        Overlaps(elements[i].worldBound, elements[j].worldBound),
                        elements[i].name + " overlaps " + elements[j].name);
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
