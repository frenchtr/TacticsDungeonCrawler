using NUnit.Framework;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.ActionSlots;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tactics.Tests.EditMode.ActionSlots
{
    public class ActionSlotPickupHighlightTests
    {
        [Test]
        public void GivenPickableActionButton_WhenPickedUp_ThenLegalActionSlotsLightUp()
        {
            // Given
            PickupHighlightFixture fixture = PickupHighlightFixture.Create();

            // When
            fixture.PickUp();

            // Then
            Assert.IsTrue(fixture.LegalSlot.ClassListContains("drop-valid"));
            Assert.IsFalse(fixture.LegalSlot.ClassListContains("drop-invalid"));
        }

        [Test]
        public void GivenPickableActionButtonPickup_WhenIllegalActionSlotsAreShown_ThenThoseActionSlotsAreDimmed()
        {
            // Given
            PickupHighlightFixture fixture = PickupHighlightFixture.Create();

            // When
            fixture.PickUp();

            // Then
            Assert.IsTrue(fixture.IllegalSlot.ClassListContains("drop-invalid"));
            Assert.IsFalse(fixture.IllegalSlot.ClassListContains("drop-valid"));
        }

        [Test]
        public void GivenLockedActionSlot_WhenActionButtonIsDragged_ThenLockedActionSlotDims()
        {
            // Given
            PickupHighlightFixture fixture = PickupHighlightFixture.Create();

            // When
            fixture.PickUp();

            // Then
            Assert.IsTrue(fixture.LockedSlot.ClassListContains("drop-invalid"));
            Assert.IsTrue(fixture.LockedSlot.ClassListContains("locked"));
            Assert.IsFalse(fixture.LockedSlot.ClassListContains("drop-valid"));
        }

        [Test]
        public void GivenDragInProgress_WhenCancelled_ThenActionSlotsReturnToNormalLook()
        {
            // Given
            PickupHighlightFixture fixture = PickupHighlightFixture.Create();
            fixture.PickUp();

            // When
            fixture.CancelDrag();

            // Then
            Assert.IsFalse(fixture.LegalSlot.ClassListContains("drop-valid"));
            Assert.IsFalse(fixture.LegalSlot.ClassListContains("drop-invalid"));
            Assert.IsFalse(fixture.IllegalSlot.ClassListContains("drop-valid"));
            Assert.IsFalse(fixture.IllegalSlot.ClassListContains("drop-invalid"));
            Assert.IsFalse(fixture.LockedSlot.ClassListContains("drop-valid"));
            Assert.IsFalse(fixture.LockedSlot.ClassListContains("drop-invalid"));
            Assert.IsTrue(fixture.LockedSlot.ClassListContains("locked"));
        }

        private sealed class PickupHighlightFixture
        {
            private readonly HudInteractionHost host;
            private readonly HudIconPayload payload;

            private PickupHighlightFixture(
                HudInteractionHost host,
                HudIconPayload payload,
                VisualElement legalSlot,
                VisualElement illegalSlot,
                VisualElement lockedSlot)
            {
                this.host = host;
                this.payload = payload;
                this.LegalSlot = legalSlot;
                this.IllegalSlot = illegalSlot;
                this.LockedSlot = lockedSlot;
            }

            public VisualElement LegalSlot { get; }

            public VisualElement IllegalSlot { get; }

            public VisualElement LockedSlot { get; }

            public static PickupHighlightFixture Create()
            {
                var overlay = new VisualElement();
                overlay.Add(new VisualElement { name = "hud-tooltip" });
                overlay.Q("hud-tooltip").Add(new Label { name = "hud-tooltip-body" });
                overlay.Add(new VisualElement { name = "hud-context-menu" });
                overlay.Add(new VisualElement { name = "hud-drag-layer" });

                var host = new HudInteractionHost(overlay);
                host.BeginSurface(new PickupHighlightSurface());

                var legalSlot = CreateActionSlot();
                var illegalSlot = CreateActionSlot();
                var lockedSlot = CreateActionSlot();
                host.RegisterDropTarget(
                    legalSlot,
                    new HudDropTarget(
                        "inventory",
                        true,
                        null,
                        null,
                        EquipmentSlot.Weapon,
                        false,
                        ActionButtonKinds.ItemKinds));
                host.RegisterDropTarget(
                    illegalSlot,
                    new HudDropTarget(
                        "ability-library",
                        false,
                        null,
                        null,
                        EquipmentSlot.Weapon,
                        false,
                        ActionButtonKinds.AbilityOnly));
                host.RegisterDropTarget(
                    lockedSlot,
                    new HudDropTarget(
                        "equipment",
                        true,
                        null,
                        null,
                        EquipmentSlot.Weapon,
                        true,
                        ActionButtonKinds.EquipmentOnly));

                var payload = new HudIconPayload(
                    HudIconKind.Equipment,
                    "stash",
                    true,
                    null,
                    "Iron Sword");
                return new PickupHighlightFixture(host, payload, legalSlot, illegalSlot, lockedSlot);
            }

            public void PickUp()
            {
                Invoke(this.host, "OnDragStarted", this.payload, Vector2.zero);
            }

            public void CancelDrag()
            {
                Invoke(this.host, "OnDragCancelled");
            }

            private static VisualElement CreateActionSlot()
            {
                var slot = new VisualElement();
                slot.AddToClassList("icon-slot");
                return slot;
            }

            private static void Invoke(HudInteractionHost host, string methodName, params object[] args)
            {
                var method = typeof(HudInteractionHost).GetMethod(
                    methodName,
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(method);
                method.Invoke(host, args);
            }
        }

        private sealed class PickupHighlightSurface : IHudIconSurface
        {
            public string TooltipFor(HudIconPayload payload)
            {
                return payload != null ? payload.Caption : "";
            }

            public void PerformDefault(HudIconPayload payload)
            {
            }

            public System.Collections.Generic.IReadOnlyList<HudMenuAction> MenuFor(HudIconPayload payload)
            {
                return System.Array.Empty<HudMenuAction>();
            }

            public bool CanDrop(HudIconPayload payload, HudDropTarget target)
            {
                return ActionButtonControls.CanDrop(payload, target);
            }

            public void ApplyDrop(HudIconPayload payload, HudDropTarget target)
            {
            }

            public Sprite GhostSprite(HudIconPayload payload)
            {
                return null;
            }

            public string GhostLabel(HudIconPayload payload)
            {
                return payload != null ? payload.Caption : "";
            }
        }
    }
}
