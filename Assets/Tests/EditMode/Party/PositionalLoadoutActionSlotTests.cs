using NUnit.Framework;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class PositionalLoadoutActionSlotTests
    {
        [Test]
        public void GivenEmptyFourthAbilityOrbActionSlot_WhenAbilityOrbIsDroppedThere_ThenAbilityOrbStaysInFourthActionSlot()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            party.TryAddItem(fireball);
            PartyLoadoutView view = this.CreateView(catalog, party);

            // When
            view.ApplyDrop(
                this.InventoryAbilityOrbPayload(fireball),
                this.EmptyAbilityOrbTarget(alden, 3));

            // Then
            CharacterOrbLoadout loadout = party.CharacterOrbs(alden);
            Assert.IsNull(loadout.AbilityOrbAt(0));
            Assert.IsNull(loadout.AbilityOrbAt(1));
            Assert.IsNull(loadout.AbilityOrbAt(2));
            Assert.IsNotNull(loadout.AbilityOrbAt(3));
            Assert.AreEqual(fireball.Id, loadout.AbilityOrbAt(3).AbilityOrb.Id);
        }

        [Test]
        public void GivenAbilityOrbsInFirstAndFourthActionSlots_WhenLoadoutRefreshes_ThenSecondAndThirdActionSlotsStayEmpty()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate frostNova = CatalogFind.Item(catalog, "orb_frost_nova");
            party.TryAddItem(fireball);
            party.TryAddItem(frostNova);
            Assert.IsTrue(party.TryEquipAbilityOrbAt(alden, fireball, 0).IsCompatible);
            Assert.IsTrue(party.TryEquipAbilityOrbAt(alden, frostNova, 3).IsCompatible);
            PartyLoadoutView view = this.CreateView(catalog, party);

            // When
            view.Refresh();

            // Then
            CharacterOrbLoadout loadout = party.CharacterOrbs(alden);
            Assert.AreEqual(fireball.Id, loadout.AbilityOrbAt(0).AbilityOrb.Id);
            Assert.IsNull(loadout.AbilityOrbAt(1));
            Assert.IsNull(loadout.AbilityOrbAt(2));
            Assert.AreEqual(frostNova.Id, loadout.AbilityOrbAt(3).AbilityOrb.Id);
        }

        [Test]
        public void GivenAbilityOrbsInFirstAndFourthActionSlots_WhenAbilityLibraryIsShown_ThenAbilitiesAppearInActionSlotOrder()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate frostNova = CatalogFind.Item(catalog, "orb_frost_nova");
            party.TryAddItem(fireball);
            party.TryAddItem(frostNova);
            Assert.IsTrue(party.TryEquipAbilityOrbAt(alden, fireball, 0).IsCompatible);
            Assert.IsTrue(party.TryEquipAbilityOrbAt(alden, frostNova, 3).IsCompatible);

            // When
            EvaluatedLoadout build = party.Evaluate(alden);

            // Then
            Assert.AreEqual(4, build.Abilities.Count);
            Assert.AreEqual(catalog.AttackAbility.Id, build.Abilities[0].Runtime.Template.Id);
            Assert.AreEqual(catalog.DefendAbility.Id, build.Abilities[1].Runtime.Template.Id);
            Assert.AreEqual(fireball.GrantedAbility.Id, build.Abilities[2].Runtime.Template.Id);
            Assert.AreEqual(frostNova.GrantedAbility.Id, build.Abilities[3].Runtime.Template.Id);
        }

        [Test]
        public void GivenEmptySupportOrbActionSlot_WhenMatchingSupportOrbIsDroppedThere_ThenSupportOrbStaysInThatActionSlot()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate increasedArea = CatalogFind.Item(catalog, "support_increased_area");
            party.TryAddItem(fireball);
            party.TryAddItem(increasedArea);
            Assert.IsTrue(party.TryEquipAbilityOrbAt(alden, fireball, 0).IsCompatible);
            PartyLoadoutView view = this.CreateView(catalog, party);

            // When
            view.ApplyDrop(
                this.InventorySupportOrbPayload(increasedArea),
                this.EmptySupportOrbTarget(alden, fireball, 3));

            // Then
            EquippedAbilityOrb equipped = party.CharacterOrbs(alden).AbilityOrbAt(0);
            Assert.IsNull(equipped.SupportOrbAt(0));
            Assert.IsNull(equipped.SupportOrbAt(1));
            Assert.IsNull(equipped.SupportOrbAt(2));
            Assert.IsNotNull(equipped.SupportOrbAt(3));
            Assert.AreEqual(increasedArea.Id, equipped.SupportOrbAt(3).Id);
        }

        [Test]
        public void GivenEmptyPassiveOrbActionSlot_WhenMatchingPassiveOrbIsDroppedThere_ThenPassiveOrbStaysInThatActionSlot()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate focus = CatalogFind.Item(catalog, "passive_focus");
            party.TryAddItem(focus);
            PartyLoadoutView view = this.CreateView(catalog, party);

            // When
            view.ApplyDrop(
                this.InventoryPassiveOrbPayload(focus),
                this.EmptyPassiveOrbTarget(alden, 3));

            // Then
            CharacterLoadout loadout = party.EnsureCharacter(alden);
            Assert.IsNull(loadout.PassiveOrbAt(0));
            Assert.IsNull(loadout.PassiveOrbAt(1));
            Assert.IsNull(loadout.PassiveOrbAt(2));
            Assert.IsNotNull(loadout.PassiveOrbAt(3));
            Assert.AreEqual(focus.Id, loadout.PassiveOrbAt(3).Template.Id);
        }

        private PartyLoadoutView CreateView(GameCatalog catalog, PartyModel party)
        {
            var view = new PartyLoadoutView(new VisualElement(), null, null, null);
            view.Show(catalog, party);
            return view;
        }

        private HudIconPayload InventoryAbilityOrbPayload(IItemTemplate abilityOrb)
        {
            return new HudIconPayload(
                HudIconKind.AbilityOrb,
                "inventory",
                true,
                null,
                abilityOrb.Name,
                abilityOrb);
        }

        private HudIconPayload InventorySupportOrbPayload(IItemTemplate supportOrb)
        {
            return new HudIconPayload(
                HudIconKind.SupportOrb,
                "inventory",
                true,
                null,
                supportOrb.Name,
                supportOrb);
        }

        private HudIconPayload InventoryPassiveOrbPayload(IItemTemplate passiveOrb)
        {
            return new HudIconPayload(
                HudIconKind.Passive,
                "inventory",
                true,
                null,
                passiveOrb.Name,
                passiveOrb);
        }

        private HudDropTarget EmptyAbilityOrbTarget(ICharacterTemplate partyMember, int slotIndex)
        {
            return new HudDropTarget(
                "ability-orb",
                true,
                partyMember,
                null,
                EquipmentSlot.Weapon,
                false,
                null,
                slotIndex);
        }

        private HudDropTarget EmptySupportOrbTarget(ICharacterTemplate partyMember, IItemTemplate abilityOrb, int slotIndex)
        {
            return new HudDropTarget(
                "support-orb",
                true,
                partyMember,
                abilityOrb,
                EquipmentSlot.Weapon,
                false,
                null,
                slotIndex);
        }

        private HudDropTarget EmptyPassiveOrbTarget(ICharacterTemplate partyMember, int slotIndex)
        {
            return new HudDropTarget(
                "passive",
                true,
                partyMember,
                null,
                EquipmentSlot.Weapon,
                false,
                null,
                slotIndex);
        }
    }
}
