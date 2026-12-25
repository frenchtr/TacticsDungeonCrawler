using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.ActionSlots;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tactics.Tests.EditMode.ActionSlots
{
    public class ActionButtonControlTests
    {
        [Test]
        public void GivenUnlockedActionButton_WhenLeftClicked_ThenDefaultActionRuns()
        {
            // Given
            var surface = new RecordingSurface();
            var host = CreateHost(surface);
            var tile = new VisualElement();
            var payload = CreatePayload(false);
            host.BindIcon(tile, payload, true);

            // When
            InvokeClick(host, payload);

            // Then
            Assert.AreEqual(1, surface.DefaultCount);
            Assert.AreSame(payload, surface.LastDefaultPayload);
        }

        [Test]
        public void GivenActionButton_WhenRightClicked_ThenContextMenuOfLegalActionsOpens()
        {
            // Given
            var surface = new RecordingSurface();
            surface.Menu.Add(new HudMenuAction("Take", () => { }));
            var overlay = CreateOverlay();
            var host = new HudInteractionHost(overlay);
            host.BeginSurface(surface);
            var tile = new VisualElement();
            var payload = CreatePayload(false);
            host.BindIcon(tile, payload, true);
            overlay.Add(tile);

            // When
            var actions = surface.MenuFor(payload);
            var context = overlay.Q("hud-context-menu");
            InvokeContext(host, payload);

            // Then
            Assert.AreEqual(1, actions.Count);
            Assert.AreEqual("Take", actions[0].Label);
            Assert.IsTrue(context.ClassListContains("visible"));
            Assert.AreEqual(1, context.childCount);
        }

        [Test]
        public void GivenLockedActionButton_WhenPickupOrDropIsAttempted_ThenTheActionButtonStaysInPlace()
        {
            // Given
            var payload = CreatePayload(true);
            var target = new HudDropTarget(
                "inventory",
                true,
                null,
                null,
                EquipmentSlot.Weapon,
                true,
                ActionButtonKinds.ItemKinds);

            // When
            bool canPickUp = ActionButtonControls.CanPickUp(payload);
            bool canDrop = ActionButtonControls.CanDrop(payload, target);
            bool canAutoPlace = ActionButtonControls.CanAutoPlace(payload);

            // Then
            Assert.IsFalse(canPickUp);
            Assert.IsFalse(canDrop);
            Assert.IsFalse(canAutoPlace);
        }

        [Test]
        public void GivenActionSlotThatDoesNotAcceptThatActionButtonKind_WhenDroppedOnto_ThenTheDropCancels()
        {
            // Given
            var payload = new HudIconPayload(HudIconKind.Ability, "ability-library", false, null, "Attack");
            var target = new HudDropTarget(
                "inventory",
                true,
                null,
                null,
                EquipmentSlot.Weapon,
                false,
                ActionButtonKinds.ItemKinds);

            // When
            bool canDrop = ActionButtonControls.CanDrop(payload, target);

            // Then
            Assert.IsFalse(canDrop);
        }

        [Test]
        public void GivenSetupScreenMarkup_WhenInspected_ThenStashInventoryLoadoutAbilityLibraryAndActionBarArePresent()
        {
            // Given
            string uxml = System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Runtime/Presentation/Shell/CombatHud.uxml"));

            // When
            bool hasStash = uxml.Contains("text=\"Stash\"");
            bool hasInventory = uxml.Contains("text=\"Inventory\"");
            bool hasLoadout = uxml.Contains("name=\"build-equipment-slots\"");
            bool hasAbilityLibrary = uxml.Contains("name=\"build-ability-slots\"") && uxml.Contains("text=\"Abilities\"");
            bool hasActionBar = uxml.Contains("name=\"action-bar\"");

            // Then
            Assert.IsTrue(hasStash);
            Assert.IsTrue(hasInventory);
            Assert.IsTrue(hasLoadout);
            Assert.IsTrue(hasAbilityLibrary);
            Assert.IsTrue(hasActionBar);
        }

        private static HudInteractionHost CreateHost(RecordingSurface surface)
        {
            var overlay = CreateOverlay();
            var host = new HudInteractionHost(overlay);
            host.BeginSurface(surface);
            return host;
        }

        private static VisualElement CreateOverlay()
        {
            var overlay = new VisualElement();
            overlay.Add(new VisualElement { name = "hud-tooltip" });
            overlay.Q("hud-tooltip").Add(new Label { name = "hud-tooltip-body" });
            overlay.Add(new VisualElement { name = "hud-context-menu" });
            overlay.Add(new VisualElement { name = "hud-drag-layer" });
            return overlay;
        }

        private static HudIconPayload CreatePayload(bool isLocked)
        {
            return new HudIconPayload(
                HudIconKind.Equipment,
                "inventory",
                true,
                null,
                "Iron Sword",
                null,
                null,
                null,
                null,
                null,
                isLocked);
        }

        private static void InvokeClick(HudInteractionHost host, HudIconPayload payload)
        {
            var method = typeof(HudInteractionHost).GetMethod(
                "OnIconClicked",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(method);
            method.Invoke(host, new object[] { payload });
        }

        private static void InvokeContext(HudInteractionHost host, HudIconPayload payload)
        {
            var method = typeof(HudInteractionHost).GetMethod(
                "OnIconContext",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(method);
            method.Invoke(host, new object[] { payload, Vector2.zero });
        }

        private sealed class RecordingSurface : IHudIconSurface
        {
            public int DefaultCount { get; private set; }
            public HudIconPayload LastDefaultPayload { get; private set; }
            public List<HudMenuAction> Menu { get; } = new List<HudMenuAction>();

            public string TooltipFor(HudIconPayload payload)
            {
                return payload != null ? payload.Caption : "";
            }

            public void PerformDefault(HudIconPayload payload)
            {
                this.DefaultCount++;
                this.LastDefaultPayload = payload;
            }

            public IReadOnlyList<HudMenuAction> MenuFor(HudIconPayload payload)
            {
                return this.Menu;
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
