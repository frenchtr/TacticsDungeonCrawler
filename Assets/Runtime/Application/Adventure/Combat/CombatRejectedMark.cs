using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// One rejected Combat mark: a Cell, an Action Slot, or the whole Action Bar.
    /// </summary>
    public sealed class CombatRejectedMark
    {
        public static readonly CombatRejectedMark None = new CombatRejectedMark(
            CombatRejectedMarkKind.None,
            CellCoord.None,
            -1);

        public CombatRejectedMarkKind Kind { get; }
        public CellCoord Cell { get; }
        public int SlotIndex { get; }

        public bool HasMark => this.Kind != CombatRejectedMarkKind.None;

        public CombatRejectedMark(CombatRejectedMarkKind kind, CellCoord cell, int slotIndex)
        {
            this.Kind = kind;
            this.Cell = cell;
            this.SlotIndex = slotIndex;
        }

        public static CombatRejectedMark ForCell(CellCoord cell)
        {
            return new CombatRejectedMark(CombatRejectedMarkKind.Cell, cell, -1);
        }

        public static CombatRejectedMark ForActionSlot(int slotIndex)
        {
            return new CombatRejectedMark(CombatRejectedMarkKind.ActionSlot, CellCoord.None, slotIndex);
        }

        public static CombatRejectedMark ForActionBar()
        {
            return new CombatRejectedMark(CombatRejectedMarkKind.ActionBar, CellCoord.None, -1);
        }

        public bool Matches(CombatRejectedMark other)
        {
            if (other == null)
            {
                return false;
            }

            return this.Kind == other.Kind && this.Cell == other.Cell && this.SlotIndex == other.SlotIndex;
        }
    }
}
