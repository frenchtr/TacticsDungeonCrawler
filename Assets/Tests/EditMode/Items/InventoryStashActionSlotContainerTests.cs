using NUnit.Framework;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Party.Inventory;
using Tactics.Runtime.Domain.Town;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Items
{
    public class InventoryStashActionSlotContainerTests
    {
        [Test]
        public void GivenAnInventoryItem_WhenTheInventoryContainerIsRead_ThenTheActionSlotHoldsThatItemInstance()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var inventory = new Inventory();
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            inventory.Add(sword);
            Item held = inventory.ItemAt(0);

            // When
            ActionSlot slot = inventory.Container.SlotAt(0);

            // Then
            Assert.AreSame(held, slot.Item);
            Assert.AreSame(held, inventory.Container.ItemAt(0));
            Assert.AreEqual(sword.Id, slot.Template.Id);
        }

        [Test]
        public void GivenAStashItem_WhenTheStashContainerIsRead_ThenTheActionSlotHoldsThatItemInstance()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var stash = new Stash();
            IItemTemplate hammer = CatalogFind.Item(catalog, "war_hammer");
            stash.Add(hammer);
            Item held = stash.ItemAt(0);

            // When
            ActionSlot slot = stash.Container.SlotAt(0);

            // Then
            Assert.AreSame(held, slot.Item);
            Assert.AreSame(held, stash.Container.ItemAt(0));
            Assert.AreEqual(hammer.Id, slot.Template.Id);
        }

        [Test]
        public void GivenAnEmptyInventoryActionSlot_WhenAnItemIsPlacedThere_ThenTheContainerKeepsThatItemInThatActionSlot()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var inventory = new Inventory();
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate bow = CatalogFind.Item(catalog, "oak_bow");
            inventory.Add(sword);
            inventory.Add(bow);
            Item moving = inventory.ItemAt(1);

            // When
            bool moved = inventory.TryMove(1, 3);

            // Then
            Assert.IsTrue(moved);
            Assert.IsNull(inventory.Container.ItemAt(1));
            Assert.AreSame(moving, inventory.Container.ItemAt(3));
            Assert.AreEqual(sword.Id, inventory.Container.ItemAt(0).Template.Id);
        }

        [Test]
        public void GivenTwoMatchingConsumableStacks_WhenTheyAreMerged_ThenTheDestinationActionSlotHoldsTheCombinedStack()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var inventory = new Inventory();
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            inventory.Add(potion);
            Item extra = potion.Create();
            Assert.IsTrue(inventory.TryPlaceAt(2, extra));

            // When
            bool merged = inventory.TryMerge(2, 0);

            // Then
            Assert.IsTrue(merged);
            Assert.AreEqual(2, inventory.Container.ItemAt(0).StackCount);
            Assert.IsNull(inventory.Container.ItemAt(2));
            Assert.AreEqual(2, inventory.Count(potion));
        }

        [Test]
        public void GivenTwoOccupiedStashActionSlots_WhenTheyAreSwapped_ThenTheContainerHoldsTheSwappedItemInstances()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var stash = new Stash();
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate bow = CatalogFind.Item(catalog, "oak_bow");
            stash.Add(sword);
            stash.Add(bow);
            Item first = stash.ItemAt(0);
            Item second = stash.ItemAt(1);

            // When
            bool swapped = stash.TrySwap(0, 1);

            // Then
            Assert.IsTrue(swapped);
            Assert.AreSame(second, stash.Container.ItemAt(0));
            Assert.AreSame(first, stash.Container.ItemAt(1));
        }

        [Test]
        public void GivenAnAbilityOrbWithLinkedSupportOrbs_WhenItMovesToAnotherInventoryActionSlot_ThenThoseSupportLinksStayOnThatItem()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate increasedArea = CatalogFind.Item(catalog, "support_increased_area");
            Item abilityOrb = fireball.Create();
            Item supportOrb = increasedArea.Create();
            Assert.IsTrue(abilityOrb.TryLinkSupport(supportOrb).IsCompatible);
            Assert.IsTrue(party.TryAddAbilityOrbItem(abilityOrb).IsCompatible);

            // When
            bool moved = party.Inventory.TryMove(0, 4);

            // Then
            Assert.IsTrue(moved);
            Assert.IsNull(party.Inventory.ItemAt(0));
            Assert.AreSame(abilityOrb, party.Inventory.Container.ItemAt(4));
            Assert.AreEqual(1, party.Inventory.ItemAt(4).LinkedSupports.Count);
            Assert.AreEqual(increasedArea.Id, party.Inventory.ItemAt(4).LinkedSupports[0].Template.Id);
            CollectionAssert.Contains(party.AbilityOrbPool, fireball);
        }

        [Test]
        public void GivenAnItemAddedToTheInventory_WhenPoolsAreRead_ThenTheyMatchTheInventoryWithoutASecondStore()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            ICharacterTemplate rowan = CatalogFind.Character(catalog, "rowan");

            // When
            party.TryAddItem(sword);
            party.TryAddItem(fireball);

            // Then
            CollectionAssert.Contains(party.EquipmentPool, sword);
            CollectionAssert.Contains(party.AbilityOrbPool, fireball);
            Assert.AreSame(party.Inventory.ItemAt(0), party.Inventory.Container.ItemAt(0));

            CompatibilityResult equipped = party.TryEquip(rowan, sword);
            Assert.IsTrue(equipped.IsCompatible, equipped.Reason);
            CollectionAssert.DoesNotContain(party.EquipmentPool, sword);
            Assert.IsFalse(party.ContainsInInventory(sword));
        }

        [Test]
        public void GivenAKilledCharacter_WhenThePartyRemovesKilledMembers_ThenThatCharacterLeavesAndARecruitCanJoin()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate rowan = CatalogFind.Character(catalog, "rowan");
            ICharacterTemplate recruit = CatalogFind.Character(catalog, "bruiser");
            party.RecordCarriedHealth(rowan, 0);

            // When
            party.RemoveKilledMembers();

            // Then
            CollectionAssert.DoesNotContain(party.PartyMembers, rowan);
            Assert.AreEqual(3, party.PartyMembers.Count);

            CompatibilityResult recruited = party.TryRecruit(recruit);
            Assert.IsTrue(recruited.IsCompatible, recruited.Reason);
            CollectionAssert.Contains(party.PartyMembers, recruit);
            Assert.AreEqual(4, party.PartyMembers.Count);
        }
    }
}
