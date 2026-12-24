using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEditor;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class InventoryStashSortViewTests
    {
        [Test]
        public void GivenThePartyPanel_WhenItOpens_ThenTheStashSortDropdownsShowKindAndAscending()
        {
            // Given
            SortViewFixture fixture = SortViewFixture.Create();

            // When
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // Then
            Assert.AreEqual("Kind", fixture.StashSortKeyDropdown.value);
            Assert.AreEqual("Ascending", fixture.StashSortDirectionDropdown.value);
            Assert.AreEqual(ContainerSortKey.Kind, fixture.View.StashSortKey);
            Assert.AreEqual(ContainerSortDirection.Ascending, fixture.View.StashSortDirection);
        }

        [Test]
        public void GivenThePartyPanel_WhenItOpens_ThenTheInventorySortDropdownsShowKindAndAscending()
        {
            // Given
            SortViewFixture fixture = SortViewFixture.Create();

            // When
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // Then
            Assert.AreEqual("Kind", fixture.InventorySortKeyDropdown.value);
            Assert.AreEqual("Ascending", fixture.InventorySortDirectionDropdown.value);
            Assert.AreEqual(ContainerSortKey.Kind, fixture.View.InventorySortKey);
            Assert.AreEqual(ContainerSortDirection.Ascending, fixture.View.InventorySortDirection);
        }

        [Test]
        public void GivenAStashWithItemsInANonKindOrderAndAGap_WhenThePartyPanelOpens_ThenTheStashActionSlotsKeepThatArrangementUntilThePlayerChoosesASort()
        {
            // Given
            SortViewFixture fixture = SortViewFixture.CreateEmptyContainers();
            IItemTemplate vitality = CatalogFind.Item(fixture.Catalog, "passive_vitality");
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(0, vitality.Create()));
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(2, sword.Create()));

            // When
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // Then
            Assert.AreEqual(vitality.Id, fixture.Session.Town.Stash.TemplateAt(0).Id);
            Assert.IsNull(fixture.Session.Town.Stash.ItemAt(1));
            Assert.AreEqual(sword.Id, fixture.Session.Town.Stash.TemplateAt(2).Id);
        }

        [Test]
        public void GivenAStashWithMixedItemKinds_WhenThePlayerSortsByKindAscending_ThenEquipmentActionSlotsComeBeforeConsumableAbilityOrbSupportOrbAndPassiveOrbActionSlots()
        {
            // Given
            SortViewFixture fixture = SortViewFixture.CreateEmptyContainers();
            IItemTemplate vitality = CatalogFind.Item(fixture.Catalog, "passive_vitality");
            IItemTemplate increasedArea = CatalogFind.Item(fixture.Catalog, "support_increased_area");
            IItemTemplate fireball = CatalogFind.Item(fixture.Catalog, "orb_fireball");
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            fixture.Session.Town.Stash.Add(vitality);
            fixture.Session.Town.Stash.Add(increasedArea);
            fixture.Session.Town.Stash.Add(fireball);
            fixture.Session.Town.Stash.Add(potion);
            fixture.Session.Town.Stash.Add(sword);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // When
            fixture.StashSortKeyDropdown.value = "Kind";
            fixture.StashSortDirectionDropdown.value = "Ascending";
            fixture.View.ChooseStashSort(ContainerSortKey.Kind, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual(sword.Id, fixture.Session.Town.Stash.TemplateAt(0).Id);
            Assert.AreEqual(potion.Id, fixture.Session.Town.Stash.TemplateAt(1).Id);
            Assert.AreEqual(fireball.Id, fixture.Session.Town.Stash.TemplateAt(2).Id);
            Assert.AreEqual(increasedArea.Id, fixture.Session.Town.Stash.TemplateAt(3).Id);
            Assert.AreEqual(vitality.Id, fixture.Session.Town.Stash.TemplateAt(4).Id);
        }

        [Test]
        public void GivenAnInventoryWithItemsNamedIronSwordAndHealthPotion_WhenThePlayerSortsByNameAscending_ThenHealthPotionComesBeforeIronSword()
        {
            // Given
            SortViewFixture fixture = SortViewFixture.CreateEmptyContainers();
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            fixture.Session.Party.TryAddItem(sword);
            fixture.Session.Party.TryAddItem(potion);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // When
            fixture.InventorySortKeyDropdown.value = "Name";
            fixture.View.ChooseInventorySort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual(potion.Id, fixture.Session.Party.Inventory.TemplateAt(0).Id);
            Assert.AreEqual(sword.Id, fixture.Session.Party.Inventory.TemplateAt(1).Id);
            Assert.AreEqual("Name", fixture.InventorySortKeyDropdown.value);
            Assert.AreEqual("Ascending", fixture.InventorySortDirectionDropdown.value);
        }

        [Test]
        public void GivenAContainerSortedByNameAscending_WhenThePlayerChoosesDescending_ThenTheNameOrderReverses()
        {
            // Given
            SortViewFixture fixture = SortViewFixture.CreateEmptyContainers();
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            IItemTemplate bow = CatalogFind.Item(fixture.Catalog, "oak_bow");
            fixture.Session.Party.TryAddItem(potion);
            fixture.Session.Party.TryAddItem(sword);
            fixture.Session.Party.TryAddItem(bow);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.InventorySortKeyDropdown.value = "Name";
            fixture.View.ChooseInventorySort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // When
            fixture.InventorySortDirectionDropdown.value = "Descending";
            fixture.View.ChooseInventorySort(ContainerSortKey.Name, ContainerSortDirection.Descending);

            // Then
            Assert.AreEqual(bow.Id, fixture.Session.Party.Inventory.TemplateAt(0).Id);
            Assert.AreEqual(sword.Id, fixture.Session.Party.Inventory.TemplateAt(1).Id);
            Assert.AreEqual(potion.Id, fixture.Session.Party.Inventory.TemplateAt(2).Id);
        }

        [Test]
        public void GivenASortedStash_WhenThePlayerSortsTheInventory_ThenTheStashOrderStaysTheSame()
        {
            // Given
            SortViewFixture fixture = SortViewFixture.CreateEmptyContainers();
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            IItemTemplate bow = CatalogFind.Item(fixture.Catalog, "oak_bow");
            fixture.Session.Town.Stash.Add(sword);
            fixture.Session.Town.Stash.Add(potion);
            fixture.Session.Party.TryAddItem(bow);
            fixture.Session.Party.TryAddItem(sword);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.View.ChooseStashSort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // When
            fixture.View.ChooseInventorySort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual(potion.Id, fixture.Session.Town.Stash.TemplateAt(0).Id);
            Assert.AreEqual(sword.Id, fixture.Session.Town.Stash.TemplateAt(1).Id);
        }

        [Test]
        public void GivenASortedInventory_WhenThePlayerDropsAnItemOntoAnEmptyInventoryActionSlot_ThenTheItemStaysInThatActionSlot()
        {
            // Given
            SortViewFixture fixture = SortViewFixture.CreateEmptyContainers();
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            fixture.Session.Party.TryAddItem(sword);
            fixture.Session.Party.TryAddItem(potion);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.View.ChooseInventorySort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // When
            fixture.View.ApplyDrop(
                fixture.InventoryPayload(potion, 0),
                fixture.EmptyInventoryTarget(3));
            fixture.View.Refresh();

            // Then
            Assert.IsNull(fixture.Session.Party.Inventory.ItemAt(0));
            Assert.AreEqual(sword.Id, fixture.Session.Party.Inventory.TemplateAt(1).Id);
            Assert.AreEqual(potion.Id, fixture.Session.Party.Inventory.TemplateAt(3).Id);
        }

        [Test]
        public void GivenASortedStash_WhenThePlayerDropsAnItemOntoAnEmptyStashActionSlot_ThenTheItemStaysInThatActionSlot()
        {
            // Given
            SortViewFixture fixture = SortViewFixture.CreateEmptyContainers();
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            fixture.Session.Town.Stash.Add(sword);
            fixture.Session.Town.Stash.Add(potion);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.View.ChooseStashSort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // When
            fixture.View.ApplyDrop(
                fixture.StashPayload(potion, 0),
                fixture.EmptyStashTarget(3));
            fixture.View.Refresh();

            // Then
            Assert.IsNull(fixture.Session.Town.Stash.ItemAt(0));
            Assert.AreEqual(sword.Id, fixture.Session.Town.Stash.TemplateAt(1).Id);
            Assert.AreEqual(potion.Id, fixture.Session.Town.Stash.TemplateAt(3).Id);
        }

        [Test]
        public void GivenASortedInventory_WhenThePlayerLaterMovesAnItemToAnotherInventoryActionSlot_ThenThatMoveStaysAndTheInventoryDoesNotResort()
        {
            // Given
            SortViewFixture fixture = SortViewFixture.CreateEmptyContainers();
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            fixture.Session.Party.TryAddItem(sword);
            fixture.Session.Party.TryAddItem(potion);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.View.ChooseInventorySort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // When
            fixture.View.ApplyDrop(
                fixture.InventoryPayload(potion, 0),
                fixture.EmptyInventoryTarget(3));
            fixture.View.Refresh();

            // Then
            Assert.IsNull(fixture.Session.Party.Inventory.ItemAt(0));
            Assert.AreEqual(sword.Id, fixture.Session.Party.Inventory.TemplateAt(1).Id);
            Assert.AreEqual(potion.Id, fixture.Session.Party.Inventory.TemplateAt(3).Id);
            Assert.AreEqual(ContainerSortKey.Name, fixture.View.InventorySortKey);
            Assert.AreEqual(ContainerSortDirection.Ascending, fixture.View.InventorySortDirection);
        }

        [Test]
        public void GivenAStashSortOfNameDescending_WhenThePlayerSortsTheInventoryByKindAscending_ThenTheStashDropdownsStayNameDescending()
        {
            // Given
            SortViewFixture fixture = SortViewFixture.CreateEmptyContainers();
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            fixture.Session.Town.Stash.Add(sword);
            fixture.Session.Town.Stash.Add(potion);
            fixture.Session.Party.TryAddItem(sword);
            fixture.Session.Party.TryAddItem(potion);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.View.ChooseStashSort(ContainerSortKey.Name, ContainerSortDirection.Descending);

            // When
            fixture.View.ChooseInventorySort(ContainerSortKey.Kind, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual("Name", fixture.StashSortKeyDropdown.value);
            Assert.AreEqual("Descending", fixture.StashSortDirectionDropdown.value);
            Assert.AreEqual(ContainerSortKey.Name, fixture.View.StashSortKey);
            Assert.AreEqual(ContainerSortDirection.Descending, fixture.View.StashSortDirection);
        }

        [Test]
        public void GivenAChosenStashSort_WhenThePlayerTakesAStashItemWhileThePartyPanelStaysOpen_ThenTheStashSortKeyAndDirectionStay()
        {
            // Given
            SortViewFixture fixture = SortViewFixture.CreateEmptyContainers();
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            fixture.Session.Town.Stash.Add(sword);
            fixture.Session.Town.Stash.Add(potion);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.View.ChooseStashSort(ContainerSortKey.Name, ContainerSortDirection.Descending);

            // When
            CompatibilityResult taken = fixture.Session.TryTakeFromStash(sword);
            fixture.View.Refresh();

            // Then
            Assert.IsTrue(taken.IsCompatible, taken.Reason);
            Assert.AreEqual(ContainerSortKey.Name, fixture.View.StashSortKey);
            Assert.AreEqual(ContainerSortDirection.Descending, fixture.View.StashSortDirection);
            Assert.AreEqual("Name", fixture.StashSortKeyDropdown.value);
            Assert.AreEqual("Descending", fixture.StashSortDirectionDropdown.value);
        }

        [Test]
        public void GivenAChosenInventorySort_WhenThePlayerSwitchesTheSelectedCharacterWhileThePartyPanelStaysOpen_ThenTheInventorySortKeyAndDirectionStay()
        {
            // Given
            SortViewFixture fixture = SortViewFixture.CreateEmptyContainers();
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            fixture.Session.Party.TryAddItem(sword);
            fixture.Session.Party.TryAddItem(potion);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.View.ChooseInventorySort(ContainerSortKey.Name, ContainerSortDirection.Descending);
            ICharacterTemplate other = fixture.OtherPartyMember();

            // When
            fixture.View.SelectPartyMember(other);

            // Then
            Assert.AreEqual(ContainerSortKey.Name, fixture.View.InventorySortKey);
            Assert.AreEqual(ContainerSortDirection.Descending, fixture.View.InventorySortDirection);
            Assert.AreEqual("Name", fixture.InventorySortKeyDropdown.value);
            Assert.AreEqual("Descending", fixture.InventorySortDirectionDropdown.value);
        }

        [Test]
        public void GivenChosenStashAndInventorySorts_WhenThePlayerClosesThePartyPanelAndOpensItAgain_ThenBothContainersDropdownsShowKindAscendingAndActionSlotsKeepTheLastArrangement()
        {
            // Given
            SortViewFixture fixture = SortViewFixture.CreateEmptyContainers();
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            fixture.Session.Town.Stash.Add(sword);
            fixture.Session.Town.Stash.Add(potion);
            fixture.Session.Party.TryAddItem(sword);
            fixture.Session.Party.TryAddItem(potion);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.View.ChooseStashSort(ContainerSortKey.Name, ContainerSortDirection.Descending);
            fixture.View.ChooseInventorySort(ContainerSortKey.Name, ContainerSortDirection.Descending);

            // When
            fixture.View.ResetBrowseSort();
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // Then
            Assert.AreEqual("Kind", fixture.StashSortKeyDropdown.value);
            Assert.AreEqual("Ascending", fixture.StashSortDirectionDropdown.value);
            Assert.AreEqual("Kind", fixture.InventorySortKeyDropdown.value);
            Assert.AreEqual("Ascending", fixture.InventorySortDirectionDropdown.value);
            Assert.AreEqual(sword.Id, fixture.Session.Town.Stash.TemplateAt(0).Id);
            Assert.AreEqual(potion.Id, fixture.Session.Town.Stash.TemplateAt(1).Id);
            Assert.AreEqual(sword.Id, fixture.Session.Party.Inventory.TemplateAt(0).Id);
            Assert.AreEqual(potion.Id, fixture.Session.Party.Inventory.TemplateAt(1).Id);
        }

        [Test]
        public void GivenKindAscendingAlreadyShown_WhenThePlayerChoosesKindAscending_ThenThatContainerRearrangesToKindAscending()
        {
            // Given
            SortViewFixture fixture = SortViewFixture.CreateEmptyContainers();
            IItemTemplate vitality = CatalogFind.Item(fixture.Catalog, "passive_vitality");
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            fixture.Session.Town.Stash.Add(vitality);
            fixture.Session.Town.Stash.Add(sword);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            Assert.AreEqual("Kind", fixture.StashSortKeyDropdown.value);
            Assert.AreEqual("Ascending", fixture.StashSortDirectionDropdown.value);
            Assert.AreEqual(vitality.Id, fixture.Session.Town.Stash.TemplateAt(0).Id);

            // When
            fixture.StashSortKeyDropdown.value = "Kind";
            fixture.StashSortDirectionDropdown.value = "Ascending";

            // Then
            Assert.AreEqual(sword.Id, fixture.Session.Town.Stash.TemplateAt(0).Id);
            Assert.AreEqual(vitality.Id, fixture.Session.Town.Stash.TemplateAt(1).Id);
        }

        private sealed class SortViewFixture
        {
            private SortViewFixture(GameCatalog catalog, GameSession session, PartyLoadoutView view, VisualElement partyBuild)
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

            public BrowseSortDropdownField StashSortKeyDropdown => this.PartyBuild.Q<BrowseSortDropdownField>("build-stash-sort-key");

            public BrowseSortDropdownField StashSortDirectionDropdown => this.PartyBuild.Q<BrowseSortDropdownField>("build-stash-sort-direction");

            public BrowseSortDropdownField InventorySortKeyDropdown => this.PartyBuild.Q<BrowseSortDropdownField>("build-inventory-sort-key");

            public BrowseSortDropdownField InventorySortDirectionDropdown => this.PartyBuild.Q<BrowseSortDropdownField>("build-inventory-sort-direction");

            public static SortViewFixture Create()
            {
                return CreateCore(false);
            }

            public static SortViewFixture CreateEmptyContainers()
            {
                return CreateCore(true);
            }

            public ICharacterTemplate OtherPartyMember()
            {
                ICharacterTemplate selected = this.View.SelectedPartyMember;
                for (int i = 0; i < this.Session.Party.PartyMembers.Count; i++)
                {
                    ICharacterTemplate partyMember = this.Session.Party.PartyMembers[i];
                    if (partyMember != selected)
                    {
                        return partyMember;
                    }
                }

                return selected;
            }

            public HudIconPayload InventoryPayload(IItemTemplate item, int slotIndex)
            {
                return new HudIconPayload(
                    item.Kind == ItemKind.Consumable ? HudIconKind.Consumable : HudIconKind.Equipment,
                    "inventory",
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

            public HudIconPayload StashPayload(IItemTemplate item, int slotIndex)
            {
                return new HudIconPayload(
                    item.Kind == ItemKind.Consumable ? HudIconKind.Consumable : HudIconKind.Equipment,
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

            public HudDropTarget EmptyStashTarget(int slotIndex)
            {
                return new HudDropTarget(
                    "stash",
                    true,
                    null,
                    null,
                    EquipmentSlot.Weapon,
                    false,
                    null,
                    slotIndex);
            }

            private static SortViewFixture CreateCore(bool emptyContainers)
            {
                var catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                if (emptyContainers)
                {
                    session.Town.Stash.Clear();
                    session.Party.Inventory.Clear();
                }

                VisualTreeAsset tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                    "Assets/Runtime/Presentation/Shell/CombatHud.uxml");
                Assert.IsNotNull(tree);
                TemplateContainer clone = tree.CloneTree();
                VisualElement partyBuild = clone.Q("party-build");
                Assert.IsNotNull(partyBuild);
                var view = new PartyLoadoutView(partyBuild, null, null, null);
                return new SortViewFixture(catalog, session, view, partyBuild);
            }
        }
    }
}
