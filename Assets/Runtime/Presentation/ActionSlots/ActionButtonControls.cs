using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Presentation.Shell;

namespace Tactics.Runtime.Presentation.ActionSlots
{
    /// <summary>
    /// Shared Action Button pickup, drop, swap, and auto-place rules.
    /// </summary>
    public static class ActionButtonControls
    {
        public static bool CanPickUp(HudIconPayload payload)
        {
            return payload != null && !payload.IsLocked;
        }

        public static bool CanDrop(HudIconPayload payload, HudDropTarget target)
        {
            if (payload == null || target == null)
            {
                return false;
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
