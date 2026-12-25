using NUnit.Framework;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Presentation.Content;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Tests.PlayMode.Content
{
    public class CatalogAssetPlayModeTests
    {
        private const string CatalogPath = "Assets/Runtime/Content/GameCatalogAsset.asset";

        [Test]
        public void GivenBakedCatalogAsset_WhenCreated_ThenPlayableEncounterAndItemIdsArePresent()
        {
            // Given
            GameCatalogAsset asset = LoadCatalogAsset();
            Assert.IsNotNull(asset, "Sample play catalog asset should be baked.");

            // When
            GameCatalog catalog = asset.Create();

            // Then
            Assert.IsTrue(CatalogFind.Character(catalog, "rowan") != null);
            Assert.IsTrue(CatalogFind.Character(catalog, "sera") != null);
            Assert.IsTrue(CatalogFind.Character(catalog, "nyx") != null);
            Assert.IsTrue(CatalogFind.Character(catalog, "alden") != null);
            Assert.IsTrue(CatalogFind.Character(catalog, "bruiser") != null);
            Assert.IsTrue(CatalogFind.Character(catalog, "skirmisher") != null);
            Assert.IsTrue(CatalogFind.Character(catalog, "skirmish_bruiser") != null);
            Assert.IsTrue(CatalogFind.Character(catalog, "skirmish_skirmisher") != null);
            Assert.IsTrue(CatalogFind.Character(catalog, "skirmish_hexer") != null);
            Assert.AreEqual("Attack", CatalogFind.Ability(catalog, "attack").Name);
            Assert.AreEqual("Defend", CatalogFind.Ability(catalog, "defend").Name);
            Assert.AreEqual("Hide", CatalogFind.Ability(catalog, "hide").Name);
            Assert.AreEqual("Hidden", CatalogFind.Condition(catalog, "hide").Name);
            Assert.AreEqual("ridge_watch", CatalogFind.Encounter(catalog, "ridge_watch").Id);
            Assert.AreEqual("Ridge Watch", CatalogFind.Encounter(catalog, "ridge_watch").Name);
            Assert.IsTrue(CatalogFind.Encounter(catalog, "stone_ford") != null);
            Assert.IsTrue(CatalogFind.Encounter(catalog, "caster_hollow") != null);
            Assert.AreEqual("prototype", CatalogFind.Encounter(catalog, "prototype").Id);
            Assert.AreEqual("Prototype", CatalogFind.Encounter(catalog, "prototype").Name);
            Assert.IsTrue(CatalogFind.Item(catalog, "hunter_edge") != null);
            Assert.IsTrue(CatalogFind.Item(catalog, "iron_sword") != null);
            Assert.IsTrue(CatalogFind.Item(catalog, "passive_vitality") != null);
            Assert.IsTrue(CatalogFind.Item(catalog, "orb_fireball") != null);
            Assert.IsTrue(CatalogFind.Item(catalog, "passive_vitality") != null);
            Assert.AreEqual(4, CatalogFind.Encounter(catalog, "ridge_watch").PartyMembers.Length);
            Assert.AreEqual(4, CatalogFind.Encounter(catalog, "prototype").PartyMembers.Length);
            Assert.AreEqual(4, catalog.EncounterTemplates.Count);
            Assert.AreEqual("ridge_watch", catalog.EncounterTemplates[0].Id);
        }

        [Test]
        public void GivenBakedPlayableCatalog_WhenRidgeWatchStoneFordAndCasterHollowAreRead_ThenEnemyStartingCellsMatchTheAuthoredCombatContactLayout()
        {
            // Given
            GameCatalog catalog = LoadCatalogAsset().Create();

            // When
            IEncounterTemplate ridgeWatch = CatalogFind.Encounter(catalog, "ridge_watch");
            IEncounterTemplate stoneFord = CatalogFind.Encounter(catalog, "stone_ford");
            IEncounterTemplate casterHollow = CatalogFind.Encounter(catalog, "caster_hollow");
            IEncounterTemplate prototype = CatalogFind.Encounter(catalog, "prototype");

            // Then
            AssertSpawn(ridgeWatch.PartyMembers, 0, "rowan", 2, 6);
            AssertSpawn(ridgeWatch.PartyMembers, 1, "sera", 2, 8);
            AssertSpawn(ridgeWatch.PartyMembers, 2, "nyx", 3, 5);
            AssertSpawn(ridgeWatch.PartyMembers, 3, "alden", 3, 9);
            Assert.AreEqual(3, ridgeWatch.Enemies.Length);
            AssertSpawn(ridgeWatch.Enemies, 0, "skirmish_bruiser", 8, 8);
            AssertSpawn(ridgeWatch.Enemies, 1, "skirmish_skirmisher", 7, 4);
            AssertSpawn(ridgeWatch.Enemies, 2, "skirmish_skirmisher", 7, 11);

            Assert.AreEqual(4, stoneFord.Enemies.Length);
            AssertSpawn(stoneFord.Enemies, 0, "skirmish_skirmisher", 7, 4);
            AssertSpawn(stoneFord.Enemies, 1, "skirmish_skirmisher", 7, 8);
            AssertSpawn(stoneFord.Enemies, 2, "skirmish_skirmisher", 8, 12);
            AssertSpawn(stoneFord.Enemies, 3, "skirmish_hexer", 9, 7);

            Assert.AreEqual(3, casterHollow.Enemies.Length);
            AssertSpawn(casterHollow.Enemies, 0, "skirmish_bruiser", 7, 7);
            AssertSpawn(casterHollow.Enemies, 1, "skirmish_hexer", 8, 5);
            AssertSpawn(casterHollow.Enemies, 2, "skirmish_skirmisher", 7, 10);

            Assert.AreEqual(3, prototype.Enemies.Length);
            AssertSpawn(prototype.Enemies, 0, "bruiser", 16, 9);
            AssertSpawn(prototype.Enemies, 1, "skirmisher", 17, 7);
            AssertSpawn(prototype.Enemies, 2, "skirmisher", 17, 11);
            Assert.AreEqual(48, CatalogFind.Character(catalog, "skirmish_bruiser").BaseHealth);
            Assert.AreEqual(7, CatalogFind.Character(catalog, "skirmish_bruiser").Power);
            Assert.AreEqual(24, CatalogFind.Character(catalog, "skirmish_skirmisher").BaseHealth);
            Assert.AreEqual(7, CatalogFind.Character(catalog, "skirmish_skirmisher").Power);
            Assert.AreEqual(22, CatalogFind.Character(catalog, "skirmish_hexer").BaseHealth);
            Assert.AreEqual(6, CatalogFind.Character(catalog, "skirmish_hexer").Power);
        }

        [Test]
        public void GivenBakedCatalogAsset_WhenCreated_ThenRewardItemIdsResolve()
        {
            // Given
            GameCatalog catalog = LoadCatalogAsset().Create();
            Reward victory = Reward.VictoryGrant(catalog);
            Reward defeat = Reward.DefeatGrant(catalog);

            // When
            // Then
            AssertRewardExists(catalog, victory);
            AssertRewardExists(catalog, defeat);
        }

        private static void AssertSpawn(IEncounterSpawn[] spawns, int index, string characterId, int x, int z)
        {
            Assert.Greater(spawns.Length, index);
            Assert.AreEqual(characterId, spawns[index].Character.Id);
            Assert.AreEqual(x, spawns[index].X);
            Assert.AreEqual(z, spawns[index].Z);
        }

        private static GameCatalogAsset LoadCatalogAsset()
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<GameCatalogAsset>(CatalogPath);
#else
            return null;
#endif
        }

        private static void AssertRewardExists(GameCatalog catalog, Reward reward)
        {
            for (int i = 0; i < reward.Equipment.Count; i++)
            {
                Assert.IsTrue(
                    catalog.Contains(reward.Equipment[i]),
                    "Missing Reward Item " + reward.Equipment[i].Id);
            }

            for (int i = 0; i < reward.PassiveOrbs.Count; i++)
            {
                Assert.IsTrue(
                    catalog.Contains(reward.PassiveOrbs[i]),
                    "Missing Reward Passive Orb " + reward.PassiveOrbs[i].Id);
            }
        }
    }
}
