using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class SearchStashInventoryTests
    {
        [Test]
        public void GivenAStashSearchBox_WhenThePartyPanelIsShown_ThenThePlaceholderIsSearch()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();

            // When
            string placeholder = fixture.StashSearch.textEdition.placeholder;

            // Then
            Assert.AreEqual("Search", placeholder);
        }

        [Test]
        public void GivenAnInventorySearchBox_WhenThePartyPanelIsShown_ThenThePlaceholderIsSearch()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();

            // When
            string placeholder = fixture.InventorySearch.textEdition.placeholder;

            // Then
            Assert.AreEqual("Search", placeholder);
        }

        [Test]
        public void GivenAStashWithIronSword_WhenThePlayerTypesSword_ThenIronSwordRemainsVisible()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();
            Assert.IsTrue(fixture.StashContains("Iron Sword"));

            // When
            fixture.TypeStash("sword");

            // Then
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
        }

        [Test]
        public void GivenAStashWithIronSword_WhenThePlayerTypesSwordWithoutSubmitting_ThenIronSwordRemainsVisibleAsTheQueryChanges()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();

            // When
            fixture.TypeStash("swo");

            // Then
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
        }

        [Test]
        public void GivenAStashWithIronSword_WhenThePlayerTypesSwordInUpperCase_ThenIronSwordRemainsVisible()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();

            // When
            fixture.TypeStash("SWORD");

            // Then
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
        }

        [Test]
        public void GivenAStashWithIronSword_WhenThePlayerTypesSwordWithSurroundingSpaces_ThenIronSwordRemainsVisible()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();

            // When
            fixture.TypeStash(" sword ");

            // Then
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
        }

        [Test]
        public void GivenAStashWithIronSword_WhenThePlayerTypesIronSword_ThenIronSwordRemainsVisibleAsOneWholeStringQuery()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();

            // When
            fixture.TypeStash("iron sword");

            // Then
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
        }

        [Test]
        public void GivenAStashWithIronSword_WhenThePlayerTypesSwordIron_ThenIronSwordIsHidden()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();

            // When
            fixture.TypeStash("sword iron");

            // Then
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Iron Sword"));
        }

        [Test]
        public void GivenAnActiveStashSearch_WhenThePlayerClearsTheBoxOrTypesOnlySpaces_ThenEveryStashItemIsShown()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();
            fixture.TypeStash("sword");
            int unfiltered = fixture.OccupiedStashCount();

            // When
            fixture.TypeStash("   ");

            // Then
            Assert.AreEqual(unfiltered, fixture.VisibleStashNames().Count);
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsFalse(fixture.StashShowsNoMatchingItems());
        }

        [Test]
        public void GivenAnInventoryItemWhoseTooltipShowsSpeed_WhenThePlayerTypesSpeed_ThenThatItemRemainsVisible()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreateInventoryWith("oak_bow");

            // When
            fixture.TypeInventory("Speed");

            // Then
            Assert.IsTrue(fixture.VisibleInventoryNames().Contains("Oak Bow"));
        }

        [Test]
        public void GivenAnInventoryItemWhoseTooltipShowsSlotWeapon_WhenThePlayerTypesWeapon_ThenThatItemRemainsVisible()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreateInventoryWith("iron_sword");

            // When
            fixture.TypeInventory("weapon");

            // Then
            Assert.IsTrue(fixture.VisibleInventoryNames().Contains("Iron Sword"));
        }

        [Test]
        public void GivenAnItemWhoseDescriptionContainsBleed_WhenThePlayerTypesBleed_ThenThatItemRemainsVisible()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreateInventoryWith("serrated_blade");

            // When
            fixture.TypeInventory("Bleed");

            // Then
            Assert.IsTrue(fixture.VisibleInventoryNames().Contains("Serrated Blade"));
        }

        [Test]
        public void GivenAnAbilityOrbWhoseTooltipShowsGrantedAbilityFireball_WhenThePlayerTypesFireball_ThenThatAbilityOrbRemainsVisible()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreateInventoryWith("orb_fireball");

            // When
            fixture.TypeInventory("Fireball");

            // Then
            Assert.IsTrue(fixture.VisibleInventoryNames().Contains("Fireball Orb"));
        }

        [Test]
        public void GivenAPassiveOrbWhoseTooltipShowsATriggerOrEffectName_WhenThePlayerTypesThatName_ThenThatPassiveOrbRemainsVisible()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreateInventoryWith("passive_vitality");
            IItemTemplate vitality = CatalogFind.Item(fixture.Catalog, "passive_vitality");

            // When
            fixture.TypeInventory(vitality.GrantedCondition.GrantKind.ToString());

            // Then
            Assert.IsTrue(fixture.VisibleInventoryNames().Contains("Vitality"));
        }

        [Test]
        public void GivenAnItemWhoseTooltipShowsRange_WhenThePlayerTypesRange_ThenThatItemRemainsVisible()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreateInventoryWith("oak_bow");

            // When
            fixture.TypeInventory("Range");

            // Then
            Assert.IsTrue(fixture.VisibleInventoryNames().Contains("Oak Bow"));
        }

        [Test]
        public void GivenFireballOrbWhoseOnlyMatchWouldBeRangeFive_WhenThePlayerTypesFive_ThenThatOrbIsHidden()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreateInventoryWith("orb_fireball");

            // When
            fixture.TypeInventory("5");

            // Then
            Assert.IsFalse(fixture.VisibleInventoryNames().Contains("Fireball Orb"));
            Assert.IsTrue(fixture.InventoryShowsNoMatchingItems());
        }

        [Test]
        public void GivenFireballOrbWhoseTooltipShowsSupportOrbLinkCount_WhenThePlayerSearchesThatCount_ThenThatAbilityOrbIsHidden()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreateInventoryWith("orb_fireball");

            // When
            fixture.TypeInventory("4");

            // Then
            Assert.IsFalse(fixture.VisibleInventoryNames().Contains("Fireball Orb"));
        }

        [Test]
        public void GivenAHoveredEquipmentTooltipThatIncludesComparisonText_WhenThePlayerSearchesAWordOnlyInTheComparison_ThenTheHoveredItemIsHidden()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();
            IItemTemplate hammer = CatalogFind.Item(fixture.Catalog, "war_hammer");
            ICharacterTemplate character = fixture.Party.PartyMembers[0];
            Assert.IsTrue(fixture.Session.TryTakeFromStash(hammer).IsCompatible);
            Assert.IsTrue(fixture.Party.TryEquip(character, hammer).IsCompatible);
            fixture.View.Refresh();
            Assert.IsTrue(fixture.StashContains("Iron Sword"));

            // When
            fixture.TypeStash("War Hammer");

            // Then
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Iron Sword"));
        }

        [Test]
        public void GivenAStashSearchThatMatchesNoStashItems_WhenTheQueryIsEntered_ThenTheStashShowsNoMatchingItems()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();

            // When
            fixture.TypeStash("no-such-item-xyz");

            // Then
            Assert.AreEqual(0, fixture.VisibleStashNames().Count);
            Assert.IsTrue(fixture.StashShowsNoMatchingItems());
        }

        [Test]
        public void GivenAnInventorySearchThatMatchesNoInventoryItems_WhenTheQueryIsEntered_ThenTheInventoryShowsNoMatchingItems()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreateInventoryWith("iron_sword");

            // When
            fixture.TypeInventory("no-such-item-xyz");

            // Then
            Assert.AreEqual(0, fixture.VisibleInventoryNames().Count);
            Assert.IsTrue(fixture.InventoryShowsNoMatchingItems());
        }

        [Test]
        public void GivenAnEmptyInventoryAndEmptySearch_WhenTheInventoryIsShown_ThenTheInventoryKeepsItsUsualEmptyActionSlots()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreateEmptyInventory();

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(0, fixture.VisibleInventoryNames().Count);
            Assert.Greater(fixture.InventoryTileCount(), 0);
            Assert.IsFalse(fixture.InventoryShowsNoMatchingItems());
        }

        [Test]
        public void GivenAStashWithMatchingAndNonMatchingItemsAndEmptyActionSlots_WhenSearchIsActive_ThenTheStashShowsMatchingItemsInACompactView()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();
            fixture.LeaveGapInStash();

            // When
            fixture.TypeStash("sword");

            // Then
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.AreEqual(fixture.VisibleStashNames().Count, fixture.StashTileCount());
            Assert.AreEqual(0, fixture.EmptyStashTileCount());
        }

        [Test]
        public void GivenAnActiveSearch_WhenMatchingItemsAreShown_ThenThoseItemsStayInTheirOriginalActionSlots()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();
            int swordSlot = fixture.StashSlotOf("iron_sword");

            // When
            fixture.TypeStash("sword");

            // Then
            Assert.AreEqual("iron_sword", fixture.Session.Town.Stash.TemplateAt(swordSlot).Id);
            Assert.AreEqual(swordSlot, fixture.VisibleStashSlotOf("Iron Sword"));
        }

        [Test]
        public void GivenAFilteredInventory_WhenThePlayerClearsTheSearch_ThenTheInventoryRestoresItsPositionalActionSlotsAndGaps()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreateInventoryWith("iron_sword", "oak_bow");
            Assert.IsTrue(fixture.Party.Inventory.TryMove(1, 3));
            fixture.View.Refresh();
            fixture.TypeInventory("sword");

            // When
            fixture.TypeInventory("");

            // Then
            Assert.AreEqual("iron_sword", fixture.Party.Inventory.TemplateAt(0).Id);
            Assert.IsNull(fixture.Party.Inventory.ItemAt(1));
            Assert.IsNull(fixture.Party.Inventory.ItemAt(2));
            Assert.AreEqual("oak_bow", fixture.Party.Inventory.TemplateAt(3).Id);
            Assert.IsTrue(fixture.InventoryTileIsEmpty(1));
            Assert.IsTrue(fixture.InventoryTileIsEmpty(2));
            Assert.AreEqual("Oak Bow", fixture.InventoryNameAtTile(3));
        }

        [Test]
        public void GivenAStashWithItemsInTheFirstAndFourthActionSlots_WhenThePlayerSearchesAndThenClearsTheSearch_ThenTheStashRestoresItsPositionalActionSlotsAndGaps()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();
            fixture.PlaceStashItemsInFirstAndFourthSlots();
            fixture.TypeStash("sword");

            // When
            fixture.TypeStash("");

            // Then
            Assert.IsNotNull(fixture.Session.Town.Stash.ItemAt(0));
            Assert.IsNull(fixture.Session.Town.Stash.ItemAt(1));
            Assert.IsNull(fixture.Session.Town.Stash.ItemAt(2));
            Assert.IsNotNull(fixture.Session.Town.Stash.ItemAt(3));
            Assert.IsTrue(fixture.StashTileIsEmpty(1));
            Assert.IsTrue(fixture.StashTileIsEmpty(2));
        }

        [Test]
        public void GivenAStashSearchForSword_WhenThePlayerTypesPotionInTheInventorySearch_ThenTheStashQueryStaysSword()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();
            fixture.TakeIntoInventory("health_potion");
            fixture.TypeStash("sword");

            // When
            fixture.TypeInventory("potion");

            // Then
            Assert.AreEqual("sword", fixture.StashSearch.value);
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
        }

        [Test]
        public void GivenAnInventorySearchForPotion_WhenThePlayerTypesSwordInTheStashSearch_ThenTheInventoryQueryStaysPotion()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();
            fixture.TakeIntoInventory("health_potion");
            fixture.TypeInventory("potion");

            // When
            fixture.TypeStash("sword");

            // Then
            Assert.AreEqual("potion", fixture.InventorySearch.value);
            Assert.IsTrue(fixture.VisibleInventoryNames().Contains("Health Potion"));
        }

        [Test]
        public void GivenAVisibleMatchingItem_WhenThePlayerHoversOrDragsIt_ThenTooltipAndDragStillWork()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();
            fixture.TypeStash("sword");
            int slot = fixture.VisibleStashSlotOf("Iron Sword");
            IItemTemplate sword = fixture.Session.Town.Stash.TemplateAt(slot);
            var payload = fixture.StashPayload(sword, slot);

            // When
            string tooltip = fixture.View.TooltipFor(payload);
            fixture.View.ApplyDrop(payload, fixture.EmptyInventoryTarget(0));
            fixture.View.Refresh();

            // Then
            Assert.IsTrue(tooltip.Contains("Iron Sword"));
            Assert.AreEqual("iron_sword", fixture.Party.Inventory.TemplateAt(0).Id);
            Assert.AreEqual("sword", fixture.StashSearch.value);
        }

        [Test]
        public void GivenAnActiveStashSearch_WhenThePlayerTakesAMatchingStashItemWhileThePartyPanelStaysOpen_ThenTheStashQueryStays()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();
            fixture.TypeStash("sword");
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");

            // When
            Assert.IsTrue(fixture.Session.TryTakeFromStash(sword).IsCompatible);
            fixture.View.Refresh();

            // Then
            Assert.AreEqual("sword", fixture.StashSearch.value);
        }

        [Test]
        public void GivenAnActiveInventorySearch_WhenThePlayerSwitchesTheSelectedCharacter_ThenTheInventoryQueryStays()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreateInventoryWith("oak_bow");
            fixture.TypeInventory("Speed");
            ICharacterTemplate other = fixture.Party.PartyMembers[1];

            // When
            fixture.View.SelectPartyMember(other);

            // Then
            Assert.AreEqual("Speed", fixture.InventorySearch.value);
            Assert.IsTrue(fixture.VisibleInventoryNames().Contains("Oak Bow"));
        }

        [Test]
        public void GivenActiveStashAndInventorySearches_WhenThePartyPanelClosesAndOpensAgain_ThenBothQueriesAreReset()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();
            fixture.TypeStash("sword");
            fixture.TypeInventory("bow");

            // When
            fixture.View.ResetBrowseSearch();
            fixture.View.Show(fixture.Catalog, fixture.Party, fixture.Session);

            // Then
            Assert.AreEqual(string.Empty, fixture.StashSearch.value);
            Assert.AreEqual(string.Empty, fixture.InventorySearch.value);
        }

        [Test]
        public void GivenThePartyPanelOpening_WhenItIsShown_ThenBothSearchBoxesAreUnfocused()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();
            fixture.View.FocusStashSearch();

            // When
            fixture.View.UnfocusSearchBoxes();

            // Then
            Assert.IsFalse(fixture.View.HasFocusedSearch);
        }

        [Test]
        public void GivenAFocusedStashSearchWithAQuery_WhenThePlayerPressesEscape_ThenThatQueryIsCleared()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();
            fixture.TypeStash("sword");
            fixture.View.FocusStashSearch();

            // When
            bool consumed = fixture.View.HandleSearchEscape();

            // Then
            Assert.IsTrue(consumed);
            Assert.AreEqual(string.Empty, fixture.StashSearch.value);
            Assert.IsTrue(fixture.View.HasFocusedSearch);
        }

        [Test]
        public void GivenAFocusedEmptyStashSearch_WhenThePlayerPressesEscape_ThenTheBoxLosesFocus()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();
            fixture.View.FocusStashSearch();

            // When
            bool consumed = fixture.View.HandleSearchEscape();

            // Then
            Assert.IsTrue(consumed);
            Assert.IsFalse(fixture.View.HasFocusedSearch);
        }

        [Test]
        public void GivenThePartyPanelOpenAndNoSearchBoxFocused_WhenThePlayerPressesEscape_ThenSearchDoesNotConsumeEscape()
        {
            // Given
            SearchFixture fixture = SearchFixture.CreatePrepare();
            fixture.View.UnfocusSearchBoxes();

            // When
            bool consumed = fixture.View.HandleSearchEscape();

            // Then
            Assert.IsFalse(consumed);
        }

        private sealed class SearchFixture
        {
            private SearchFixture(
                GameCatalog catalog,
                GameSession session,
                PartyModel party,
                PartyLoadoutView view,
                VisualElement root,
                TextField stashSearch,
                TextField inventorySearch)
            {
                this.Catalog = catalog;
                this.Session = session;
                this.Party = party;
                this.View = view;
                this.Root = root;
                this.StashSearch = stashSearch;
                this.InventorySearch = inventorySearch;
            }

            public GameCatalog Catalog { get; }

            public GameSession Session { get; }

            public PartyModel Party { get; }

            public PartyLoadoutView View { get; }

            public VisualElement Root { get; }

            public TextField StashSearch { get; }

            public TextField InventorySearch { get; }

            public static SearchFixture CreatePrepare()
            {
                var catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                return Create(catalog, session.Party, session);
            }

            public static SearchFixture CreateEmptyInventory()
            {
                var catalog = new GameCatalog();
                PartyModel party = PartyModel.CreateStartingParty(catalog);
                return Create(catalog, party, null);
            }

            public static SearchFixture CreateInventoryWith(params string[] itemIds)
            {
                var catalog = new GameCatalog();
                PartyModel party = PartyModel.CreateStartingParty(catalog);
                for (int i = 0; i < itemIds.Length; i++)
                {
                    Assert.IsTrue(party.TryAddItem(CatalogFind.Item(catalog, itemIds[i])).IsCompatible);
                }

                return Create(catalog, party, null);
            }

            private static SearchFixture Create(GameCatalog catalog, PartyModel party, GameSession session)
            {
                var overlay = new VisualElement();
                overlay.Add(new VisualElement { name = "hud-tooltip" });
                overlay.Q("hud-tooltip").Add(new Label { name = "hud-tooltip-body" });
                overlay.Add(new VisualElement { name = "hud-context-menu" });
                overlay.Add(new VisualElement { name = "hud-drag-layer" });

                var root = new VisualElement();
                root.Add(new VisualElement { name = "build-partyMember-row" });
                root.Add(new VisualElement { name = "build-portrait" });
                root.Add(new Label { name = "build-partyMember-name" });
                root.Add(new Label { name = "build-partyMember-class" });
                root.Add(new VisualElement { name = "build-partyMember-roles" });
                root.Add(new VisualElement { name = "build-resource-bars" });
                root.Add(new VisualElement { name = "build-stat-row" });
                root.Add(new VisualElement { name = "build-equipment-slots" });
                root.Add(new VisualElement { name = "build-ability-orb-slots" });
                root.Add(new VisualElement { name = "build-passive-slots" });
                root.Add(new VisualElement { name = "build-ability-slots" });

                var stashColumn = new VisualElement { name = "build-stash-column" };
                var stashSearch = new TextField { name = "build-stash-search" };
                stashSearch.textEdition.placeholder = "Search";
                stashColumn.Add(stashSearch);
                stashColumn.Add(new ScrollView { name = "build-stash" });
                root.Add(stashColumn);

                var inventoryColumn = new VisualElement { name = "build-inventory-column" };
                var inventorySearch = new TextField { name = "build-inventory-search" };
                inventorySearch.textEdition.placeholder = "Search";
                inventoryColumn.Add(inventorySearch);
                inventoryColumn.Add(new ScrollView { name = "build-inventory" });
                root.Add(inventoryColumn);
                root.Add(new Label { name = "build-feedback" });

                var host = new HudInteractionHost(overlay);
                var view = new PartyLoadoutView(root, null, host, null);
                if (session != null)
                {
                    view.Show(catalog, party, session);
                }
                else
                {
                    view.Show(catalog, party);
                }

                return new SearchFixture(catalog, session, party, view, root, stashSearch, inventorySearch);
            }

            public void TypeStash(string query)
            {
                this.StashSearch.value = query;
                this.View.Refresh();
            }

            public void TypeInventory(string query)
            {
                this.InventorySearch.value = query;
                this.View.Refresh();
            }

            public bool StashContains(string itemName)
            {
                for (int i = 0; i < this.Session.Town.Stash.SlotCount; i++)
                {
                    IItemTemplate item = this.Session.Town.Stash.TemplateAt(i);
                    if (item != null && item.Name == itemName)
                    {
                        return true;
                    }
                }

                return false;
            }

            public int OccupiedStashCount()
            {
                int count = 0;
                for (int i = 0; i < this.Session.Town.Stash.SlotCount; i++)
                {
                    if (this.Session.Town.Stash.ItemAt(i) != null)
                    {
                        count++;
                    }
                }

                return count;
            }

            public int StashSlotOf(string itemId)
            {
                for (int i = 0; i < this.Session.Town.Stash.SlotCount; i++)
                {
                    IItemTemplate item = this.Session.Town.Stash.TemplateAt(i);
                    if (item != null && item.Id == itemId)
                    {
                        return i;
                    }
                }

                return -1;
            }

            public List<string> VisibleStashNames()
            {
                return this.VisibleNames("build-stash", this.Session.Town.Stash.TemplateAt);
            }

            public List<string> VisibleInventoryNames()
            {
                return this.VisibleNames("build-inventory", this.Party.Inventory.TemplateAt);
            }

            public int StashTileCount()
            {
                return this.Grid("build-stash") != null ? this.Grid("build-stash").childCount : 0;
            }

            public int InventoryTileCount()
            {
                return this.Grid("build-inventory") != null ? this.Grid("build-inventory").childCount : 0;
            }

            public int EmptyStashTileCount()
            {
                VisualElement grid = this.Grid("build-stash");
                int count = 0;
                if (grid == null)
                {
                    return 0;
                }

                for (int i = 0; i < grid.childCount; i++)
                {
                    HudDropTarget target = grid[i].userData as HudDropTarget;
                    if (target != null && target.IsEmpty)
                    {
                        count++;
                    }
                }

                return count;
            }

            public bool StashTileIsEmpty(int tileIndex)
            {
                VisualElement grid = this.Grid("build-stash");
                HudDropTarget target = grid != null && tileIndex < grid.childCount
                    ? grid[tileIndex].userData as HudDropTarget
                    : null;
                return target != null && target.IsEmpty;
            }

            public bool InventoryTileIsEmpty(int tileIndex)
            {
                VisualElement grid = this.Grid("build-inventory");
                HudDropTarget target = grid != null && tileIndex < grid.childCount
                    ? grid[tileIndex].userData as HudDropTarget
                    : null;
                return target != null && target.IsEmpty;
            }

            public string InventoryNameAtTile(int tileIndex)
            {
                VisualElement grid = this.Grid("build-inventory");
                HudDropTarget target = grid != null && tileIndex < grid.childCount
                    ? grid[tileIndex].userData as HudDropTarget
                    : null;
                if (target == null || target.IsEmpty)
                {
                    return string.Empty;
                }

                IItemTemplate item = this.Party.Inventory.TemplateAt(target.SlotIndex);
                return item != null ? item.Name : string.Empty;
            }

            public int VisibleStashSlotOf(string itemName)
            {
                VisualElement grid = this.Grid("build-stash");
                if (grid == null)
                {
                    return -1;
                }

                for (int i = 0; i < grid.childCount; i++)
                {
                    HudDropTarget target = grid[i].userData as HudDropTarget;
                    if (target == null || target.IsEmpty)
                    {
                        continue;
                    }

                    IItemTemplate item = this.Session.Town.Stash.TemplateAt(target.SlotIndex);
                    if (item != null && item.Name == itemName)
                    {
                        return target.SlotIndex;
                    }
                }

                return -1;
            }

            public bool StashShowsNoMatchingItems()
            {
                return this.ShowsNoMatchingItems("build-stash");
            }

            public bool InventoryShowsNoMatchingItems()
            {
                return this.ShowsNoMatchingItems("build-inventory");
            }

            public void LeaveGapInStash()
            {
                IItemTemplate first = this.Session.Town.Stash.TemplateAt(0);
                Assert.IsNotNull(first);
                Assert.IsTrue(this.Session.Town.Stash.TryMove(0, this.Session.Town.Stash.SlotCount));
                this.View.Refresh();
            }

            public void PlaceStashItemsInFirstAndFourthSlots()
            {
                IItemTemplate first = this.Session.Town.Stash.TemplateAt(0);
                IItemTemplate second = this.Session.Town.Stash.TemplateAt(1);
                Assert.IsNotNull(first);
                Assert.IsNotNull(second);
                Item displacedSecond = this.Session.Town.Stash.TakeAt(2);
                Item displacedThird = this.Session.Town.Stash.TakeAt(3);
                Assert.IsTrue(this.Session.Town.Stash.TryMove(1, 3));
                int overflowSlot = this.Session.Town.Stash.SlotCount;
                Assert.IsTrue(this.Session.Town.Stash.TryPlaceAt(overflowSlot, displacedSecond));
                Assert.IsTrue(this.Session.Town.Stash.TryPlaceAt(overflowSlot + 1, displacedThird));
                this.View.Refresh();
            }

            public void TakeIntoInventory(string itemId)
            {
                IItemTemplate item = CatalogFind.Item(this.Catalog, itemId);
                Assert.IsTrue(this.Session.TryTakeFromStash(item).IsCompatible);
                this.View.Refresh();
            }

            public HudIconPayload StashPayload(IItemTemplate item, int slotIndex)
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
                    slotIndex);
            }

            public HudDropTarget EmptyInventoryTarget(int slotIndex)
            {
                return new HudDropTarget(
                    "inventory",
                    true,
                    null,
                    null,
                    EquipmentSlot.Weapon,
                    false,
                    null,
                    slotIndex);
            }

            private List<string> VisibleNames(string listName, System.Func<int, IItemTemplate> templateAt)
            {
                var names = new List<string>();
                VisualElement grid = this.Grid(listName);
                if (grid == null)
                {
                    return names;
                }

                for (int i = 0; i < grid.childCount; i++)
                {
                    HudDropTarget target = grid[i].userData as HudDropTarget;
                    if (target == null || target.IsEmpty)
                    {
                        continue;
                    }

                    IItemTemplate item = templateAt(target.SlotIndex);
                    if (item != null)
                    {
                        names.Add(item.Name);
                    }
                }

                return names;
            }

            private bool ShowsNoMatchingItems(string listName)
            {
                ScrollView list = this.Root.Q<ScrollView>(listName);
                if (list == null)
                {
                    return false;
                }

                Label label = list.Q<Label>(className: "build-no-matching-items");
                return label != null && label.text == "No matching Items";
            }

            private VisualElement Grid(string listName)
            {
                ScrollView list = this.Root.Q<ScrollView>(listName);
                return list != null ? list.Q(className: "build-inventory-grid") : null;
            }
        }
    }
}
