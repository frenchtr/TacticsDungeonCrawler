using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;
using Tactics.Tests.EditMode.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Items
{
    public class ContainerOwnershipTests
    {
        [Test]
        public void GivenAnItemInTheInventory_WhenThePlayerEquipsIt_ThenItLeavesTheInventoryAndEntersThatCharactersLoadout()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate rowan = CatalogFind.Character(catalog, "rowan");
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            party.TryAddItem(sword);

            // When
            var equipped = party.TryEquip(rowan, sword);

            // Then
            Assert.IsTrue(equipped.IsCompatible, equipped.Reason);
            Assert.IsFalse(party.ContainsInInventory(sword));
            Assert.AreEqual(0, party.InventoryCount(sword));
            CollectionAssert.DoesNotContain(party.EquipmentPool, sword);
            Assert.AreEqual(sword.Id, party.EquippedItem(rowan, EquipmentSlot.Weapon).Id);
        }

        [Test]
        public void GivenAnEquippedSword_WhenThePartyHoldingsCheckLooksForASword_ThenThePartyHasThatSword()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate rowan = CatalogFind.Character(catalog, "rowan");
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            party.TryAddItem(sword);
            Assert.IsTrue(party.TryEquip(rowan, sword).IsCompatible);

            // When
            bool partyHasSword = party.HasItem(sword);
            bool inventoryHasSword = party.ContainsInInventory(sword);

            // Then
            Assert.IsTrue(partyHasSword);
            Assert.IsFalse(inventoryHasSword);
        }

        [Test]
        public void GivenItemsInTheInventoryAndPartyLoadouts_WhenTheAdventureEndsInDefeat_ThenThoseItemsAreLostAndTheStashRemains()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            GameSessionPartyFixture.ClearLoadoutsToStash(session);
            ICharacterTemplate rowan = GameSessionPartyFixture.MemberAt(session.Party, 0);
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            IItemTemplate leftover = CatalogFind.Item(catalog, "oak_bow");
            Assert.IsTrue(session.TryTakeFromStash(sword).IsCompatible);
            Assert.IsTrue(session.TryTakeFromStash(potion).IsCompatible);
            Assert.IsTrue(session.Party.TryEquip(rowan, sword).IsCompatible);
            int stashBowBefore = session.Town.Stash.Count(leftover);
            int stashPotionBefore = session.Town.Stash.Count(potion);
            Assert.Greater(stashBowBefore, 0);
            Assert.Greater(stashPotionBefore, 0);

            // When
            session.Embark();
            session.ChooseDoor(0);
            session.CompleteCombatEncounter(false);
            session.ReturnToTown();

            // Then
            Assert.IsTrue(session.Party.Inventory.IsEmpty);
            Assert.IsFalse(session.Party.HasItem(sword));
            Assert.IsFalse(session.Party.HasItem(potion));
            Assert.IsNull(session.Party.EquippedItem(rowan, EquipmentSlot.Weapon));
            Assert.AreEqual(stashBowBefore, session.Town.Stash.Count(leftover));
            Assert.AreEqual(0, session.Town.Stash.Count(sword));
            Assert.AreEqual(stashPotionBefore, session.Town.Stash.Count(potion));
        }

        [Test]
        public void GivenRemainingInventoryItemsAndPartyLoadoutItems_WhenTheAdventureSucceeds_ThenThoseItemsReturnToTheStash()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            GameSessionPartyFixture.ClearLoadoutsToStash(session);
            ICharacterTemplate rowan = GameSessionPartyFixture.MemberAt(session.Party, 0);
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            Assert.IsTrue(session.TryTakeFromStash(sword).IsCompatible);
            Assert.IsTrue(session.TryTakeFromStash(potion).IsCompatible);
            Assert.IsTrue(session.Party.TryEquip(rowan, sword).IsCompatible);
            Assert.IsFalse(session.Party.ContainsInInventory(sword));
            Assert.IsTrue(session.Party.ContainsInInventory(potion));

            // When
            session.Embark();
            this.CompleteQuest(session);
            session.ReturnToTown();

            // Then
            Assert.IsTrue(session.Party.Inventory.IsEmpty);
            Assert.IsNull(session.Party.EquippedItem(rowan, EquipmentSlot.Weapon));
            Assert.GreaterOrEqual(session.Town.Stash.Count(sword), 1);
            Assert.GreaterOrEqual(session.Town.Stash.Count(potion), 1);
        }

        private void CompleteQuest(GameSession session)
        {
            for (int victory = 0; victory < 3; victory++)
            {
                session.ChooseDoor(0);
                session.CompleteCombatEncounter(true);
                if (!session.Adventure.IsOver)
                {
                    session.ContinueAfterOutfit();
                }
            }
        }
    }
}
