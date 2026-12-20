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
            Assert.IsTrue(catalog.ActorTemplates.ContainsKey("brakka_s1"));
            Assert.IsTrue(catalog.ActorTemplates.ContainsKey("brakka_s4"));
            Assert.IsTrue(catalog.ActorTemplates.ContainsKey("grunt"));
            Assert.AreEqual("Attack", catalog.AbilityTemplates["attack"].Definition.Name);
            Assert.AreEqual("Defend", catalog.AbilityTemplates["defend"].Definition.Name);
            Assert.IsTrue(catalog.EncounterTemplates.ContainsKey("slice1"));
            Assert.IsTrue(catalog.EncounterTemplates.ContainsKey("slice4"));
            Assert.IsTrue(catalog.EncounterTemplates.ContainsKey("prototype"));
            Assert.IsTrue(catalog.ItemTemplates.ContainsKey("hunter_edge"));
            Assert.IsTrue(catalog.ItemTemplates.ContainsKey("iron_sword"));
            Assert.IsTrue(catalog.PassiveTemplates.ContainsKey("passive_vitality"));
            Assert.IsTrue(catalog.AbilityOrbs.ContainsKey("orb_fireball"));
            Assert.IsTrue(catalog.ItemTemplates.ContainsKey("orb_fireball"));
            Assert.IsTrue(catalog.ItemTemplates.ContainsKey("passive_vitality"));
            Assert.AreEqual(2, catalog.EncounterTemplates["slice1"].Definition.Heroes.Length);
        }

        [Test]
        public void GivenBakedCatalogAsset_WhenCreated_ThenCombatRewardLootIdsResolve()
        {
            // Given
            GameCatalog catalog = LoadCatalogAsset().Create();
            CombatReward victory = CombatReward.VictoryGrant();
            CombatReward defeat = CombatReward.DefeatGrant();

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
            for (int i = 0; i < reward.EquipmentIds.Count; i++)
            {
                Assert.IsTrue(
                    catalog.ItemTemplates.ContainsKey(reward.EquipmentIds[i]),
                    "Missing loot item " + reward.EquipmentIds[i]);
            }

            for (int i = 0; i < reward.PassiveOrbIds.Count; i++)
            {
                Assert.IsTrue(
                    catalog.PassiveTemplates.ContainsKey(reward.PassiveOrbIds[i]),
                    "Missing loot passive " + reward.PassiveOrbIds[i]);
            }
        }
    }
}
