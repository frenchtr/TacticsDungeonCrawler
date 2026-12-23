using System.Collections.Generic;
using Tactics.Runtime.Presentation.ActionSlots;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tactics.Runtime.Presentation.Shell
{
    /// <summary>
    /// Owns shared HUD icon tooltip, context menu, drag ghost, and drop highlighting.
    /// </summary>
    public sealed class HudInteractionHost
    {
        private readonly VisualElement overlayRoot;
        private readonly VisualElement tooltip;
        private readonly Label tooltipBody;
        private readonly VisualElement contextMenu;
        private readonly VisualElement dragLayer;
        private readonly List<VisualElement> dropTargets = new List<VisualElement>();
        private VisualElement dragGhost;
        private HudIconPayload activeDrag;

        public IHudIconSurface Surface { get; set; }

        public bool HasActiveDrag => this.activeDrag != null;

        public HudIconPayload ActiveDrag => this.activeDrag;

        public HudInteractionHost(VisualElement overlayRoot)
        {
            this.overlayRoot = overlayRoot;
            this.tooltip = overlayRoot != null ? overlayRoot.Q("hud-tooltip") : null;
            this.tooltipBody = overlayRoot != null ? overlayRoot.Q<Label>("hud-tooltip-body") : null;
            this.contextMenu = overlayRoot != null ? overlayRoot.Q("hud-context-menu") : null;
            this.dragLayer = overlayRoot != null ? overlayRoot.Q("hud-drag-layer") : null;
            if (this.overlayRoot != null)
            {
                this.overlayRoot.RegisterCallback<PointerDownEvent>(this.OnOverlayPointerDown, TrickleDown.TrickleDown);
                this.overlayRoot.RegisterCallback<PointerMoveEvent>(this.OnOverlayPointerMove, TrickleDown.TrickleDown);
                this.overlayRoot.RegisterCallback<PointerUpEvent>(this.OnOverlayPointerUp, TrickleDown.TrickleDown);
            }
        }

        public void BeginSurface(IHudIconSurface surface)
        {
            this.Surface = surface;
            this.dropTargets.Clear();
            this.HideTooltip();
            this.HideMenu();
            this.ClearDragVisuals();
        }

        public void BeginSurfacePreservingDrag(IHudIconSurface surface)
        {
            this.Surface = surface;
            this.dropTargets.Clear();
            this.HideTooltip();
            this.HideMenu();
        }

        public void RestoreActiveDragHighlights()
        {
            if (this.activeDrag != null)
            {
                this.HighlightDropTargets(this.activeDrag);
            }
        }

        public void RegisterDropTarget(VisualElement element, HudDropTarget target)
        {
            if (element == null || target == null)
            {
                return;
            }

            element.userData = target;
            element.EnableInClassList("locked", target.IsLocked);
            if (!this.dropTargets.Contains(element))
            {
                this.dropTargets.Add(element);
            }
        }

        public void BindIcon(VisualElement tile, HudIconPayload payload, bool canDrag)
        {
            if (tile == null || payload == null)
            {
                return;
            }

            bool canPickUp = canDrag && ActionButtonControls.CanPickUp(payload);
            tile.EnableInClassList("locked", payload.IsLocked);
            tile.AddManipulator(new HudIconManipulator(
                payload,
                canPickUp,
                this.OnIconClicked,
                this.OnIconContext,
                this.OnDragStarted,
                this.OnDragMoved,
                this.OnDragEnded,
                this.OnDragCancelled));
            tile.RegisterCallback<PointerEnterEvent>(_ => this.ShowTooltip(this.Surface != null ? this.Surface.TooltipFor(payload) : payload.Caption, tile));
            tile.RegisterCallback<PointerLeaveEvent>(_ => this.HideTooltip());
        }

        public void BindHover(VisualElement element, System.Func<string> tooltipFactory)
        {
            if (element == null || tooltipFactory == null)
            {
                return;
            }

            element.RegisterCallback<PointerEnterEvent>(_ => this.ShowTooltip(tooltipFactory(), element));
            element.RegisterCallback<PointerLeaveEvent>(_ => this.HideTooltip());
        }

        public void HideOverlays()
        {
            this.HideTooltip();
            this.HideMenu();
            this.ClearDragVisuals();
        }

        private void OnIconClicked(HudIconPayload payload)
        {
            this.HideMenu();
            this.HideTooltip();
            this.Surface?.PerformDefault(payload);
        }

        private void OnIconContext(HudIconPayload payload, Vector2 panelPosition)
        {
            this.HideTooltip();
            this.ShowMenu(payload, panelPosition);
            this.contextMenu?.BringToFront();
        }

        private void OnDragStarted(HudIconPayload payload, Vector2 panelPosition)
        {
            if (!ActionButtonControls.CanPickUp(payload))
            {
                return;
            }

            this.HideTooltip();
            this.HideMenu();
            this.activeDrag = payload;
            this.CreateGhost(payload);
            this.MoveGhost(panelPosition);
            this.HighlightDropTargets(payload);
        }

        private void OnDragMoved(Vector2 panelPosition)
        {
            this.MoveGhost(panelPosition);
        }

        private void OnDragEnded(HudIconPayload payload, Vector2 panelPosition)
        {
            if (this.activeDrag == null)
            {
                return;
            }

            var target = this.FindDropTarget(panelPosition);
            this.ClearDragVisuals();
            if (!ActionButtonControls.CanDrop(payload, target))
            {
                return;
            }

            this.Surface?.ApplyDrop(payload, target);
        }

        private void OnDragCancelled()
        {
            this.ClearDragVisuals();
        }

        private void ShowMenu(HudIconPayload payload, Vector2 panelPosition)
        {
            if (this.contextMenu == null || this.Surface == null)
            {
                return;
            }

            this.contextMenu.Clear();
            var actions = this.Surface.MenuFor(payload);
            if (actions == null || actions.Count == 0)
            {
                this.HideMenu();
                return;
            }

            foreach (var action in actions)
            {
                var captured = action;
                var button = new Button { text = captured.Label };
                button.AddToClassList("hud-context-action");
                button.style.backgroundImage = StyleKeyword.None;
                button.clicked += () =>
                {
                    this.HideMenu();
                    captured.Invoke?.Invoke();
                };
                this.contextMenu.Add(button);
            }

            this.contextMenu.AddToClassList("visible");
            Vector2 local = this.overlayRoot.WorldToLocal(panelPosition);
            this.contextMenu.style.left = local.x;
            this.contextMenu.style.top = local.y;
        }

        private void ShowTooltip(string text, VisualElement anchor)
        {
            if (this.tooltip == null || this.tooltipBody == null || string.IsNullOrEmpty(text) || this.activeDrag != null)
            {
                this.HideTooltip();
                return;
            }

            this.tooltipBody.text = text;
            this.tooltip.AddToClassList("visible");
            this.tooltip.BringToFront();
            if (anchor != null && this.overlayRoot != null)
            {
                Rect bound = anchor.worldBound;
                Vector2 local = this.overlayRoot.WorldToLocal(new Vector2(bound.xMax + 8f, bound.yMin));
                float tooltipWidth = 320f;
                float tooltipHeight = 160f;
                float maxX = Mathf.Max(8f, this.overlayRoot.layout.width - tooltipWidth - 8f);
                float maxY = Mathf.Max(8f, this.overlayRoot.layout.height - tooltipHeight - 8f);
                if (local.x > maxX)
                {
                    local.x = this.overlayRoot.WorldToLocal(new Vector2(bound.xMin - tooltipWidth - 8f, bound.yMin)).x;
                }

                this.tooltip.style.left = Mathf.Clamp(local.x, 8f, maxX);
                this.tooltip.style.top = Mathf.Clamp(local.y, 8f, maxY);
            }
        }

        private void HideTooltip()
        {
            if (this.tooltip != null)
            {
                this.tooltip.RemoveFromClassList("visible");
            }
        }

        private void HideMenu()
        {
            if (this.contextMenu != null)
            {
                this.contextMenu.RemoveFromClassList("visible");
                this.contextMenu.Clear();
            }
        }

        public bool IsPreservingDragRebuild { get; private set; }

        public void BeginDragRebuild()
        {
            this.IsPreservingDragRebuild = true;
        }

        public void EndDragRebuild()
        {
            this.IsPreservingDragRebuild = false;
        }

        private void OnOverlayPointerDown(PointerDownEvent evt)
        {
            this.HideTooltip();
            if (this.contextMenu == null || !this.contextMenu.ClassListContains("visible"))
            {
                return;
            }

            var target = evt.target as VisualElement;
            if (target != null && (target == this.contextMenu || this.contextMenu.Contains(target)))
            {
                return;
            }

            this.HideMenu();
        }

        private void OnOverlayPointerMove(PointerMoveEvent evt)
        {
            if (this.activeDrag == null)
            {
                return;
            }

            this.OnDragMoved(evt.position);
        }

        private void OnOverlayPointerUp(PointerUpEvent evt)
        {
            if (this.activeDrag == null || evt.button != (int)MouseButton.LeftMouse)
            {
                return;
            }

            this.OnDragEnded(this.activeDrag, evt.position);
        }

        private void HighlightDropTargets(HudIconPayload payload)
        {
            foreach (var element in this.dropTargets)
            {
                var target = element.userData as HudDropTarget;
                bool locked = target != null && target.IsLocked;
                bool valid = !locked
                    && this.Surface != null
                    && target != null
                    && ActionButtonControls.CanDrop(payload, target)
                    && this.Surface.CanDrop(payload, target);
                element.EnableInClassList("drop-valid", valid);
                element.EnableInClassList("drop-invalid", !valid);
                element.EnableInClassList("locked", locked);
            }
        }

        private HudDropTarget FindDropTarget(Vector2 panelPosition)
        {
            VisualElement bestElement = null;
            HudDropTarget bestTarget = null;
            float bestArea = float.MaxValue;
            for (int i = 0; i < this.dropTargets.Count; i++)
            {
                VisualElement element = this.dropTargets[i];
                if (!element.worldBound.Contains(panelPosition))
                {
                    continue;
                }

                HudDropTarget target = element.userData as HudDropTarget;
                if (target == null)
                {
                    continue;
                }

                float area = element.worldBound.width * element.worldBound.height;
                bool betterSlot = bestTarget == null
                    || (target.SlotIndex >= 0 && bestTarget.SlotIndex < 0)
                    || (target.SlotIndex >= 0 == bestTarget.SlotIndex >= 0 && area < bestArea);
                if (!betterSlot)
                {
                    continue;
                }

                bestElement = element;
                bestTarget = target;
                bestArea = area;
            }

            return bestElement != null ? bestTarget : null;
        }

        private void CreateGhost(HudIconPayload payload)
        {
            this.ClearGhost();
            if (this.dragLayer == null || this.Surface == null)
            {
                return;
            }

            this.dragGhost = new VisualElement();
            this.dragGhost.AddToClassList("hud-drag-ghost");
            this.dragGhost.pickingMode = PickingMode.Ignore;
            this.dragGhost.usageHints = UsageHints.DynamicTransform;
            var icon = new VisualElement();
            icon.AddToClassList("hud-drag-ghost-icon");
            icon.pickingMode = PickingMode.Ignore;
            var sprite = this.Surface.GhostSprite(payload);
            if (sprite != null)
            {
                icon.style.backgroundImage = new StyleBackground(sprite);
            }

            var name = new Label(this.Surface.GhostLabel(payload) ?? payload.Caption ?? "");
            name.AddToClassList("hud-drag-ghost-name");
            name.pickingMode = PickingMode.Ignore;
            this.dragGhost.Add(icon);
            this.dragGhost.Add(name);
            this.dragLayer.Add(this.dragGhost);
        }

        private void MoveGhost(Vector2 panelPosition)
        {
            if (this.dragGhost == null || this.dragLayer == null)
            {
                return;
            }

            Vector2 local = this.dragLayer.WorldToLocal(panelPosition);
            this.dragGhost.style.left = local.x + 12f;
            this.dragGhost.style.top = local.y + 12f;
        }

        private void ClearDragVisuals()
        {
            this.activeDrag = null;
            this.ClearGhost();
            foreach (var element in this.dropTargets)
            {
                element.RemoveFromClassList("drop-valid");
                element.RemoveFromClassList("drop-invalid");
            }
        }

        private void ClearGhost()
        {
            if (this.dragGhost != null)
            {
                this.dragGhost.RemoveFromHierarchy();
                this.dragGhost = null;
            }
        }
    }
}
