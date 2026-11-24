using System;
using System.Collections.Generic;
using TacticsDungeon.Domain.Party;
using TacticsDungeon.Domain.Shared;

namespace TacticsDungeon.Domain.Encounter
{
    /// <summary>
    /// Tactical grid. MVP default is 8×8 Cells.
    /// </summary>
    public sealed class Board
    {
        public const int DefaultWidth = 8;
        public const int DefaultHeight = 8;

        readonly Cell[,] _cells;

        public int Width { get; }
        public int Height { get; }

        public Board(int width = DefaultWidth, int height = DefaultHeight)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

            Width = width;
            Height = height;
            _cells = new Cell[width, height];
            for (var x = 0; x < width; x++)
            for (var y = 0; y < height; y++)
                _cells[x, y] = new Cell(new GridPosition(x, y));
        }

        public Cell GetCell(GridPosition position)
        {
            if (!InBounds(position))
                throw new ArgumentOutOfRangeException(nameof(position), $"Out of bounds: {position}");
            return _cells[position.X, position.Y];
        }

        public bool InBounds(GridPosition position)
            => position.X >= 0 && position.Y >= 0 && position.X < Width && position.Y < Height;

        public void Place(Unit unit, GridPosition position)
        {
            GetCell(position).Place(unit);
        }

        public bool TryFindUnit(EntityId unitId, out GridPosition position, out Unit unit)
        {
            for (var x = 0; x < Width; x++)
            for (var y = 0; y < Height; y++)
            {
                var cell = _cells[x, y];
                if (cell.IsOccupied && cell.Occupant.Id == unitId)
                {
                    position = cell.Position;
                    unit = cell.Occupant;
                    return true;
                }
            }

            position = default;
            unit = null;
            return false;
        }

        public IEnumerable<Unit> Occupants()
        {
            for (var x = 0; x < Width; x++)
            for (var y = 0; y < Height; y++)
            {
                var cell = _cells[x, y];
                if (cell.IsOccupied)
                    yield return cell.Occupant;
            }
        }

        public void Move(Unit unit, GridPosition to)
        {
            if (!TryFindUnit(unit.Id, out var from, out _))
                throw new InvalidOperationException($"Unit {unit.Id} is not on the Board.");

            if (from == to) return;

            var destination = GetCell(to);
            if (destination.IsOccupied)
                throw new InvalidOperationException($"Destination {to} is occupied.");

            GetCell(from).Clear();
            destination.Place(unit);
        }
    }
}
