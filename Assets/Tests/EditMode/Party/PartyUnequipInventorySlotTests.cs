using NUnit.Framework;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class PartyUnequipInventorySlotTests
    {
        [Test]
        public void GivenEquippedEquipmentAndNamedEmptyInventoryActionSlot_WhenPartyUnequipsThatEquipmentOntoThatActionSlot_ThenTheLoadoutActionSlotIsEmptyAndThatInventoryActionSlotHoldsTheEquipment()
        {
            // Given
            UnequipFixture fixture = UnequipFixture.Create();
            if (fixture.Party.EquippedItem(fixture.Member, EquipmentSlot.Weapon) != null)
            {
                Assert.IsTrue(fixture.Party.TryUnequip(fixture.Member, EquipmentSlot.Weapon).IsCompatible);
                fixture.Party.Inventory.Clear();
            }

            fixture.Party.TryAddItem(fixture.WarHammer);
            Assert.IsTrue(fixture.Party.TryEquip(fixture.Member, fixture.WarHammer).IsCompatible);
            Assert.IsTrue(fixture.Party.Inventory.TryPlaceAt(4, fixture.HealthPotion.Create()));

            // When
            CompatibilityResult unequipped = fixture.Party.TryUnequip(fixture.Member, EquipmentSlot.Weapon, 2);

            // Then
            Assert.IsTrue(unequipped.IsCompatible, unequipped.Reason);
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Member, EquipmentSlot.Weapon));
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.Inventory.TemplateAt(2).Id);
            Assert.IsNull(fixture.Party.Inventory.ItemAt(0));
            Assert.AreEqual(fixture.HealthPotion.Id, fixture.Party.Inventory.TemplateAt(4).Id);
        }

        [Test]
        public void GivenEquippedAbilityOrbWithLinkedSupportOrbsAndNamedEmptyInventoryActionSlot_WhenPartyUnequipsThatAbilityOrbOntoThatActionSlot_ThenTheAbilityOrbOccupiesThatInventoryActionSlotWithThoseSupportOrbsStillLinked()
        {
            // Given
            UnequipFixture fixture = UnequipFixture.Create();
            fixture.Party.TryAddItem(fixture.Fireball);
            fixture.Party.TryAddItem(fixture.IncreasedArea);
            Assert.IsTrue(fixture.Party.TryEquipAbilityOrbAt(fixture.Member, fixture.Fireball, 0).IsCompatible);
            Assert.IsTrue(fixture.Party.TryLinkSupport(fixture.Member, fixture.Fireball, fixture.IncreasedArea).IsCompatible);

            // When
            CompatibilityResult unequipped = fixture.Party.TryUnequipAbilityOrb(fixture.Member, fixture.Fireball, 3);

            // Then
            Assert.IsTrue(unequipped.IsCompatible, unequipped.Reason);
            Assert.IsNull(fixture.Party.CharacterOrbs(fixture.Member).AbilityOrbAt(0));
            Item landed = fixture.Party.Inventory.ItemAt(3);
            Assert.IsNotNull(landed);
            Assert.AreEqual(fixture.Fireball.Id, landed.Template.Id);
            Assert.AreEqual(1, landed.LinkedSupports.Count);
            Assert.AreEqual(fixture.IncreasedArea.Id, landed.LinkedSupports[0].Template.Id);
        }

        [Test]
        public void GivenEquippedPassiveOrbAndNamedEmptyInventoryActionSlot_WhenPartyUnequipsThatPassiveOrbOntoThatActionSlot_ThenThatInventoryActionSlotHoldsThePassiveOrb()
        {
            // Given
            UnequipFixture fixture = UnequipFixture.Create();
            fixture.Party.TryAddItem(fixture.Focus);
            Assert.IsTrue(fixture.Party.TryEquipPassiveOrbAt(fixture.Member, fixture.Focus, 1).IsCompatible);

            // When
            CompatibilityResult unequipped = fixture.Party.TryUnequipPassiveOrb(fixture.Member, fixture.Focus, 5);

            // Then
            Assert.IsTrue(unequipped.IsCompatible, unequipped.Reason);
            Assert.IsNull(fixture.Party.EnsureCharacter(fixture.Member).PassiveOrbAt(1));
            Assert.AreEqual(fixture.Focus.Id, fixture.Party.Inventory.TemplateAt(5).Id);
        }

        [Test]
        public void GivenLinkedSupportOrbAndNamedEmptyInventoryActionSlot_WhenPartyUnlinksThatSupportOrbOntoThatActionSlot_ThenThatInventoryActionSlotHoldsTheSupportOrb()
        {
            // Given
            UnequipFixture fixture = UnequipFixture.Create();
            fixture.Party.TryAddItem(fixture.Fireball);
            fixture.Party.TryAddItem(fixture.IncreasedArea);
            Assert.IsTrue(fixture.Party.TryEquipAbilityOrbAt(fixture.Member, fixture.Fireball, 0).IsCompatible);
            Assert.IsTrue(fixture.Party.TryLinkSupport(fixture.Member, fixture.Fireball, fixture.IncreasedArea).IsCompatible);

            // When
            CompatibilityResult unlinked = fixture.Party.TryUnlinkSupport(
                fixture.Member,
                fixture.Fireball,
                fixture.IncreasedArea,
                6);

            // Then
            Assert.IsTrue(unlinked.IsCompatible, unlinked.Reason);
            Assert.AreEqual(0, fixture.Party.CharacterOrbs(fixture.Member).FindAbility(fixture.Fireball).SupportOrbs.Count);
            Assert.AreEqual(fixture.IncreasedArea.Id, fixture.Party.Inventory.TemplateAt(6).Id);
        }

        [Test]
        public void GivenEquippedItemAndUnnamedInventoryDropTarget_WhenPartyUnequipsThatItemToTheInventory_ThenTheItemOccupiesARealInventoryActionSlot()
        {
            // Given
            UnequipFixture fixture = UnequipFixture.Create();
            if (fixture.Party.EquippedItem(fixture.Member, EquipmentSlot.Weapon) != null)
            {
                Assert.IsTrue(fixture.Party.TryUnequip(fixture.Member, EquipmentSlot.Weapon).IsCompatible);
                fixture.Party.Inventory.Clear();
            }

            fixture.Party.TryAddItem(fixture.WarHammer);
            Assert.IsTrue(fixture.Party.TryEquip(fixture.Member, fixture.WarHammer).IsCompatible);

            // When
            CompatibilityResult unequipped = fixture.Party.TryUnequip(fixture.Member, EquipmentSlot.Weapon);

            // Then
            Assert.IsTrue(unequipped.IsCompatible, unequipped.Reason);
            int landedSlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.WarHammer);
            Assert.GreaterOrEqual(landedSlot, 0);
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.Inventory.TemplateAt(landedSlot).Id);
        }

        [Test]
        public void GivenPassiveOrbInKnownInventoryActionSlotAndOccupiedPassiveActionSlot_WhenPartyPlaceFails_ThenThePassiveOrbOccupiesTheInventoryActionSlotItLeft()
        {
            // Given
            UnequipFixture fixture = UnequipFixture.Create();
            fixture.Party.TryAddItem(fixture.Focus);
            fixture.Party.TryAddItem(fixture.Vitality);
            int focusSlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.Focus);
            Assert.GreaterOrEqual(focusSlot, 0);
            Assert.IsTrue(fixture.Party.TryEquipPassiveOrbAt(fixture.Member, fixture.Focus, 0, focusSlot).IsCompatible);
            int vitalitySlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.Vitality);
            Assert.GreaterOrEqual(vitalitySlot, 0);
            Assert.IsTrue(fixture.Party.Inventory.TryMove(vitalitySlot, 3));
            Assert.AreEqual(fixture.Vitality.Id, fixture.Party.Inventory.TemplateAt(3).Id);

            // When
            CompatibilityResult placed = fixture.Party.TryEquipPassiveOrbAt(
                fixture.Member,
                fixture.Vitality,
                0,
                3);

            // Then
            Assert.IsFalse(placed.IsCompatible);
            Assert.AreEqual(fixture.Vitality.Id, fixture.Party.Inventory.TemplateAt(3).Id);
            Assert.AreEqual(fixture.Focus.Id, fixture.Party.EnsureCharacter(fixture.Member).PassiveOrbAt(0).Template.Id);
        }

        private sealed class UnequipFixture
        {
            private UnequipFixture(GameCatalog catalog, PartyModel party)
            {
                this.Party = party;
                this.Member = CatalogFind.Character(catalog, "rowan");
                this.WarHammer = CatalogFind.Item(catalog, "war_hammer");
                this.HealthPotion = CatalogFind.Item(catalog, "health_potion");
                this.Fireball = CatalogFind.Item(catalog, "orb_fireball");
                this.IncreasedArea = CatalogFind.Item(catalog, "support_increased_area");
                this.Focus = CatalogFind.Item(catalog, "passive_focus");
                this.Vitality = CatalogFind.Item(catalog, "passive_vitality");
            }

            public PartyModel Party { get; }

            public ICharacterTemplate Member { get; }

            public IItemTemplate WarHammer { get; }

            public IItemTemplate HealthPotion { get; }

            public IItemTemplate Fireball { get; }

            public IItemTemplate IncreasedArea { get; }

            public IItemTemplate Focus { get; }

            public IItemTemplate Vitality { get; }

            public static UnequipFixture Create()
            {
                var catalog = new GameCatalog();
                return new UnequipFixture(catalog, PartyModel.CreateStartingParty(catalog));
            }
        }
    }
}
