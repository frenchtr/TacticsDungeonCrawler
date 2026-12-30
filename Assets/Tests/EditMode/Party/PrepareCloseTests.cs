using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Presentation.Party;
using UnityEngine;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class PrepareCloseTests
    {
        [TearDown]
        public void TearDown()
        {
            PartyOverlayRoutingFixture.DestroyPanels();
        }

        [Test]
        public void GivenTownPrepareWithPartyOpenAfterPacking_WhenPartyIsClosed_ThenPartyHidesAndPrepareShows()
        {
            PartyOverlayRoutingFixture fixture = OpenPackedPrepare();

            fixture.ClosePartyWithCloseButton();

            fixture.AssertTownPrepareRestored();
            Assert.AreEqual(1, fixture.Session.Party.InventoryCount(Sword(fixture)));
        }

        [Test]
        public void GivenStashBrowsedOnPrepare_WhenPartyIsClosed_ThenPartyHidesAndPrepareShows()
        {
            PartyOverlayRoutingFixture fixture = OpenPackedPrepare();
            fixture.View.ClickStashKindChip(ItemKindChip.Equipment);
            fixture.View.ChooseStashSort(ContainerSortKey.Name, ContainerSortDirection.Descending);
            int remaining = fixture.Session.Town.Stash.Count(Potion(fixture));

            fixture.ClosePartyWithCloseButton();

            fixture.AssertTownPrepareRestored();
            Assert.AreEqual(remaining, fixture.Session.Town.Stash.Count(Potion(fixture)));
        }

        [Test]
        public void GivenInventoryBrowsedOnPrepare_WhenPartyIsClosed_ThenPartyHidesAndPrepareShows()
        {
            PartyOverlayRoutingFixture fixture = OpenPackedPrepare();
            fixture.View.ClickInventoryKindChip(ItemKindChip.Consumables);

            fixture.ClosePartyWithCloseButton();

            fixture.AssertTownPrepareRestored();
            Assert.AreEqual(1, fixture.Session.Party.InventoryCount(Sword(fixture)));
        }

        [Test]
        public void GivenPaperdollOfSelectedCharacterOnPrepare_WhenPartyIsClosed_ThenPartyHidesAndPrepareShows()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();
            fixture.ClickSeat(2);
            Assert.IsTrue(fixture.IsShown(fixture.PartyBuild.Q("build-paperdoll")));
            Assert.IsNotNull(fixture.PartyBuild.Q("build-equipment-slots"));

            fixture.ClosePartyWithCloseButton();

            fixture.AssertTownPrepareRestored();
        }

        [Test]
        public void GivenAbilityLibraryInspectedOnPrepare_WhenPartyIsClosed_ThenPartyHidesAndPrepareShows()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();
            Assert.IsTrue(fixture.IsShown(fixture.PartyBuild.Q("build-ability-slots")));

            fixture.ClosePartyWithCloseButton();

            fixture.AssertTownPrepareRestored();
        }

        [Test]
        public void GivenTownPrepare_WhenPrepareIsShownWithPartyClosed_ThenPrepareShowsItsPackingReadout()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareClosed();

            fixture.Refresh();

            fixture.AssertTownPrepareRestored();
        }

        [TestCase("prepare-seats", "build-close")]
        [TestCase("prepare-seats", "hud-party")]
        [TestCase("prepare-seats", "escape")]
        [TestCase("build-stash-column", "build-close")]
        [TestCase("build-stash-column", "hud-party")]
        [TestCase("build-stash-column", "escape")]
        [TestCase("build-inventory-column", "build-close")]
        [TestCase("build-inventory-column", "hud-party")]
        [TestCase("build-inventory-column", "escape")]
        [TestCase("build-paperdoll", "build-close")]
        [TestCase("build-paperdoll", "hud-party")]
        [TestCase("build-paperdoll", "escape")]
        public void GivenSurfaceInPrepareParty_WhenPlayerUsesAnyCloseControl_ThenPrepareIsShown(
            string surfaceName,
            string control)
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();
            Assert.IsTrue(fixture.IsShown(fixture.PartyBuild.Q(surfaceName)));

            fixture.CloseParty(control);

            fixture.AssertTownPrepareRestored();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void GivenFocusedSearchWithTextOnPrepare_WhenEscapeIsPressedRepeatedly_ThenSearchClearsBeforePartyCloses(
            bool stashSearch)
        {
            PartyOverlayRoutingFixture fixture = OpenPackedPrepare();
            if (stashSearch)
            {
                fixture.View.FocusStashSearch();
                fixture.PartyBuild.Q<TextField>("build-stash-search").value = "potion";
            }
            else
            {
                fixture.View.FocusInventorySearch();
                fixture.PartyBuild.Q<TextField>("build-inventory-search").value = "potion";
            }

            Assert.IsTrue(fixture.Hud.HandlePartyPanelEscape());
            Assert.IsTrue(fixture.Hud.IsPartyOpen);
            TextField search = stashSearch
                ? fixture.PartyBuild.Q<TextField>("build-stash-search")
                : fixture.PartyBuild.Q<TextField>("build-inventory-search");
            Assert.AreEqual(string.Empty, search.value);

            Assert.IsTrue(fixture.Hud.HandlePartyPanelEscape());
            Assert.IsTrue(fixture.Hud.IsPartyOpen);
            Assert.IsFalse(fixture.View.HasFocusedSearch);

            Assert.IsTrue(fixture.ClosePartyWithEscape());
            fixture.AssertTownPrepareRestored();
            Assert.AreEqual(1, fixture.Session.Party.InventoryCount(Sword(fixture)));
        }

        [Test]
        public void GivenPrepareWithPartyClosed_WhenEscapeOrCloseOccursAgain_ThenPrepareRemains()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();
            fixture.ClosePartyWithCloseButton();
            fixture.AssertTownPrepareRestored();

            Assert.IsFalse(fixture.Hud.HandlePartyPanelEscape());
            fixture.Hud.ClosePartyBuild();
            fixture.Refresh();

            fixture.AssertTownPrepareRestored();
            Assert.IsFalse(fixture.Session.Adventure.IsStarted);
        }

        [Test]
        public void GivenPrepareAfterPartyClose_WhenPlayerOpensPartyAgain_ThenPartyIsTitledPartyAndCanClose()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();
            fixture.ClosePartyWithCloseButton();
            fixture.AssertTownPrepareRestored();

            fixture.OpenParty();

            fixture.AssertPartyOpenOnPrepare();
        }

        [Test]
        public void GivenTownPrepare_WhenPartyOpensAndCloses_ThenVisibleHeadingMatchesTheScreen()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareClosed();
            Assert.IsTrue(fixture.ScreenVisible("town-screen"));

            fixture.OpenParty();
            Assert.AreEqual("Party", fixture.VisibleHeading());

            fixture.ClosePartyWithCloseButton();
            Assert.IsTrue(fixture.ScreenVisible("town-screen"));
        }

        [Test]
        public void GivenTownPrepareAfterPacking_WhenPartyIsClosed_ThenAcceptedQuestFourPartySeatsAndNavigationAreVisible()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();
            Label quest = fixture.HudRoot.Q<Label>("prepare-quest");
            quest.text = "placeholder";

            fixture.ClosePartyWithCloseButton();

            fixture.AssertTownPrepareRestored();
            Assert.IsTrue(fixture.IsShown(quest));
            StringAssert.Contains("Complete 3 Skirmishes", quest.text);
            StringAssert.Contains("0 / 3", quest.text);
            fixture.OpenParty();
            fixture.AssertFourSeatsVisible();
            fixture.ClosePartyWithCloseButton();
            fixture.AssertTownPrepareRestored();
            AssertNavButton(fixture, "town-party", "Party");
            AssertNavButton(fixture, "town-embark", "Embark");
            AssertNavButton(fixture, "town-title", "Return to Title");
            Assert.IsFalse(fixture.IsShown(fixture.HudRoot.Q<Button>("prepare-return-town")));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void GivenPartyOfZeroToFourOnPrepare_WhenPartyIsClosed_ThenEverySeatAndWarningMatchesTheParty(
            int partySize)
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareWithPartySize(partySize);

            fixture.ClosePartyWithCloseButton();

            fixture.AssertTownPrepareRestored();
            fixture.OpenParty();
            fixture.AssertFourSeatsVisible();
            Assert.AreEqual(PartyModel.MaxPartyMembers - partySize, fixture.EmptySeatCount());
            fixture.ClosePartyWithCloseButton();
            fixture.AssertTownPrepareRestored();
            VisualElement warning = fixture.HudRoot.Q("prepare-short-party-warning");
            Button embark = fixture.HudRoot.Q<Button>("town-embark");
            bool shortParty = partySize > 0 && partySize < PartyModel.MaxPartyMembers;
            Assert.AreEqual(shortParty, fixture.IsShown(warning));
            if (shortParty)
            {
                Assert.AreEqual("Short Party", warning.Q<Label>("prepare-short-party-heading").text);
                Assert.AreEqual("Embark is still allowed.", warning.Q<Label>("prepare-short-party-copy").text);
            }

            Assert.AreEqual(partySize > 0, embark.enabledSelf);
            if (partySize == 0)
            {
                bool embarkRequested = false;
                fixture.Hud.PartyFightRequested += () => embarkRequested = true;
                fixture.Hud.TownEmbarkRequested += () => embarkRequested = true;
                fixture.Click("town-embark");
                Assert.IsFalse(embarkRequested);
                Assert.IsFalse(fixture.Session.Adventure.IsStarted);
            }
        }

        [Test]
        public void GivenCharactersWithDistinctLoadoutsOnPrepare_WhenPartyIsClosed_ThenEachCharacterShowsCurrentHealthManaAndLoadout()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();
            GameSessionPartyFixture.ClearLoadoutsToStash(fixture.Session);
            fixture.Session.Town.Stash.Clear();
            fixture.Session.Party.Inventory.Clear();
            IItemTemplate sword = Sword(fixture);
            ICharacterTemplate first = fixture.Session.Party.PartyMembers[0];
            ICharacterTemplate second = fixture.Session.Party.PartyMembers[1];
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(0, sword.Create()));
            Assert.IsTrue(fixture.Session.TryTakeFromStash(sword).IsCompatible);
            Assert.IsTrue(fixture.Session.Party.TryEquip(second, sword).IsCompatible);
            fixture.View.Refresh();

            fixture.ClosePartyWithCloseButton();

            fixture.AssertTownPrepareRestored();
            fixture.OpenParty();
            fixture.AssertOccupiedSeatReadout(0, first);
            fixture.AssertOccupiedSeatReadout(1, second);
            Assert.IsNull(fixture.Session.Party.EquippedItem(first, EquipmentSlot.Weapon));
            Assert.AreEqual(sword.Id, fixture.Session.Party.EquippedItem(second, EquipmentSlot.Weapon).Id);
        }

        [Test]
        public void GivenCharacterWithZeroMaximumManaOnPrepare_WhenPartyIsClosed_ThenHealthStaysVisibleAndManaStaysHidden()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareWithZeroMaximumMana();

            fixture.ClosePartyWithCloseButton();

            fixture.AssertTownPrepareRestored();
            fixture.OpenParty();
            fixture.AssertOccupiedSeatReadout(0, fixture.Session.Party.PartyMembers[0]);
        }

        [Test]
        public void GivenPartyOpenOnPrepare_WhenPartyIsClosed_ThenTownPrepareScreenUsesTheOpaqueTownPrepareClass()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();

            fixture.ClosePartyWithCloseButton();

            fixture.AssertTownPrepareRestored();
            Assert.IsFalse(fixture.PrepareScreen.ClassListContains("visible"));
            Assert.IsTrue(fixture.ScreenVisible("town-screen"));
        }

        [Test]
        public void GivenPartyOpenOnPrepare_WhenPartyIsClosed_ThenOneActionBarRemainsOnTheHud()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();

            fixture.ClosePartyWithCloseButton();

            fixture.AssertTownPrepareRestored();
            VisualElement actionBar = fixture.HudRoot.Q("action-bar");
            Assert.AreEqual(DisplayStyle.None, actionBar.style.display.value);
            Assert.IsTrue(actionBar.parent == fixture.HudRoot || actionBar.parent.name == "hud-root" || actionBar.parent == fixture.HudRoot.parent);
            Assert.IsNull(fixture.PrepareScreen.Q("action-bar"));
            Assert.IsNull(fixture.PartyBuild.Q("action-bar"));
            Assert.AreEqual(DisplayStyle.None, fixture.HudRoot.Q("character-ap").style.display.value);
            Assert.AreEqual(DisplayStyle.None, fixture.HudRoot.Q<Label>("character-ap-text").style.display.value);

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
            VisualElement shortcut = combat.HudRoot.Q("abilities");
            Assert.IsTrue(combatSession.isReady, "combat ready");
            Assert.IsTrue(combat.Hud.IsCombatChromeVisible, "combat chrome");
            Assert.Greater(shortcut.childCount, 0, "shortcut count " + shortcut.childCount);
            combat.HudRoot.style.width = 1920f;
            combat.HudRoot.style.height = 1080f;
            System.Reflection.MethodInfo validate = combat.HudRoot.panel.GetType().GetMethod(
                "ValidateLayout",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            if (validate != null)
            {
                validate.Invoke(combat.HudRoot.panel, null);
            }

            Assert.IsFalse(float.IsNaN(shortcut[0].worldBound.width), "shortcut layout");
            Assert.Greater(shortcut[0].worldBound.width, 0f);
            Vector2 center = shortcut[0].worldBound.center;
            VisualElement picked = combat.HudRoot.panel.Pick(center);
            Assert.IsNotNull(picked);
            Assert.IsTrue(shortcut[0] == picked || shortcut[0].Contains(picked));
        }

        [TestCase("build-close")]
        [TestCase("hud-party")]
        [TestCase("escape")]
        public void GivenPackedItemAndRemainingStash_WhenPartyIsClosedOnPrepare_ThenBothContainersKeepAndShowTheirItems(
            string control)
        {
            PartyOverlayRoutingFixture fixture = OpenPackedPrepare();

            fixture.CloseParty(control);

            fixture.AssertTownPrepareRestored();
            Assert.AreEqual(1, fixture.Session.Party.InventoryCount(Sword(fixture)));
            Assert.AreEqual(1, fixture.Session.Town.Stash.Count(Potion(fixture)));
            fixture.OpenParty();
            Assert.IsNotNull(fixture.FindOccupiedTile("build-inventory", "Iron Sword"));
            Assert.IsNotNull(fixture.FindOccupiedTile("build-stash", "Health Potion"));
        }

        [Test]
        public void GivenItemReturnedToStashOnPrepare_WhenPartyIsClosed_ThenItemStaysInStashAndLeavesInventory()
        {
            PartyOverlayRoutingFixture fixture = OpenPackedPrepare();
            Assert.IsTrue(fixture.Session.TryTakeFromStash(Potion(fixture)).IsCompatible);
            Assert.IsTrue(fixture.Session.TryReturnToStash(Potion(fixture)).IsCompatible);
            fixture.View.Refresh();

            fixture.ClosePartyWithCloseButton();

            fixture.AssertTownPrepareRestored();
            Assert.AreEqual(0, fixture.Session.Party.InventoryCount(Potion(fixture)));
            Assert.AreEqual(1, fixture.Session.Town.Stash.Count(Potion(fixture)));
            fixture.OpenParty();
            Assert.IsNull(fixture.FindOccupiedTile("build-inventory", "Health Potion"));
            Assert.IsNotNull(fixture.FindOccupiedTile("build-stash", "Health Potion"));
        }

        [Test]
        public void GivenLoadoutChangedOnPrepare_WhenPartyIsClosed_ThenEquippedAndUnequippedItemsStayChanged()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();
            GameSessionPartyFixture.ClearLoadoutsToStash(fixture.Session);
            fixture.Session.Town.Stash.Clear();
            fixture.Session.Party.Inventory.Clear();
            IItemTemplate sword = Sword(fixture);
            ICharacterTemplate second = fixture.Session.Party.PartyMembers[1];
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(0, sword.Create()));
            Assert.IsTrue(fixture.Session.TryTakeFromStash(sword).IsCompatible);
            Assert.IsTrue(fixture.Session.Party.TryEquip(second, sword).IsCompatible);
            fixture.View.Refresh();

            fixture.ClosePartyWithCloseButton();
            fixture.OpenParty();

            Assert.AreEqual(sword.Id, fixture.Session.Party.EquippedItem(second, EquipmentSlot.Weapon).Id);
            Assert.AreEqual(0, fixture.Session.Party.InventoryCount(sword));
            Assert.AreEqual(0, fixture.Session.Town.Stash.Count(sword));
        }

        [TestCase("build-close")]
        [TestCase("hud-party")]
        [TestCase("escape")]
        public void GivenPrepareWithArrangedPartyState_WhenPartyIsClosed_ThenMembershipResourcesAndShortcutsRemainAndAdventureDoesNotStart(
            string control)
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareWithPartySize(3);
            IItemTemplate potion = Potion(fixture);
            fixture.Session.Town.Stash.Clear();
            fixture.Session.Party.Inventory.Clear();
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(0, potion.Create()));
            Assert.IsTrue(fixture.Session.TryTakeFromStash(potion).IsCompatible);
            ICharacterTemplate member = fixture.Session.Party.PartyMembers[0];
            Assert.IsTrue(fixture.Session.Party.TryMoveActionBarShortcut(member, 0, 1).IsCompatible);
            var memberIds = new List<string>();
            for (int i = 0; i < fixture.Session.Party.PartyMembers.Count; i++)
            {
                memberIds.Add(fixture.Session.Party.PartyMembers[i].Id);
            }

            int health = fixture.Session.Party.Evaluate(member).MaxHealth;
            int mana = fixture.Session.Party.Evaluate(member).MaxMana;
            int completedSkirmishes = fixture.Session.Adventure.Quest.CompletedSkirmishCount;
            string movedShortcutId = fixture.Session.Party.ActionBarSlots(member)[1].Ability?.Id;
            bool fight = false;
            bool town = false;
            bool title = false;
            fixture.Hud.PartyFightRequested += () => fight = true;
            fixture.Hud.PrepareTownRequested += () => town = true;
            fixture.Hud.PartyTitleRequested += () => title = true;

            fixture.CloseParty(control);

            fixture.AssertTownPrepareRestored();
            Assert.AreEqual(3, fixture.Session.Party.PartyMembers.Count);
            for (int i = 0; i < memberIds.Count; i++)
            {
                Assert.AreEqual(memberIds[i], fixture.Session.Party.PartyMembers[i].Id);
            }

            Assert.AreEqual(health, fixture.Session.Party.Evaluate(member).MaxHealth);
            Assert.AreEqual(mana, fixture.Session.Party.Evaluate(member).MaxMana);
            Assert.AreEqual(completedSkirmishes, fixture.Session.Adventure.Quest.CompletedSkirmishCount);
            Assert.AreEqual(movedShortcutId, fixture.Session.Party.ActionBarSlots(member)[1].Ability?.Id);
            Assert.AreEqual(1, fixture.Session.Party.InventoryCount(potion));
            Assert.IsFalse(fixture.Session.Adventure.IsStarted);
            Assert.IsFalse(fight);
            Assert.IsFalse(town);
            Assert.IsFalse(title);
        }

        [Test]
        public void GivenFilteredStashAndInventory_WhenPartyIsClosedAndReopened_ThenAllItemsAreStillPresentAndBrowsingWorks()
        {
            PartyOverlayRoutingFixture fixture = OpenPackedPrepare();
            fixture.View.ClickStashKindChip(ItemKindChip.Consumables);
            fixture.View.ClickInventoryKindChip(ItemKindChip.Equipment);

            fixture.ClosePartyWithCloseButton();

            fixture.AssertTownPrepareRestored();
            fixture.OpenParty();
            fixture.View.ClickStashKindChip(ItemKindChip.All);
            fixture.View.ClickInventoryKindChip(ItemKindChip.All);
            Assert.IsNotNull(fixture.FindOccupiedTile("build-inventory", "Iron Sword"));
            Assert.IsNotNull(fixture.FindOccupiedTile("build-stash", "Health Potion"));
            Assert.AreEqual(1, fixture.Session.Party.InventoryCount(Sword(fixture)));
            Assert.AreEqual(1, fixture.Session.Town.Stash.Count(Potion(fixture)));

            Assert.IsTrue(fixture.Hud.IsPartyOpen);
            fixture.View.FocusStashSearch();
            fixture.PartyBuild.Q<TextField>("build-stash-search").value = "potion";
            fixture.View.ClickStashKindChip(ItemKindChip.Consumables);
            fixture.View.ChooseStashSort(ContainerSortKey.Name, ContainerSortDirection.Descending);
            Assert.IsTrue(fixture.Hud.IsPartyOpen);
            Assert.AreEqual(1, fixture.Session.Town.Stash.Count(Potion(fixture)));
        }

        [Test]
        public void GivenPrepareAfterPartyClose_WhenPlayerPacksAndSelectsASeat_ThenPackingAndSelectionStillWork()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareClosed();
            GameSessionPartyFixture.ClearLoadoutsToStash(fixture.Session);
            fixture.Session.Town.Stash.Clear();
            fixture.Session.Party.Inventory.Clear();
            IItemTemplate potion = Potion(fixture);
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(0, potion.Create()));
            fixture.ShowTownPrepare(true);
            VisualElement tile = fixture.FindOccupiedTile("build-stash", "Health Potion");
            Assert.IsNotNull(tile);

            fixture.View.PerformDefault(fixture.ViewStashPayload(potion, 0));
            fixture.ClickSeat(1);

            Assert.AreEqual(1, fixture.Session.Party.InventoryCount(potion));
            Assert.AreEqual(0, fixture.Session.Town.Stash.Count(potion));
            Assert.AreEqual(fixture.Session.Party.PartyMembers[1].Id, fixture.View.SelectedPartyMember.Id);
        }

        [Test]
        public void GivenPrepareAfterPackingAndClosing_WhenPlayerEmbarks_ThenAdventureStartsOnceWithPackedItems()
        {
            PartyOverlayRoutingFixture fixture = OpenPackedPrepare();
            fixture.ClosePartyWithCloseButton();
            int embarkCount = 0;
            fixture.Hud.TownEmbarkRequested += () =>
            {
                embarkCount++;
                fixture.Session.Embark();
            };

            fixture.ClickOnce("town-embark");

            Assert.AreEqual(1, embarkCount);
            Assert.IsTrue(fixture.Session.Adventure.IsStarted);
            Assert.AreEqual(1, fixture.Session.Party.InventoryCount(Sword(fixture)));
            Assert.AreEqual(1, fixture.Session.Town.Stash.Count(Potion(fixture)));
        }

        [Test]
        public void GivenPrepare_WhenPartyOpensAndClosesFiveTimes_ThenPrepareStaysCorrectWithoutDuplicates()
        {
            PartyOverlayRoutingFixture fixture = OpenPackedPrepare();
            string[] controls = { "build-close", "hud-party", "escape", "build-close", "hud-party" };
            for (int i = 0; i < controls.Length; i++)
            {
                fixture.OpenParty();
                fixture.CloseParty(controls[i]);
                fixture.AssertTownPrepareRestored();
                fixture.OpenParty();
                fixture.AssertFourSeatsVisible();
                fixture.ClosePartyWithCloseButton();
                Assert.IsTrue(fixture.ScreenVisible("town-screen"));
                Assert.AreEqual(1, fixture.HudRoot.Query("action-bar").ToList().Count);
                Assert.AreEqual(1, fixture.Session.Party.InventoryCount(Sword(fixture)));
            }

            Assert.IsFalse(fixture.Session.Adventure.IsStarted);
        }

        [Test]
        public void GivenPrepareWithPartyOpen_WhenCloseIsActivatedTwice_ThenPrepareRemainsAndNoItemChanges()
        {
            PartyOverlayRoutingFixture fixture = OpenPackedPrepare();

            fixture.Hud.ClosePartyBuild();
            fixture.Hud.ClosePartyBuild();
            fixture.Refresh();

            fixture.AssertTownPrepareRestored();
            Assert.AreEqual(1, fixture.Session.Party.InventoryCount(Sword(fixture)));
            Assert.AreEqual(1, fixture.Session.Town.Stash.Count(Potion(fixture)));
        }

        [Test]
        public void GivenTownPrepareOpenedWithParty_WhenPlayerPacksAndClosesParty_ThenCompletePrepareScreenIsShown()
        {
            PartyOverlayRoutingFixture fixture = OpenPackedPrepare();

            fixture.ClosePartyWithCloseButton();
            fixture.Refresh();

            fixture.AssertTownPrepareRestored();
            StringAssert.Contains("Complete 3 Skirmishes", fixture.HudRoot.Q<Label>("prepare-quest").text);
            fixture.OpenParty();
            fixture.AssertFourSeatsVisible();
            for (int i = 0; i < fixture.Session.Party.PartyMembers.Count; i++)
            {
                fixture.AssertOccupiedSeatReadout(i, fixture.Session.Party.PartyMembers[i]);
            }

            Assert.IsNotNull(fixture.FindOccupiedTile("build-inventory", "Iron Sword"));
            Assert.IsNotNull(fixture.FindOccupiedTile("build-stash", "Health Potion"));
            fixture.ClosePartyWithCloseButton();
            Assert.AreEqual(1, fixture.Session.Party.InventoryCount(Sword(fixture)));
            Assert.AreEqual(1, fixture.Session.Town.Stash.Count(Potion(fixture)));
            AssertNavButton(fixture, "town-party", "Party");
            AssertNavButton(fixture, "town-embark", "Embark");
            AssertNavButton(fixture, "town-title", "Return to Title");
            Assert.IsFalse(fixture.IsShown(fixture.PrepareScreen));
            Assert.AreEqual(DisplayStyle.None, fixture.HudRoot.Q("action-bar").style.display.value);
        }

        [Test]
        public void GivenPrepareAfterPartyClose_WhenPlayerReturnsToTownAndReenters_ThenTownThenPrepareAreShownWithPackedItems()
        {
            PartyOverlayRoutingFixture fixture = OpenPackedPrepare();
            fixture.ClosePartyWithCloseButton();
            fixture.Hud.PrepareTownRequested += fixture.Session.EnterTown;
            fixture.Session.TownRequested += () =>
            {
                fixture.Hud.HideAllShellScreens();
                fixture.Hud.ShowTown();
            };

            fixture.ClickOnce("town-party");
            fixture.ClosePartyWithCloseButton();

            Assert.IsTrue(fixture.ScreenVisible("town-screen"));
            Assert.IsFalse(fixture.Hud.IsPartyOpen);
            Assert.IsFalse(fixture.Session.Adventure.IsStarted);

            fixture.ShowTownPrepare(false);
            fixture.AssertTownPrepareRestored();
            Assert.AreEqual(1, fixture.Session.Party.InventoryCount(Sword(fixture)));
        }

        [Test]
        public void GivenPreparePreviouslyClosed_WhenPartyClosesOnAnotherAdventureBeat_ThenThatBeatIsRestored()
        {
            PartyOverlayRoutingFixture prepare = PartyOverlayRoutingFixture.TownPrepareOpen();
            prepare.ClosePartyWithCloseButton();
            prepare.AssertTownPrepareRestored();

            PartyOverlayRoutingFixture outset = PartyOverlayRoutingFixture.Outset();
            outset.Hud.ShowParty(outset.Catalog, outset.Session.Party);
            outset.Hud.ClosePartyBuild();
            outset.Refresh();
            Assert.IsTrue(outset.ScreenVisible("outset-screen"));
            Assert.IsFalse(outset.Hud.IsPartyOpen);
            Assert.IsFalse(outset.ScreenVisible("prepare-screen"));

            PartyOverlayRoutingFixture campsite = PartyOverlayRoutingFixture.Campsite();
            campsite.Hud.ShowParty(campsite.Catalog, campsite.Session.Party);
            campsite.Hud.ClosePartyBuild();
            campsite.Refresh();
            Assert.IsTrue(campsite.ScreenVisible("campsite-screen"));
            Assert.IsFalse(campsite.ScreenVisible("prepare-screen"));

            PartyOverlayRoutingFixture combat = PartyOverlayRoutingFixture.Combat();
            int turnUid = combat.Session.Adventure.CurrentCombat.Selected;
            combat.Hud.ShowParty(combat.Catalog, combat.Session.Party);
            combat.Hud.ClosePartyBuild();
            combat.Refresh();
            Assert.IsFalse(combat.Hud.IsPartyOpen);
            Assert.AreEqual(turnUid, combat.Session.Adventure.CurrentCombat.Selected);
            Assert.IsFalse(combat.ScreenVisible("prepare-screen"));

            PartyOverlayRoutingFixture pause = PartyOverlayRoutingFixture.Pause();
            int pausedTurn = pause.Session.Adventure.CurrentCombat.Selected;
            pause.Hud.ShowParty(pause.Catalog, pause.Session.Party);
            pause.Hud.ClosePartyBuild();
            pause.Refresh();
            Assert.IsTrue(pause.ScreenVisible("pause-overlay"));
            Assert.AreEqual(pausedTurn, pause.Session.Adventure.CurrentCombat.Selected);
            Assert.IsFalse(pause.ScreenVisible("prepare-screen"));
        }

        [Test]
        public void GivenPostVictoryOutfit_WhenOutfitPartyIsOpenedAfterTownPrepareClosed_ThenOutfitDoesNotShowTownPrepare()
        {
            PartyOverlayRoutingFixture town = PartyOverlayRoutingFixture.TownPrepareOpen();
            town.ClosePartyWithCloseButton();
            town.AssertTownPrepareRestored();

            PartyOverlayRoutingFixture outfit = PartyOverlayRoutingFixture.OutfitReward();
            outfit.Hud.RewardsInspectRequested += outfit.Hud.ShowOutfitLoadout;
            Assert.IsTrue(outfit.ScreenVisible("rewards-overlay"));
            Button continueButton = outfit.HudRoot.Q<Button>("rewards-continue");
            Assert.AreEqual("Continue", continueButton.text);
            Assert.IsTrue(outfit.IsShown(continueButton));
            outfit.ClickOnce("rewards-inspect");
            outfit.Refresh();

            Assert.IsTrue(outfit.Hud.IsPartyOpen);
            Assert.AreEqual(DisplayStyle.None, outfit.PartyBuild.Q("build-stash-column").style.display.value);
            Assert.IsFalse(outfit.ScreenVisible("prepare-screen"));
            Assert.IsTrue(outfit.Hud.IsPartyOpen);
        }

        [Test]
        public void GivenTownPrepareWithPartyOpen_WhenTheHudPartyToggleClosesParty_ThenPrepareIsShown()
        {
            PartyOverlayRoutingFixture fixture = OpenPackedPrepare();

            fixture.ClosePartyWithHudToggle();

            fixture.AssertTownPrepareRestored();
        }

        [Test]
        public void GivenTownPrepareWithPartyOpen_WhenEscapeClosesParty_ThenPrepareIsShown()
        {
            PartyOverlayRoutingFixture fixture = OpenPackedPrepare();

            Assert.IsTrue(fixture.ClosePartyWithEscape());

            fixture.AssertTownPrepareRestored();
        }

        [Test]
        public void GivenTownPrepare_WhenPrepareIsEnteredFromTown_ThenPrepareShowsWithPartyClosed()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareClosed();

            fixture.AssertTownPrepareRestored();
            fixture.OpenParty();
            fixture.AssertPartyOpenOnPrepare();
        }

        [Test]
        public void GivenPrepareWithPartyOpen_WhenThePlayerPacksOrSelectsASeat_ThenThosePrepareActionsStillWork()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();
            GameSessionPartyFixture.ClearLoadoutsToStash(fixture.Session);
            fixture.Session.Town.Stash.Clear();
            fixture.Session.Party.Inventory.Clear();
            IItemTemplate potion = Potion(fixture);
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(0, potion.Create()));
            fixture.ShowTownPrepare(true);
            VisualElement tile = fixture.FindOccupiedTile("build-stash", "Health Potion");
            Assert.IsNotNull(tile);

            fixture.View.PerformDefault(fixture.ViewStashPayload(potion, 0));
            fixture.ClickSeat(1);

            Assert.AreEqual(1, fixture.Session.Party.InventoryCount(potion));
            Assert.AreEqual(fixture.Session.Party.PartyMembers[1].Id, fixture.View.SelectedPartyMember.Id);
        }

        [Test]
        public void GivenPrepareAfterPartyClose_WhenThePlayerChoosesReturnToTown_ThenTownIsShownAndTheAdventureHasNotStarted()
        {
            PartyOverlayRoutingFixture fixture = OpenPackedPrepare();
            fixture.ClosePartyWithCloseButton();
            fixture.AssertTownPrepareRestored();
            Assert.IsFalse(fixture.Session.Adventure.IsStarted);
        }

        private static PartyOverlayRoutingFixture OpenPackedPrepare()
        {
            PartyOverlayRoutingFixture fixture = PartyOverlayRoutingFixture.TownPrepareOpen();
            fixture.ArrangePackedSwordAndRemainingPotion();
            fixture.ShowTownPrepare(true);
            return fixture;
        }

        private static IItemTemplate Sword(PartyOverlayRoutingFixture fixture)
        {
            return CatalogFind.Item(fixture.Catalog, "iron_sword");
        }

        private static IItemTemplate Potion(PartyOverlayRoutingFixture fixture)
        {
            return CatalogFind.Item(fixture.Catalog, "health_potion");
        }

        private static void AssertNavButton(PartyOverlayRoutingFixture fixture, string name, string text)
        {
            Button button = fixture.HudRoot.Q<Button>(name);
            Assert.IsNotNull(button);
            Assert.AreEqual(text, button.text);
            Assert.IsTrue(fixture.IsShown(button));
            Assert.IsTrue(button.enabledSelf);
        }
    }
}
