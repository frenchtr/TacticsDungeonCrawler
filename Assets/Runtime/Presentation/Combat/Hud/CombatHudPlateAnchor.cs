using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat.Hud
{
    /// <summary>
    /// HUD-space plate position for one Character view.
    /// </summary>
    public readonly struct CombatHudPlateAnchor
    {
        public int Uid { get; }
        public Vector2 HudPosition { get; }
        public bool IsVisible { get; }

        public CombatHudPlateAnchor(int uid, Vector2 hudPosition, bool isVisible)
        {
            this.Uid = uid;
            this.HudPosition = hudPosition;
            this.IsVisible = isVisible;
        }
    }
}
