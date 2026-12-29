using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class CrossCharacterLoadoutMoveTests
    {
        [Test]
        public void GivenLoadoutItemAndEmptyMatchingActionSlotOnAnotherCharacter_WhenDropped_ThenDestinationEquipsItAndSourceActionSlotStaysEmpty()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipArmor(fixture.Alden, fixture.ChainVest);
            PartyLoadoutView view = fixture.CreateView();
            HudIconPayload incoming = fixture.EquippedArmorPayload(fixture.Alden, fixture.ChainVest);
            HudDropTarget destination = fixture.EquipmentTarget(fixture.Nyx, EquipmentSlot.Armor, true);

            // When
            view.ApplyDrop(incoming, destination);

            // Then
            Assert.AreEqual(fixture.ChainVest.Id, fixture.Party.EquippedItem(fixture.Nyx, EquipmentSlot.Armor).Id);
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Alden, EquipmentSlot.Armor));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.ChainVest));
        }

        [Test]
        public void GivenMatchingOccupiedActionSlotsWhoseItemsCanLandLegally_WhenDropped_ThenTheItemsSwap()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipWeapon(fixture.Alden, fixture.WarHammer);
            fixture.EquipWeapon(fixture.Nyx, fixture.IronSword);
            PartyLoadoutView view = fixture.CreateView();

            // When
            view.ApplyDrop(
                fixture.EquippedWeaponPayload(fixture.Alden, fixture.WarHammer),
                fixture.EquipmentTarget(fixture.Nyx, EquipmentSlot.Weapon, false));

            // Then
            Assert.AreEqual(fixture.IronSword.Id, fixture.Party.EquippedItem(fixture.Alden, EquipmentSlot.Weapon).Id);
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Nyx, EquipmentSlot.Weapon).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.IronSword));
        }

        [Test]
        public void GivenCrossCharacterDropThatEitherItemCannotComplete_WhenDropped_ThenBothItemsReturnHome()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipWeapon(fixture.Alden, fixture.WarHammer);
            fixture.EquipArmor(fixture.Nyx, fixture.ChainVest);
            PartyLoadoutView view = fixture.CreateView();
            HudIconPayload incoming = fixture.EquippedWeaponPayload(fixture.Alden, fixture.WarHammer);
            HudDropTarget illegalSlot = fixture.EquipmentTarget(fixture.Nyx, EquipmentSlot.Armor, false);

            // When
            bool canDrop = view.CanDrop(incoming, illegalSlot);
            view.ApplyDrop(incoming, illegalSlot);

            // Then
            Assert.IsFalse(canDrop);
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Alden, EquipmentSlot.Weapon).Id);
            Assert.AreEqual(fixture.ChainVest.Id, fixture.Party.EquippedItem(fixture.Nyx, EquipmentSlot.Armor).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.ChainVest));
        }

        [Test]
        public void GivenAbilityOrbWithLinkedSupportOrbs_WhenMovedToAnotherCharactersEmptyAbilityOrbActionSlot_ThenThoseSupportOrbsStayLinked()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipAbilityOrb(fixture.Alden, fixture.Fireball, 0);
            fixture.LinkSupport(fixture.Alden, fixture.Fireball, fixture.IncreasedArea, 0);
            fixture.LinkSupport(fixture.Alden, fixture.Fireball, fixture.Burning, 2);
            PartyLoadoutView view = fixture.CreateView();

            // When
            view.ApplyDrop(
                fixture.EquippedAbilityOrbPayload(fixture.Alden, fixture.Fireball),
                fixture.EmptyAbilityOrbTarget(fixture.Nyx, 3));

            // Then
            Assert.IsNull(fixture.Party.CharacterOrbs(fixture.Alden).AbilityOrbAt(0));
            Assert.IsNotNull(fixture.Party.CharacterOrbs(fixture.Nyx).AbilityOrbAt(3));
            Assert.AreEqual(fixture.Fireball.Id, fixture.Party.CharacterOrbs(fixture.Nyx).AbilityOrbAt(3).AbilityOrb.Id);
            CollectionAssert.AreEqual(
                new[] { fixture.IncreasedArea.Id, fixture.Burning.Id },
                fixture.LinkedSupportIds(fixture.Fireball));
            Assert.AreEqual(fixture.IncreasedArea.Id, fixture.Party.CharacterOrbs(fixture.Nyx).AbilityOrbAt(3).SupportOrbAt(0).Id);
            Assert.IsNull(fixture.Party.CharacterOrbs(fixture.Nyx).AbilityOrbAt(3).SupportOrbAt(1));
            Assert.AreEqual(fixture.Burning.Id, fixture.Party.CharacterOrbs(fixture.Nyx).AbilityOrbAt(3).SupportOrbAt(2).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Fireball));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.IncreasedArea));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Burning));
        }

        [Test]
        public void GivenWeaponEquipmentAndAnotherCharactersEmptyWeaponActionSlot_WhenDropped_ThenDestinationEquipsItAndSourceWeaponActionSlotIsEmpty()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipWeapon(fixture.Alden, fixture.WarHammer);
            PartyLoadoutView view = fixture.CreateView();

            // When
            view.ApplyDrop(
                fixture.EquippedWeaponPayload(fixture.Alden, fixture.WarHammer),
                fixture.EquipmentTarget(fixture.Nyx, EquipmentSlot.Weapon, true));

            // Then
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Nyx, EquipmentSlot.Weapon).Id);
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Alden, EquipmentSlot.Weapon));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
        }

        [Test]
        public void GivenPassiveOrbAndAnotherCharactersEmptyPassiveOrbActionSlot_WhenDropped_ThenItStaysInThatActionSlotAndEmptyGapsStayEmpty()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipPassive(fixture.Alden, fixture.Focus, 1);
            fixture.EquipPassive(fixture.Nyx, fixture.Vitality, 0);
            PartyLoadoutView view = fixture.CreateView();

            // When
            view.ApplyDrop(
                fixture.EquippedPassivePayload(fixture.Alden, fixture.Focus),
                fixture.EmptyPassiveTarget(fixture.Nyx, 3));

            // Then
            CharacterLoadout source = fixture.Party.EnsureCharacter(fixture.Alden);
            CharacterLoadout destination = fixture.Party.EnsureCharacter(fixture.Nyx);
            Assert.IsNull(source.PassiveOrbAt(0));
            Assert.IsNull(source.PassiveOrbAt(1));
            Assert.IsNull(source.PassiveOrbAt(2));
            Assert.IsNull(source.PassiveOrbAt(3));
            Assert.AreEqual(fixture.Vitality.Id, destination.PassiveOrbAt(0).Template.Id);
            Assert.IsNull(destination.PassiveOrbAt(1));
            Assert.IsNull(destination.PassiveOrbAt(2));
            Assert.AreEqual(fixture.Focus.Id, destination.PassiveOrbAt(3).Template.Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Focus));
        }

        [Test]
        public void GivenAbilityOrbAndAnotherCharactersEmptyAbilityOrbActionSlot_WhenDropped_ThenItStaysInThatActionSlot()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipAbilityOrb(fixture.Alden, fixture.Fireball, 0);
            fixture.EquipAbilityOrb(fixture.Nyx, fixture.FrostNova, 0);
            PartyLoadoutView view = fixture.CreateView();

            // When
            view.ApplyDrop(
                fixture.EquippedAbilityOrbPayload(fixture.Alden, fixture.Fireball),
                fixture.EmptyAbilityOrbTarget(fixture.Nyx, 3));

            // Then
            CharacterLoadout destination = fixture.Party.CharacterOrbs(fixture.Nyx);
            Assert.IsNull(fixture.Party.CharacterOrbs(fixture.Alden).AbilityOrbAt(0));
            Assert.AreEqual(fixture.FrostNova.Id, destination.AbilityOrbAt(0).AbilityOrb.Id);
            Assert.IsNull(destination.AbilityOrbAt(1));
            Assert.IsNull(destination.AbilityOrbAt(2));
            Assert.AreEqual(fixture.Fireball.Id, destination.AbilityOrbAt(3).AbilityOrb.Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Fireball));
        }

        [Test]
        public void GivenLinkedSupportOrbAndAnotherCharactersEmptyCompatibleSupportOrbActionSlot_WhenDropped_ThenItLinksToTheDestinationAbilityOrbInThatActionSlot()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipAbilityOrb(fixture.Alden, fixture.Fireball, 0);
            fixture.LinkSupport(fixture.Alden, fixture.Fireball, fixture.IncreasedArea, 0);
            fixture.EquipAbilityOrb(fixture.Nyx, fixture.FireballCopy(), 0);
            PartyLoadoutView view = fixture.CreateView();

            // When
            view.ApplyDrop(
                fixture.EquippedSupportPayload(fixture.Alden, fixture.Fireball, fixture.IncreasedArea),
                fixture.EmptySupportTarget(fixture.Nyx, fixture.Party.CharacterOrbs(fixture.Nyx).AbilityOrbAt(0).AbilityOrb, 2));

            // Then
            EquippedAbilityOrb source = fixture.Party.CharacterOrbs(fixture.Alden).AbilityOrbAt(0);
            EquippedAbilityOrb destination = fixture.Party.CharacterOrbs(fixture.Nyx).AbilityOrbAt(0);
            Assert.IsNull(source.SupportOrbAt(0));
            Assert.IsNull(destination.SupportOrbAt(0));
            Assert.IsNull(destination.SupportOrbAt(1));
            Assert.AreEqual(fixture.IncreasedArea.Id, destination.SupportOrbAt(2).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.IncreasedArea));
        }

        [Test]
        public void GivenWeaponEquipmentOnTwoCharacters_WhenDroppedOntoTheOccupiedWeaponActionSlot_ThenTheWeaponsSwapAndNeitherEntersTheInventory()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipWeapon(fixture.Alden, fixture.WarHammer);
            fixture.EquipWeapon(fixture.Nyx, fixture.IronSword);
            PartyLoadoutView view = fixture.CreateView();

            // When
            view.ApplyDrop(
                fixture.EquippedWeaponPayload(fixture.Alden, fixture.WarHammer),
                fixture.EquipmentTarget(fixture.Nyx, EquipmentSlot.Weapon, false));

            // Then
            Assert.AreEqual(fixture.IronSword.Id, fixture.Party.EquippedItem(fixture.Alden, EquipmentSlot.Weapon).Id);
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Nyx, EquipmentSlot.Weapon).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.IronSword));
        }

        [Test]
        public void GivenAbilityOrbsWithLinkedSupportOrbsOnTwoCharacters_WhenDroppedOntoTheOccupiedAbilityOrbActionSlot_ThenTheAbilityOrbsSwapAndEachKeepsItsOwnSupportOrbs()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipAbilityOrb(fixture.Alden, fixture.Fireball, 1);
            fixture.LinkSupport(fixture.Alden, fixture.Fireball, fixture.IncreasedArea, 0);
            fixture.EquipAbilityOrb(fixture.Nyx, fixture.FrostNova, 2);
            fixture.LinkSupport(fixture.Nyx, fixture.FrostNova, fixture.Permafrost, 1);
            PartyLoadoutView view = fixture.CreateView();

            // When
            view.ApplyDrop(
                fixture.EquippedAbilityOrbPayload(fixture.Alden, fixture.Fireball),
                fixture.OccupiedAbilityOrbTarget(fixture.Nyx, fixture.FrostNova, 2));

            // Then
            CharacterLoadout alden = fixture.Party.CharacterOrbs(fixture.Alden);
            CharacterLoadout nyx = fixture.Party.CharacterOrbs(fixture.Nyx);
            Assert.IsNull(alden.AbilityOrbAt(0));
            Assert.AreEqual(fixture.FrostNova.Id, alden.AbilityOrbAt(1).AbilityOrb.Id);
            Assert.AreEqual(fixture.Permafrost.Id, alden.AbilityOrbAt(1).SupportOrbAt(1).Id);
            Assert.AreEqual(fixture.Fireball.Id, nyx.AbilityOrbAt(2).AbilityOrb.Id);
            Assert.AreEqual(fixture.IncreasedArea.Id, nyx.AbilityOrbAt(2).SupportOrbAt(0).Id);
            CollectionAssert.AreEqual(new[] { fixture.IncreasedArea.Id }, fixture.LinkedSupportIds(fixture.Fireball));
            CollectionAssert.AreEqual(new[] { fixture.Permafrost.Id }, fixture.LinkedSupportIds(fixture.FrostNova));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Fireball));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.FrostNova));
        }

        [Test]
        public void GivenPassiveOrbsOnTwoCharacters_WhenDroppedOntoTheOccupiedPassiveOrbActionSlot_ThenThePassiveOrbsSwap()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipPassive(fixture.Alden, fixture.Focus, 0);
            fixture.EquipPassive(fixture.Nyx, fixture.Vitality, 2);
            PartyLoadoutView view = fixture.CreateView();

            // When
            view.ApplyDrop(
                fixture.EquippedPassivePayload(fixture.Alden, fixture.Focus),
                fixture.OccupiedPassiveTarget(fixture.Nyx, 2));

            // Then
            Assert.AreEqual(fixture.Vitality.Id, fixture.Party.EnsureCharacter(fixture.Alden).PassiveOrbAt(0).Template.Id);
            Assert.AreEqual(fixture.Focus.Id, fixture.Party.EnsureCharacter(fixture.Nyx).PassiveOrbAt(2).Template.Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Focus));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Vitality));
        }

        [Test]
        public void GivenCompatibleSupportOrbsOnTwoCharacters_WhenDroppedOntoTheOccupiedCompatibleSupportOrbActionSlot_ThenTheSupportOrbsSwap()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipAbilityOrb(fixture.Alden, fixture.Fireball, 0);
            fixture.LinkSupport(fixture.Alden, fixture.Fireball, fixture.IncreasedArea, 0);
            IItemTemplate nyxFireball = fixture.FireballCopy();
            fixture.EquipAbilityOrb(fixture.Nyx, nyxFireball, 0);
            fixture.LinkSupport(fixture.Nyx, nyxFireball, fixture.Burning, 1);
            PartyLoadoutView view = fixture.CreateView();

            // When
            view.ApplyDrop(
                fixture.EquippedSupportPayload(fixture.Alden, fixture.Fireball, fixture.IncreasedArea),
                fixture.OccupiedSupportTarget(fixture.Nyx, nyxFireball, 1));

            // Then
            Assert.AreEqual(fixture.Burning.Id, fixture.Party.CharacterOrbs(fixture.Alden).AbilityOrbAt(0).SupportOrbAt(0).Id);
            Assert.AreEqual(fixture.IncreasedArea.Id, fixture.Party.CharacterOrbs(fixture.Nyx).AbilityOrbAt(0).SupportOrbAt(1).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.IncreasedArea));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Burning));
        }

        [Test]
        public void GivenWeaponEquipment_WhenDroppedOntoAnotherCharactersArmorActionSlot_ThenTheDropCancelsAndTheWeaponStaysOnTheSourceCharacter()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipWeapon(fixture.Alden, fixture.WarHammer);
            PartyLoadoutView view = fixture.CreateView();
            HudIconPayload incoming = fixture.EquippedWeaponPayload(fixture.Alden, fixture.WarHammer);
            HudDropTarget armorSlot = fixture.EquipmentTarget(fixture.Nyx, EquipmentSlot.Armor, true);

            // When
            bool canDrop = view.CanDrop(incoming, armorSlot);
            view.ApplyDrop(incoming, armorSlot);

            // Then
            Assert.IsFalse(canDrop);
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Alden, EquipmentSlot.Weapon).Id);
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Nyx, EquipmentSlot.Armor));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
        }

        [Test]
        public void GivenPassiveOrb_WhenDroppedOntoAnotherCharactersAbilityOrbActionSlot_ThenTheDropCancelsAndBothLoadoutsStayUnchanged()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipPassive(fixture.Alden, fixture.Focus, 0);
            fixture.EquipAbilityOrb(fixture.Nyx, fixture.Fireball, 0);
            PartyLoadoutView view = fixture.CreateView();
            HudIconPayload incoming = fixture.EquippedPassivePayload(fixture.Alden, fixture.Focus);
            HudDropTarget abilitySlot = fixture.OccupiedAbilityOrbTarget(fixture.Nyx, fixture.Fireball, 0);

            // When
            bool canDrop = view.CanDrop(incoming, abilitySlot);
            view.ApplyDrop(incoming, abilitySlot);

            // Then
            Assert.IsFalse(canDrop);
            Assert.AreEqual(fixture.Focus.Id, fixture.Party.EnsureCharacter(fixture.Alden).PassiveOrbAt(0).Template.Id);
            Assert.AreEqual(fixture.Fireball.Id, fixture.Party.CharacterOrbs(fixture.Nyx).AbilityOrbAt(0).AbilityOrb.Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Focus));
        }

        [Test]
        public void GivenSupportOrbThatCannotModifyTheDestinationAbilityOrb_WhenDropped_ThenTheDropCancelsAndBothSupportOrbsReturnHome()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipAbilityOrb(fixture.Alden, fixture.Fireball, 0);
            fixture.LinkSupport(fixture.Alden, fixture.Fireball, fixture.WiderBurst, 0);
            fixture.EquipAbilityOrb(fixture.Nyx, fixture.FrostNova, 0);
            fixture.LinkSupport(fixture.Nyx, fixture.FrostNova, fixture.Permafrost, 0);
            PartyLoadoutView view = fixture.CreateView();
            HudIconPayload incoming = fixture.EquippedSupportPayload(fixture.Alden, fixture.Fireball, fixture.WiderBurst);
            HudDropTarget destination = fixture.EmptySupportTarget(fixture.Nyx, fixture.FrostNova, 1);

            // When
            bool canDrop = view.CanDrop(incoming, destination);
            view.ApplyDrop(incoming, destination);

            // Then
            Assert.IsFalse(canDrop);
            Assert.AreEqual(fixture.WiderBurst.Id, fixture.Party.CharacterOrbs(fixture.Alden).AbilityOrbAt(0).SupportOrbAt(0).Id);
            Assert.AreEqual(fixture.Permafrost.Id, fixture.Party.CharacterOrbs(fixture.Nyx).AbilityOrbAt(0).SupportOrbAt(0).Id);
            Assert.IsNull(fixture.Party.CharacterOrbs(fixture.Nyx).AbilityOrbAt(0).SupportOrbAt(1));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WiderBurst));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Permafrost));
        }

        [Test]
        public void GivenOccupiedSupportOrbSwapWhereEitherSupportOrbCannotModifyTheAbilityOrb_WhenDropped_ThenBothSupportOrbsReturnHome()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipAbilityOrb(fixture.Alden, fixture.Fireball, 0);
            fixture.LinkSupport(fixture.Alden, fixture.Fireball, fixture.WiderBurst, 0);
            fixture.EquipAbilityOrb(fixture.Nyx, fixture.FrostNova, 0);
            fixture.LinkSupport(fixture.Nyx, fixture.FrostNova, fixture.Permafrost, 0);
            PartyLoadoutView view = fixture.CreateView();
            HudIconPayload incoming = fixture.EquippedSupportPayload(fixture.Alden, fixture.Fireball, fixture.WiderBurst);
            HudDropTarget occupiedSlot = fixture.OccupiedSupportTarget(fixture.Nyx, fixture.FrostNova, 0);

            // When
            bool canDrop = view.CanDrop(incoming, occupiedSlot);
            view.ApplyDrop(incoming, occupiedSlot);

            // Then
            Assert.IsFalse(canDrop);
            Assert.AreEqual(fixture.WiderBurst.Id, fixture.Party.CharacterOrbs(fixture.Alden).AbilityOrbAt(0).SupportOrbAt(0).Id);
            Assert.AreEqual(fixture.Permafrost.Id, fixture.Party.CharacterOrbs(fixture.Nyx).AbilityOrbAt(0).SupportOrbAt(0).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WiderBurst));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Permafrost));
        }

        [Test]
        public void GivenAbilityOrbAlreadyEquippedOnTheDestinationCharacter_WhenDroppedOntoAnEmptyAbilityOrbActionSlot_ThenTheDropCancelsAndTheIncomingAbilityOrbStaysOnTheSourceCharacter()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipAbilityOrb(fixture.Alden, fixture.Fireball, 0);
            IItemTemplate duplicate = fixture.FireballCopy();
            fixture.EquipAbilityOrb(fixture.Nyx, duplicate, 1);
            PartyLoadoutView view = fixture.CreateView();
            HudIconPayload incoming = fixture.EquippedAbilityOrbPayload(fixture.Alden, fixture.Fireball);
            HudDropTarget emptySlot = fixture.EmptyAbilityOrbTarget(fixture.Nyx, 3);

            // When
            bool canDrop = view.CanDrop(incoming, emptySlot);
            view.ApplyDrop(incoming, emptySlot);

            // Then
            Assert.IsFalse(canDrop);
            Assert.AreEqual(fixture.Fireball.Id, fixture.Party.CharacterOrbs(fixture.Alden).AbilityOrbAt(0).AbilityOrb.Id);
            Assert.AreEqual(duplicate.Id, fixture.Party.CharacterOrbs(fixture.Nyx).AbilityOrbAt(1).AbilityOrb.Id);
            Assert.IsNull(fixture.Party.CharacterOrbs(fixture.Nyx).AbilityOrbAt(3));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Fireball));
        }

        [Test]
        public void GivenTwoCopiesOfTheSameAbilityOrbOnTwoCharacters_WhenDroppedOntoTheOccupiedAbilityOrbActionSlot_ThenTheAbilityOrbsSwap()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipAbilityOrb(fixture.Alden, fixture.Fireball, 0);
            fixture.Party.TryAddItem(fixture.FireballCopy());
            Assert.IsTrue(fixture.Party.TryEquipAbilityOrbAt(fixture.Nyx, fixture.FireballCopy(), 1).IsCompatible);
            PartyLoadoutView view = fixture.CreateView();

            // When
            view.ApplyDrop(
                fixture.EquippedAbilityOrbPayload(fixture.Alden, fixture.Fireball),
                fixture.OccupiedAbilityOrbTarget(fixture.Nyx, fixture.FireballCopy(), 1));

            // Then
            Assert.AreEqual(fixture.Fireball.Id, fixture.Party.CharacterOrbs(fixture.Alden).AbilityOrbAt(0).AbilityOrb.Id);
            Assert.IsNull(fixture.Party.CharacterOrbs(fixture.Alden).AbilityOrbAt(1));
            Assert.IsNull(fixture.Party.CharacterOrbs(fixture.Nyx).AbilityOrbAt(0));
            Assert.AreEqual(fixture.Fireball.Id, fixture.Party.CharacterOrbs(fixture.Nyx).AbilityOrbAt(1).AbilityOrb.Id);
        }

        [Test]
        public void GivenDestinationCharacterAlreadyHasAPassiveOrbCopy_WhenASecondCopyIsDroppedOnAnEmptyPassiveActionSlot_ThenThatCharacterEquipsBothCopies()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipPassive(fixture.Alden, fixture.Vitality, 0);
            fixture.Party.TryAddItem(fixture.Vitality);
            Assert.IsTrue(fixture.Party.TryEquipPassiveOrbAt(fixture.Nyx, fixture.Vitality, 1).IsCompatible);
            fixture.Party.TryAddItem(fixture.Vitality);
            Assert.IsTrue(fixture.Party.TryEquipPassiveOrbAt(fixture.Alden, fixture.Vitality, 2).IsCompatible);
            PartyLoadoutView view = fixture.CreateView();

            // When
            bool canDrop = view.CanDrop(
                fixture.EquippedPassivePayload(fixture.Alden, fixture.Vitality),
                fixture.EmptyPassiveTarget(fixture.Nyx, 0));
            view.ApplyDrop(
                fixture.EquippedPassivePayload(fixture.Alden, fixture.Vitality),
                fixture.EmptyPassiveTarget(fixture.Nyx, 0));

            // Then
            Assert.IsTrue(canDrop);
            Assert.AreEqual(fixture.Vitality.Id, fixture.Party.EnsureCharacter(fixture.Nyx).PassiveOrbAt(0).Template.Id);
            Assert.AreEqual(fixture.Vitality.Id, fixture.Party.EnsureCharacter(fixture.Nyx).PassiveOrbAt(1).Template.Id);
        }

        [Test]
        public void GivenCombatEncounterInProgress_WhenDroppingALoadoutItemOntoAnotherCharactersMatchingActionSlot_ThenTheItemStaysOnTheSourceCharacter()
        {
            // Given
            CrossCharacterCombatFixture fixture = CrossCharacterCombatFixture.StartSkirmish();
            IItemTemplate equipped = fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon);
            Assert.IsNotNull(equipped);
            HudIconPayload incoming = fixture.EquippedWeaponPayload(equipped);
            HudDropTarget destination = fixture.EquipmentTarget(fixture.Nyx, EquipmentSlot.Weapon, true);

            // When
            bool canDrop = fixture.View.CanDrop(incoming, destination);
            fixture.View.ApplyDrop(incoming, destination);

            // Then
            Assert.IsFalse(canDrop);
            Assert.AreEqual(equipped.Id, fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon).Id);
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Nyx, EquipmentSlot.Weapon));
        }

        [Test]
        public void GivenSkirmishVictoryThatDoesNotCompleteTheQuest_WhenDroppingALoadoutItemOntoAnotherCharactersEmptyMatchingActionSlot_ThenThatCharacterEquipsIt()
        {
            // Given
            CrossCharacterCombatFixture fixture = CrossCharacterCombatFixture.StartSkirmish();
            IItemTemplate equipped = fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon);
            Assert.IsNotNull(equipped);
            fixture.Session.CompleteCombatEncounter(true);
            Assert.IsTrue(fixture.Session.IsAwaitingOutfit);
            Assert.IsFalse(fixture.Session.Adventure.Quest.IsCompleted);
            fixture.View.Show(fixture.Catalog, fixture.Party, fixture.Session);

            // When
            fixture.View.ApplyDrop(
                fixture.EquippedWeaponPayload(equipped),
                fixture.EquipmentTarget(fixture.Nyx, EquipmentSlot.Weapon, true));

            // Then
            Assert.AreEqual(equipped.Id, fixture.Party.EquippedItem(fixture.Nyx, EquipmentSlot.Weapon).Id);
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon));
            Assert.IsFalse(fixture.Party.ContainsInInventory(equipped));
        }

        [Test]
        public void GivenLoadoutItemPickedUpFromOneCharacter_WhenCanDropIsAskedAboutAnotherCharactersEmptyMatchingActionSlot_ThenTheDropIsLegal()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipWeapon(fixture.Alden, fixture.WarHammer);
            PartyLoadoutView view = fixture.CreateView();

            // When
            bool canDrop = view.CanDrop(
                fixture.EquippedWeaponPayload(fixture.Alden, fixture.WarHammer),
                fixture.EquipmentTarget(fixture.Nyx, EquipmentSlot.Weapon, true));

            // Then
            Assert.IsTrue(canDrop);
        }

        [Test]
        public void GivenLoadoutItemPickedUpFromOneCharacter_WhenCanDropIsAskedAboutAnotherCharactersIllegalActionSlot_ThenTheDropIsIllegal()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipPassive(fixture.Alden, fixture.Focus, 0);
            PartyLoadoutView view = fixture.CreateView();

            // When
            bool canDrop = view.CanDrop(
                fixture.EquippedPassivePayload(fixture.Alden, fixture.Focus),
                fixture.EmptyAbilityOrbTarget(fixture.Nyx, 0));

            // Then
            Assert.IsFalse(canDrop);
        }

        [Test]
        public void GivenLoadoutItemDragFromTheSelectedCharacter_WhenAnotherPartyMemberIsSelected_ThenThatCharactersLoadoutActionSlotsBecomeDropDestinationsAndTheDragStaysActive()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipWeapon(fixture.Alden, fixture.WarHammer);
            CrossCharacterDragFixture drag = fixture.CreateDragFixture();
            drag.PickUp(fixture.EquippedWeaponPayload(fixture.Alden, fixture.WarHammer));

            // When
            drag.View.SelectPartyMember(fixture.Nyx);

            // Then
            Assert.IsTrue(drag.Host.HasActiveDrag);
            Assert.AreEqual(fixture.Nyx.Id, drag.View.SelectedPartyMember.Id);
            HudDropTarget destinationWeapon = drag.FindEquipmentTarget(EquipmentSlot.Weapon);
            Assert.IsNotNull(destinationWeapon);
            Assert.AreEqual(fixture.Nyx.Id, destinationWeapon.PartyMember.Id);
            Assert.IsTrue(drag.View.CanDrop(
                fixture.EquippedWeaponPayload(fixture.Alden, fixture.WarHammer),
                destinationWeapon));
        }

        [Test]
        public void GivenAbilityOrbEquippedOnOneCharacter_WhenMovedToAnotherCharacter_ThenAbilityLibrariesFollowTheMovedAbilityOrbInActionSlotOrder()
        {
            // Given
            CrossCharacterLoadoutFixture fixture = CrossCharacterLoadoutFixture.CreateEmptyParty();
            fixture.EquipAbilityOrb(fixture.Alden, fixture.Fireball, 0);
            fixture.EquipAbilityOrb(fixture.Nyx, fixture.FrostNova, 0);
            PartyLoadoutView view = fixture.CreateView();

            // When
            view.ApplyDrop(
                fixture.EquippedAbilityOrbPayload(fixture.Alden, fixture.Fireball),
                fixture.EmptyAbilityOrbTarget(fixture.Nyx, 3));

            // Then
            EvaluatedLoadout source = fixture.Party.Evaluate(fixture.Alden);
            EvaluatedLoadout destination = fixture.Party.Evaluate(fixture.Nyx);
            Assert.AreEqual(2, source.Abilities.Count);
            Assert.AreEqual(fixture.Catalog.AttackAbility.Id, source.Abilities[0].Runtime.Template.Id);
            Assert.AreEqual(fixture.Catalog.DefendAbility.Id, source.Abilities[1].Runtime.Template.Id);
            Assert.AreEqual(4, destination.Abilities.Count);
            Assert.AreEqual(fixture.Catalog.AttackAbility.Id, destination.Abilities[0].Runtime.Template.Id);
            Assert.AreEqual(fixture.Catalog.DefendAbility.Id, destination.Abilities[1].Runtime.Template.Id);
            Assert.AreEqual(fixture.FrostNova.GrantedAbility.Id, destination.Abilities[2].Runtime.Template.Id);
            Assert.AreEqual(fixture.Fireball.GrantedAbility.Id, destination.Abilities[3].Runtime.Template.Id);
        }

        private sealed class CrossCharacterLoadoutFixture
        {
            private CrossCharacterLoadoutFixture(GameCatalog catalog, PartyModel party)
            {
                this.Catalog = catalog;
                this.Party = party;
                this.Alden = CatalogFind.Character(catalog, "alden");
                this.Nyx = CatalogFind.Character(catalog, "nyx");
                this.WarHammer = CatalogFind.Item(catalog, "war_hammer");
                this.IronSword = CatalogFind.Item(catalog, "iron_sword");
                this.ChainVest = CatalogFind.Item(catalog, "chain_vest");
                this.Focus = CatalogFind.Item(catalog, "passive_focus");
                this.Vitality = CatalogFind.Item(catalog, "passive_vitality");
                this.Fireball = CatalogFind.Item(catalog, "orb_fireball");
                this.FrostNova = CatalogFind.Item(catalog, "orb_frost_nova");
                this.IncreasedArea = CatalogFind.Item(catalog, "support_increased_area");
                this.Burning = CatalogFind.Item(catalog, "support_burning");
                this.WiderBurst = CatalogFind.Item(catalog, "support_fireball_meteor_heart");
                this.Permafrost = CatalogFind.Item(catalog, "support_frost_nova_permafrost");
            }

            public GameCatalog Catalog { get; }

            public PartyModel Party { get; }

            public ICharacterTemplate Alden { get; }

            public ICharacterTemplate Nyx { get; }

            public IItemTemplate WarHammer { get; }

            public IItemTemplate IronSword { get; }

            public IItemTemplate ChainVest { get; }

            public IItemTemplate Focus { get; }

            public IItemTemplate Vitality { get; }

            public IItemTemplate Fireball { get; }

            public IItemTemplate FrostNova { get; }

            public IItemTemplate IncreasedArea { get; }

            public IItemTemplate Burning { get; }

            public IItemTemplate WiderBurst { get; }

            public IItemTemplate Permafrost { get; }

            public static CrossCharacterLoadoutFixture CreateEmptyParty()
            {
                var catalog = new GameCatalog();
                return new CrossCharacterLoadoutFixture(catalog, PartyModel.CreateStartingParty(catalog));
            }

            public IItemTemplate FireballCopy()
            {
                return CatalogFind.Item(this.Catalog, "orb_fireball");
            }

            public void EquipWeapon(ICharacterTemplate partyMember, IItemTemplate weapon)
            {
                this.Party.TryAddItem(weapon);
                Assert.IsTrue(this.Party.TryEquip(partyMember, weapon).IsCompatible);
            }

            public void EquipArmor(ICharacterTemplate partyMember, IItemTemplate armor)
            {
                this.Party.TryAddItem(armor);
                Assert.IsTrue(this.Party.TryEquip(partyMember, armor).IsCompatible);
            }

            public void EquipPassive(ICharacterTemplate partyMember, IItemTemplate passiveOrb, int slotIndex)
            {
                this.Party.TryAddItem(passiveOrb);
                Assert.IsTrue(this.Party.TryEquipPassiveOrbAt(partyMember, passiveOrb, slotIndex).IsCompatible);
            }

            public void EquipAbilityOrb(ICharacterTemplate partyMember, IItemTemplate abilityOrb, int slotIndex)
            {
                this.Party.TryAddItem(abilityOrb);
                Assert.IsTrue(this.Party.TryEquipAbilityOrbAt(partyMember, abilityOrb, slotIndex).IsCompatible);
            }

            public void LinkSupport(
                ICharacterTemplate partyMember,
                IItemTemplate abilityOrb,
                IItemTemplate supportOrb,
                int slotIndex)
            {
                this.Party.TryAddItem(supportOrb);
                Assert.IsTrue(this.Party.TryLinkSupportAt(partyMember, abilityOrb, supportOrb, slotIndex).IsCompatible);
            }

            public PartyLoadoutView CreateView()
            {
                var view = new PartyLoadoutView(new VisualElement(), null, null, null);
                view.Show(this.Catalog, this.Party);
                return view;
            }

            public CrossCharacterDragFixture CreateDragFixture()
            {
                return CrossCharacterDragFixture.Create(this.Catalog, this.Party);
            }

            public HudIconPayload EquippedWeaponPayload(ICharacterTemplate partyMember, IItemTemplate weapon)
            {
                return new HudIconPayload(
                    HudIconKind.Equipment,
                    EquipmentSlot.Weapon.ToString(),
                    false,
                    null,
                    weapon.Name,
                    weapon,
                    null,
                    null,
                    partyMember);
            }

            public HudIconPayload EquippedArmorPayload(ICharacterTemplate partyMember, IItemTemplate armor)
            {
                return new HudIconPayload(
                    HudIconKind.Equipment,
                    EquipmentSlot.Armor.ToString(),
                    false,
                    null,
                    armor.Name,
                    armor,
                    null,
                    null,
                    partyMember);
            }

            public HudIconPayload EquippedPassivePayload(ICharacterTemplate partyMember, IItemTemplate passiveOrb)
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

            public HudIconPayload EquippedAbilityOrbPayload(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
            {
                return new HudIconPayload(
                    HudIconKind.AbilityOrb,
                    "assigned",
                    false,
                    null,
                    abilityOrb.Name,
                    abilityOrb,
                    null,
                    null,
                    partyMember);
            }

            public HudIconPayload EquippedSupportPayload(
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

            public HudDropTarget EquipmentTarget(ICharacterTemplate partyMember, EquipmentSlot slot, bool empty)
            {
                return new HudDropTarget("equipment", empty, partyMember, null, slot);
            }

            public HudDropTarget EmptyPassiveTarget(ICharacterTemplate partyMember, int slotIndex)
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

            public HudDropTarget OccupiedPassiveTarget(ICharacterTemplate partyMember, int slotIndex)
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

            public HudDropTarget EmptyAbilityOrbTarget(ICharacterTemplate partyMember, int slotIndex)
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

            public HudDropTarget OccupiedAbilityOrbTarget(
                ICharacterTemplate partyMember,
                IItemTemplate occupant,
                int slotIndex)
            {
                return new HudDropTarget(
                    "ability-orb",
                    false,
                    partyMember,
                    occupant,
                    EquipmentSlot.Weapon,
                    false,
                    null,
                    slotIndex);
            }

            public HudDropTarget EmptySupportTarget(
                ICharacterTemplate partyMember,
                IItemTemplate abilityOrb,
                int slotIndex)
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

            public HudDropTarget OccupiedSupportTarget(
                ICharacterTemplate partyMember,
                IItemTemplate abilityOrb,
                int slotIndex)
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

            public string[] LinkedSupportIds(IItemTemplate abilityOrb)
            {
                var ids = new List<string>();
                foreach (IItemTemplate support in this.Party.LinkedSupportOrbs(abilityOrb))
                {
                    ids.Add(support.Id);
                }

                return ids.ToArray();
            }
        }

        private sealed class CrossCharacterDragFixture
        {
            private CrossCharacterDragFixture(
                PartyLoadoutView view,
                HudInteractionHost host,
                VisualElement root)
            {
                this.View = view;
                this.Host = host;
                this.Root = root;
            }

            public PartyLoadoutView View { get; }

            public HudInteractionHost Host { get; }

            public VisualElement Root { get; }

            public static CrossCharacterDragFixture Create(GameCatalog catalog, PartyModel party)
            {
                var overlay = new VisualElement();
                overlay.Add(new VisualElement { name = "hud-tooltip" });
                overlay.Q("hud-tooltip").Add(new Label { name = "hud-tooltip-body" });
                overlay.Add(new VisualElement { name = "hud-context-menu" });
                overlay.Add(new VisualElement { name = "hud-drag-layer" });

                var root = new VisualElement();
                root.Add(new VisualElement { name = "build-partyMember-row" });
                root.Add(new VisualElement { name = "build-portrait" });
                root.Add(new Label { name = "build-partyMember-name" });
                root.Add(new Label { name = "build-partyMember-class" });
                root.Add(new VisualElement { name = "build-partyMember-roles" });
                root.Add(new VisualElement { name = "build-resource-bars" });
                root.Add(new VisualElement { name = "build-stat-row" });
                root.Add(new VisualElement { name = "build-equipment-slots" });
                root.Add(new VisualElement { name = "build-ability-orb-slots" });
                root.Add(new VisualElement { name = "build-passive-slots" });
                root.Add(new VisualElement { name = "build-ability-slots" });
                root.Add(new ScrollView { name = "build-inventory" });
                root.Add(new VisualElement { name = "build-inventory-column" });
                root.Add(new ScrollView { name = "build-stash" });
                root.Add(new VisualElement { name = "build-stash-column" });
                root.Add(new Label { name = "build-feedback" });

                var host = new HudInteractionHost(overlay);
                var view = new PartyLoadoutView(root, null, host, null);
                view.Show(catalog, party);
                return new CrossCharacterDragFixture(view, host, root);
            }

            public void PickUp(HudIconPayload payload)
            {
                var method = typeof(HudInteractionHost).GetMethod(
                    "OnDragStarted",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(method);
                method.Invoke(this.Host, new object[] { payload, Vector2.zero });
            }

            public HudDropTarget FindEquipmentTarget(EquipmentSlot slot)
            {
                VisualElement equipmentSlots = this.Root.Q("build-equipment-slots");
                if (equipmentSlots == null)
                {
                    return null;
                }

                var tiles = equipmentSlots.Query(className: "icon-slot").ToList();
                for (int i = 0; i < tiles.Count; i++)
                {
                    HudDropTarget target = tiles[i].userData as HudDropTarget;
                    if (target != null && target.Kind == "equipment" && target.Slot == slot)
                    {
                        return target;
                    }
                }

                return null;
            }
        }

        private sealed class CrossCharacterCombatFixture
        {
            private CrossCharacterCombatFixture(
                GameCatalog catalog,
                GameSession session,
                PartyLoadoutView view,
                ICharacterTemplate rowan,
                ICharacterTemplate nyx)
            {
                this.Catalog = catalog;
                this.Session = session;
                this.View = view;
                this.Rowan = rowan;
                this.Nyx = nyx;
            }

            public GameCatalog Catalog { get; }

            public GameSession Session { get; }

            public PartyLoadoutView View { get; }

            public ICharacterTemplate Rowan { get; }

            public ICharacterTemplate Nyx { get; }

            public PartyModel Party => this.Session.Party;

            public static CrossCharacterCombatFixture StartSkirmish()
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                GameSessionPartyFixture.ClearLoadoutsToStash(session);
                ICharacterTemplate rowan = GameSessionPartyFixture.MemberAt(session.Party, 0);
                ICharacterTemplate nyx = GameSessionPartyFixture.MemberAt(session.Party, 1);
                IItemTemplate hammer = CatalogFind.Item(catalog, "war_hammer");
                Assert.IsTrue(session.TryTakeFromStash(hammer).IsCompatible);
                Assert.IsTrue(session.Party.TryEquip(rowan, hammer).IsCompatible);
                session.Embark();
                session.ChooseDoor(FirstSkirmishDoor(session));
                Assert.IsTrue(session.IsCombatEncounterInProgress);
                var view = new PartyLoadoutView(new VisualElement(), null, null, null);
                view.Show(catalog, session.Party, session);
                return new CrossCharacterCombatFixture(catalog, session, view, rowan, nyx);
            }

            public HudIconPayload EquippedWeaponPayload(IItemTemplate weapon)
            {
                return new HudIconPayload(
                    HudIconKind.Equipment,
                    EquipmentSlot.Weapon.ToString(),
                    false,
                    null,
                    weapon.Name,
                    weapon,
                    null,
                    null,
                    this.Rowan);
            }

            public HudDropTarget EquipmentTarget(ICharacterTemplate partyMember, EquipmentSlot slot, bool empty)
            {
                return new HudDropTarget("equipment", empty, partyMember, null, slot);
            }

            private static int FirstSkirmishDoor(GameSession session)
            {
                for (int i = 0; i < session.Adventure.Doors.Count; i++)
                {
                    if (session.Adventure.Doors[i].Kind == AdventureStopKind.Skirmish)
                    {
                        return i;
                    }
                }

                Assert.Fail("The Outset did not offer a Skirmish.");
                return 0;
            }
        }
    }
}
