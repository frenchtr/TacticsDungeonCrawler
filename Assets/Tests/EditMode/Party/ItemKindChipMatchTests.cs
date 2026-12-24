using NUnit.Framework;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class ItemKindChipMatchTests
    {
        [Test]
        public void GivenIronSword_WhenTheChipIsAll_ThenTheEquipmentMatches()
        {
            // Given
            IItemTemplate sword = CatalogFind.Item(new GameCatalog(), "iron_sword");

            // When
            bool matches = ItemKindChipMatch.Matches(sword, ItemKindChip.All);

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenHealthPotion_WhenTheChipIsAll_ThenTheConsumableMatches()
        {
            // Given
            IItemTemplate potion = CatalogFind.Item(new GameCatalog(), "health_potion");

            // When
            bool matches = ItemKindChipMatch.Matches(potion, ItemKindChip.All);

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenFireballOrb_WhenTheChipIsAll_ThenTheAbilityOrbMatches()
        {
            // Given
            IItemTemplate fireball = CatalogFind.Item(new GameCatalog(), "orb_fireball");

            // When
            bool matches = ItemKindChipMatch.Matches(fireball, ItemKindChip.All);

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenIronSword_WhenTheChipIsEquipment_ThenTheEquipmentMatches()
        {
            // Given
            IItemTemplate sword = CatalogFind.Item(new GameCatalog(), "iron_sword");

            // When
            bool matches = ItemKindChipMatch.Matches(sword, ItemKindChip.Equipment);

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenHealthPotion_WhenTheChipIsEquipment_ThenTheConsumableDoesNotMatch()
        {
            // Given
            IItemTemplate potion = CatalogFind.Item(new GameCatalog(), "health_potion");

            // When
            bool matches = ItemKindChipMatch.Matches(potion, ItemKindChip.Equipment);

            // Then
            Assert.IsFalse(matches);
        }

        [Test]
        public void GivenFireballOrb_WhenTheChipIsEquipment_ThenTheAbilityOrbDoesNotMatch()
        {
            // Given
            IItemTemplate fireball = CatalogFind.Item(new GameCatalog(), "orb_fireball");

            // When
            bool matches = ItemKindChipMatch.Matches(fireball, ItemKindChip.Equipment);

            // Then
            Assert.IsFalse(matches);
        }

        [Test]
        public void GivenHealthPotion_WhenTheChipIsConsumables_ThenTheConsumableMatches()
        {
            // Given
            IItemTemplate potion = CatalogFind.Item(new GameCatalog(), "health_potion");

            // When
            bool matches = ItemKindChipMatch.Matches(potion, ItemKindChip.Consumables);

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenIronSword_WhenTheChipIsConsumables_ThenTheEquipmentDoesNotMatch()
        {
            // Given
            IItemTemplate sword = CatalogFind.Item(new GameCatalog(), "iron_sword");

            // When
            bool matches = ItemKindChipMatch.Matches(sword, ItemKindChip.Consumables);

            // Then
            Assert.IsFalse(matches);
        }

        [Test]
        public void GivenFireballOrb_WhenTheChipIsOrbs_ThenTheAbilityOrbMatches()
        {
            // Given
            IItemTemplate fireball = CatalogFind.Item(new GameCatalog(), "orb_fireball");

            // When
            bool matches = ItemKindChipMatch.Matches(fireball, ItemKindChip.Orbs);

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenIncreasedArea_WhenTheChipIsOrbs_ThenTheSupportOrbMatches()
        {
            // Given
            IItemTemplate increasedArea = CatalogFind.Item(new GameCatalog(), "support_increased_area");

            // When
            bool matches = ItemKindChipMatch.Matches(increasedArea, ItemKindChip.Orbs);

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenVitality_WhenTheChipIsOrbs_ThenThePassiveOrbMatches()
        {
            // Given
            IItemTemplate vitality = CatalogFind.Item(new GameCatalog(), "passive_vitality");

            // When
            bool matches = ItemKindChipMatch.Matches(vitality, ItemKindChip.Orbs);

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenIronSword_WhenTheChipIsOrbs_ThenTheEquipmentDoesNotMatch()
        {
            // Given
            IItemTemplate sword = CatalogFind.Item(new GameCatalog(), "iron_sword");

            // When
            bool matches = ItemKindChipMatch.Matches(sword, ItemKindChip.Orbs);

            // Then
            Assert.IsFalse(matches);
        }

        [Test]
        public void GivenHealthPotion_WhenTheChipIsOrbs_ThenTheConsumableDoesNotMatch()
        {
            // Given
            IItemTemplate potion = CatalogFind.Item(new GameCatalog(), "health_potion");

            // When
            bool matches = ItemKindChipMatch.Matches(potion, ItemKindChip.Orbs);

            // Then
            Assert.IsFalse(matches);
        }
    }
}
