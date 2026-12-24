using NUnit.Framework;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Inventory;
using Tactics.Runtime.Domain.Town;

namespace Tactics.Tests.EditMode.Items
{
    public class InventoryStashSortTests
    {
        [Test]
        public void GivenAStashWithMixedItemKinds_WhenSortedByKindAscending_ThenEquipmentComesBeforeConsumableAbilityOrbSupportOrbAndPassiveOrb()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var stash = new Stash();
            IItemTemplate vitality = CatalogFind.Item(catalog, "passive_vitality");
            IItemTemplate increasedArea = CatalogFind.Item(catalog, "support_increased_area");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            stash.Add(vitality);
            stash.Add(increasedArea);
            stash.Add(fireball);
            stash.Add(potion);
            stash.Add(sword);

            // When
            stash.Sort(ContainerSortKey.Kind, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual(sword.Id, stash.TemplateAt(0).Id);
            Assert.AreEqual(potion.Id, stash.TemplateAt(1).Id);
            Assert.AreEqual(fireball.Id, stash.TemplateAt(2).Id);
            Assert.AreEqual(increasedArea.Id, stash.TemplateAt(3).Id);
            Assert.AreEqual(vitality.Id, stash.TemplateAt(4).Id);
        }

        [Test]
        public void GivenAnInventoryWithIronSwordAndHealthPotion_WhenSortedByNameAscending_ThenHealthPotionComesBeforeIronSword()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var inventory = new Inventory();
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            inventory.Add(sword);
            inventory.Add(potion);

            // When
            inventory.Sort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual(potion.Id, inventory.TemplateAt(0).Id);
            Assert.AreEqual(sword.Id, inventory.TemplateAt(1).Id);
        }

        [Test]
        public void GivenAContainerSortedByNameAscending_WhenSortedDescending_ThenTheNameOrderReverses()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var inventory = new Inventory();
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate bow = CatalogFind.Item(catalog, "oak_bow");
            inventory.Add(potion);
            inventory.Add(sword);
            inventory.Add(bow);
            inventory.Sort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // When
            inventory.Sort(ContainerSortKey.Name, ContainerSortDirection.Descending);

