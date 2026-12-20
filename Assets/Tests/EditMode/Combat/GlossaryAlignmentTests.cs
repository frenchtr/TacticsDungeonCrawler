using NUnit.Framework;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Loadouts;
using Tactics.Runtime.Domain.Turns;

namespace Tactics.Tests.EditMode.Combat
{
    public class GlossaryAlignmentTests
    {
        [Test]
        public void GivenConsecutiveSameSideCharacters_WhenTheRoundStarts_ThenTheyFormOneInitiativeGroup()
        {
            // Given
            var catalog = new GameCatalog();
            var party = Party.CreateSandbox(catalog);
            var world = new CombatTestWorld("slice4", catalog, party.Orbs, party);
            world.Session.Turns.Begin();

            // When
            TurnEntry entry = world.Session.Turns.Advance();
            while (entry != null && (entry.side != "party" || entry.characters.Count < 2))
            {
                entry = world.Session.Turns.Advance();
            }

            // Then
            Assert.IsNotNull(entry);
            Assert.AreEqual("party", entry.side);
            Assert.Greater(entry.characters.Count, 1);
            for (int i = 0; i < entry.characters.Count; i++)
            {
                Assert.IsTrue(world.Session.Characters[entry.characters[i]].IsPartyMember);
            }

            foreach (int uid in world.Session.Turns.AliveCharacters(entry))
            {
                world.Session.Turns.BeginTurnOf(uid);
            }

            world.Session.OnPlayerTurn();
            Assert.Greater(world.Session.Turns.CanActNow().Count, 1);
            int other = world.Session.Turns.CanActNow()[1];
            world.Session.Select(other);
            Assert.AreEqual(other, world.Session.Selected);
        }

        [Test]
        public void GivenOppositeSidesAdjacentInInitiative_WhenTheRoundStarts_ThenTheyTakeSeparateTurns()
        {
            // Given
            var catalog = new GameCatalog();
            var world = new CombatTestWorld("slice1", catalog, null, null);
            world.Session.Turns.Begin();

            // When
            TurnEntry first = world.Session.Turns.Advance();
            TurnEntry second = world.Session.Turns.Advance();

            // Then
            Assert.IsNotNull(first);
            Assert.IsNotNull(second);
            Assert.AreNotEqual(first.side, second.side);
            Assert.AreEqual(1, first.characters.Count);
            Assert.AreEqual(1, second.characters.Count);
            Assert.Less(first.characters.Count, world.Session.PartyMemberUids.Count);
        }

        [Test]
        public void GivenAnEquippedItem_WhenInventoryMembershipIsQueried_ThenTheItemRemainsInInventory()
        {
            // Given
            var catalog = new GameCatalog();
            var party = Party.CreateSandbox(catalog);
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");

            // When
            bool inInventory = party.ContainsInInventory(sword);
            int available = party.AvailableCount(sword);

            // Then
            Assert.IsTrue(inInventory);
            Assert.AreEqual(1, party.InventoryCount(sword));
            Assert.AreEqual(0, available);
            CollectionAssert.DoesNotContain(party.EquipmentPool, sword);
        }

        [Test]
        public void GivenAnEquippedItem_WhenItIsUnequipped_ThenItReturnsToTheVisibleInventory()
        {
            // Given
            var catalog = new GameCatalog();
            var party = Party.CreateSandbox(catalog);
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            var brakka = CatalogFind.Character(catalog, "brakka_s4");

            // When
            var result = party.TryUnequip(brakka, EquipmentSlot.Weapon);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(1, party.AvailableCount(sword));
            CollectionAssert.Contains(party.EquipmentPool, sword);
        }

        [Test]
        public void GivenAHealthPotionInCombat_WhenUsedWithEnoughActionPoints_ThenHealthIsRestoredAndThePotionIsSpent()
        {
            // Given
            var catalog = new GameCatalog();
            var party = Party.CreateSandbox(catalog);
            var world = new CombatTestWorld("slice4", catalog, party.Orbs, party);
            Character character = this.BeginPartyTurn(world);
            character.SetHp(character.MaxHp - 8);
            int hpBefore = character.Hp;
            int apBefore = character.Ap;
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            int potionsBefore = party.InventoryCount(potion);

            // When
            var result = world.Session.TryUseConsumable(character.Uid, potion);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(apBefore - potion.UseActionPoints, character.Ap);
            Assert.Greater(character.Hp, hpBefore);
            Assert.AreEqual(potionsBefore - 1, party.InventoryCount(potion));
        }

