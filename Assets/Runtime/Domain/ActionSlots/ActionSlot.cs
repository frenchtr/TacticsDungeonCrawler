using System;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Domain.ActionSlots
{
    /// <summary>
    /// A place that holds one Action Button. In Loadout Containers that button is
    /// bound to the Item that lives in this Action Slot. The Action Slot can lock
    /// on its own and accepts only the Action Button kinds it is configured for.
    /// </summary>
    public sealed class ActionSlot
    {
        private readonly ActionButtonKind[] acceptedKinds;
        private readonly Container container;
        private bool isLocked;
        private Item heldItem;

        public bool IsLocked => this.isLocked || (this.container != null && this.container.IsLocked);

        public Item Item => this.heldItem;

        public IItemTemplate Template => this.heldItem != null ? this.heldItem.Template : null;

        public bool IsEmpty => this.heldItem == null;

        public Container Container => this.container;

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

        /// <summary>
        /// Occupancy write used by the owning Container. Play-path lock is checked
        /// by CanPickUp, CanDrop, CanSwap, and Default Action.
        /// </summary>
        public void Occupy(Item item)
        {
            this.heldItem = item;
        }

        public Item Vacate()
        {
            Item item = this.heldItem;
            this.heldItem = null;
            return item;
        }

        public static ActionButtonKind KindOf(Item item)
        {
            return item != null ? KindOf(item.Template) : ActionButtonKind.Equipment;
        }

        public static ActionButtonKind KindOf(IItemTemplate item)
        {
            if (item == null)
            {
                return ActionButtonKind.Equipment;
            }

            if (item.IsConsumable || item.Kind == ItemKind.Consumable)
            {
                return ActionButtonKind.Consumable;
            }

            if (item.Kind == ItemKind.AbilityOrb)
            {
                return ActionButtonKind.AbilityOrb;
            }

            if (item.Kind == ItemKind.SupportOrb)
            {
                return ActionButtonKind.SupportOrb;
            }

            if (item.Kind == ItemKind.PassiveOrb)
            {
                return ActionButtonKind.PassiveOrb;
            }

            return ActionButtonKind.Equipment;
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

        public static bool CanSwap(ActionSlot source, ActionSlot destination)
        {
            if (source == null || destination == null || source.IsEmpty)
            {
                return false;
            }

            ActionButtonKind sourceKind = KindOf(source.Item);
            if (destination.IsEmpty)
            {
                return source.CanPickUp() && destination.CanDrop(sourceKind);
            }

            return CanSwap(source, sourceKind, destination, KindOf(destination.Item));
        }

        public static bool CanDropHeldItem(ActionSlot source, ActionSlot destination)
        {
            if (source == null || destination == null || source.IsEmpty)
            {
                return false;
            }

            if (destination.IsEmpty)
            {
                return source.CanPickUp() && destination.CanDrop(KindOf(source.Item));
            }

            return CanSwap(source, destination);
        }
    }
}
