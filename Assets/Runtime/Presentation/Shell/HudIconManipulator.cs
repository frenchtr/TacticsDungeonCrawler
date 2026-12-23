using UnityEngine;
using UnityEngine.UIElements;

namespace Tactics.Runtime.Presentation.Shell
{
    /// <summary>
    /// Shared pointer behavior for HUD icons: left-click, drag, and right-click.
    /// </summary>
    public sealed class HudIconManipulator : PointerManipulator
    {
        private const float DragThreshold = 6f;

        private readonly HudIconPayload payload;
        private readonly bool canDrag;
        private readonly System.Action<HudIconPayload> onClick;
        private readonly System.Action<HudIconPayload, Vector2> onContext;
        private readonly System.Action<HudIconPayload, Vector2> onDragStarted;
        private readonly System.Action<Vector2> onDragMoved;
        private readonly System.Action<HudIconPayload, Vector2> onDragEnded;
        private readonly System.Action onDragCancelled;

        private bool pointerDown;
        private bool dragging;
        private int pointerId = -1;
        private Vector2 startPosition;
        private Vector2 lastPosition;

        public HudIconManipulator(
            HudIconPayload payload,
            bool canDrag,
            System.Action<HudIconPayload> onClick,
            System.Action<HudIconPayload, Vector2> onContext,
            System.Action<HudIconPayload, Vector2> onDragStarted,
            System.Action<Vector2> onDragMoved,
            System.Action<HudIconPayload, Vector2> onDragEnded,
            System.Action onDragCancelled)
        {
            this.payload = payload;
            this.canDrag = canDrag;
            this.onClick = onClick;
            this.onContext = onContext;
            this.onDragStarted = onDragStarted;
            this.onDragMoved = onDragMoved;
            this.onDragEnded = onDragEnded;
            this.onDragCancelled = onDragCancelled;
            this.activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse });
        }

        protected override void RegisterCallbacksOnTarget()
        {
            this.target.RegisterCallback<PointerDownEvent>(this.OnPointerDown, TrickleDown.TrickleDown);
            this.target.RegisterCallback<PointerMoveEvent>(this.OnPointerMove, TrickleDown.TrickleDown);
            this.target.RegisterCallback<PointerUpEvent>(this.OnPointerUp, TrickleDown.TrickleDown);
            this.target.RegisterCallback<PointerCaptureOutEvent>(this.OnPointerCaptureOut);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            this.target.UnregisterCallback<PointerDownEvent>(this.OnPointerDown, TrickleDown.TrickleDown);
            this.target.UnregisterCallback<PointerMoveEvent>(this.OnPointerMove, TrickleDown.TrickleDown);
            this.target.UnregisterCallback<PointerUpEvent>(this.OnPointerUp, TrickleDown.TrickleDown);
            this.target.UnregisterCallback<PointerCaptureOutEvent>(this.OnPointerCaptureOut);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button == (int)MouseButton.RightMouse)
            {
                this.onContext?.Invoke(this.payload, evt.position);
                evt.StopPropagation();
                return;
            }

            if (!this.CanStartManipulation(evt) || this.pointerDown)
            {
                return;
            }

            this.pointerDown = true;
            this.dragging = false;
            this.pointerId = evt.pointerId;
            this.startPosition = evt.position;
            this.lastPosition = evt.position;
            this.target.CapturePointer(this.pointerId);
            evt.StopPropagation();
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (!this.pointerDown || !this.HasCapturedPointer())
            {
                return;
            }

            Vector2 position = evt.position;
            this.lastPosition = position;
            if (this.canDrag && !this.dragging && (position - this.startPosition).sqrMagnitude >= DragThreshold * DragThreshold)
            {
                this.dragging = true;
                this.target.AddToClassList("dragging");
                this.onDragStarted?.Invoke(this.payload, position);
            }

            if (this.dragging)
            {
                this.onDragMoved?.Invoke(position);
            }

            evt.StopPropagation();
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (!this.pointerDown || evt.pointerId != this.pointerId)
            {
                return;
            }

            this.lastPosition = evt.position;
            this.CompletePointer(true);
            evt.StopPropagation();
        }

        private void OnPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            if (!this.pointerDown)
            {
                return;
            }

            if (this.dragging)
            {
                this.pointerDown = false;
                this.dragging = false;
                this.pointerId = -1;
                this.target.RemoveFromClassList("dragging");
                return;
            }

            this.CompletePointer(this.dragging);
        }

        private void CompletePointer(bool applyDrop)
        {
            bool wasDragging = this.dragging;
            Vector2 position = this.lastPosition;
            this.pointerDown = false;
            this.FinishPointer();
            if (!wasDragging)
            {
                if (applyDrop)
                {
                    this.onClick?.Invoke(this.payload);
                }

                return;
            }

            if (applyDrop)
            {
                this.onDragEnded?.Invoke(this.payload, position);
            }
            else
            {
                this.onDragCancelled?.Invoke();
            }
        }

        private void FinishPointer()
        {
            int capturedPointerId = this.pointerId;
            this.pointerDown = false;
            this.dragging = false;
            this.pointerId = -1;
            if (this.HasCapturedPointer(capturedPointerId))
            {
                this.target.ReleasePointer(capturedPointerId);
            }

            this.target.RemoveFromClassList("dragging");
        }

        private bool HasCapturedPointer()
        {
            return this.HasCapturedPointer(this.pointerId);
        }

        private bool HasCapturedPointer(int capturedPointerId)
        {
            if (this.target == null || capturedPointerId < 0 || capturedPointerId >= PointerId.maxPointers)
            {
                return false;
            }

            return this.target.HasPointerCapture(capturedPointerId);
        }
    }
}
