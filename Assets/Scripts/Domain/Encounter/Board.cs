// STUB: Domain/Encounter — prefer Domain branch types on merge; keep ubiquitous language identical.
using System;
using System.Collections.Generic;

namespace TacticsDungeonCrawler.Domain.Encounter
{
    public sealed class Board
    {
        public int Width { get; }
        public int Height { get; }

        readonly Cell[,] _cells;

        public Board(int width, int height)
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentOutOfRangeException(nameof(width), "Board must be at least 1×1.");

            Width = width;
            Height = height;
            _cells = new Cell[width, height];
            for (var x = 0; x < width; x++)
            for (var y = 0; y < height; y++)
                _cells[x, y] = new Cell(new CellCoord(x, y));
        }

        public bool IsInBounds(CellCoord coord) =>
            coord.X >= 0 && coord.Y >= 0 && coord.X < Width && coord.Y < Height;

        public Cell GetCell(CellCoord coord)
        {
            if (!IsInBounds(coord))
                throw new ArgumentOutOfRangeException(nameof(coord), coord.ToString());
            return _cells[coord.X, coord.Y];
        }

        public bool TryGetCell(CellCoord coord, out Cell cell)
        {
            if (!IsInBounds(coord))
            {
                cell = null;
                return false;
            }

            cell = _cells[coord.X, coord.Y];
            return true;
        }

        public IEnumerable<Cell> AllCells()
        {
            for (var x = 0; x < Width; x++)
            for (var y = 0; y < Height; y++)
                yield return _cells[x, y];
        }

        public IEnumerable<Cell> Neighbors4(CellCoord coord)
        {
            var deltas = new[]
            {
                new CellCoord(coord.X + 1, coord.Y),
                new CellCoord(coord.X - 1, coord.Y),
                new CellCoord(coord.X, coord.Y + 1),
                new CellCoord(coord.X, coord.Y - 1)
            };

            foreach (var d in deltas)
            {
                if (TryGetCell(d, out var cell))
                    yield return cell;
            }
        }
    }
}