        [Test]
        public void GivenAHealthPotionInCombat_WhenTheCharacterLacksActionPoints_ThenTheUseIsRejected()
        {
            // Given
            var catalog = new GameCatalog();
            var party = Party.CreateSandbox(catalog);
            var world = new CombatTestWorld("slice4", catalog, party.Orbs, party);
            Character character = this.BeginPartyTurn(world);
            character.SetActionPoints(0);
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            int potionsBefore = party.InventoryCount(potion);

            // When
            var result = world.Session.TryUseConsumable(character.Uid, potion);

            // Then
            Assert.IsFalse(result.IsCompatible);
            Assert.AreEqual(potionsBefore, party.InventoryCount(potion));
        }

        [Test]
        public void GivenAHealthPotionDuringPrepare_WhenItIsUsed_ThenTheItemIsSpentWithoutActionPoints()
        {
            // Given
            var catalog = new GameCatalog();
            var party = Party.CreateSandbox(catalog);
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            int before = party.InventoryCount(potion);

            // When
            var result = party.TryUseItem(potion);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(before - 1, party.InventoryCount(potion));
        }

        [Test]
        public void GivenEveryPartyMemberFallen_WhenTheCombatEncounterEnds_ThenDefeatClearsInventoryAndGrantsNoReward()
        {
            // Given
            var catalog = new GameCatalog();
            var party = Party.CreateSandbox(catalog);
            var world = new CombatTestWorld("slice4", catalog, party.Orbs, party);
            for (int i = 0; i < world.Session.PartyMemberUids.Count; i++)
            {
                world.Session.Characters[world.Session.PartyMemberUids[i]].SetHp(0);
            }

            // When
            bool ended = world.Session.CheckEnd();
            Reward reward = Reward.Roll(catalog, false, new CombatRandom((min, max) => min));

            // Then
            Assert.IsTrue(ended);
            Assert.AreEqual("Defeat", world.Session.ResultTitle);
            Assert.AreEqual(0, reward.Equipment.Count);
            Assert.AreEqual(0, reward.PassiveOrbs.Count);
            Assert.IsTrue(party.Inventory.IsEmpty);
            Assert.AreEqual(0, party.Orbs.AbilityOrbPool.Count);
            Assert.AreEqual(0, party.Orbs.SupportOrbPool.Count);
            ICharacterTemplate brakka = CatalogFind.Character(catalog, "brakka_s4");
            Assert.AreEqual(0, party.Orbs.Character(brakka).AbilityOrbs.Count);
            Assert.IsNull(party.EquippedItem(brakka, EquipmentSlot.Weapon));
        }

        [Test]
        public void GivenEveryEnemyFallen_WhenTheCombatEncounterEnds_ThenVictoryGrantsAReward()
        {
            // Given
            var catalog = new GameCatalog();
            var party = Party.CreateSandbox(catalog);
            var world = new CombatTestWorld("slice4", catalog, party.Orbs, party);
            for (int i = 0; i < world.Session.EnemyUids.Count; i++)
            {
                world.Session.Characters[world.Session.EnemyUids[i]].SetHp(0);
            }

            // When
            bool ended = world.Session.CheckEnd();
            Reward reward = Reward.Roll(catalog, true, new CombatRandom((min, max) => min));
            party.Grant(reward);

            // Then
            Assert.IsTrue(ended);
            Assert.AreEqual("Victory", world.Session.ResultTitle);
            Assert.Greater(reward.Equipment.Count + reward.PassiveOrbs.Count, 0);
            Assert.IsFalse(party.Inventory.IsEmpty);
        }

        [Test]
        public void GivenACurrentEncounterAsset_WhenItsTypeIsRead_ThenPlayersSeeSkirmish()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            string type = CatalogFind.Encounter(catalog, "slice4").Type;

            // Then
            Assert.AreEqual("Skirmish", type);
        }

        private Character BeginPartyTurn(CombatTestWorld world)
        {
            world.Session.Turns.Begin();
            TurnEntry entry = world.Session.Turns.Advance();
            while (entry != null && entry.side != "party")
            {
                entry = world.Session.Turns.Advance();
            }

            Assert.IsNotNull(entry);
            foreach (int uid in world.Session.Turns.AliveCharacters(entry))
            {
                world.Session.Turns.BeginTurnOf(uid);
            }

            world.Session.OnPlayerTurn();
            Character character = world.Session.Characters[world.Session.Selected];
            character.SetActionPoints(character.MaxAp);
            return character;
        }
    }
}
