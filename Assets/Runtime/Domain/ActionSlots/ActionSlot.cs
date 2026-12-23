using System;

namespace Tactics.Runtime.Domain.ActionSlots
{
    /// <summary>
    /// A place that holds one Action Button. The Action Slot can lock on its own
    /// and accepts only the Action Button kinds it is configured for.
    /// </summary>
    public sealed class ActionSlot
    {
        private readonly ActionButtonKind[] acceptedKinds;
        private readonly Container container;
        private bool isLocked;

        public bool IsLocked => this.isLocked || (this.container != null && this.container.IsLocked);

        public ActionSlot(ActionButtonKind[] acceptedKinds, Container container = null)
        {
            this.acceptedKinds = acceptedKinds ?? Array.Empty<ActionButtonKind>();
            this.container = container;
        }

        public void Lock()
        {
            this.isLocked = true;
        }

        public void Unlock()
        {
            this.isLocked = false;
        }

        public bool Accepts(ActionButtonKind kind)
        {
            if (this.acceptedKinds.Length == 0)
            {
                return true;
            }

            for (int i = 0; i < this.acceptedKinds.Length; i++)
            {
                if (this.acceptedKinds[i] == kind)
                {
                    return true;
                }
            }

            return false;
        }

        public bool CanPickUp()
        {
            return !this.IsLocked;
        }

        public bool CanDrop(ActionButtonKind kind)
        {
            return !this.IsLocked && this.Accepts(kind);
        }

        public bool CanAutoPlace(ActionButtonKind kind)
        {
            return this.CanDrop(kind);
        }

        public static bool CanSwap(
            ActionSlot source,
            ActionButtonKind sourceKind,
            ActionSlot destination,
            ActionButtonKind destinationKind)
        {
            if (source == null || destination == null)
            {
                return false;
            }

            if (!source.CanPickUp() || !destination.CanPickUp())
            {
                return false;
            }

            return destination.Accepts(sourceKind) && source.Accepts(destinationKind);
        }
    }
}
