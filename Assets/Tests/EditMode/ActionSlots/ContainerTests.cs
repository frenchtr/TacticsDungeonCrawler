using NUnit.Framework;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Tests.EditMode.ActionSlots
{
    public class ContainerTests
    {
        [Test]
        public void GivenEmptyActionSlot_WhenItemIsPlaced_ThenTheActionSlotHoldsThatItem()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            IItemTemplate hammer = CatalogFind.Item(catalog, "war_hammer");
            Item item = hammer.Create();
            var container = new Container("Equipment", 3, new[] { ActionButtonKind.Equipment });

            // When
            bool placed = container.TryPlace(1, item);

            // Then
            Assert.IsTrue(placed);
            Assert.AreSame(item, container.ItemAt(1));
            Assert.IsTrue(container.IsEmpty(0));
            Assert.IsTrue(container.IsEmpty(2));
        }

        [Test]
        public void GivenItemsInTheFirstAndFourthActionSlots_WhenContainerIsRead_ThenEmptyGapsStayEmpty()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            Item fireball = CatalogFind.Item(catalog, "orb_fireball").Create();
            Item frostNova = CatalogFind.Item(catalog, "orb_frost_nova").Create();
            var container = new Container("Ability Orbs", 4, new[] { ActionButtonKind.AbilityOrb });
            Assert.IsTrue(container.TryPlace(0, fireball));
            Assert.IsTrue(container.TryPlace(3, frostNova));

            // When
            Item second = container.ItemAt(1);
            Item third = container.ItemAt(2);

            // Then
            Assert.AreSame(fireball, container.ItemAt(0));
            Assert.IsNull(second);
            Assert.IsNull(third);
            Assert.AreSame(frostNova, container.ItemAt(3));
        }

        [Test]
        public void GivenEmptyLegalActionSlot_WhenDefaultActionDestinationIsChosen_ThenTheFirstEmptyActionSlotWins()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            Item frostNova = CatalogFind.Item(catalog, "orb_frost_nova").Create();
            var container = new Container("Ability Orbs", 4, new[] { ActionButtonKind.AbilityOrb });
            Assert.IsTrue(container.TryPlace(3, frostNova));

            // When
            int destination = container.DefaultActionSlotIndex(ActionButtonKind.AbilityOrb);

            // Then
            Assert.AreEqual(0, destination);
        }

        [Test]
        public void GivenFullLegalActionSlots_WhenDefaultActionDestinationIsChosen_ThenTheFirstOccupiedActionSlotIsUsed()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var container = new Container("Ability Orbs", 4, new[] { ActionButtonKind.AbilityOrb });
            Assert.IsTrue(container.TryPlace(0, CatalogFind.Item(catalog, "orb_fireball").Create()));
            Assert.IsTrue(container.TryPlace(1, CatalogFind.Item(catalog, "orb_frost_nova").Create()));
            Assert.IsTrue(container.TryPlace(2, CatalogFind.Item(catalog, "orb_shield_wall").Create()));
            Assert.IsTrue(container.TryPlace(3, CatalogFind.Item(catalog, "orb_healing_light").Create()));

            // When
            int destination = container.DefaultActionSlotIndex(ActionButtonKind.AbilityOrb);

            // Then
            Assert.AreEqual(0, destination);
        }

        [Test]
        public void GivenTwoOccupiedLegalActionSlots_WhenDropped_ThenTheItemsSwap()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            Item fireball = CatalogFind.Item(catalog, "orb_fireball").Create();
            Item frostNova = CatalogFind.Item(catalog, "orb_frost_nova").Create();
            var container = new Container("Ability Orbs", 4, new[] { ActionButtonKind.AbilityOrb });
            Assert.IsTrue(container.TryPlace(0, fireball));
            Assert.IsTrue(container.TryPlace(1, frostNova));

            // When
            bool dropped = container.TryDrop(container.SlotAt(0), 1);

            // Then
            Assert.IsTrue(dropped);
            Assert.AreSame(frostNova, container.ItemAt(0));
            Assert.AreSame(fireball, container.ItemAt(1));
        }

        [Test]
        public void GivenGrowableContainer_WhenAnItemIsPlacedPastTheLastActionSlot_ThenTheContainerGrowsAndHoldsThatItem()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            Item sword = CatalogFind.Item(catalog, "iron_sword").Create();
            Container container = Container.CreateGrowable("Inventory", new[] { ActionButtonKind.Equipment });

            // When
            bool placed = container.TryPlace(3, sword);

            // Then
            Assert.IsTrue(placed);
            Assert.AreEqual(4, container.SlotCount);
            Assert.IsTrue(container.IsEmpty(0));
            Assert.AreSame(sword, container.ItemAt(3));
        }

        [Test]
        public void GivenLockedContainer_WhenDropOrDefaultActionIsAsked_ThenTheActionSlotsRejectTheMove()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            Item fireball = CatalogFind.Item(catalog, "orb_fireball").Create();
            Item frostNova = CatalogFind.Item(catalog, "orb_frost_nova").Create();
            var container = new Container("Ability Orbs", 4, new[] { ActionButtonKind.AbilityOrb });
            Assert.IsTrue(container.TryPlace(0, fireball));
            container.Lock();

            // When
            bool canDrop = container.CanDrop(container.SlotAt(0), 1);
            int destination = container.DefaultActionSlotIndex(ActionButtonKind.AbilityOrb);
            bool dropped = container.TryDrop(container.SlotAt(0), 1);

            // Then
            Assert.IsFalse(canDrop);
            Assert.AreEqual(-1, destination);
            Assert.IsFalse(dropped);
            Assert.AreSame(fireball, container.ItemAt(0));
            Assert.IsNull(container.ItemAt(1));
            Assert.IsFalse(ActionSlot.CanSwap(container.SlotAt(0), container.SlotAt(1)));
            Assert.IsNotNull(frostNova);
        }
    }
}
