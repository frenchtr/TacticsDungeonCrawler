using System;
using TacticsDungeon.Domain.Party;
using TacticsDungeon.Domain.Shared;

namespace TacticsDungeon.Domain.Encounter
{
    public sealed class Cell
    {
        public GridPosition Position { get; }
        public Unit Occupant { get; private set; }
        public bool IsOccupied => Occupant != null;
        public bool IsEmpty => Occupant == null;

        public Cell(GridPosition position)
        {
            Position = position;
        }

        public void Place(Unit unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            if (IsOccupied)
                throw new InvalidOperationException($"Cell {Position} is occupied.");
            Occupant = unit;
        }

        public Unit Clear()
        {
            var unit = Occupant;
            Occupant = null;
            return unit;
        }
    }
}
