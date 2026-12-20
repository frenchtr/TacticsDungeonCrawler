using NUnit.Framework;
using Tactics.Runtime.Domain.Builds;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Presentation.Content;

namespace Tactics.Tests.PlayMode.Content
{
    public class CatalogAssetPlayModeTests
    {
        private const string CatalogPath = "Assets/Runtime/Presentation/Content/GameCatalogAsset.asset";

        [Test]
        public void GivenBakedCatalogAsset_WhenCreated_ThenSliceContentAndLootIdsArePresent()
        {
            // Given
            GameCatalogAsset asset = LoadCatalogAsset();
            Assert.IsNotNull(asset, "Sample play catalog asset should be baked.");

            // When
            GameCatalog catalog = asset.Create();

            // Then
            Assert.IsTrue(CatalogFind.Actor(catalog, "brakka_s1") != null);
            Assert.IsTrue(CatalogFind.Actor(catalog, "brakka_s4") != null);
            Assert.IsTrue(CatalogFind.Actor(catalog, "grunt") != null);
            Assert.AreEqual("Attack", CatalogFind.Ability(catalog, "attack").Name);
            Assert.AreEqual("Defend", CatalogFind.Ability(catalog, "defend").Name);
            Assert.IsTrue(CatalogFind.Encounter(catalog, "slice1") != null);
            Assert.IsTrue(CatalogFind.Encounter(catalog, "slice4") != null);
            Assert.IsTrue(CatalogFind.Encounter(catalog, "prototype") != null);
            Assert.IsTrue(CatalogFind.Item(catalog, "hunter_edge") != null);
            Assert.IsTrue(CatalogFind.Item(catalog, "iron_sword") != null);
            Assert.IsTrue(CatalogFind.Passive(catalog, "passive_vitality") != null);
            Assert.IsTrue(CatalogFind.Item(catalog, "orb_fireball") != null);
            Assert.IsTrue(CatalogFind.Item(catalog, "passive_vitality") != null);
            Assert.AreEqual(2, CatalogFind.Encounter(catalog, "slice1").Heroes.Length);
        }

        [Test]
        public void GivenBakedCatalogAsset_WhenCreated_ThenCombatRewardLootIdsResolve()
        {
            // Given
            GameCatalog catalog = LoadCatalogAsset().Create();
            CombatReward victory = CombatReward.VictoryGrant(catalog);
            CombatReward defeat = CombatReward.DefeatGrant(catalog);

            // When
            // Then
            AssertLootExists(catalog, victory);
            AssertLootExists(catalog, defeat);
        }

        private static GameCatalogAsset LoadCatalogAsset()
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<GameCatalogAsset>(CatalogPath);
#else
            return null;
#endif
        }

        private static void AssertLootExists(GameCatalog catalog, CombatReward reward)
        {
            for (int i = 0; i < reward.Equipment.Count; i++)
            {
                Assert.IsTrue(
                    catalog.Contains(reward.Equipment[i]),
                    "Missing loot item " + reward.Equipment[i].Id);
            }

            for (int i = 0; i < reward.PassiveOrbs.Count; i++)
            {
                Assert.IsTrue(
                    catalog.Contains(reward.PassiveOrbs[i]),
                    "Missing loot passive " + reward.PassiveOrbs[i].Id);
            }
        }
    }
}
