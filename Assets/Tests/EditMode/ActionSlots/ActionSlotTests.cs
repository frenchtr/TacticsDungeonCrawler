using NUnit.Framework;
using Tactics.Runtime.Domain.ActionSlots;

namespace Tactics.Tests.EditMode.ActionSlots
{
    public class ActionSlotTests
    {
        [Test]
        public void GivenUnlockedActionSlot_WhenPickedUp_ThenPickupIsAllowed()
        {
            // Given
            var slot = new ActionSlot(new[] { ActionButtonKind.Equipment });

            // When
            bool canPickUp = slot.CanPickUp();

            // Then
            Assert.IsTrue(canPickUp);
        }

        [Test]
        public void GivenLockedActionSlot_WhenPickedUpOrDroppedOn_ThenTheActionButtonStaysInPlace()
        {
            // Given
            var slot = new ActionSlot(new[] { ActionButtonKind.Equipment });
            slot.Lock();

            // When
            bool canPickUp = slot.CanPickUp();
            bool canDrop = slot.CanDrop(ActionButtonKind.Equipment);
            bool canAutoPlace = slot.CanAutoPlace(ActionButtonKind.Equipment);

            // Then
            Assert.IsFalse(canPickUp);
            Assert.IsFalse(canDrop);
            Assert.IsFalse(canAutoPlace);
        }

        [Test]
        public void GivenLockedContainer_WhenActionSlotIsUsed_ThenPickupDropAndAutoPlaceAreRejected()
        {
            // Given
            var container = new Container("Loadout");
            var slot = new ActionSlot(new[] { ActionButtonKind.AbilityOrb }, container);
            container.Lock();

            // When
            bool canPickUp = slot.CanPickUp();
            bool canDrop = slot.CanDrop(ActionButtonKind.AbilityOrb);
            bool canSwap = ActionSlot.CanSwap(slot, ActionButtonKind.AbilityOrb, new ActionSlot(new[] { ActionButtonKind.AbilityOrb }), ActionButtonKind.AbilityOrb);

            // Then
            Assert.IsTrue(slot.IsLocked);
            Assert.IsFalse(canPickUp);
            Assert.IsFalse(canDrop);
            Assert.IsFalse(canSwap);
        }

        [Test]
        public void GivenActionSlotThatDoesNotAcceptThatActionButtonKind_WhenDroppedOnto_ThenTheDropIsRejected()
        {
            // Given
            var slot = new ActionSlot(new[] { ActionButtonKind.Equipment });

            // When
            bool acceptsAbility = slot.Accepts(ActionButtonKind.Ability);
            bool canDropAbility = slot.CanDrop(ActionButtonKind.Ability);
            bool canDropEquipment = slot.CanDrop(ActionButtonKind.Equipment);

            // Then
            Assert.IsFalse(acceptsAbility);
            Assert.IsFalse(canDropAbility);
            Assert.IsTrue(canDropEquipment);
        }

        [Test]
        public void GivenTwoUnlockedLegalActionSlots_WhenSwapped_ThenTheSwapIsAllowed()
        {
            // Given
            var source = new ActionSlot(new[] { ActionButtonKind.Consumable });
            var destination = new ActionSlot(new[] { ActionButtonKind.Consumable });

            // When
            bool canSwap = ActionSlot.CanSwap(
                source,
                ActionButtonKind.Consumable,
                destination,
                ActionButtonKind.Consumable);

            // Then
            Assert.IsTrue(canSwap);
        }
    }
}