            // Then
            Assert.AreEqual(bow.Id, inventory.TemplateAt(0).Id);
            Assert.AreEqual(sword.Id, inventory.TemplateAt(1).Id);
            Assert.AreEqual(potion.Id, inventory.TemplateAt(2).Id);
        }

        [Test]
        public void GivenASortedStash_WhenTheInventoryIsSorted_ThenTheStashOrderStaysTheSame()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var stash = new Stash();
            var inventory = new Inventory();
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            IItemTemplate bow = CatalogFind.Item(catalog, "oak_bow");
            stash.Add(sword);
            stash.Add(potion);
            stash.Sort(ContainerSortKey.Name, ContainerSortDirection.Ascending);
            inventory.Add(bow);
            inventory.Add(sword);

            // When
            inventory.Sort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual(potion.Id, stash.TemplateAt(0).Id);
            Assert.AreEqual(sword.Id, stash.TemplateAt(1).Id);
            Assert.AreEqual(sword.Id, inventory.TemplateAt(0).Id);
            Assert.AreEqual(bow.Id, inventory.TemplateAt(1).Id);
        }

        [Test]
        public void GivenAStashWithMixedItemKindsAndAGap_WhenSortedByKindAscending_ThenOccupiedActionSlotsPackToTheFront()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var stash = new Stash();
            IItemTemplate vitality = CatalogFind.Item(catalog, "passive_vitality");
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            Assert.IsTrue(stash.TryPlaceAt(0, vitality.Create()));
            Assert.IsTrue(stash.TryPlaceAt(2, potion.Create()));
            Assert.IsTrue(stash.TryPlaceAt(4, sword.Create()));

            // When
            stash.Sort(ContainerSortKey.Kind, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual(sword.Id, stash.TemplateAt(0).Id);
            Assert.AreEqual(potion.Id, stash.TemplateAt(1).Id);
            Assert.AreEqual(vitality.Id, stash.TemplateAt(2).Id);
            Assert.IsNull(stash.ItemAt(3));
            Assert.IsNull(stash.ItemAt(4));
        }

        [Test]
        public void GivenTwoEquipmentItems_WhenSortedByNameAscending_ThenThoseNamesOrderAToZIgnoringCase()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var inventory = new Inventory();
            IItemTemplate bow = CatalogFind.Item(catalog, "oak_bow");
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            inventory.Add(bow);
            inventory.Add(sword);

            // When
            inventory.Sort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual(sword.Name, "Iron Sword");
            Assert.AreEqual(bow.Name, "Oak Bow");
            Assert.AreEqual(sword.Id, inventory.TemplateAt(0).Id);
            Assert.AreEqual(bow.Id, inventory.TemplateAt(1).Id);
        }

        [Test]
        public void GivenTwoItemsOfTheSameKindWithDifferentNames_WhenSortedByKindAscending_ThenTheTieUsesNameOrder()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var inventory = new Inventory();
            IItemTemplate hammer = CatalogFind.Item(catalog, "war_hammer");
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            inventory.Add(hammer);
            inventory.Add(sword);

            // When
            inventory.Sort(ContainerSortKey.Kind, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual(sword.Id, inventory.TemplateAt(0).Id);
            Assert.AreEqual(hammer.Id, inventory.TemplateAt(1).Id);
        }

        [Test]
        public void GivenTwoItemsWithTheSameNameAndDifferentItemIds_WhenSortedByNameAscending_ThenTheTieUsesItemIdOrder()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var stash = new Stash();
            IItemTemplate lingeringMagic = CatalogFind.Item(catalog, "support_lingering_magic");
            IItemTemplate lingering = CatalogFind.Item(catalog, "lingering");
            stash.Add(lingeringMagic);
            stash.Add(lingering);

            // When
            stash.Sort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual(lingering.Name, lingeringMagic.Name);
            Assert.AreEqual(lingering.Id, stash.TemplateAt(0).Id);
            Assert.AreEqual(lingeringMagic.Id, stash.TemplateAt(1).Id);
        }

        [Test]
        public void GivenAContainerSortedByKindAscending_WhenSortedDescending_ThenTheKindOrderReversesIncludingTies()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var stash = new Stash();
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate hammer = CatalogFind.Item(catalog, "war_hammer");
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            stash.Add(sword);
            stash.Add(hammer);
            stash.Add(potion);
            stash.Add(fireball);
            stash.Sort(ContainerSortKey.Kind, ContainerSortDirection.Ascending);

            // When
            stash.Sort(ContainerSortKey.Kind, ContainerSortDirection.Descending);

            // Then
            Assert.AreEqual(fireball.Id, stash.TemplateAt(0).Id);
            Assert.AreEqual(potion.Id, stash.TemplateAt(1).Id);
            Assert.AreEqual(hammer.Id, stash.TemplateAt(2).Id);
            Assert.AreEqual(sword.Id, stash.TemplateAt(3).Id);
        }

        [Test]
        public void GivenASortedInventory_WhenTheStashIsSorted_ThenTheInventoryOrderStaysTheSame()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var stash = new Stash();
            var inventory = new Inventory();
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            IItemTemplate bow = CatalogFind.Item(catalog, "oak_bow");
            inventory.Add(bow);
            inventory.Add(sword);
            inventory.Sort(ContainerSortKey.Name, ContainerSortDirection.Ascending);
            stash.Add(sword);
            stash.Add(potion);

            // When
            stash.Sort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual(sword.Id, inventory.TemplateAt(0).Id);
            Assert.AreEqual(bow.Id, inventory.TemplateAt(1).Id);
            Assert.AreEqual(potion.Id, stash.TemplateAt(0).Id);
            Assert.AreEqual(sword.Id, stash.TemplateAt(1).Id);
        }

        [Test]
        public void GivenAnAbilityOrbWithALinkedSupportOrbInTheStash_WhenTheStashIsSorted_ThenThatSupportOrbStaysLinkedToThatAbilityOrb()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var stash = new Stash();
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate increasedArea = CatalogFind.Item(catalog, "support_increased_area");
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            Item abilityOrb = fireball.Create();
            Item supportOrb = increasedArea.Create();
            Assert.IsTrue(abilityOrb.TryLinkSupport(supportOrb).IsCompatible);
            stash.Add(abilityOrb);
            stash.Add(sword);

            // When
            stash.Sort(ContainerSortKey.Kind, ContainerSortDirection.Ascending);

            // Then
            Assert.AreSame(abilityOrb, stash.ItemAt(1));
            Assert.AreEqual(1, stash.ItemAt(1).LinkedSupports.Count);
            Assert.AreEqual(increasedArea.Id, stash.ItemAt(1).LinkedSupports[0].Template.Id);
            Assert.AreEqual(1, stash.Count(fireball));
        }

        [Test]
        public void GivenAHealthPotionStackOfTwo_WhenThatContainerIsSorted_ThenTheStackStaysOneActionSlotWithCountTwo()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var inventory = new Inventory();
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            inventory.Add(sword);
            inventory.Add(potion);
            inventory.Add(potion);

            // When
            inventory.Sort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual(potion.Id, inventory.TemplateAt(0).Id);
            Assert.AreEqual(2, inventory.StackCountAt(0));
            Assert.AreEqual(sword.Id, inventory.TemplateAt(1).Id);
            Assert.AreEqual(2, inventory.Count(potion));
            Assert.AreEqual(2, inventory.OccupiedItems().Count);
        }

        [Test]
        public void GivenASortedInventory_WhenAnItemMovesToAnotherInventoryActionSlot_ThenThatMoveStaysAndTheInventoryDoesNotResort()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var inventory = new Inventory();
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            inventory.Add(sword);
            inventory.Add(potion);
            inventory.Sort(ContainerSortKey.Name, ContainerSortDirection.Ascending);

            // When
            bool moved = inventory.TryMove(0, 3);

            // Then
            Assert.IsTrue(moved);
            Assert.IsNull(inventory.ItemAt(0));
            Assert.AreEqual(sword.Id, inventory.TemplateAt(1).Id);
            Assert.AreEqual(potion.Id, inventory.TemplateAt(3).Id);
        }
    }
}
