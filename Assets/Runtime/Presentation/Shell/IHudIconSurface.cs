using System.Collections.Generic;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Shell
{
    /// <summary>
    /// Screen-specific rules for shared icon click, menu, tooltip, and drop behavior.
    /// </summary>
    public interface IHudIconSurface
    {
        string TooltipFor(HudIconPayload payload);
        void PerformDefault(HudIconPayload payload);
        IReadOnlyList<HudMenuAction> MenuFor(HudIconPayload payload);
        bool CanDrop(HudIconPayload payload, HudDropTarget target);
        void ApplyDrop(HudIconPayload payload, HudDropTarget target);
        Sprite GhostSprite(HudIconPayload payload);
        string GhostLabel(HudIconPayload payload);
    }
}
