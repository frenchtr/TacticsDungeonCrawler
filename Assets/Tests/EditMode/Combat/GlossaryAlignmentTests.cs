using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Domain.Party.Inventory;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Combat
{
    public class GlossaryAlignmentTests
    {
        [Test]
        public void GivenConsecutiveSameSideCharacters_WhenTheRoundStarts_ThenTheyFormOneInitiativeGroup()
        {
            // Given
            var catalog = new GameCatalog();
            var party = StartingPartyFixture.CreateOutfitted(catalog);
            var world = new CombatTestWorld("ridge_watch", catalog, party);
            world.OpenCombat();

            // When
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();
            for (int step = 0; step < 16 && snapshot.ReadyUids.Count < 2; step++)
            {
                if (snapshot.Selected > 0 && snapshot.CanAct(snapshot.Selected))
                {
                    world.Session.Submit(CombatCommand.EndTurn());
                }
                else
                {
                    world.Session.AdvanceToNextGroup();
                }

                snapshot = world.Session.EncounterSnapshot();
            }

            // Then
            Assert.AreEqual("party", snapshot.CurrentSide);
            Assert.Greater(snapshot.ReadyUids.Count, 1);
            for (int i = 0; i < snapshot.ReadyUids.Count; i++)
            {
                Assert.AreEqual("party", snapshot.Character(snapshot.ReadyUids[i]).Side);
            }

            int other = snapshot.ReadyUids[1];
            world.Session.Submit(CombatCommand.Select(other));
            CombatEncounterSnapshot after = world.Session.EncounterSnapshot();
            Assert.AreEqual(other, after.Selected);
            CollectionAssert.Contains(after.ReadyUids, other);
        }

        [Test]
        public void GivenOppositeSidesAdjacentInInitiative_WhenTheRoundStarts_ThenTheyTakeSeparateTurns()
        {
            // Given
            var catalog = new GameCatalog();
            var world = new CombatTestWorld("ridge_watch", catalog, null);
            world.Session.StartTurns();

            // When
            var sides = new List<string>();
            for (int step = 0; step < 16; step++)
            {
                CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();
                if (string.IsNullOrEmpty(snapshot.CurrentSide))
                {
                    break;
                }

                sides.Add(snapshot.CurrentSide);
                if (snapshot.CurrentSide == "party")
                {
                    this.EndReadyPartyTurns(world);
                }

                if (world.Session.AdvanceToNextGroup() == null)
                {
                    break;
                }
            }

            // Then
            Assert.Greater(sides.Count, 1);
            bool foundOppositeAdjacent = false;
            for (int i = 0; i < sides.Count - 1; i++)
            {
                Assert.AreNotEqual(sides[i], sides[i + 1]);
                foundOppositeAdjacent = true;
            }

            Assert.IsTrue(foundOppositeAdjacent);
        }

        [Test]
        public void GivenACharacterWithArmor_WhenCombatStarts_ThenCurrentArmorEqualsMaximumArmor()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            Character warrior = world.PartyMember("rowan");

            // Then
            Assert.Greater(warrior.MaxArmor, 0);
            Assert.AreEqual(warrior.MaxArmor, warrior.Armor);
        }

        [Test]
        public void GivenCurrentArmor_WhenIncomingDamageIsLessThanArmor_ThenArmorFallsAndHealthStays()
        {
            // Given
            var world = CreateWorldWithoutBulwark();
            Character warrior = world.PartyMember("rowan");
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
            Character warrior = world.PartyMember("rowan");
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
            Character warrior = world.PartyMember("rowan");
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
            Character warrior = world.PartyMember("rowan");
            warrior.TakeDamage(warrior.Armor);
            Assert.AreEqual(0, warrior.Armor);

            // When
            warrior.RefillArmor();

            // Then
            Assert.AreEqual(warrior.MaxArmor, warrior.Armor);
        }

        [Test]
        public void GivenAnEquippedItem_WhenInventoryMembershipIsQueried_ThenTheItemIsNotInTheInventory()
        {
            // Given
            var catalog = new GameCatalog();
            var party = StartingPartyFixture.CreateOutfitted(catalog);
            IItemTemplate sword = CatalogFind.Item(catalog, "war_hammer");

            // When
            bool inInventory = party.ContainsInInventory(sword);
            int available = party.AvailableCount(sword);

            // Then
            Assert.IsFalse(inInventory);
            Assert.AreEqual(0, party.InventoryCount(sword));
            Assert.AreEqual(0, available);
            Assert.IsTrue(party.HasItem(sword));
            CollectionAssert.DoesNotContain(party.EquipmentPool, sword);
        }

        [Test]
        public void GivenAnEquippedItem_WhenItIsUnequipped_ThenItReturnsToTheVisibleInventory()
        {
            // Given
            var catalog = new GameCatalog();
            var party = StartingPartyFixture.CreateOutfitted(catalog);
            IItemTemplate sword = CatalogFind.Item(catalog, "war_hammer");
            var brakka = CatalogFind.Character(catalog, "rowan");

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
            var party = StartingPartyFixture.CreateOutfitted(catalog);
            var world = new CombatTestWorld("ridge_watch", catalog, party);
            int uid = this.BeginPartyTurn(world);
            CharacterSnapshot before = world.Session.Snapshot(uid);
            world.SetHealth(uid, before.MaxHealth - 8);
            before = world.Session.Snapshot(uid);
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            int potionsBefore = party.InventoryCount(potion);

            // When
            CombatCommandResult result = world.Session.Submit(CombatCommand.UseItem(uid, potion));
            CharacterSnapshot after = world.Session.Snapshot(uid);

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.AreEqual(before.Ap - potion.UseActionPoints, after.Ap);
            Assert.Greater(after.Health, before.Health);
            Assert.AreEqual(potionsBefore - 1, party.InventoryCount(potion));
        }

        [Test]
        public void GivenAHealthPotionInCombat_WhenTheCharacterLacksActionPoints_ThenTheUseIsRejected()
        {
            // Given
            var catalog = new GameCatalog();
            var party = StartingPartyFixture.CreateOutfitted(catalog);
            var world = new CombatTestWorld("ridge_watch", catalog, party);
            int uid = this.BeginPartyTurn(world);
            world.SetActionPoints(uid, 0);
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            int potionsBefore = party.InventoryCount(potion);

            // When
            CombatCommandResult result = world.Session.Submit(CombatCommand.UseItem(uid, potion));

            // Then
            Assert.IsFalse(result.IsOk);
            Assert.AreEqual(potionsBefore, party.InventoryCount(potion));
        }

        [Test]
        public void GivenAHealthPotionDuringPrepare_WhenItIsUsed_ThenTheItemIsSpentWithoutActionPoints()
        {
            // Given
            var catalog = new GameCatalog();
            var party = StartingPartyFixture.CreateOutfitted(catalog);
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
            var party = StartingPartyFixture.CreateOutfitted(catalog);
            var world = new CombatTestWorld("ridge_watch", catalog, party);
            world.DefeatSide("party");

            // When
            bool ended = world.Session.CheckEnd();
            Reward reward = Reward.Roll(catalog, false, new CombatRandom((min, max) => min));
            var adventure = new Adventure(catalog, new CombatRandom((min, max) => min), party);
            adventure.Begin();
            adventure.CompleteCombatEncounter(false);

            // Then
            Assert.IsTrue(ended);
            Assert.AreEqual("Defeat", world.Session.EncounterSnapshot().Outcome.Title);
            Assert.AreEqual(0, reward.Equipment.Count);
            Assert.AreEqual(0, reward.PassiveOrbs.Count);
            Assert.IsTrue(adventure.IsOver);
            Assert.IsTrue(party.Inventory.IsEmpty);
            Assert.AreEqual(0, party.AbilityOrbPool.Count);
            Assert.AreEqual(0, party.SupportOrbPool.Count);
            ICharacterTemplate brakka = CatalogFind.Character(catalog, "rowan");
            Assert.AreEqual(0, party.CharacterOrbs(brakka).AbilityOrbs.Count);
            Assert.IsNull(party.EquippedItem(brakka, EquipmentSlot.Weapon));
        }

        [Test]
        public void GivenEveryEnemyKilled_WhenTheCombatEncounterEnds_ThenVictoryGrantsAReward()
        {
            // Given
            var catalog = new GameCatalog();
            var party = StartingPartyFixture.CreateOutfitted(catalog);
            var world = new CombatTestWorld("ridge_watch", catalog, party);
            world.DefeatSide("enemy");

            // When
            bool ended = world.Session.CheckEnd();
            Reward reward = Reward.Roll(catalog, true, new CombatRandom((min, max) => min));
            party.Grant(reward);

            // Then
            Assert.IsTrue(ended);
            Assert.AreEqual("Victory", world.Session.EncounterSnapshot().Outcome.Title);
            Assert.Greater(reward.Equipment.Count + reward.PassiveOrbs.Count, 0);
            Assert.IsFalse(party.Inventory.IsEmpty);
        }

        [Test]
        public void GivenACurrentEncounterAsset_WhenItsTypeIsRead_ThenPlayersSeeSkirmish()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            string type = CatalogFind.Encounter(catalog, "ridge_watch").Type;

            // Then
            Assert.AreEqual("Skirmish", type);
        }

        private static CombatTestWorld CreateWorldWithoutBulwark()
        {
            var catalog = new GameCatalog();
            var party = StartingPartyFixture.CreateOutfitted(catalog);
            ICharacterTemplate warrior = CatalogFind.Character(catalog, "rowan");
            var unequipped = party.TryUnequipPassiveOrb(warrior, CatalogFind.Item(catalog, "passive_bulwark"));
            Assert.IsTrue(unequipped.IsCompatible, unequipped.Reason);
            return new CombatTestWorld("ridge_watch", catalog, party);
        }

        private int BeginPartyTurn(CombatTestWorld world)
        {
            world.OpenCombat();
            int uid = world.Session.EncounterSnapshot().Selected;
            world.Ready(uid);
            return uid;
        }

        private void EndReadyPartyTurns(CombatTestWorld world)
        {
            for (int step = 0; step < 16; step++)
            {
                CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();
                if (snapshot.CurrentSide != "party" || snapshot.Selected <= 0 || !snapshot.CanAct(snapshot.Selected))
                {
                    return;
                }

                world.Session.Submit(CombatCommand.EndTurn());
            }
        }
    }
}
