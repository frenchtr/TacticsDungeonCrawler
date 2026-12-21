using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Domain.Party.Inventory;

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
            var world = new CombatTestWorld("buildcraft_ambush", catalog, party.Orbs, party);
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
            var world = new CombatTestWorld("buildcraft_ambush", catalog, null, null);
            world.Session.Turns.Begin();

            // When
            var entries = new List<TurnEntry>();
            int remaining = world.Session.Characters.Count;
            while (remaining > 0)
            {
                TurnEntry entry = world.Session.Turns.Advance();
                Assert.IsNotNull(entry);
                entries.Add(entry);
                remaining -= entry.characters.Count;
            }

            // Then
            Assert.Greater(entries.Count, 1);
            bool foundOppositeAdjacent = false;
            for (int i = 0; i < entries.Count - 1; i++)
            {
                Assert.AreNotEqual(entries[i].side, entries[i + 1].side);
                Character lastInGroup = world.Session.Characters[entries[i].characters[entries[i].characters.Count - 1]];
                Character firstInNextGroup = world.Session.Characters[entries[i + 1].characters[0]];
                Assert.AreNotEqual(lastInGroup.Side, firstInNextGroup.Side);
                foundOppositeAdjacent = true;
            }

            Assert.IsTrue(foundOppositeAdjacent);
        }

        [Test]
        public void GivenACharacterWithArmor_WhenCombatStarts_ThenCurrentArmorEqualsMaximumArmor()
        {
            // Given
            var world = new CombatTestWorld("buildcraft_ambush");
            Character warrior = world.PartyMember("brakka_s4");

            // Then
            Assert.Greater(warrior.MaxArmor, 0);
            Assert.AreEqual(warrior.MaxArmor, warrior.Armor);
        }

        [Test]
        public void GivenCurrentArmor_WhenIncomingDamageIsLessThanArmor_ThenArmorFallsAndHealthStays()
        {
            // Given
            var world = CreateWorldWithoutBulwark();
            Character warrior = world.PartyMember("brakka_s4");
            int healthBefore = warrior.Health;
            int armorBefore = warrior.Armor;
            Assert.Greater(armorBefore, 0);

            // When
            int healthLost = warrior.TakeDamage(armorBefore);

            // Then
            Assert.AreEqual(0, healthLost);
            Assert.AreEqual(healthBefore, warrior.Health);
            Assert.AreEqual(0, warrior.Armor);
        }

        [Test]
        public void GivenCurrentArmor_WhenIncomingDamageExceedsArmor_ThenLeftoverDamageReducesHealth()
        {
            // Given
            var world = CreateWorldWithoutBulwark();
            Character warrior = world.PartyMember("brakka_s4");
            int healthBefore = warrior.Health;
            int armorBefore = warrior.Armor;
            int incoming = armorBefore + 3;

            // When
            int healthLost = warrior.TakeDamage(incoming);

            // Then
            Assert.AreEqual(0, warrior.Armor);
            Assert.AreEqual(3, healthLost);
            Assert.AreEqual(healthBefore - 3, warrior.Health);
        }

        [Test]
        public void GivenZeroArmor_WhenDamaged_ThenTheFullDamageAmountIsTaken()
        {
            // Given
            var world = CreateWorldWithoutBulwark();
            Character warrior = world.PartyMember("brakka_s4");
            warrior.TakeDamage(warrior.Armor);
            Assert.AreEqual(0, warrior.Armor);
            int healthBefore = warrior.Health;

            // When
            int healthLost = warrior.TakeDamage(4);

            // Then
            Assert.AreEqual(4, healthLost);
            Assert.AreEqual(healthBefore - 4, warrior.Health);
            Assert.AreEqual(0, warrior.Armor);
        }

        [Test]
        public void GivenDepletedArmor_WhenArmorIsRefilled_ThenCurrentArmorReturnsToMaximum()
        {
            // Given
            var world = CreateWorldWithoutBulwark();
            Character warrior = world.PartyMember("brakka_s4");
            warrior.TakeDamage(warrior.Armor);
            Assert.AreEqual(0, warrior.Armor);

            // When
            warrior.RefillArmor();

            // Then
            Assert.AreEqual(warrior.MaxArmor, warrior.Armor);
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
            var world = new CombatTestWorld("buildcraft_ambush", catalog, party.Orbs, party);
            Character character = this.BeginPartyTurn(world);
            character.SetHealth(character.MaxHealth - 8);
            int hpBefore = character.Health;
            int apBefore = character.Ap;
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            int potionsBefore = party.InventoryCount(potion);

            // When
            var result = world.Session.TryUseConsumable(character.Uid, potion);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(apBefore - potion.UseActionPoints, character.Ap);
            Assert.Greater(character.Health, hpBefore);
            Assert.AreEqual(potionsBefore - 1, party.InventoryCount(potion));
        }

        [Test]
        public void GivenAHealthPotionInCombat_WhenTheCharacterLacksActionPoints_ThenTheUseIsRejected()
        {
            // Given
            var catalog = new GameCatalog();
            var party = Party.CreateSandbox(catalog);
            var world = new CombatTestWorld("buildcraft_ambush", catalog, party.Orbs, party);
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
        public void GivenEveryPartyMemberKilled_WhenTheCombatEncounterEnds_ThenDefeatClearsInventoryAndGrantsNoReward()
        {
            // Given
            var catalog = new GameCatalog();
            var party = Party.CreateSandbox(catalog);
            var world = new CombatTestWorld("buildcraft_ambush", catalog, party.Orbs, party);
            for (int i = 0; i < world.Session.PartyMemberUids.Count; i++)
            {
                world.Session.Characters[world.Session.PartyMemberUids[i]].SetHealth(0);
            }

            // When
            bool ended = world.Session.CheckEnd();
            Reward reward = Reward.Roll(catalog, false, new CombatRandom((min, max) => min));
            var adventure = new Adventure(catalog, new CombatRandom((min, max) => min), party);
            adventure.Begin();
            adventure.CompleteCombatEncounter(false);

            // Then
            Assert.IsTrue(ended);
            Assert.AreEqual("Defeat", world.Session.ResultTitle);
            Assert.AreEqual(0, reward.Equipment.Count);
            Assert.AreEqual(0, reward.PassiveOrbs.Count);
            Assert.IsTrue(adventure.IsOver);
            Assert.IsTrue(party.Inventory.IsEmpty);
            Assert.AreEqual(0, party.Orbs.AbilityOrbPool.Count);
            Assert.AreEqual(0, party.Orbs.SupportOrbPool.Count);
            ICharacterTemplate brakka = CatalogFind.Character(catalog, "brakka_s4");
            Assert.AreEqual(0, party.Orbs.Character(brakka).AbilityOrbs.Count);
            Assert.IsNull(party.EquippedItem(brakka, EquipmentSlot.Weapon));
        }

        [Test]
        public void GivenEveryEnemyKilled_WhenTheCombatEncounterEnds_ThenVictoryGrantsAReward()
        {
            // Given
            var catalog = new GameCatalog();
            var party = Party.CreateSandbox(catalog);
            var world = new CombatTestWorld("buildcraft_ambush", catalog, party.Orbs, party);
            for (int i = 0; i < world.Session.EnemyUids.Count; i++)
            {
                world.Session.Characters[world.Session.EnemyUids[i]].SetHealth(0);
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
            string type = CatalogFind.Encounter(catalog, "buildcraft_ambush").Type;

            // Then
            Assert.AreEqual("Skirmish", type);
        }

        private static CombatTestWorld CreateWorldWithoutBulwark()
        {
            var catalog = new GameCatalog();
            var party = Party.CreateSandbox(catalog);
            ICharacterTemplate warrior = CatalogFind.Character(catalog, "brakka_s4");
            var unequipped = party.TryUnequipPassiveOrb(warrior, CatalogFind.Passive(catalog, "passive_bulwark"));
            Assert.IsTrue(unequipped.IsCompatible, unequipped.Reason);
            return new CombatTestWorld("buildcraft_ambush", catalog, party.Orbs, party);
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
