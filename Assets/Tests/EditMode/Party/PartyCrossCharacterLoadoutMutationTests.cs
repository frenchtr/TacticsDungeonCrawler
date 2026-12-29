using NUnit.Framework;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class PartyCrossCharacterLoadoutMutationTests
    {
        [Test]
        public void GivenLoadoutItemAndEmptyMatchingActionSlotOnAnotherCharacter_WhenPartyMovesThatItem_ThenTheDestinationHoldsItAndTheItemIsNotInTheInventory()
        {
            // Given
            CrossCharacterFixture fixture = CrossCharacterFixture.Create();
            fixture.Party.TryAddItem(fixture.ChainVest);
            Assert.IsTrue(fixture.Party.TryEquip(fixture.Alden, fixture.ChainVest).IsCompatible);

            // When
            CompatibilityResult moved = fixture.Party.TryMoveEquipmentToCharacterActionSlot(
                fixture.Alden,
                fixture.Nyx,
                EquipmentSlot.Armor);

            // Then
            Assert.IsTrue(moved.IsCompatible, moved.Reason);
            Assert.AreEqual(fixture.ChainVest.Id, fixture.Party.EquippedItem(fixture.Nyx, EquipmentSlot.Armor).Id);
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Alden, EquipmentSlot.Armor));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.ChainVest));
        }

        [Test]
        public void GivenMatchingOccupiedLoadoutActionSlotsWhoseItemsCanLandLegally_WhenPartySwapsThoseItemsAcrossCharacters_ThenEachCharacterHoldsTheOthersItem()
        {
            // Given
            CrossCharacterFixture fixture = CrossCharacterFixture.Create();
            fixture.Party.TryAddItem(fixture.WarHammer);
            fixture.Party.TryAddItem(fixture.IronSword);
            Assert.IsTrue(fixture.Party.TryEquip(fixture.Alden, fixture.WarHammer).IsCompatible);
            Assert.IsTrue(fixture.Party.TryEquip(fixture.Nyx, fixture.IronSword).IsCompatible);

            // When
            CompatibilityResult swapped = fixture.Party.TrySwapOccupiedEquipment(
                fixture.Nyx,
                EquipmentSlot.Weapon,
                fixture.WarHammer,
                fixture.Alden);

            // Then
            Assert.IsTrue(swapped.IsCompatible, swapped.Reason);
            Assert.AreEqual(fixture.IronSword.Id, fixture.Party.EquippedItem(fixture.Alden, EquipmentSlot.Weapon).Id);
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Nyx, EquipmentSlot.Weapon).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.IronSword));
        }

        [Test]
        public void GivenCrossCharacterMoveThatEitherItemCannotComplete_WhenPartyTriesThatMove_ThenBothItemsStayInTheirOriginalLoadoutActionSlots()
        {
            // Given
            CrossCharacterFixture fixture = CrossCharacterFixture.Create();
            fixture.Party.TryAddItem(fixture.WarHammer);
            fixture.Party.TryAddItem(fixture.ChainVest);
            Assert.IsTrue(fixture.Party.TryEquip(fixture.Alden, fixture.WarHammer).IsCompatible);
            Assert.IsTrue(fixture.Party.TryEquip(fixture.Nyx, fixture.ChainVest).IsCompatible);

            // When
            CompatibilityResult moved = fixture.Party.TryMoveEquipmentToCharacterActionSlot(
                fixture.Alden,
                fixture.Nyx,
                EquipmentSlot.Armor);

            // Then
            Assert.IsFalse(moved.IsCompatible);
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Alden, EquipmentSlot.Weapon).Id);
            Assert.AreEqual(fixture.ChainVest.Id, fixture.Party.EquippedItem(fixture.Nyx, EquipmentSlot.Armor).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.ChainVest));
        }

        private sealed class CrossCharacterFixture
        {
            private CrossCharacterFixture(GameCatalog catalog, PartyModel party)
            {
                this.Party = party;
                this.Alden = CatalogFind.Character(catalog, "alden");
                this.Nyx = CatalogFind.Character(catalog, "nyx");
                this.ChainVest = CatalogFind.Item(catalog, "chain_vest");
                this.WarHammer = CatalogFind.Item(catalog, "war_hammer");
                this.IronSword = CatalogFind.Item(catalog, "iron_sword");
            }

            public PartyModel Party { get; }

            public ICharacterTemplate Alden { get; }

            public ICharacterTemplate Nyx { get; }

            public IItemTemplate ChainVest { get; }

            public IItemTemplate WarHammer { get; }

            public IItemTemplate IronSword { get; }

            public static CrossCharacterFixture Create()
            {
                var catalog = new GameCatalog();
                return new CrossCharacterFixture(catalog, PartyModel.CreateStartingParty(catalog));
            }
        }
    }
}
