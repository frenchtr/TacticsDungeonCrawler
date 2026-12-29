using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class PrepareSeatsChromeTests
    {
        [TearDown]
        public void TearDown()
        {
            PrepareFixture.DestroyPanels();
        }

        [Test]
        public void GivenPrepare_WhenTheScreenIsShown_ThenItShowsTheAcceptedQuestFourPartySeatsAndEachPresentCharacterReadout()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepare();

            // When
            fixture.ShowTownPrepare();

            // Then
            Label quest = fixture.HudRoot.Q<Label>("prepare-quest");
            Assert.IsNotNull(quest);
            Assert.AreNotEqual(DisplayStyle.None, quest.style.display.value);
            StringAssert.Contains("Complete 3 Skirmishes", quest.text);
            fixture.AssertFourSeats();
            for (int i = 0; i < fixture.Session.Party.PartyMembers.Count; i++)
            {
                fixture.AssertOccupiedSeatReadout(i, fixture.Session.Party.PartyMembers[i]);
            }

            VisualElement warning = fixture.HudRoot.Q("prepare-short-party-warning");
            Assert.AreEqual("prepare-screen", quest.parent.name);
            Assert.AreEqual(quest.parent, warning.parent);
            Assert.Less(quest.parent.IndexOf(quest), warning.parent.IndexOf(warning));
        }

        [Test]
        public void GivenAPartyWithFewerThanFourCharacters_WhenPrepareIsShown_ThenEmptySeatsStayVisible()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepareWithPartySize(2);

            // When
            fixture.ShowTownPrepare();

            // Then
            fixture.AssertFourSeats();
            Assert.AreEqual(2, fixture.EmptySeatCount());
        }

        [Test]
        public void GivenAPartyOfOne_WhenPrepareIsShown_ThenTheShortPartyWarningIsShownAndEmbarkStaysAvailable()
        {
            this.AssertShortPartyWarningAndEmbark(1);
        }

        [Test]
        public void GivenAPartyOfTwo_WhenPrepareIsShown_ThenTheShortPartyWarningIsShownAndEmbarkStaysAvailable()
        {
            this.AssertShortPartyWarningAndEmbark(2);
        }

        [Test]
        public void GivenAPartyOfThree_WhenPrepareIsShown_ThenTheShortPartyWarningIsShownAndEmbarkStaysAvailable()
        {
            this.AssertShortPartyWarningAndEmbark(3);
        }

        [Test]
        public void GivenAnEmptyParty_WhenThePlayerTriesToEmbark_ThenEmbarkDoesNotStartTheAdventure()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepareWithPartySize(0);

            // When
            TestDelegate embark = () => fixture.Session.Embark();

            // Then
            Assert.Throws<System.InvalidOperationException>(embark);
            Assert.IsFalse(fixture.Session.Adventure.IsStarted);
        }

        [Test]
        public void GivenEmptyInventoryAndEmptyLoadouts_WhenThePlayerEmbarksWithAtLeastOnePartyMember_ThenTheAdventureStarts()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepare();
            GameSessionPartyFixture.ClearLoadoutsToStash(fixture.Session);
            fixture.Session.Party.Inventory.Clear();
            fixture.ShowTownPrepare();

            // When
            Assert.IsTrue(fixture.HudRoot.Q<Button>("prepare-start-combat").enabledSelf);
            fixture.Session.Embark();

            // Then
            Assert.IsTrue(fixture.Session.Adventure.IsStarted);
            Assert.AreEqual(0, fixture.Session.Party.Inventory.Items.Count);
        }

        [Test]
        public void GivenPrepare_WhenTheScreenIsShown_ThenItOffersEmbarkReturnToTownAndReturnToTitle()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepare();

            // When
            fixture.ShowTownPrepare();

            // Then
            Button embark = fixture.HudRoot.Q<Button>("prepare-start-combat");
            Button town = fixture.HudRoot.Q<Button>("prepare-return-town");
            Button title = fixture.HudRoot.Q<Button>("prepare-title");
            Assert.IsNotNull(embark);
            Assert.AreEqual("Embark", embark.text);
            Assert.AreNotEqual(DisplayStyle.None, embark.style.display.value);
            Assert.IsNotNull(town);
            Assert.AreEqual("Return to Town", town.text);
            Assert.AreNotEqual(DisplayStyle.None, town.style.display.value);
            Assert.IsNotNull(title);
            Assert.AreEqual("Return to Title", title.text);
            Assert.AreNotEqual(DisplayStyle.None, title.style.display.value);
        }

        [Test]
        public void GivenPrepare_WhenThePlayerUsesTheSeatsOrPrepareChrome_ThenPartyMembershipDoesNotChange()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepareWithPartySize(2);
            fixture.ShowTownPrepare();
            List<string> before = fixture.PartyMemberIds();

            // When
            fixture.ClickSeat(0);
            fixture.ClickSeat(2);
            fixture.Click("prepare-return-town");
            fixture.Session.OpenPrepare();
            fixture.ShowTownPrepare();

            // Then
            CollectionAssert.AreEqual(before, fixture.PartyMemberIds());
        }

        [Test]
        public void GivenPrepare_WhenTheScreenIsShown_ThenTheActionBarStaysOnTheHudBelowPrepareAndIsNotRepeated()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepare();

            // When
            fixture.ShowTownPrepare();

            // Then
            VisualElement actionBar = fixture.HudRoot.Q("action-bar");
            VisualElement partyBuild = fixture.HudRoot.Q("party-build");
            Assert.IsNotNull(actionBar);
            Assert.AreEqual(DisplayStyle.Flex, actionBar.style.display.value);
            Assert.IsNull(partyBuild.Q("action-bar"));
            Assert.IsNull(fixture.HudRoot.Q("prepare-screen").Q("action-bar"));
        }

        [Test]
        public void GivenPrepare_WhenThePlayerPacksOutfitsBrowsesOrOpensATooltip_ThenThosePackingAndInspectActionsStillWork()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepareWithClearedLoadout();
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(0, sword.Create()));
            fixture.ShowTownPrepare();
            fixture.View.Refresh();

            // When
            Assert.IsTrue(fixture.Session.TryTakeFromStash(sword).IsCompatible);
            fixture.View.Refresh();
            Assert.IsTrue(fixture.Session.Party.TryEquip(fixture.View.SelectedPartyMember, sword).IsCompatible);
            fixture.View.Refresh();
            fixture.View.FocusInventorySearch();
            string tooltip = fixture.View.TooltipFor(fixture.WeaponPayload(sword));

            // Then
            Assert.AreEqual(sword.Id, fixture.Session.Party.EquippedItem(fixture.View.SelectedPartyMember, EquipmentSlot.Weapon).Id);
            Assert.IsNotNull(fixture.PartyBuild.Q<TextField>("build-stash-search"));
            Assert.IsNotNull(fixture.PartyBuild.Q("build-inventory-kind-chips"));
            StringAssert.Contains(sword.Name, tooltip);
        }

        [Test]
        public void GivenAShortParty_WhenPrepareIsShown_ThenTheWarningShowsShortPartyAndEmbarkIsStillAllowed()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepareWithPartySize(2);

            // When
            fixture.ShowTownPrepare();

            // Then
            VisualElement warning = fixture.HudRoot.Q("prepare-short-party-warning");
            Assert.IsNotNull(warning);
            Assert.AreNotEqual(DisplayStyle.None, warning.style.display.value);
            Assert.AreNotEqual(DisplayStyle.None, fixture.HudRoot.Q<Label>("prepare-quest").style.display.value);
            Assert.AreEqual("Short Party", warning.Q<Label>("prepare-short-party-heading").text);
            Assert.AreEqual("Embark is still allowed.", warning.Q<Label>("prepare-short-party-copy").text);
        }

        [Test]
        public void GivenAShortParty_WhenPrepareIsShown_ThenEachEmptySeatShowsEmptySeat()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepareWithPartySize(1);

            // When
            fixture.ShowTownPrepare();

            // Then
            VisualElement seats = fixture.PartyBuild.Q("prepare-seats");
            Assert.IsNotNull(seats);
            for (int i = 1; i < PartyModel.MaxPartyMembers; i++)
            {
                Label empty = seats.Q("prepare-seat-" + i).Q<Label>("prepare-seat-empty");
                Assert.IsNotNull(empty);
                Assert.AreEqual("Empty seat", empty.text);
            }
        }

        [Test]
        public void GivenAFullPartyOfFour_WhenPrepareIsShown_ThenTheShortPartyWarningIsHiddenAndEmbarkStaysAvailable()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepare();
            Assert.AreEqual(4, fixture.Session.Party.PartyMembers.Count);

            // When
            fixture.ShowTownPrepare();

            // Then
            VisualElement warning = fixture.HudRoot.Q("prepare-short-party-warning");
            Assert.IsNotNull(warning);
            Assert.AreEqual(DisplayStyle.None, warning.style.display.value);
            Button embark = fixture.HudRoot.Q<Button>("prepare-start-combat");
            Assert.IsTrue(embark.enabledSelf);
        }

        [Test]
        public void GivenAnEmptyParty_WhenPrepareIsShown_ThenFourEmptySeatsStayVisibleTheShortPartyWarningIsHiddenAndEmbarkIsDisabled()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepareWithPartySize(0);

            // When
            fixture.ShowTownPrepare();

            // Then
            fixture.AssertFourSeats();
            Assert.AreEqual(4, fixture.EmptySeatCount());
            VisualElement warning = fixture.HudRoot.Q("prepare-short-party-warning");
            Assert.AreEqual(DisplayStyle.None, warning.style.display.value);
            Assert.IsFalse(fixture.HudRoot.Q<Button>("prepare-start-combat").enabledSelf);
        }

        [Test]
        public void GivenAnEmptyPartyOnPrepare_WhenThePlayerTriesToEmbark_ThenThePlayerStaysOnPrepare()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepareWithPartySize(0);
            fixture.ShowTownPrepare();
            bool embarkRequested = false;
            fixture.Hud.PartyFightRequested += () => embarkRequested = true;

            // When
            fixture.Click("prepare-start-combat");

            // Then
            Assert.IsFalse(fixture.HudRoot.Q<Button>("prepare-start-combat").enabledSelf);
            Assert.IsFalse(embarkRequested);
            Assert.IsTrue(fixture.HudRoot.Q("prepare-screen").ClassListContains("visible"));
            Assert.IsFalse(fixture.Session.Adventure.IsStarted);
        }

        [Test]
        public void GivenPrepare_WhenThePlayerSelectsAnOccupiedSeat_ThenThatCharacterBh1PaperdollIsShown()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepare();
            fixture.ShowTownPrepare();
            ICharacterTemplate other = fixture.Session.Party.PartyMembers[1];

            // When
            fixture.ClickSeat(1);

            // Then
            Assert.AreEqual(other.Id, fixture.View.SelectedPartyMember.Id);
            Assert.AreEqual(other.DisplayName, fixture.PartyBuild.Q<Label>("build-partyMember-name").text);
            Assert.IsNotNull(fixture.PartyBuild.Q("build-paperdoll"));
            Assert.IsNotNull(fixture.PartyBuild.Q("build-equipment-slots"));
        }

        [Test]
        public void GivenPrepare_WhenThePlayerClicksAnEmptySeat_ThenPartyMembershipStaysUnchanged()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepareWithPartySize(2);
            fixture.ShowTownPrepare();
            List<string> before = fixture.PartyMemberIds();

            // When
            fixture.ClickSeat(3);

            // Then
            CollectionAssert.AreEqual(before, fixture.PartyMemberIds());
            Assert.AreEqual(2, fixture.Session.Party.PartyMembers.Count);
        }

        [Test]
        public void GivenPackedInventoryItemsAndRemainingStashItems_WhenPrepareIsShown_ThenPackedInventoryAndRemainingStashAreBothVisible()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepareWithClearedLoadout();
            IItemTemplate packed = CatalogFind.Item(fixture.Catalog, "iron_sword");
            IItemTemplate remaining = CatalogFind.Item(fixture.Catalog, "health_potion");
            fixture.Session.Town.Stash.Clear();
            fixture.Session.Party.Inventory.Clear();
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(0, packed.Create()));
            Assert.IsTrue(fixture.Session.TryTakeFromStash(packed).IsCompatible);
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(0, remaining.Create()));

            // When
            fixture.ShowTownPrepare();

            // Then
            Assert.AreNotEqual(DisplayStyle.None, fixture.PartyBuild.Q("build-stash-column").style.display.value);
            Assert.AreNotEqual(DisplayStyle.None, fixture.PartyBuild.Q("build-inventory-column").style.display.value);
            Assert.AreEqual(1, fixture.Session.Party.InventoryCount(packed));
            Assert.AreEqual(1, fixture.Session.Town.Stash.Count(remaining));
            Assert.IsNull(fixture.HudRoot.Q("prepare-stash-column"));
            Assert.IsNull(fixture.HudRoot.Q("prepare-inventory-column"));
        }

        [Test]
        public void GivenPrepare_WhenThePlayerTakesAStashConsumableWithoutUsingIt_ThenThatConsumableMovesIntoTheInventoryAndIsNotSpent()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepareWithClearedLoadout();
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            fixture.Session.Town.Stash.Clear();
            fixture.Session.Party.Inventory.Clear();
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(0, potion.Create()));
            ICharacterTemplate member = fixture.Session.Party.PartyMembers[0];
            int health = fixture.Session.Party.Evaluate(member).MaxHealth;

            // When
            Assert.IsTrue(fixture.Session.TryTakeFromStash(potion).IsCompatible);

            // Then
            Assert.AreEqual(1, fixture.Session.Party.InventoryCount(potion));
            Assert.AreEqual(0, fixture.Session.Town.Stash.Count(potion));
            Assert.AreEqual(health, fixture.Session.Party.Evaluate(member).MaxHealth);
            Assert.IsFalse(fixture.Session.TryUseOutfitConsumable(member, potion).IsCompatible);
            Assert.AreEqual(1, fixture.Session.Party.InventoryCount(potion));
        }

        [Test]
        public void GivenPrepareInTownAfterAnAdventure_WhenTheSeatsAndPaperdollRefresh_ThenRemainingPartyMembersShowFullHealthAndFullMana()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepareAfterAdventureRestore();
            fixture.ShowTownPrepare();
            ICharacterTemplate member = fixture.Session.Party.PartyMembers[0];
            var build = fixture.Session.Party.Evaluate(member);

            // When
            fixture.View.Refresh();

            // Then
            Label health = fixture.Seat(0).Q<Label>("prepare-seat-health");
            Label mana = fixture.Seat(0).Q<Label>("prepare-seat-mana");
            Assert.AreEqual("Health " + build.MaxHealth + " / " + build.MaxHealth, health.text);
            Assert.AreEqual("Mana " + build.MaxMana + " / " + build.MaxMana, mana.text);
            Assert.AreEqual(build.MaxHealth + " / " + build.MaxHealth, fixture.PaperdollResource("Health"));
            Assert.AreEqual(build.MaxMana + " / " + build.MaxMana, fixture.PaperdollResource("Mana"));
        }

        [Test]
        public void GivenPrepare_WhenThePlayerChoosesReturnToTown_ThenTownIsShownAndTheAdventureHasNotStarted()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepare();
            fixture.ShowTownPrepare();
            fixture.Hud.PrepareTownRequested += fixture.Session.EnterTown;
            fixture.Session.TownRequested += fixture.Hud.ShowTown;

            // When
            fixture.Click("prepare-return-town");

            // Then
            Assert.IsTrue(fixture.HudRoot.Q("town-screen").ClassListContains("visible"));
            Assert.IsFalse(fixture.Session.Adventure.IsStarted);
        }

        [Test]
        public void GivenPackedInventoryItems_WhenThePlayerReturnsToTownFromPrepareAndOpensPrepareAgain_ThenThoseItemsAreStillInTheInventory()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepareWithClearedLoadout();
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(0, sword.Create()));
            Assert.IsTrue(fixture.Session.TryTakeFromStash(sword).IsCompatible);
            fixture.ShowTownPrepare();
            fixture.Hud.PrepareTownRequested += fixture.Session.EnterTown;

            // When
            fixture.Click("prepare-return-town");
            fixture.Session.OpenPrepare();
            fixture.ShowTownPrepare();

            // Then
            Assert.AreEqual(1, fixture.Session.Party.InventoryCount(sword));
        }

        [Test]
        public void GivenPrepare_WhenThePlayerChoosesReturnToTitle_ThenTitleIsShown()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepare();
            fixture.ShowTownPrepare();
            fixture.Hud.PartyTitleRequested += () => fixture.Hud.ShowTitle(true);

            // When
            fixture.Click("prepare-title");

            // Then
            Assert.IsTrue(fixture.HudRoot.Q("title-screen").ClassListContains("visible"));
        }

        [Test]
        public void GivenPartyOnAnAdventure_WhenTheOverlayIsShown_ThenRemainingCharactersAreListedWithoutPrepareSeatsWarningOrEmbark()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.PartyOnAdventure();

            // When
            fixture.ShowPartyOverlay();

            // Then
            Assert.Greater(fixture.PartyBuild.Q("build-partyMember-row").childCount, 0);
            VisualElement seats = fixture.PartyBuild.Q("prepare-seats");
            Assert.IsTrue(seats == null || seats.style.display.value == DisplayStyle.None);
            VisualElement warning = fixture.HudRoot.Q("prepare-short-party-warning");
            Assert.IsTrue(warning == null || warning.style.display.value == DisplayStyle.None);
            Assert.IsFalse(fixture.HudRoot.Q("prepare-screen").ClassListContains("visible"));
        }

        [Test]
        public void GivenPartyOnAnAdventure_WhenTheOverlayIsShown_ThenTheStashIsNotShown()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.PartyOnAdventure();

            // When
            fixture.ShowPartyOverlay();

            // Then
            Assert.AreEqual(DisplayStyle.None, fixture.PartyBuild.Q("build-stash-column").style.display.value);
        }

        [Test]
        public void GivenThePostVictoryOutfitBeat_WhenThatBeatIsShown_ThenContinueStaysAndTownPrepareEmbarkChromeIsNotRequired()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.OutfitBeat();

            // When
            fixture.ShowOutfitBeat();

            // Then
            Button embark = fixture.HudRoot.Q<Button>("prepare-start-combat");
            Assert.AreEqual("Continue", embark.text);
            Button town = fixture.HudRoot.Q<Button>("prepare-return-town");
            Assert.IsTrue(town == null || town.style.display.value == DisplayStyle.None);
            VisualElement warning = fixture.HudRoot.Q("prepare-short-party-warning");
            Assert.IsTrue(warning == null || warning.style.display.value == DisplayStyle.None);
            VisualElement seats = fixture.PartyBuild.Q("prepare-seats");
            Assert.IsTrue(seats == null || seats.style.display.value == DisplayStyle.None);
            Assert.Greater(fixture.PartyBuild.Q("build-partyMember-row").childCount, 0);
        }

        [Test]
        public void GivenPrepare_WhenThePlayerSelectsACharacter_ThenTheBh1PaperdollNamedEquipmentFramesAndSideBySideBagsStillAppear()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepare();
            fixture.ShowTownPrepare();

            // When
            fixture.ClickSeat(0);

            // Then
            Assert.IsNotNull(fixture.PartyBuild.Q("build-paperdoll"));
            Assert.IsNotNull(fixture.FindEquipmentFrame("Weapon"));
            Assert.IsNotNull(fixture.FindEquipmentFrame("Armor"));
            Assert.IsNotNull(fixture.FindEquipmentFrame("Accessory"));
            Assert.AreSame(
                fixture.PartyBuild.Q("build-stash-column").parent,
                fixture.PartyBuild.Q("build-inventory-column").parent);
        }

        [Test]
        public void GivenPrepare_WhenABagIsShown_ThenSearchKindChipsAndOneSortControlStillWork()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepare();

            // When
            fixture.ShowTownPrepare();

            // Then
            Assert.IsNotNull(fixture.PartyBuild.Q<TextField>("build-stash-search"));
            Assert.IsNotNull(fixture.PartyBuild.Q("build-stash-kind-chips"));
            Assert.IsNotNull(fixture.PartyBuild.Q<BrowseSortDropdownField>("build-stash-sort"));
            Assert.IsNotNull(fixture.PartyBuild.Q<TextField>("build-inventory-search"));
            Assert.IsNotNull(fixture.PartyBuild.Q("build-inventory-kind-chips"));
            Assert.IsNotNull(fixture.PartyBuild.Q<BrowseSortDropdownField>("build-inventory-sort"));
        }

        [Test]
        public void GivenALegalLoadoutChangeOnPrepare_WhenThePlayerEquipsUnequipsUsesDefaultActionOrOpensATooltip_ThenThatActionStillWorks()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepareWithClearedLoadout();
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(0, sword.Create()));
            fixture.ShowTownPrepare();
            ICharacterTemplate member = fixture.View.SelectedPartyMember;

            // When
            fixture.View.PerformDefault(fixture.StashPayload(sword, 0));
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(sword.Id, fixture.Session.Party.EquippedItem(member, EquipmentSlot.Weapon).Id);
            fixture.View.PerformDefault(fixture.WeaponPayload(sword));
            fixture.View.Refresh();
            Assert.IsNull(fixture.Session.Party.EquippedItem(member, EquipmentSlot.Weapon));
            StringAssert.Contains(sword.Name, fixture.View.TooltipFor(fixture.StashPayload(sword, fixture.Session.Town.Stash.FirstMatchingSlot(sword))));
        }

        [Test]
        public void GivenPrepare_WhenThePlayerLeftClicksAnActionBarShortcut_ThenThatShortcutIsInspectedAndNotUsed()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepare();
            fixture.ShowTownPrepare();
            ICharacterTemplate member = fixture.View.SelectedPartyMember;
            var before = fixture.Session.Party.ActionBarSlots(member)[0].Ability;

            // When
            fixture.View.PerformDefault(fixture.ActionBarAbilityPayload(fixture.Catalog.AttackAbility, 0));

            // Then
            Assert.AreEqual(before.Id, fixture.Session.Party.ActionBarSlots(member)[0].Ability.Id);
        }

        [Test]
        public void GivenACharacterWithMaximumManaZero_WhenThatCharacterSeatRefreshes_ThenManaStaysHiddenAndHealthStaysShown()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepareWithZeroMaximumMana();

            // When
            fixture.ShowTownPrepare();

            // Then
            VisualElement seat = fixture.Seat(0);
            Assert.AreNotEqual(DisplayStyle.None, seat.Q("prepare-seat-health").style.display.value);
            VisualElement mana = seat.Q("prepare-seat-mana");
            Assert.IsTrue(mana == null || mana.style.display.value == DisplayStyle.None);
        }

        [Test]
        public void GivenPrepare_WhenAnOccupiedSeatLoadoutIconIsHovered_ThenTheTooltipShowsThatItemDetail()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepare();
            fixture.ShowTownPrepare();
            ICharacterTemplate member = fixture.Session.Party.PartyMembers[0];
            IItemTemplate weapon = fixture.Session.Party.EquippedItem(member, EquipmentSlot.Weapon);
            if (weapon == null)
            {
                weapon = CatalogFind.Item(fixture.Catalog, "iron_sword");
                Assert.IsTrue(fixture.Session.TryTakeFromStash(weapon).IsCompatible);
                Assert.IsTrue(fixture.Session.Party.TryEquip(member, weapon).IsCompatible);
                fixture.View.Refresh();
            }

            HudIconTile icon = fixture.Seat(0).Q("prepare-seat-loadout").Q<HudIconTile>();
            Assert.IsNotNull(icon);
            Assert.AreEqual(weapon.Name, icon.Caption);

            // When
            fixture.Hover(icon);
            string tooltip = fixture.HudRoot.Q<Label>("hud-tooltip-body").text;

            // Then
            StringAssert.Contains(weapon.Name, tooltip);
        }

        private void AssertShortPartyWarningAndEmbark(int partySize)
        {
            // Given
            PrepareFixture fixture = PrepareFixture.TownPrepareWithPartySize(partySize);

            // When
            fixture.ShowTownPrepare();

            // Then
            VisualElement warning = fixture.HudRoot.Q("prepare-short-party-warning");
            Assert.IsNotNull(warning);
            Assert.AreNotEqual(DisplayStyle.None, warning.style.display.value);
            Assert.IsTrue(fixture.HudRoot.Q<Button>("prepare-start-combat").enabledSelf);
        }

        private sealed class PrepareFixture
        {
            private static readonly List<GameObject> Panels = new List<GameObject>();
            private PrepareFixture(
                GameCatalog catalog,
                GameSession session,
                CombatHud hud,
                VisualElement hudRoot)
            {
                this.Catalog = catalog;
                this.Session = session;
                this.Hud = hud;
                this.HudRoot = hudRoot;
            }

            public GameCatalog Catalog { get; }

            public GameSession Session { get; }

            public CombatHud Hud { get; }

            public VisualElement HudRoot { get; }

            public PartyLoadoutView View => this.Hud.PartyLoadout;

            public VisualElement PartyBuild => this.HudRoot.Q("party-build");

            public static void DestroyPanels()
            {
                for (int i = 0; i < Panels.Count; i++)
                {
                    if (Panels[i] != null)
                    {
                        Object.DestroyImmediate(Panels[i]);
                    }
                }

                Panels.Clear();
            }

            public static PrepareFixture TownPrepare()
            {
                return Create(session => { });
            }

            public static PrepareFixture TownPrepareWithClearedLoadout()
            {
                return Create(session =>
                {
                    GameSessionPartyFixture.ClearLoadoutsToStash(session);
                    session.Town.Stash.Clear();
                    session.Party.Inventory.Clear();
                });
            }

            public static PrepareFixture TownPrepareWithPartySize(int size)
            {
                return Create(session => ShrinkParty(session, size));
            }

            public static PrepareFixture TownPrepareAfterAdventureRestore()
            {
                return Create(session =>
                {
                    session.Embark();
                    session.ChooseDoor(FirstDoor(session, AdventureStopKind.Skirmish));
                    session.CompleteCombatEncounter(false);
                    Assert.IsTrue(session.Adventure.IsOver);
                    session.ReturnToTown();
                });
            }

            public static PrepareFixture PartyOnAdventure()
            {
                PrepareFixture fixture = Create(session => session.Embark());
                return fixture;
            }

            public static PrepareFixture OutfitBeat()
            {
                return Create(session =>
                {
                    session.Embark();
                    session.ChooseDoor(FirstDoor(session, AdventureStopKind.Skirmish));
                    session.CompleteCombatEncounter(true);
                    Assert.IsTrue(session.IsAwaitingOutfit);
                });
            }

            public static PrepareFixture TownPrepareWithZeroMaximumMana()
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                ICharacterTemplate original = session.Party.PartyMembers[0];
                ShrinkParty(session, 0);
                var zeroMana = new CatalogCharacterTemplate(
                    original.Id,
                    original.DisplayName,
                    original.PresetName,
                    original.Roles,
                    original.Ai,
                    original.Color,
                    original.BodyScale,
                    original.BaseHealth,
                    0,
                    original.Power,
                    original.Toughness,
                    original.Speed,
                    original.Armor,
                    original.MoveRange,
                    original.Initiative,
                    original.AttackRange,
                    original.Equipment,
                    original.Conditions,
                    original.StartingAbilityOrbs,
                    original.Abilities);
                Assert.IsTrue(session.Party.TryRecruit(zeroMana).IsCompatible);
                return Bind(catalog, session);
            }

            public void ShowTownPrepare()
            {
                this.Hud.HideAllShellScreens();
                this.Hud.ShowPrepare(this.Catalog, this.Session.Party, this.Session, true);
            }

            public void ShowPartyOverlay()
            {
                this.Hud.HideAllShellScreens();
                this.Hud.ShowParty(this.Catalog, this.Session.Party);
            }

            public void ShowOutfitBeat()
            {
                this.Hud.HideAllShellScreens();
                this.Hud.ShowOutfitReward(
                    this.Session.Adventure.LastEncounterReward,
                    this.Catalog,
                    this.Session,
                    this.Session.Party);
                this.Hud.ShowOutfitLoadout();
            }

            public void AssertFourSeats()
            {
                VisualElement seats = this.PartyBuild.Q("prepare-seats");
                Assert.IsNotNull(seats);
                Assert.AreNotEqual(DisplayStyle.None, seats.style.display.value);
                Assert.AreEqual(PartyModel.MaxPartyMembers, seats.childCount);
            }

            public int EmptySeatCount()
            {
                int empty = 0;
                VisualElement seats = this.PartyBuild.Q("prepare-seats");
                for (int i = 0; i < seats.childCount; i++)
                {
                    if (seats[i].Q("prepare-seat-empty") != null)
                    {
                        empty++;
                    }
                }

                return empty;
            }

            public VisualElement Seat(int index)
            {
                VisualElement seat = this.PartyBuild.Q("prepare-seat-" + index);
                Assert.IsNotNull(seat);
                return seat;
            }

            public void AssertOccupiedSeatReadout(int index, ICharacterTemplate member)
            {
                VisualElement seat = this.Seat(index);
                var build = this.Session.Party.Evaluate(member);
                Assert.AreEqual(member.DisplayName, seat.Q<Label>("prepare-seat-name").text);
                Assert.AreEqual(build.PresetName, seat.Q<Label>("prepare-seat-preset").text);
                Assert.AreEqual(member.Roles, seat.Q<Label>("prepare-seat-role").text);
                Assert.AreEqual("Health " + build.MaxHealth + " / " + build.MaxHealth, seat.Q<Label>("prepare-seat-health").text);
                if (build.MaxMana > 0)
                {
                    Assert.AreEqual("Mana " + build.MaxMana + " / " + build.MaxMana, seat.Q<Label>("prepare-seat-mana").text);
                }

                VisualElement loadout = seat.Q("prepare-seat-loadout");
                Assert.IsNotNull(loadout);
                if (this.Session.Party.EquippedItem(member, EquipmentSlot.Weapon) != null
                    || this.Session.Party.EquippedItem(member, EquipmentSlot.Armor) != null
                    || this.Session.Party.EquippedItem(member, EquipmentSlot.Accessory) != null
                    || this.Session.Party.CharacterOrbs(member).AbilityOrbs.Count > 0
                    || this.Session.Party.CharacterOrbs(member).PassiveOrbs.Count > 0)
                {
                    Assert.IsNotNull(loadout.Q<HudIconTile>());
                }
            }

            public List<string> PartyMemberIds()
            {
                var ids = new List<string>();
                for (int i = 0; i < this.Session.Party.PartyMembers.Count; i++)
                {
                    ids.Add(this.Session.Party.PartyMembers[i].Id);
                }

                return ids;
            }

            public void ClickSeat(int index)
            {
                this.ClickElement(this.Seat(index));
                this.View.Refresh();
            }

            public void Click(string buttonName)
            {
                Button button = this.HudRoot.Q<Button>(buttonName);
                Assert.IsNotNull(button);
                this.ClickElement(button);
            }

            public void Hover(VisualElement element)
            {
                using (PointerEnterEvent enter = PointerEnterEvent.GetPooled())
                {
                    enter.target = element;
                    element.SendEvent(enter);
                }
            }

            public VisualElement FindEquipmentFrame(string frameName)
            {
                VisualElement slots = this.PartyBuild.Q("build-equipment-slots");
                for (int i = 0; i < slots.childCount; i++)
                {
                    Label name = slots[i].Q<Label>(className: "build-equipment-frame-name");
                    if (name != null && name.text == frameName)
                    {
                        return slots[i];
                    }
                }

                return null;
            }

            public string PaperdollResource(string label)
            {
                VisualElement bars = this.PartyBuild.Q("build-resource-bars");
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

            public HudIconPayload WeaponPayload(IItemTemplate weapon)
            {
                return this.WeaponPayload(weapon, this.View.SelectedPartyMember);
            }

            public HudIconPayload WeaponPayload(IItemTemplate weapon, ICharacterTemplate member)
            {
                return new HudIconPayload(
                    HudIconKind.Equipment,
                    EquipmentSlot.Weapon.ToString(),
                    false,
                    null,
                    weapon.Name,
                    weapon,
                    null,
                    null,
                    member);
            }

            public HudIconPayload StashPayload(IItemTemplate item, int slot)
            {
                return new HudIconPayload(
                    HudIconKind.Equipment,
                    "stash",
                    true,
                    null,
                    item.Name,
                    item,
                    null,
                    null,
                    null,
                    null,
                    false,
                    slot);
            }

            public HudIconPayload ActionBarAbilityPayload(Tactics.Runtime.Domain.Abilities.IAbilityTemplate ability, int slot)
            {
                return new HudIconPayload(
                    HudIconKind.Ability,
                    "action-bar",
                    false,
                    null,
                    ability.Name,
                    null,
                    ability,
                    null,
                    this.View.SelectedPartyMember,
                    slot.ToString(),
                    false,
                    slot);
            }

            private void ClickElement(VisualElement element)
            {
                using (PointerDownEvent down = PointerDownEvent.GetPooled())
                {
                    down.target = element;
                    element.SendEvent(down);
                }

                using (PointerUpEvent up = PointerUpEvent.GetPooled())
                {
                    up.target = element;
                    element.SendEvent(up);
                }

                using (ClickEvent click = ClickEvent.GetPooled())
                {
                    click.target = element;
                    element.SendEvent(click);
                }

                if (element is Button)
                {
                    using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
                    {
                        submit.target = element;
                        element.SendEvent(submit);
                    }
                }
            }

            private static PrepareFixture Create(System.Action<GameSession> setup)
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                setup(session);
                return Bind(catalog, session);
            }

            private static PrepareFixture Bind(GameCatalog catalog, GameSession session)
            {
                VisualTreeAsset tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                    "Assets/Runtime/Presentation/Shell/CombatHud.uxml");
                Assert.IsNotNull(tree);
                TemplateContainer clone = tree.CloneTree();
                PanelSettings panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(
                    "Assets/Runtime/Presentation/Shell/PanelSettings.asset");
                Assert.IsNotNull(panelSettings);
                var panelObject = new GameObject("prepare-seats-hud-panel");
                UIDocument document = panelObject.AddComponent<UIDocument>();
                document.panelSettings = panelSettings;
                document.rootVisualElement.Add(clone);
                Panels.Add(panelObject);

                var hudObject = new GameObject("prepare-seats-hud");
                hudObject.SetActive(false);
                CombatHud hud = hudObject.AddComponent<CombatHud>();
                hud.BindHudTree(clone);
                Panels.Add(hudObject);
                return new PrepareFixture(catalog, session, hud, clone);
            }

            private static void ShrinkParty(GameSession session, int remaining)
            {
                Assert.GreaterOrEqual(session.Party.PartyMembers.Count, remaining);
                var members = new List<ICharacterTemplate>(session.Party.PartyMembers);
                for (int i = remaining; i < members.Count; i++)
                {
                    session.Party.RecordCarriedHealth(members[i], 0);
                }

                session.Party.RemoveKilledMembers();
                Assert.AreEqual(remaining, session.Party.PartyMembers.Count);
            }

            private static int FirstDoor(GameSession session, AdventureStopKind kind)
            {
                for (int i = 0; i < session.Adventure.Doors.Count; i++)
                {
                    if (session.Adventure.Doors[i].Kind == kind)
                    {
                        return i;
                    }
                }

                Assert.Fail("The Outset did not offer a " + kind + ".");
                return 0;
            }
        }
    }
}
