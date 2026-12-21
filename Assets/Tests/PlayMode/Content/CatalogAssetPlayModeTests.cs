using NUnit.Framework;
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
        public void GivenBakedCatalogAsset_WhenCreated_ThenSliceContentAndItemIdsArePresent()
        {
            // Given
            GameCatalogAsset asset = LoadCatalogAsset();
            Assert.IsNotNull(asset, "Sample play catalog asset should be baked.");

            // When
            GameCatalog catalog = asset.Create();

            // Then
            Assert.IsTrue(CatalogFind.Character(catalog, "brakka_s1") != null);
            Assert.IsTrue(CatalogFind.Character(catalog, "brakka_s4") != null);
            Assert.IsTrue(CatalogFind.Character(catalog, "grunt") != null);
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
            Assert.AreEqual(2, CatalogFind.Encounter(catalog, "slice1").PartyMembers.Length);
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
