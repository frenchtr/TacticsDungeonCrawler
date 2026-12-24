using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEditor;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class SearchAndSortStashInventoryTests
    {
        [Test]
        public void GivenThePartyPanel_WhenItOpens_ThenStashAndInventoryShowSearchBoxesAndSortDropdowns()
        {
            // Given
            CombinedFixture fixture = CombinedFixture.CreateEmptyContainers();

            // When
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // Then
            Assert.AreEqual("Search", fixture.StashSearch.textEdition.placeholder);
            Assert.AreEqual("Search", fixture.InventorySearch.textEdition.placeholder);
            Assert.AreEqual("Kind", fixture.StashSortKeyDropdown.value);
            Assert.AreEqual("Ascending", fixture.StashSortDirectionDropdown.value);
            Assert.AreEqual("Kind", fixture.InventorySortKeyDropdown.value);
            Assert.AreEqual("Ascending", fixture.InventorySortDirectionDropdown.value);
        }

        [Test]
        public void GivenAStashSortedByName_WhenThePlayerSearchesSword_ThenIronSwordStaysInItsSortedActionSlotAndHealthPotionIsHidden()
        {
            // Given
            CombinedFixture fixture = CombinedFixture.CreateEmptyContainers();
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            fixture.Session.Town.Stash.Add(sword);
            fixture.Session.Town.Stash.Add(potion);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.View.ChooseStashSort(ContainerSortKey.Name, ContainerSortDirection.Ascending);
            Assert.AreEqual(potion.Id, fixture.Session.Town.Stash.TemplateAt(0).Id);
            Assert.AreEqual(sword.Id, fixture.Session.Town.Stash.TemplateAt(1).Id);

            // When
            fixture.TypeStash("sword");

            // Then
            Assert.AreEqual(potion.Id, fixture.Session.Town.Stash.TemplateAt(0).Id);
            Assert.AreEqual(sword.Id, fixture.Session.Town.Stash.TemplateAt(1).Id);
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Health Potion"));
            Assert.AreEqual(1, fixture.VisibleStashSlotOf("Iron Sword"));
        }

        [Test]
        public void GivenAnActiveStashSearch_WhenThePlayerSortsByName_ThenActionSlotsRearrangeAndSearchStillHidesNonMatchingItems()
        {
            // Given
            CombinedFixture fixture = CombinedFixture.CreateEmptyContainers();
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            fixture.Session.Town.Stash.Add(sword);
            fixture.Session.Town.Stash.Add(potion);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.TypeStash("sword");
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Health Potion"));

            // When
            fixture.View.ChooseStashSort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual(potion.Id, fixture.Session.Town.Stash.TemplateAt(0).Id);
            Assert.AreEqual(sword.Id, fixture.Session.Town.Stash.TemplateAt(1).Id);
            Assert.AreEqual("sword", fixture.StashSearch.value);
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Health Potion"));
            Assert.AreEqual(1, fixture.VisibleStashSlotOf("Iron Sword"));
        }

        [Test]
        public void GivenASortedAndFilteredInventory_WhenThePlayerClearsSearch_ThenTheInventoryRestoresTheSortedActionSlots()
        {
            // Given
            CombinedFixture fixture = CombinedFixture.CreateEmptyContainers();
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            fixture.Session.Party.TryAddItem(sword);
            fixture.Session.Party.TryAddItem(potion);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.View.ChooseInventorySort(ContainerSortKey.Name, ContainerSortDirection.Ascending);
            fixture.TypeInventory("sword");
            Assert.IsFalse(fixture.VisibleInventoryNames().Contains("Health Potion"));

            // When
            fixture.TypeInventory("");

            // Then
            Assert.AreEqual(potion.Id, fixture.Session.Party.Inventory.TemplateAt(0).Id);
            Assert.AreEqual(sword.Id, fixture.Session.Party.Inventory.TemplateAt(1).Id);
            Assert.IsTrue(fixture.VisibleInventoryNames().Contains("Health Potion"));
            Assert.IsTrue(fixture.VisibleInventoryNames().Contains("Iron Sword"));
        }

        private sealed class CombinedFixture
        {
            private CombinedFixture(GameCatalog catalog, GameSession session, PartyLoadoutView view, VisualElement partyBuild)
            {
                this.Catalog = catalog;
                this.Session = session;
                this.View = view;
                this.PartyBuild = partyBuild;
            }

            public GameCatalog Catalog { get; }

            public GameSession Session { get; }

            public PartyLoadoutView View { get; }

            public VisualElement PartyBuild { get; }

            public TextField StashSearch => this.PartyBuild.Q<TextField>("build-stash-search");

            public TextField InventorySearch => this.PartyBuild.Q<TextField>("build-inventory-search");

            public BrowseSortDropdownField StashSortKeyDropdown => this.PartyBuild.Q<BrowseSortDropdownField>("build-stash-sort-key");

            public BrowseSortDropdownField StashSortDirectionDropdown => this.PartyBuild.Q<BrowseSortDropdownField>("build-stash-sort-direction");

            public BrowseSortDropdownField InventorySortKeyDropdown => this.PartyBuild.Q<BrowseSortDropdownField>("build-inventory-sort-key");

            public BrowseSortDropdownField InventorySortDirectionDropdown => this.PartyBuild.Q<BrowseSortDropdownField>("build-inventory-sort-direction");

            public static CombinedFixture CreateEmptyContainers()
            {
                var catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                session.Town.Stash.Clear();
                session.Party.Inventory.Clear();

                VisualTreeAsset tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                    "Assets/Runtime/Presentation/Shell/CombatHud.uxml");
                Assert.IsNotNull(tree);
                TemplateContainer clone = tree.CloneTree();
                VisualElement partyBuild = clone.Q("party-build");
                Assert.IsNotNull(partyBuild);

                var overlay = new VisualElement();
                overlay.Add(new VisualElement { name = "hud-tooltip" });
                overlay.Q("hud-tooltip").Add(new Label { name = "hud-tooltip-body" });
                overlay.Add(new VisualElement { name = "hud-context-menu" });
                overlay.Add(new VisualElement { name = "hud-drag-layer" });
                var host = new HudInteractionHost(overlay);
                var view = new PartyLoadoutView(partyBuild, null, host, null);
                return new CombinedFixture(catalog, session, view, partyBuild);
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

            public List<string> VisibleStashNames()
            {
                return this.VisibleNames("build-stash", slot => this.Session.Town.Stash.TemplateAt(slot));
            }

            public List<string> VisibleInventoryNames()
            {
                return this.VisibleNames("build-inventory", slot => this.Session.Party.Inventory.TemplateAt(slot));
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

            private VisualElement Grid(string listName)
            {
                ScrollView list = this.PartyBuild.Q<ScrollView>(listName);
                return list != null ? list.Q(className: "build-inventory-grid") : null;
            }
        }
    }
}
