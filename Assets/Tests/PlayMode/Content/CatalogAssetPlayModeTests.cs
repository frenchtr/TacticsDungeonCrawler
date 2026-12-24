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
