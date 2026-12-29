using NUnit.Framework;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Catalog
{
    public class SkirmishCatalogTests
    {
        [Test]
        public void GivenTheCatalog_WhenRidgeWatchStoneFordAndCasterHollowAreRead_ThenTheyUseTheSkirmishEnemyTemplatesAndTheTac51ContactCells()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            IEncounterTemplate ridgeWatch = CatalogFind.Encounter(catalog, "ridge_watch");
            IEncounterTemplate stoneFord = CatalogFind.Encounter(catalog, "stone_ford");
            IEncounterTemplate casterHollow = CatalogFind.Encounter(catalog, "caster_hollow");

            // Then
            this.AssertSpawn(ridgeWatch.Enemies, 0, "skirmish_bruiser", 8, 8);
            this.AssertSpawn(ridgeWatch.Enemies, 1, "skirmish_skirmisher", 7, 4);
            this.AssertSpawn(ridgeWatch.Enemies, 2, "skirmish_skirmisher", 7, 11);
            this.AssertSpawn(stoneFord.Enemies, 0, "skirmish_skirmisher", 7, 4);
            this.AssertSpawn(stoneFord.Enemies, 1, "skirmish_skirmisher", 7, 8);
            this.AssertSpawn(stoneFord.Enemies, 2, "skirmish_skirmisher", 8, 12);
            this.AssertSpawn(stoneFord.Enemies, 3, "skirmish_hexer", 9, 7);
            this.AssertSpawn(casterHollow.Enemies, 0, "skirmish_bruiser", 7, 7);
            this.AssertSpawn(casterHollow.Enemies, 1, "skirmish_hexer", 8, 5);
            this.AssertSpawn(casterHollow.Enemies, 2, "skirmish_skirmisher", 7, 10);
        }

        [Test]
        public void GivenTheCatalog_WhenPrototypeIsRead_ThenItStillUsesBruiserAndSkirmisherOnTheCurrentFarCells()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            IEncounterTemplate prototype = CatalogFind.Encounter(catalog, "prototype");

            // Then
            Assert.AreEqual(3, prototype.Enemies.Length);
            this.AssertSpawn(prototype.Enemies, 0, "bruiser", 16, 9);
            this.AssertSpawn(prototype.Enemies, 1, "skirmisher", 17, 7);
            this.AssertSpawn(prototype.Enemies, 2, "skirmisher", 17, 11);
            Assert.AreEqual(30, CatalogFind.Character(catalog, "bruiser").BaseHealth);
            Assert.AreEqual(6, CatalogFind.Character(catalog, "bruiser").Power);
            Assert.AreEqual(14, CatalogFind.Character(catalog, "skirmisher").BaseHealth);
            Assert.AreEqual(6, CatalogFind.Character(catalog, "skirmisher").Power);
            Assert.AreEqual(16, CatalogFind.Character(catalog, "caster").BaseHealth);
            Assert.AreEqual(5, CatalogFind.Character(catalog, "caster").Power);
        }

        [Test]
        public void GivenTheCatalog_WhenSkirmishEnemyTemplatesAreRead_ThenTheyKeepTheSameCastAndCarryTheRetunedHealthAndPower()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            ICharacterTemplate bruiser = CatalogFind.Character(catalog, "skirmish_bruiser");
            ICharacterTemplate skirmisher = CatalogFind.Character(catalog, "skirmish_skirmisher");
            ICharacterTemplate hexer = CatalogFind.Character(catalog, "skirmish_hexer");

            // Then
            Assert.IsNotNull(bruiser);
            Assert.IsNotNull(skirmisher);
            Assert.IsNotNull(hexer);
            Assert.AreEqual("Ogre Bruiser", bruiser.DisplayName);
            Assert.AreEqual("Goblin Skirmisher", skirmisher.DisplayName);
            Assert.AreEqual("Goblin Hexer", hexer.DisplayName);
            Assert.AreEqual("bruiser", bruiser.Ai);
            Assert.AreEqual("skirmisher", skirmisher.Ai);
            Assert.AreEqual("caster", hexer.Ai);
            Assert.AreEqual(48, bruiser.BaseHealth);
            Assert.AreEqual(7, bruiser.Power);
            Assert.AreEqual(24, skirmisher.BaseHealth);
            Assert.AreEqual(7, skirmisher.Power);
            Assert.AreEqual(22, hexer.BaseHealth);
            Assert.AreEqual(6, hexer.Power);
            Assert.Greater(bruiser.BaseHealth, CatalogFind.Character(catalog, "bruiser").BaseHealth);
            Assert.Greater(skirmisher.BaseHealth, CatalogFind.Character(catalog, "skirmisher").BaseHealth);
            Assert.Greater(hexer.BaseHealth, CatalogFind.Character(catalog, "caster").BaseHealth);
            Assert.AreEqual(2, hexer.Abilities.Length);
            Assert.AreEqual("s2_hexbolt", hexer.Abilities[0].Ability.Id);
            Assert.AreEqual("s2_cinder", hexer.Abilities[1].Ability.Id);
        }

        [Test]
        public void GivenTheCatalog_WhenSkirmishRocksAreRead_ThenTheyAreStillTheAuthoredCells()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            IEncounterTemplate ridgeWatch = CatalogFind.Encounter(catalog, "ridge_watch");
            IEncounterTemplate stoneFord = CatalogFind.Encounter(catalog, "stone_ford");
            IEncounterTemplate casterHollow = CatalogFind.Encounter(catalog, "caster_hollow");

            // Then
            this.AssertRocks(ridgeWatch, new[] { new CellCoord(6, 7), new CellCoord(7, 8), new CellCoord(9, 6) });
            this.AssertRocks(stoneFord, new[] { new CellCoord(5, 4), new CellCoord(8, 8), new CellCoord(10, 5), new CellCoord(7, 11) });
            this.AssertRocks(casterHollow, new[] { new CellCoord(6, 5), new CellCoord(6, 10), new CellCoord(9, 7) });
        }

        private void AssertSpawn(IEncounterSpawn[] spawns, int index, string characterId, int x, int z)
        {
            Assert.Greater(spawns.Length, index);
            Assert.AreEqual(characterId, spawns[index].Character.Id);
            Assert.AreEqual(x, spawns[index].X);
            Assert.AreEqual(z, spawns[index].Z);
        }

        private void AssertRocks(IEncounterTemplate encounter, CellCoord[] expected)
        {
            Assert.AreEqual(expected.Length, encounter.Rocks.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i].x, encounter.Rocks[i].x);
                Assert.AreEqual(expected[i].z, encounter.Rocks[i].z);
            }
        }
    }
}
