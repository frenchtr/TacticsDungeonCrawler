using NUnit.Framework;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party.Orbs;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class LoadoutOccupancyTests
    {
        [Test]
        public void GivenEquippedPassiveOrb_WhenLoadoutIsRead_ThenPartyAndCharacterLoadoutShareTheSameOccupancy()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate rowan = CatalogFind.Character(catalog, "rowan");
            IItemTemplate vitality = CatalogFind.Item(catalog, "passive_vitality");
            party.TryAddItem(vitality);
            Assert.IsTrue(party.TryEquipPassiveOrbAt(rowan, vitality, 2).IsCompatible);

            // When
            CharacterLoadout loadout = party.EnsureCharacter(rowan);

            // Then
            Assert.AreSame(loadout, party.CharacterOrbs(rowan));
            Assert.AreEqual(1, loadout.PassiveOrbs.Count);
            Assert.AreSame(loadout.PassiveOrbs[0], party.PassiveItems(rowan)[0]);
            Assert.AreEqual(vitality.Id, loadout.PassiveOrbAt(2).Template.Id);
            Assert.IsNull(loadout.PassiveOrbAt(0));
        }

        [Test]
        public void GivenEquippedAbilityOrbWithSupport_WhenLoadoutIsRead_ThenAbilityItemAndSupportLinksShareTheSameOccupancy()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate increasedArea = CatalogFind.Item(catalog, "support_increased_area");
            party.TryAddItem(fireball);
            party.TryAddItem(increasedArea);
            Assert.IsTrue(party.TryEquipAbilityOrbAt(alden, fireball, 3).IsCompatible);
            Assert.IsTrue(party.TryLinkSupportAt(alden, fireball, increasedArea, 1).IsCompatible);

            // When
            CharacterLoadout loadout = party.EnsureCharacter(alden);
            EquippedAbilityOrb equipped = loadout.AbilityOrbAt(3);
            Item abilityItem = party.AbilityItems(alden)[0];

            // Then
            Assert.IsNotNull(equipped);
            Assert.AreSame(equipped.AbilityItem, abilityItem);
            Assert.AreSame(abilityItem, loadout.AbilityItems[0]);
            Assert.AreEqual(fireball.Id, equipped.AbilityOrb.Id);
            Assert.AreEqual(increasedArea.Id, equipped.SupportOrbAt(1).Id);
            Assert.IsNull(equipped.SupportOrbAt(0));
            Assert.AreEqual(1, abilityItem.LinkedSupports.Count);
            Assert.AreEqual(increasedArea.Id, abilityItem.LinkedSupports[0].TemplateId);
        }

        [Test]
        public void GivenPassiveOrbOnOneCharacter_WhenMovedToAnotherCharacter_ThenOnlyTheDestinationLoadoutHoldsIt()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            ICharacterTemplate nyx = CatalogFind.Character(catalog, "nyx");
            IItemTemplate vitality = CatalogFind.Item(catalog, "passive_vitality");
            party.TryAddItem(vitality);
            Assert.IsTrue(party.TryEquipPassiveOrbAt(alden, vitality, 0).IsCompatible);

            // When
            var moved = party.TryMovePassiveOrbToCharacterActionSlot(alden, nyx, vitality, 2);

            // Then
            Assert.IsTrue(moved.IsCompatible, moved.Reason);
            Assert.IsNull(party.EnsureCharacter(alden).PassiveOrbAt(0));
            Assert.AreEqual(0, party.PassiveItems(alden).Count);
            Assert.AreEqual(vitality.Id, party.EnsureCharacter(nyx).PassiveOrbAt(2).Template.Id);
            Assert.AreEqual(1, party.PassiveItems(nyx).Count);
            Assert.IsFalse(party.ContainsInInventory(vitality));
        }

        [Test]
        public void GivenAbilityOrbWithSupportOnOneCharacter_WhenMovedToAnotherCharacter_ThenSupportLinksStayWithTheAbilityOrb()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            ICharacterTemplate nyx = CatalogFind.Character(catalog, "nyx");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate burning = CatalogFind.Item(catalog, "support_burning");
            party.TryAddItem(fireball);
            party.TryAddItem(burning);
            Assert.IsTrue(party.TryEquipAbilityOrbAt(alden, fireball, 0).IsCompatible);
            Assert.IsTrue(party.TryLinkSupportAt(alden, fireball, burning, 2).IsCompatible);

            // When
            var moved = party.TryMoveAbilityOrbToCharacterActionSlot(alden, nyx, fireball, 1);

            // Then
            Assert.IsTrue(moved.IsCompatible, moved.Reason);
            Assert.IsNull(party.EnsureCharacter(alden).AbilityOrbAt(0));
            Assert.AreEqual(0, party.AbilityItems(alden).Count);
            EquippedAbilityOrb destination = party.EnsureCharacter(nyx).AbilityOrbAt(1);
            Assert.IsNotNull(destination);
            Assert.AreEqual(fireball.Id, destination.AbilityOrb.Id);
            Assert.AreEqual(burning.Id, destination.SupportOrbAt(2).Id);
            Assert.AreEqual(1, destination.AbilityItem.LinkedSupports.Count);
            Assert.AreEqual(burning.Id, party.AbilityItems(nyx)[0].LinkedSupports[0].TemplateId);
        }
    }
}
