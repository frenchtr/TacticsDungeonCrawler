using System;
using System.Collections.Generic;
using System.Linq;
using TacticsDungeonCrawler.Domain.Shared;

namespace TacticsDungeonCrawler.Domain.Encounter
{
    public sealed class Board
    {
        readonly Dictionary<CellCoord, string> _occupancy = new Dictionary<CellCoord, string>();

        public int Width { get; }
        public int Height { get; }

        public Board(int width = 8, int height = 8)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException();
            Width = width;
            Height = height;
        }

        public bool InBounds(CellCoord cell) =>
            cell.X >= 0 && cell.Y >= 0 && cell.X < Width && cell.Y < Height;

        public bool IsOccupied(CellCoord cell) => _occupancy.ContainsKey(cell);

        public bool TryGetOccupant(CellCoord cell, out string unitId) =>
            _occupancy.TryGetValue(cell, out unitId);

        public void Place(string unitId, CellCoord cell)
        {
            if (!InBounds(cell)) throw new InvalidOperationException($"Cell {cell} out of bounds.");
            if (IsOccupied(cell)) throw new InvalidOperationException($"Cell {cell} occupied.");
            _occupancy[cell] = unitId;
        }

        public CellCoord Find(string unitId)
        {
            foreach (var pair in _occupancy)
            {
                if (pair.Value == unitId)
                    return pair.Key;
            }
            throw new InvalidOperationException($"Unit {unitId} not on Board.");
        }

        public bool TryFind(string unitId, out CellCoord cell)
        {
            foreach (var pair in _occupancy)
            {
                if (pair.Value == unitId)
                {
                    cell = pair.Key;
                    return true;
                }
            }
            cell = default;
            return false;
        }

        public void Move(string unitId, CellCoord to)
        {
            if (!InBounds(to)) throw new InvalidOperationException($"Cell {to} out of bounds.");
            if (IsOccupied(to)) throw new InvalidOperationException($"Cell {to} occupied.");
            var from = Find(unitId);
            _occupancy.Remove(from);
            _occupancy[to] = unitId;
        }

        public void Remove(string unitId)
        {
            if (TryFind(unitId, out var cell))
                _occupancy.Remove(cell);
        }

        /// <summary>Hotspot default: Downed Heroes still occupy a Cell.</summary>
        public IEnumerable<CellCoord> Neighbors(CellCoord cell, int range = 1)
        {
            for (var dx = -range; dx <= range; dx++)
            for (var dy = -range; dy <= range; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                if (Math.Abs(dx) + Math.Abs(dy) > range) continue;
                var n = new CellCoord(cell.X + dx, cell.Y + dy);
                if (InBounds(n)) yield return n;
            }
        }

        public IReadOnlyList<CellCoord> LineToward(CellCoord from, CellCoord to, int maxLength)
        {
            var dx = Math.Sign(to.X - from.X);
            var dy = Math.Sign(to.Y - from.Y);
            if (dx != 0 && dy != 0 && Math.Abs(to.X - from.X) != Math.Abs(to.Y - from.Y))
                return Array.Empty<CellCoord>(); // only orthogonal or perfect diagonal

            var cells = new List<CellCoord>();
            var cur = from;
            for (var i = 0; i < maxLength; i++)
            {
                cur = new CellCoord(cur.X + dx, cur.Y + dy);
                if (!InBounds(cur)) break;
                cells.Add(cur);
                if (cur == to) break;
            }
            return cells;
        }

        public IReadOnlyList<CellCoord> Cross(CellCoord center, int radius)
        {
            var cells = new List<CellCoord> { center };
            cells.AddRange(Neighbors(center, radius));
            return cells.Distinct().ToList();
        }
    }
}
