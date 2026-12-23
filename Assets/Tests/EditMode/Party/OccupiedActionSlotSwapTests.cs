using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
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
    public class OccupiedActionSlotSwapTests
    {
        [Test]
        public void GivenEmptyLegalActionSlot_WhenItemIsDropped_ThenItemOccupiesThatActionSlot()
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
                this.InventoryPassivePayload(focus),
                this.EmptyPassiveTarget(alden, 3));

            // Then
            CharacterLoadout loadout = party.EnsureCharacter(alden);
            Assert.IsNull(loadout.PassiveOrbAt(0));
            Assert.IsNull(loadout.PassiveOrbAt(1));
            Assert.IsNull(loadout.PassiveOrbAt(2));
            Assert.IsNotNull(loadout.PassiveOrbAt(3));
            Assert.AreEqual(focus.Id, loadout.PassiveOrbAt(3).Template.Id);
        }

        [Test]
        public void GivenTwoItemsThatCanOccupyEachOthersActionSlots_WhenDroppedOntoOccupiedActionSlot_ThenTheItemsSwap()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate focus = CatalogFind.Item(catalog, "passive_focus");
            IItemTemplate vitality = CatalogFind.Item(catalog, "passive_vitality");
            party.TryAddItem(focus);
            party.TryAddItem(vitality);
            Assert.IsTrue(party.TryEquipPassiveOrbAt(alden, focus, 0).IsCompatible);
            Assert.IsTrue(party.TryEquipPassiveOrbAt(alden, vitality, 1).IsCompatible);
            PartyLoadoutView view = this.CreateView(catalog, party);

            // When
            view.ApplyDrop(
                this.EquippedPassivePayload(alden, focus),
                this.OccupiedPassiveTarget(alden, 1));

            // Then
            CharacterLoadout loadout = party.EnsureCharacter(alden);
            Assert.AreEqual(vitality.Id, loadout.PassiveOrbAt(0).Template.Id);
            Assert.AreEqual(focus.Id, loadout.PassiveOrbAt(1).Template.Id);
        }

        [Test]
        public void GivenInventoryItemAndOccupiedLoadoutActionSlot_WhenDropped_ThenTheItemsSwap()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate focus = CatalogFind.Item(catalog, "passive_focus");
            IItemTemplate vitality = CatalogFind.Item(catalog, "passive_vitality");
            party.TryAddItem(focus);
            party.TryAddItem(vitality);
            Assert.IsTrue(party.TryEquipPassiveOrbAt(alden, focus, 0).IsCompatible);
            PartyLoadoutView view = this.CreateView(catalog, party);

            // When
            view.ApplyDrop(
                this.InventoryPassivePayload(vitality),
                this.OccupiedPassiveTarget(alden, 0));

            // Then
            CharacterLoadout loadout = party.EnsureCharacter(alden);
            Assert.AreEqual(vitality.Id, loadout.PassiveOrbAt(0).Template.Id);
            Assert.IsTrue(party.ContainsInInventory(focus));
            Assert.IsFalse(party.ContainsInInventory(vitality));
        }

        [Test]
        public void GivenTwoSupportOrbsThatCanOccupyEachOthersActionSlots_WhenDroppedOntoOccupiedActionSlot_ThenTheSupportOrbsSwap()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate increasedArea = CatalogFind.Item(catalog, "support_increased_area");
            IItemTemplate burning = CatalogFind.Item(catalog, "support_burning");
            party.TryAddItem(fireball);
            party.TryAddItem(increasedArea);
            party.TryAddItem(burning);
            Assert.IsTrue(party.TryEquipAbilityOrbAt(alden, fireball, 0).IsCompatible);
            Assert.IsTrue(party.TryLinkSupportAt(alden, fireball, increasedArea, 0).IsCompatible);
            Assert.IsTrue(party.TryLinkSupportAt(alden, fireball, burning, 1).IsCompatible);
            PartyLoadoutView view = this.CreateView(catalog, party);

            // When
            view.ApplyDrop(
                this.EquippedSupportPayload(alden, fireball, increasedArea),
                this.OccupiedSupportTarget(alden, fireball, 1));

            // Then
            EquippedAbilityOrb equipped = party.CharacterOrbs(alden).AbilityOrbAt(0);
            Assert.AreEqual(burning.Id, equipped.SupportOrbAt(0).Id);
            Assert.AreEqual(increasedArea.Id, equipped.SupportOrbAt(1).Id);
        }

        [Test]
        public void GivenASwapWhereEitherItemCannotOccupyTheDestinationActionSlot_WhenDropped_ThenBothItemsReturnHome()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate frostNova = CatalogFind.Item(catalog, "orb_frost_nova");
            IItemTemplate widerBurst = CatalogFind.Item(catalog, "support_fireball_meteor_heart");
            IItemTemplate permafrost = CatalogFind.Item(catalog, "support_frost_nova_permafrost");
            party.TryAddItem(fireball);
            party.TryAddItem(frostNova);
            party.TryAddItem(widerBurst);
            party.TryAddItem(permafrost);
            Assert.IsTrue(party.TryEquipAbilityOrbAt(alden, fireball, 0).IsCompatible);
            Assert.IsTrue(party.TryEquipAbilityOrbAt(alden, frostNova, 1).IsCompatible);
            Assert.IsTrue(party.TryLinkSupportAt(alden, fireball, widerBurst, 0).IsCompatible);
            Assert.IsTrue(party.TryLinkSupportAt(alden, frostNova, permafrost, 0).IsCompatible);
            PartyLoadoutView view = this.CreateView(catalog, party);
            HudIconPayload incoming = this.EquippedSupportPayload(alden, fireball, widerBurst);
            HudDropTarget occupiedSlot = this.OccupiedSupportTarget(alden, frostNova, 0);

            // When
            bool canDrop = view.CanDrop(incoming, occupiedSlot);
            view.ApplyDrop(incoming, occupiedSlot);

            // Then
            CharacterOrbLoadout loadout = party.CharacterOrbs(alden);
            Assert.IsFalse(canDrop);
            Assert.AreEqual(widerBurst.Id, loadout.AbilityOrbAt(0).SupportOrbAt(0).Id);
            Assert.AreEqual(permafrost.Id, loadout.AbilityOrbAt(1).SupportOrbAt(0).Id);
            Assert.IsFalse(party.ContainsInInventory(widerBurst));
            Assert.IsFalse(party.ContainsInInventory(permafrost));
        }

        [Test]
        public void GivenIllegalDrop_WhenDropped_ThenTheItemReturnsToTheOriginalActionSlot()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate focus = CatalogFind.Item(catalog, "passive_focus");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            party.TryAddItem(focus);
            party.TryAddItem(fireball);
            Assert.IsTrue(party.TryEquipPassiveOrbAt(alden, focus, 0).IsCompatible);
            PartyLoadoutView view = this.CreateView(catalog, party);
            HudIconPayload incoming = this.EquippedPassivePayload(alden, focus);
            HudDropTarget illegalSlot = this.EmptyAbilityOrbTarget(alden, 0);

            // When
            bool canDrop = view.CanDrop(incoming, illegalSlot);
            view.ApplyDrop(incoming, illegalSlot);

            // Then
            Assert.IsFalse(canDrop);
            Assert.AreEqual(focus.Id, party.EnsureCharacter(alden).PassiveOrbAt(0).Template.Id);
            Assert.IsNull(party.CharacterOrbs(alden).AbilityOrbAt(0));
            Assert.IsTrue(party.ContainsInInventory(fireball));
        }

        [Test]
        public void GivenAbilityShortcut_WhenDroppedOntoItemActionSlot_ThenTheDropCancels()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate focus = CatalogFind.Item(catalog, "passive_focus");
            party.TryAddItem(focus);
            Assert.IsTrue(party.TryEquipPassiveOrbAt(alden, focus, 0).IsCompatible);
            PartyLoadoutView view = this.CreateView(catalog, party);
            HudIconPayload shortcut = this.AbilityShortcutPayload(alden, catalog.AttackAbility);
            HudDropTarget itemSlot = this.OccupiedPassiveTarget(alden, 0);

            // When
            bool canDrop = view.CanDrop(shortcut, itemSlot);
            view.ApplyDrop(shortcut, itemSlot);

            // Then
            Assert.IsFalse(canDrop);
            Assert.AreEqual(focus.Id, party.EnsureCharacter(alden).PassiveOrbAt(0).Template.Id);
            Assert.IsFalse(party.ContainsInInventory(focus));
        }

        private PartyLoadoutView CreateView(GameCatalog catalog, PartyModel party)
        {
            var view = new PartyLoadoutView(new VisualElement(), null, null, null);
            view.Show(catalog, party);
            return view;
        }

        private HudIconPayload InventoryPassivePayload(IItemTemplate passiveOrb)
        {
            return new HudIconPayload(
                HudIconKind.Passive,
                "inventory",
                true,
                null,
                passiveOrb.Name,
                passiveOrb);
        }

        private HudIconPayload EquippedPassivePayload(ICharacterTemplate partyMember, IItemTemplate passiveOrb)
        {
            return new HudIconPayload(
                HudIconKind.Passive,
                "assigned",
                false,
                null,
                passiveOrb.Name,
                passiveOrb,
                null,
                null,
                partyMember);
        }

        private HudIconPayload EquippedSupportPayload(
            ICharacterTemplate partyMember,
            IItemTemplate abilityOrb,
            IItemTemplate supportOrb)
        {
            return new HudIconPayload(
                HudIconKind.SupportOrb,
                "assigned",
                false,
                null,
                supportOrb.Name,
                supportOrb,
                null,
                abilityOrb,
                partyMember);
        }

        private HudIconPayload AbilityShortcutPayload(ICharacterTemplate partyMember, IAbilityTemplate ability)
        {
            return new HudIconPayload(
                HudIconKind.Ability,
                "ability-library",
                false,
                null,
                ability.Name,
                null,
                ability,
                null,
                partyMember);
        }

        private HudDropTarget EmptyPassiveTarget(ICharacterTemplate partyMember, int slotIndex)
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

        private HudDropTarget OccupiedPassiveTarget(ICharacterTemplate partyMember, int slotIndex)
        {
            return new HudDropTarget(
                "passive",
                false,
                partyMember,
                null,
                EquipmentSlot.Weapon,
                false,
                null,
                slotIndex);
        }

        private HudDropTarget OccupiedSupportTarget(ICharacterTemplate partyMember, IItemTemplate abilityOrb, int slotIndex)
        {
            return new HudDropTarget(
                "support-orb",
                false,
                partyMember,
                abilityOrb,
                EquipmentSlot.Weapon,
                false,
                null,
                slotIndex);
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
    }
}
