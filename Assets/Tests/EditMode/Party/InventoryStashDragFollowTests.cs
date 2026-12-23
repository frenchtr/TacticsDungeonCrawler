using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class InventoryStashDragFollowTests
    {
        [Test]
        public void GivenInventoryActionSlots_WhenTheInventoryGeometryChanges_ThenOccupiedActionSlotTilesStayInPlace()
        {
            // Given
            DragFollowFixture fixture = DragFollowFixture.Create();
            VisualElement occupiedTile = fixture.FirstOccupiedInventoryTile();
            Assert.IsNotNull(occupiedTile);

            // When
            fixture.ChangeInventoryGeometry();

            // Then
            Assert.AreSame(occupiedTile, fixture.FirstOccupiedInventoryTile());
        }

        [Test]
        public void GivenInventoryItemDrag_WhenThePointerLeavesTheInventoryFrame_ThenTheDragStaysActiveAndTheGhostFollowsThePointer()
        {
            // Given
            DragFollowFixture fixture = DragFollowFixture.Create();
            HudIconPayload payload = fixture.FirstInventoryPayload();
            fixture.PickUp(payload, new Vector2(40f, 40f));
            Assert.IsTrue(fixture.Host.HasActiveDrag);

            // When
            fixture.MovePointer(new Vector2(420f, 80f));

            // Then
            Assert.IsTrue(fixture.Host.HasActiveDrag);
            VisualElement ghost = fixture.Overlay.Q(className: "hud-drag-ghost");
            Assert.IsNotNull(ghost);
            Assert.AreEqual(432f, ghost.style.left.value.value);
            Assert.AreEqual(92f, ghost.style.top.value.value);
        }

        [Test]
        public void GivenInventoryItemDraggedOntoAnEmptyActionSlot_WhenDropped_ThenTheItemMovesToThatActionSlot()
        {
            // Given
            DragFollowFixture fixture = DragFollowFixture.Create();
            HudIconPayload payload = fixture.FirstInventoryPayload();
            int destinationSlot = fixture.FirstEmptyInventorySlot();
            VisualElement destinationTile = fixture.InventoryTileAt(destinationSlot);
            HudDropTarget destination = destinationTile.userData as HudDropTarget;
            fixture.PickUp(payload, fixture.TileCenter(fixture.FirstOccupiedInventoryTile()));

            // When
            if (destinationTile.worldBound.width > 1f && destinationTile.worldBound.height > 1f)
            {
                fixture.DropAt(fixture.TileCenter(destinationTile));
            }
            else
            {
                fixture.View.ApplyDrop(payload, destination);
            }

            // Then
            Assert.IsNull(fixture.Session.Party.Inventory.ItemAt(0));
            Assert.AreEqual(payload.Item.Id, fixture.Session.Party.Inventory.TemplateAt(destinationSlot).Id);
        }

        [Test]
        public void GivenAVisibleItemTooltip_WhenThePointerIsPressed_ThenTheTooltipHides()
        {
            // Given
            DragFollowFixture fixture = DragFollowFixture.Create();
            fixture.ShowTooltip("Shattering Cold");
            Assert.IsTrue(fixture.Tooltip.ClassListContains("visible"));

            // When
            fixture.PressPointer();

            // Then
            Assert.IsFalse(fixture.Tooltip.ClassListContains("visible"));
        }

        private sealed class DragFollowFixture
        {
            private DragFollowFixture(
                PartyLoadoutView view,
                HudInteractionHost host,
                VisualElement overlay,
                VisualElement root,
                GameSession session)
            {
                this.View = view;
                this.Host = host;
                this.Overlay = overlay;
                this.Root = root;
                this.Session = session;
            }

            public PartyLoadoutView View { get; }

            public HudInteractionHost Host { get; }

            public VisualElement Overlay { get; }

            public VisualElement Root { get; }

            public GameSession Session { get; }

            public VisualElement Tooltip => this.Overlay.Q("hud-tooltip");

            public static DragFollowFixture Create()
            {
                var catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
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
                view.Show(catalog, session.Party, session);
                IItemTemplate taken = session.Town.Stash.TemplateAt(0);
                Assert.IsNotNull(taken);
                Assert.IsTrue(session.TryTakeFromStash(taken).IsCompatible);
                view.Refresh();
                return new DragFollowFixture(view, host, overlay, root, session);
            }

            public VisualElement FirstOccupiedInventoryTile()
            {
                return this.InventoryTileAt(0);
            }

            public VisualElement InventoryTileAt(int slotIndex)
            {
                ScrollView inventory = this.Root.Q<ScrollView>("build-inventory");
                VisualElement grid = inventory != null ? inventory.Q(className: "build-inventory-grid") : null;
                if (grid == null || slotIndex < 0 || slotIndex >= grid.childCount)
                {
                    return null;
                }

                return grid[slotIndex];
            }

            public int FirstEmptyInventorySlot()
            {
                ScrollView inventory = this.Root.Q<ScrollView>("build-inventory");
                VisualElement grid = inventory != null ? inventory.Q(className: "build-inventory-grid") : null;
                Assert.IsNotNull(grid);
                for (int i = 0; i < grid.childCount; i++)
                {
                    HudDropTarget target = grid[i].userData as HudDropTarget;
                    if (target != null && target.IsEmpty)
                    {
                        return i;
                    }
                }

                Assert.Fail("No empty Inventory Action Slot was available.");
                return -1;
            }

            public Vector2 TileCenter(VisualElement tile)
            {
                Assert.IsNotNull(tile);
                Rect bound = tile.worldBound;
                return new Vector2(bound.xMin + (bound.width * 0.5f), bound.yMin + (bound.height * 0.5f));
            }

            public void DropAt(Vector2 panelPosition)
            {
                this.InvokeHost("OnDragEnded", this.Host.ActiveDrag, panelPosition);
            }

            public HudIconPayload FirstInventoryPayload()
            {
                Item item = this.Session.Party.Inventory.ItemAt(0);
                Assert.IsNotNull(item);
                return new HudIconPayload(
                    item.IsConsumable ? HudIconKind.Consumable : HudIconKind.Equipment,
                    "inventory",
                    true,
                    null,
                    item.Name,
                    item.Template,
                    null,
                    null,
                    null,
                    null,
                    false,
                    0);
            }

            public void ChangeInventoryGeometry()
            {
                var method = typeof(PartyLoadoutView).GetMethod(
                    "PadInventorySlots",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(method);
                method.Invoke(this.View, null);
            }

            public void PickUp(HudIconPayload payload, Vector2 panelPosition)
            {
                this.InvokeHost("OnDragStarted", payload, panelPosition);
            }

            public void MovePointer(Vector2 panelPosition)
            {
                this.InvokeHost("OnDragMoved", panelPosition);
            }

            public void ShowTooltip(string text)
            {
                this.Tooltip.AddToClassList("visible");
                Label body = this.Overlay.Q<Label>("hud-tooltip-body");
                if (body != null)
                {
                    body.text = text;
                }
            }

            public void PressPointer()
            {
                var method = typeof(HudInteractionHost).GetMethod(
                    "OnOverlayPointerDown",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(method);
                method.Invoke(this.Host, new object[] { null });
            }

            private void InvokeHost(string methodName, params object[] args)
            {
                var method = typeof(HudInteractionHost).GetMethod(
                    methodName,
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(method);
                method.Invoke(this.Host, args);
            }
        }
    }
}
