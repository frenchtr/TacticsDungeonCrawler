using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEditor;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class FilterStashInventoryKindTests
    {
        [Test]
        public void GivenThePartyPanel_WhenItOpens_ThenTheStashChipsShowAllEquipmentConsumablesAndOrbsWithAllSelected()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreatePrepare();

            // When
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // Then
            CollectionAssert.AreEqual(
                new[] { "All", "Equipment", "Consumables", "Orbs" },
                fixture.StashChipLabels());
            Assert.AreEqual(ItemKindChip.All, fixture.View.StashKindChip);
            Assert.IsTrue(fixture.StashChipIsSelected("All"));
        }

        [Test]
        public void GivenThePartyPanel_WhenItOpens_ThenTheInventoryChipsShowAllEquipmentConsumablesAndOrbsWithAllSelected()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreatePrepare();

            // When
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // Then
            CollectionAssert.AreEqual(
                new[] { "All", "Equipment", "Consumables", "Orbs" },
                fixture.InventoryChipLabels());
            Assert.AreEqual(ItemKindChip.All, fixture.View.InventoryKindChip);
            Assert.IsTrue(fixture.InventoryChipIsSelected("All"));
        }

        [Test]
        public void GivenAStashWithEquipmentAndOrbs_WhenThePlayerSelectsEquipment_ThenOnlyEquipmentRemainsVisibleInTheStash()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("iron_sword", "orb_fireball");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Fireball Orb"));

            // When
            fixture.ClickStashChip("Equipment");

            // Then
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Fireball Orb"));
            Assert.AreEqual(1, fixture.VisibleStashNames().Count);
        }

        [Test]
        public void GivenAnInventoryWithConsumablesAndEquipment_WhenThePlayerSelectsConsumables_ThenOnlyConsumablesRemainVisibleInTheInventory()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInInventory("health_potion", "iron_sword");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // When
            fixture.ClickInventoryChip("Consumables");

            // Then
            Assert.IsTrue(fixture.VisibleInventoryNames().Contains("Health Potion"));
            Assert.IsFalse(fixture.VisibleInventoryNames().Contains("Iron Sword"));
            Assert.AreEqual(1, fixture.VisibleInventoryNames().Count);
        }

        [Test]
        public void GivenAStashWithAbilityOrbsSupportOrbsAndPassiveOrbs_WhenThePlayerSelectsOrbs_ThenAllThreeOrbKindsRemainVisible()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("orb_fireball", "support_increased_area", "passive_vitality");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // When
            fixture.ClickStashChip("Orbs");

            // Then
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Fireball Orb"));
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Increased Area"));
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Vitality"));
            Assert.AreEqual(3, fixture.VisibleStashNames().Count);
        }

        [Test]
        public void GivenAStashWithEquipmentConsumablesAndOrbs_WhenThePlayerSelectsOrbs_ThenEquipmentAndConsumablesAreHidden()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("iron_sword", "health_potion", "orb_fireball");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // When
            fixture.ClickStashChip("Orbs");

            // Then
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Health Potion"));
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Fireball Orb"));
        }

        [Test]
        public void GivenOrbsSelectedAndTheQueryFire_WhenBothAreActive_ThenOnlyOrbsWhoseDisplayedPropertiesMatchFireRemainVisible()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("orb_fireball", "orb_shield_wall", "iron_sword");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.ClickStashChip("Orbs");

            // When
            fixture.TypeStash("fire");

            // Then
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Fireball Orb"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Shield Wall Orb"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Iron Sword"));
        }

        [Test]
        public void GivenEquipmentSelectedAndASearchThatMatchesAConsumable_WhenBothAreActive_ThenThatConsumableIsHidden()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("iron_sword", "health_potion");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.ClickStashChip("Equipment");

            // When
            fixture.TypeStash("potion");

            // Then
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Health Potion"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsTrue(fixture.StashShowsNoMatchingItems());
        }

        [Test]
        public void GivenASearchThatMatchesAnEquipmentItem_WhenThePlayerSelectsConsumables_ThenThatEquipmentItemIsHidden()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("iron_sword", "health_potion");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.TypeStash("sword");
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));

            // When
            fixture.ClickStashChip("Consumables");

            // Then
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Health Potion"));
            Assert.IsTrue(fixture.StashShowsNoMatchingItems());
        }

        [Test]
        public void GivenEquipmentSelectedAndASearchThatStillMatchesSomeEquipment_WhenThePlayerClicksAll_ThenEveryItemThatStillMatchesTheSearchRemainsVisible()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("iron_sword", "oak_bow", "health_potion");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.TypeStash("o");
            fixture.ClickStashChip("Equipment");
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Health Potion"));

            // When
            fixture.ClickStashChip("All");

            // Then
            Assert.AreEqual("o", fixture.StashSearch.value);
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Health Potion"));
            Assert.AreEqual(ItemKindChip.All, fixture.View.StashKindChip);
        }

        [Test]
        public void GivenEquipmentSelected_WhenThePlayerClicksEquipmentAgain_ThenTheContainerReturnsToAll()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("iron_sword", "orb_fireball");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.ClickStashChip("Equipment");
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Fireball Orb"));

            // When
            fixture.ClickStashChip("Equipment");

            // Then
            Assert.AreEqual(ItemKindChip.All, fixture.View.StashKindChip);
            Assert.IsTrue(fixture.StashChipIsSelected("All"));
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Fireball Orb"));
        }

        [Test]
        public void GivenAllAlreadySelected_WhenThePlayerClicksAll_ThenTheContainerStaysOnAll()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("iron_sword", "health_potion");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            Assert.AreEqual(ItemKindChip.All, fixture.View.StashKindChip);

            // When
            fixture.ClickStashChip("All");

            // Then
            Assert.AreEqual(ItemKindChip.All, fixture.View.StashKindChip);
            Assert.IsTrue(fixture.StashChipIsSelected("All"));
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Health Potion"));
        }

        [Test]
        public void GivenEquipmentSelected_WhenThePlayerSelectsConsumables_ThenOnlyConsumablesRemainVisible()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("iron_sword", "health_potion");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.ClickStashChip("Equipment");

            // When
            fixture.ClickStashChip("Consumables");

            // Then
            Assert.AreEqual(ItemKindChip.Consumables, fixture.View.StashKindChip);
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Health Potion"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Iron Sword"));
        }

        [Test]
        public void GivenAStashWithMatchingAndNonMatchingItemsAndEmptyActionSlots_WhenEquipmentIsSelected_ThenTheStashShowsMatchingItemsInACompactViewWithNoEmptyPlacementActionSlots()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreatePrepare();
            fixture.LeaveGapInStash();

            // When
            fixture.ClickStashChip("Equipment");

            // Then
            Assert.Greater(fixture.VisibleStashNames().Count, 0);
            Assert.AreEqual(fixture.VisibleStashNames().Count, fixture.StashTileCount());
            Assert.AreEqual(0, fixture.EmptyStashTileCount());
        }

        [Test]
        public void GivenAnActiveChip_WhenMatchingItemsAreShown_ThenThoseItemsStayInTheirOriginalActionSlotsUnderneathTheCompactView()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreatePrepare();
            int swordSlot = fixture.StashSlotOf("iron_sword");

            // When
            fixture.ClickStashChip("Equipment");

            // Then
            Assert.AreEqual("iron_sword", fixture.Session.Town.Stash.TemplateAt(swordSlot).Id);
            Assert.AreEqual(swordSlot, fixture.VisibleStashSlotOf("Iron Sword"));
        }

        [Test]
        public void GivenAChipThatHidesEveryItemInAContainerThatHasItems_WhenThatChipIsSelected_ThenTheContainerShowsNoMatchingItems()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("iron_sword");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // When
            fixture.ClickStashChip("Consumables");

            // Then
            Assert.AreEqual(0, fixture.VisibleStashNames().Count);
            Assert.IsTrue(fixture.StashShowsNoMatchingItems());
        }

        [Test]
        public void GivenAnEmptyStashEmptySearchAndAllSelected_WhenTheStashIsShown_ThenTheStashKeepsItsUsualEmptyActionSlots()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(0, fixture.VisibleStashNames().Count);
            Assert.Greater(fixture.StashTileCount(), 0);
            Assert.IsFalse(fixture.StashShowsNoMatchingItems());
        }

        [Test]
        public void GivenAFilteredInventoryWithAChipOtherThanAllAndEmptySearch_WhenThePlayerReturnsTheChipToAll_ThenTheInventoryRestoresItsPositionalActionSlotsAndGaps()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInInventory("iron_sword", "oak_bow");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            Assert.IsTrue(fixture.Session.Party.Inventory.TryMove(1, 3));
            fixture.View.Refresh();
            fixture.ClickInventoryChip("Equipment");

            // When
            fixture.ClickInventoryChip("All");

            // Then
            Assert.AreEqual("iron_sword", fixture.Session.Party.Inventory.TemplateAt(0).Id);
            Assert.IsNull(fixture.Session.Party.Inventory.ItemAt(1));
            Assert.IsNull(fixture.Session.Party.Inventory.ItemAt(2));
            Assert.AreEqual("oak_bow", fixture.Session.Party.Inventory.TemplateAt(3).Id);
            Assert.IsTrue(fixture.InventoryTileIsEmpty(1));
            Assert.IsTrue(fixture.InventoryTileIsEmpty(2));
            Assert.AreEqual("Oak Bow", fixture.InventoryNameAtTile(3));
        }

        [Test]
        public void GivenAStashWithItemsInTheFirstAndFourthActionSlots_WhenThePlayerSelectsEquipmentAndThenReturnsToAll_ThenTheStashRestoresItsPositionalActionSlotsAndGaps()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreatePrepare();
            fixture.PlaceStashItemsInFirstAndFourthSlots();
            fixture.ClickStashChip("Equipment");

            // When
            fixture.ClickStashChip("All");

            // Then
            Assert.IsNotNull(fixture.Session.Town.Stash.ItemAt(0));
            Assert.IsNull(fixture.Session.Town.Stash.ItemAt(1));
            Assert.IsNull(fixture.Session.Town.Stash.ItemAt(2));
            Assert.IsNotNull(fixture.Session.Town.Stash.ItemAt(3));
            Assert.IsTrue(fixture.StashTileIsEmpty(1));
            Assert.IsTrue(fixture.StashTileIsEmpty(2));
        }

        [Test]
        public void GivenEquipmentSelectedAndAnActiveSearch_WhenThePlayerReturnsTheChipToAll_ThenTheSearchCompactViewStaysAndTheQueryStays()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("iron_sword", "oak_bow", "health_potion");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            Assert.IsTrue(fixture.Session.Town.Stash.TryMove(2, 4));
            fixture.View.Refresh();
            fixture.TypeStash("o");
            fixture.ClickStashChip("Equipment");

            // When
            fixture.ClickStashChip("All");

            // Then
            Assert.AreEqual("o", fixture.StashSearch.value);
            Assert.AreEqual(ItemKindChip.All, fixture.View.StashKindChip);
            Assert.AreEqual(fixture.VisibleStashNames().Count, fixture.StashTileCount());
            Assert.AreEqual(0, fixture.EmptyStashTileCount());
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Health Potion"));
        }

        [Test]
        public void GivenAnActiveSearchAndAllSelected_WhenThePlayerSelectsEquipment_ThenCompactViewStaysAndOnlyEquipmentThatMatchesTheQueryRemainsVisible()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("iron_sword", "oak_bow", "health_potion");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.TypeStash("o");
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Health Potion"));

            // When
            fixture.ClickStashChip("Equipment");

            // Then
            Assert.AreEqual("o", fixture.StashSearch.value);
            Assert.AreEqual(fixture.VisibleStashNames().Count, fixture.StashTileCount());
            Assert.AreEqual(0, fixture.EmptyStashTileCount());
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Health Potion"));
        }

        [Test]
        public void GivenAStashFilteredToEquipment_WhenThePlayerOpensInventory_ThenTheInventoryChipStaysAll()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreatePrepare();
            fixture.TakeIntoInventory("health_potion");
            fixture.ClickStashChip("Equipment");

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(ItemKindChip.Equipment, fixture.View.StashKindChip);
            Assert.AreEqual(ItemKindChip.All, fixture.View.InventoryKindChip);
            Assert.IsTrue(fixture.InventoryChipIsSelected("All"));
            Assert.IsTrue(fixture.VisibleInventoryNames().Contains("Health Potion"));
        }

        [Test]
        public void GivenAStashChipOfEquipment_WhenThePlayerSelectsConsumablesOnTheInventory_ThenTheStashChipStaysEquipment()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreatePrepare();
            fixture.TakeIntoInventory("health_potion");
            fixture.ClickStashChip("Equipment");

            // When
            fixture.ClickInventoryChip("Consumables");

            // Then
            Assert.AreEqual(ItemKindChip.Equipment, fixture.View.StashKindChip);
            Assert.IsTrue(fixture.StashChipIsSelected("Equipment"));
            Assert.AreEqual(ItemKindChip.Consumables, fixture.View.InventoryKindChip);
        }

        [Test]
        public void GivenAnInventoryChipOfOrbs_WhenThePlayerSelectsEquipmentOnTheStash_ThenTheInventoryChipStaysOrbs()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreatePrepare();
            fixture.TakeIntoInventory("orb_fireball");
            fixture.ClickInventoryChip("Orbs");

            // When
            fixture.ClickStashChip("Equipment");

            // Then
            Assert.AreEqual(ItemKindChip.Orbs, fixture.View.InventoryKindChip);
            Assert.IsTrue(fixture.InventoryChipIsSelected("Orbs"));
            Assert.AreEqual(ItemKindChip.Equipment, fixture.View.StashKindChip);
        }

        [Test]
        public void GivenAStashSortedByName_WhenThePlayerSelectsEquipment_ThenMatchingEquipmentStaysInItsSortedActionSlotAndNonEquipmentIsHidden()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("iron_sword", "health_potion");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.View.ChooseStashSort(ContainerSortKey.Name, ContainerSortDirection.Ascending);
            Assert.AreEqual("health_potion", fixture.Session.Town.Stash.TemplateAt(0).Id);
            Assert.AreEqual("iron_sword", fixture.Session.Town.Stash.TemplateAt(1).Id);

            // When
            fixture.ClickStashChip("Equipment");

            // Then
            Assert.AreEqual("health_potion", fixture.Session.Town.Stash.TemplateAt(0).Id);
            Assert.AreEqual("iron_sword", fixture.Session.Town.Stash.TemplateAt(1).Id);
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Health Potion"));
            Assert.AreEqual(1, fixture.VisibleStashSlotOf("Iron Sword"));
        }

        [Test]
        public void GivenEquipmentSelected_WhenThePlayerSortsByName_ThenActionSlotsRearrangeAndEquipmentRemainsTheOnlyVisibleKind()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("oak_bow", "iron_sword", "health_potion");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.ClickStashChip("Equipment");
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Health Potion"));

            // When
            fixture.View.ChooseStashSort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual("health_potion", fixture.Session.Town.Stash.TemplateAt(0).Id);
            Assert.AreEqual("iron_sword", fixture.Session.Town.Stash.TemplateAt(1).Id);
            Assert.AreEqual("oak_bow", fixture.Session.Town.Stash.TemplateAt(2).Id);
            Assert.AreEqual(ItemKindChip.Equipment, fixture.View.StashKindChip);
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Oak Bow"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Health Potion"));
            Assert.AreEqual(1, fixture.VisibleStashSlotOf("Iron Sword"));
            Assert.AreEqual(2, fixture.VisibleStashSlotOf("Oak Bow"));
        }

        [Test]
        public void GivenOrbsSelectedAndTheQueryFire_WhenThePlayerSortsThatContainer_ThenActionSlotsRearrangeAndOnlyOrbsWhoseDisplayedPropertiesMatchFireRemainVisible()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("orb_shield_wall", "orb_fireball", "iron_sword");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.ClickStashChip("Orbs");
            fixture.TypeStash("fire");

            // When
            fixture.View.ChooseStashSort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual("orb_fireball", fixture.Session.Town.Stash.TemplateAt(0).Id);
            Assert.AreEqual("iron_sword", fixture.Session.Town.Stash.TemplateAt(1).Id);
            Assert.AreEqual("orb_shield_wall", fixture.Session.Town.Stash.TemplateAt(2).Id);
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Fireball Orb"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Shield Wall Orb"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.AreEqual(0, fixture.VisibleStashSlotOf("Fireball Orb"));
        }

        [Test]
        public void GivenASortedAndChipFilteredInventory_WhenThePlayerReturnsTheChipToAllWithEmptySearch_ThenTheInventoryRestoresTheSortedPositionalActionSlots()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInInventory("iron_sword", "health_potion");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.View.ChooseInventorySort(ContainerSortKey.Name, ContainerSortDirection.Ascending);
            fixture.ClickInventoryChip("Equipment");
            Assert.IsFalse(fixture.VisibleInventoryNames().Contains("Health Potion"));

            // When
            fixture.ClickInventoryChip("All");

            // Then
            Assert.AreEqual("health_potion", fixture.Session.Party.Inventory.TemplateAt(0).Id);
            Assert.AreEqual("iron_sword", fixture.Session.Party.Inventory.TemplateAt(1).Id);
            Assert.IsTrue(fixture.VisibleInventoryNames().Contains("Health Potion"));
            Assert.IsTrue(fixture.VisibleInventoryNames().Contains("Iron Sword"));
        }

        [Test]
        public void GivenAVisibleMatchingItem_WhenThePlayerHoversOrDragsIt_ThenTooltipAndDragStillWork()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreatePrepare();
            fixture.ClickStashChip("Equipment");
            int slot = fixture.VisibleStashSlotOf("Iron Sword");
            IItemTemplate sword = fixture.Session.Town.Stash.TemplateAt(slot);
            HudIconPayload payload = fixture.StashPayload(sword, slot);

            // When
            string tooltip = fixture.View.TooltipFor(payload);
            fixture.View.ApplyDrop(payload, fixture.EmptyInventoryTarget(0));
            fixture.View.Refresh();

            // Then
            Assert.IsTrue(tooltip.Contains("Iron Sword"));
            Assert.AreEqual("iron_sword", fixture.Session.Party.Inventory.TemplateAt(0).Id);
            Assert.AreEqual(ItemKindChip.Equipment, fixture.View.StashKindChip);
        }

        [Test]
        public void GivenEquipmentSelectedOnTheStash_WhenThePlayerTakesAMatchingStashItemWhileThePartyPanelStaysOpen_ThenTheStashChipStaysEquipment()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreatePrepare();
            fixture.ClickStashChip("Equipment");
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");

            // When
            Assert.IsTrue(fixture.Session.TryTakeFromStash(sword).IsCompatible);
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(ItemKindChip.Equipment, fixture.View.StashKindChip);
            Assert.IsTrue(fixture.StashChipIsSelected("Equipment"));
        }

        [Test]
        public void GivenConsumablesSelectedOnTheInventory_WhenThePlayerSwitchesTheSelectedCharacterWhileThePartyPanelStaysOpen_ThenTheInventoryChipStaysConsumables()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreatePrepare();
            fixture.TakeIntoInventory("health_potion");
            fixture.ClickInventoryChip("Consumables");
            ICharacterTemplate other = fixture.OtherPartyMember();

            // When
            fixture.View.SelectPartyMember(other);

            // Then
            Assert.AreEqual(ItemKindChip.Consumables, fixture.View.InventoryKindChip);
            Assert.IsTrue(fixture.InventoryChipIsSelected("Consumables"));
            Assert.IsTrue(fixture.VisibleInventoryNames().Contains("Health Potion"));
        }

        [Test]
        public void GivenStashAndInventoryChipsOtherThanAll_WhenThePlayerClosesThePartyPanelAndOpensItAgain_ThenBothChipsAreResetToAll()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreatePrepare();
            fixture.ClickStashChip("Equipment");
            fixture.ClickInventoryChip("Orbs");

            // When
            fixture.View.ResetBrowseKindChips();
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // Then
            Assert.AreEqual(ItemKindChip.All, fixture.View.StashKindChip);
            Assert.AreEqual(ItemKindChip.All, fixture.View.InventoryKindChip);
            Assert.IsTrue(fixture.StashChipIsSelected("All"));
            Assert.IsTrue(fixture.InventoryChipIsSelected("All"));
        }

        [Test]
        public void GivenAChipOtherThanAllAndEmptySearch_WhenThePlayerClearsSearch_ThenCompactViewStaysForTheChip()
        {
            // Given
            KindChipFixture fixture = KindChipFixture.CreateEmptyContainers();
            fixture.PlaceInStash("iron_sword", "health_potion");
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            Assert.IsTrue(fixture.Session.Town.Stash.TryMove(1, 3));
            fixture.View.Refresh();
            fixture.ClickStashChip("Equipment");
            fixture.TypeStash("sword");

            // When
            fixture.TypeStash("");

            // Then
            Assert.AreEqual(ItemKindChip.Equipment, fixture.View.StashKindChip);
            Assert.IsTrue(fixture.VisibleStashNames().Contains("Iron Sword"));
            Assert.IsFalse(fixture.VisibleStashNames().Contains("Health Potion"));
            Assert.AreEqual(fixture.VisibleStashNames().Count, fixture.StashTileCount());
            Assert.AreEqual(0, fixture.EmptyStashTileCount());
        }

        private sealed class KindChipFixture
        {
            private KindChipFixture(
                GameCatalog catalog,
                GameSession session,
                PartyLoadoutView view,
                VisualElement partyBuild)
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

            public static KindChipFixture CreatePrepare()
            {
                return CreateCore(false);
            }

            public static KindChipFixture CreateEmptyContainers()
            {
                return CreateCore(true);
            }

            private static KindChipFixture CreateCore(bool emptyContainers)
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

                var overlay = new VisualElement();
                overlay.Add(new VisualElement { name = "hud-tooltip" });
                overlay.Q("hud-tooltip").Add(new Label { name = "hud-tooltip-body" });
                overlay.Add(new VisualElement { name = "hud-context-menu" });
                overlay.Add(new VisualElement { name = "hud-drag-layer" });
                var host = new HudInteractionHost(overlay);
                var view = new PartyLoadoutView(partyBuild, null, host, null);
                view.Show(catalog, session.Party, session);
                return new KindChipFixture(catalog, session, view, partyBuild);
            }

            public void ClickStashChip(string label)
            {
                this.ClickChip("build-stash-kind-chips", label);
            }

            public void ClickInventoryChip(string label)
            {
                this.ClickChip("build-inventory-kind-chips", label);
            }

            public void TypeStash(string query)
            {
                this.StashSearch.value = query;
                this.View.Refresh();
            }

            public List<string> StashChipLabels()
            {
                return this.ChipLabels("build-stash-kind-chips");
            }

            public List<string> InventoryChipLabels()
            {
                return this.ChipLabels("build-inventory-kind-chips");
            }

            public bool StashChipIsSelected(string label)
            {
                return this.ChipIsSelected("build-stash-kind-chips", label);
            }

            public bool InventoryChipIsSelected(string label)
            {
                return this.ChipIsSelected("build-inventory-kind-chips", label);
            }

            public void PlaceInStash(params string[] itemIds)
            {
                for (int i = 0; i < itemIds.Length; i++)
                {
                    this.Session.Town.Stash.Add(CatalogFind.Item(this.Catalog, itemIds[i]));
                }
            }

            public void PlaceInInventory(params string[] itemIds)
            {
                for (int i = 0; i < itemIds.Length; i++)
                {
                    Assert.IsTrue(this.Session.Party.TryAddItem(CatalogFind.Item(this.Catalog, itemIds[i])).IsCompatible);
                }
            }

            public void TakeIntoInventory(string itemId)
            {
                IItemTemplate item = CatalogFind.Item(this.Catalog, itemId);
                Assert.IsTrue(this.Session.TryTakeFromStash(item).IsCompatible);
                this.View.Refresh();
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

            public List<string> VisibleStashNames()
            {
                return this.VisibleNames("build-stash", slot => this.Session.Town.Stash.TemplateAt(slot));
            }

            public List<string> VisibleInventoryNames()
            {
                return this.VisibleNames("build-inventory", slot => this.Session.Party.Inventory.TemplateAt(slot));
            }

            public int StashTileCount()
            {
                VisualElement grid = this.Grid("build-stash");
                return grid != null ? grid.childCount : 0;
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

                IItemTemplate item = this.Session.Party.Inventory.TemplateAt(target.SlotIndex);
                return item != null ? item.Name : string.Empty;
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
                ScrollView list = this.PartyBuild.Q<ScrollView>("build-stash");
                if (list == null)
                {
                    return false;
                }

                Label label = list.Q<Label>(className: "build-no-matching-items");
                return label != null && label.text == "No matching Items";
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

            private void ClickChip(string rowName, string label)
            {
                Button chip = this.FindChip(rowName, label);
                Assert.IsNotNull(chip, "Missing kind chip " + label + " in " + rowName);
                ItemKindChip kindChip = ParseChip(label);
                if (rowName == "build-stash-kind-chips")
                {
                    this.View.ClickStashKindChip(kindChip);
                }
                else
                {
                    this.View.ClickInventoryKindChip(kindChip);
                }
            }

            private static ItemKindChip ParseChip(string label)
            {
                if (label == "Equipment")
                {
                    return ItemKindChip.Equipment;
                }

                if (label == "Consumables")
                {
                    return ItemKindChip.Consumables;
                }

                if (label == "Orbs")
                {
                    return ItemKindChip.Orbs;
                }

                return ItemKindChip.All;
            }

            private List<string> ChipLabels(string rowName)
            {
                var labels = new List<string>();
                VisualElement row = this.PartyBuild.Q(rowName);
                if (row == null)
                {
                    return labels;
                }

                for (int i = 0; i < row.childCount; i++)
                {
                    Button chip = row[i] as Button;
                    if (chip != null)
                    {
                        labels.Add(chip.text);
                    }
                }

                return labels;
            }

            private bool ChipIsSelected(string rowName, string label)
            {
                Button chip = this.FindChip(rowName, label);
                return chip != null && chip.ClassListContains("build-kind-chip-selected");
            }

            private Button FindChip(string rowName, string label)
            {
                VisualElement row = this.PartyBuild.Q(rowName);
                if (row == null)
                {
                    return null;
                }

                for (int i = 0; i < row.childCount; i++)
                {
                    Button chip = row[i] as Button;
                    if (chip != null && chip.text == label)
                    {
                        return chip;
                    }
                }

                return null;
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
