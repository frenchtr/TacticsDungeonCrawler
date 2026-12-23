using NUnit.Framework;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Inventory;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Town;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Items
{
    public class PositionalInventoryStashContainerTests
    {
        [Test]
        public void GivenTwoCopiesOfTheSameEquipment_WhenTheyArePlacedInTheInventory_ThenTheyOccupyTwoActionSlots()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var inventory = new Inventory();
            IItemTemplate silkRobe = CatalogFind.Item(catalog, "silk_robe");

            // When
            inventory.Add(silkRobe);
            inventory.Add(silkRobe);

            // Then
            Assert.AreEqual(silkRobe.Id, inventory.TemplateAt(0).Id);
            Assert.AreEqual(silkRobe.Id, inventory.TemplateAt(1).Id);
            Assert.AreEqual(2, inventory.Count(silkRobe));
            Assert.IsTrue(inventory.Contains(silkRobe));
        }

        [Test]
        public void GivenTwoCopiesOfTheSameEquipment_WhenTheyArePlacedInTheStash_ThenTheyOccupyTwoActionSlots()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var stash = new Stash();
            IItemTemplate silkRobe = CatalogFind.Item(catalog, "silk_robe");

            // When
            stash.Add(silkRobe);
            stash.Add(silkRobe);

            // Then
            Assert.AreEqual(silkRobe.Id, stash.TemplateAt(0).Id);
            Assert.AreEqual(silkRobe.Id, stash.TemplateAt(1).Id);
            Assert.AreEqual(2, stash.Count(silkRobe));
        }

        [Test]
        public void GivenAnOrb_WhenItIsPlacedInTheInventory_ThenItOccupiesOneActionSlot()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var inventory = new Inventory();
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");

            // When
            inventory.Add(fireball);

            // Then
            Assert.AreEqual(fireball.Id, inventory.TemplateAt(0).Id);
            Assert.IsNull(inventory.ItemAt(1));
            Assert.AreEqual(1, inventory.Count(fireball));
        }

        [Test]
        public void GivenAnOrb_WhenItIsPlacedInTheStash_ThenItOccupiesOneActionSlot()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var stash = new Stash();
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");

            // When
            stash.Add(fireball);

            // Then
            Assert.AreEqual(fireball.Id, stash.TemplateAt(0).Id);
            Assert.IsNull(stash.ItemAt(1));
            Assert.AreEqual(1, stash.Count(fireball));
        }

        [Test]
        public void GivenAStackableConsumableAlreadyInTheInventory_WhenAnotherOfThatConsumableEntersWithNoChosenActionSlot_ThenItMergesIntoTheFirstMatchingStackWithRoom()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var inventory = new Inventory();
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            inventory.Add(potion);

            // When
            inventory.Add(potion);

            // Then
            Assert.AreEqual(potion.Id, inventory.TemplateAt(0).Id);
            Assert.AreEqual(2, inventory.StackCountAt(0));
            Assert.IsNull(inventory.ItemAt(1));
            Assert.AreEqual(2, inventory.Count(potion));
        }

        [Test]
        public void GivenANonStackingItemEnteringTheInventoryWithNoChosenActionSlot_WhenAGapExistsBeforeLaterOccupiedActionSlots_ThenTheItemOccupiesTheFirstEmptyActionSlotAndLaterGapsStayEmpty()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var inventory = new Inventory();
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate bow = CatalogFind.Item(catalog, "oak_bow");
            IItemTemplate robe = CatalogFind.Item(catalog, "silk_robe");
            inventory.Add(sword);
            inventory.Add(bow);
            Assert.IsTrue(inventory.TryMove(1, 3));

            // When
            inventory.Add(robe);

            // Then
            Assert.AreEqual(sword.Id, inventory.TemplateAt(0).Id);
            Assert.AreEqual(robe.Id, inventory.TemplateAt(1).Id);
            Assert.IsNull(inventory.ItemAt(2));
            Assert.AreEqual(bow.Id, inventory.TemplateAt(3).Id);
        }

        [Test]
        public void GivenItemsInTheFirstAndFourthInventoryActionSlots_WhenHoldingsAreQueried_ThenCountAndContainsStayValid()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate bow = CatalogFind.Item(catalog, "oak_bow");
            party.TryAddItem(sword);
            party.TryAddItem(bow);
            Assert.IsTrue(party.Inventory.TryMove(1, 3));

            // When
            int swordCount = party.InventoryCount(sword);
            bool containsBow = party.ContainsInInventory(bow);
            bool hasSword = party.HasItem(sword);

            // Then
            Assert.AreEqual(1, swordCount);
            Assert.IsTrue(containsBow);
            Assert.IsTrue(hasSword);
            Assert.IsNull(party.Inventory.ItemAt(1));
            Assert.IsNull(party.Inventory.ItemAt(2));
        }

        [Test]
        public void GivenAnAbilityOrbWithLinkedSupportOrbs_WhenItIsPlacedInTheInventory_ThenTheActionSlotKeepsThatAbilityOrbInstance()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate increasedArea = CatalogFind.Item(catalog, "support_increased_area");
            Item abilityOrb = fireball.Create();
            Item supportOrb = increasedArea.Create();
            Assert.IsTrue(abilityOrb.TryLinkSupport(supportOrb).IsCompatible);

            // When
            CompatibilityResult added = party.TryAddAbilityOrbItem(abilityOrb);

            // Then
            Assert.IsTrue(added.IsCompatible, added.Reason);
            Assert.AreSame(abilityOrb, party.Inventory.ItemAt(0));
            Assert.AreEqual(1, party.Inventory.ItemAt(0).LinkedSupports.Count);
            Assert.AreEqual(increasedArea.Id, party.Inventory.ItemAt(0).LinkedSupports[0].Template.Id);
        }

        [Test]
        public void GivenAnItemPlacedPastTheCurrentLastActionSlot_WhenTheInventoryGrows_ThenThatActionSlotHoldsTheItem()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var inventory = new Inventory();
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            inventory.Add(sword);

            // When
            bool placed = inventory.TryMove(0, 5);

            // Then
            Assert.IsTrue(placed);
            Assert.IsNull(inventory.ItemAt(0));
            Assert.AreEqual(sword.Id, inventory.TemplateAt(5).Id);
            Assert.GreaterOrEqual(inventory.SlotCount, 6);
        }
    }
}
