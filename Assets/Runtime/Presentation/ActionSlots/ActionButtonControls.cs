using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Presentation.Shell;

namespace Tactics.Runtime.Presentation.ActionSlots
{
    /// <summary>
    /// Shared Action Button pickup, drop, swap, and auto-place rules.
    /// Lock and kind acceptance come from the Action Slot when the HUD binds one.
    /// </summary>
    public static class ActionButtonControls
    {
        public static bool CanPickUp(HudIconPayload payload)
        {
            if (payload == null)
            {
                return false;
            }

            if (payload.ActionSlot != null)
            {
                return payload.ActionSlot.CanPickUp();
            }

            return !payload.IsLocked;
        }

        public static bool CanDrop(HudIconPayload payload, HudDropTarget target)
        {
            if (payload == null || target == null)
            {
                return false;
            }

            if (payload.ActionSlot != null && target.ActionSlot != null)
            {
                if (!target.IsEmpty)
                {
                    return ActionSlot.CanSwap(payload.ActionSlot, target.ActionSlot);
                }

                return payload.ActionSlot.CanPickUp()
                    && target.ActionSlot.CanDrop(ActionButtonKinds.FromHud(payload.Kind));
            }

            if (payload.IsLocked || target.IsLocked)
            {
                return false;
            }

            return target.Accepts(ActionButtonKinds.FromHud(payload.Kind));
        }

        public static bool CanAutoPlace(HudIconPayload payload)
        {
            return CanPickUp(payload);
        }
    }
}
