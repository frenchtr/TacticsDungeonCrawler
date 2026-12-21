using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Read-only telegraph Cell and radius for Combat chrome.
    /// </summary>
    public readonly struct CombatTelegraphSnapshot
    {
        public CellCoord Cell { get; }
        public int Radius { get; }

        public CombatTelegraphSnapshot(CellCoord cell, int radius)
        {
            this.Cell = cell;
            this.Radius = radius;
        }
    }
}
