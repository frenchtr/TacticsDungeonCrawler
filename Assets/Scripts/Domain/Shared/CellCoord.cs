using System;

namespace TacticsDungeonCrawler.Domain.Shared
{
    /// <summary>One square on the Board. Prefer Cell over Tile in domain language.</summary>
    public readonly struct CellCoord : IEquatable<CellCoord>
    {
        public int X { get; }
        public int Y { get; }

        public CellCoord(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int ManhattanTo(CellCoord other) =>
            Math.Abs(X - other.X) + Math.Abs(Y - other.Y);

        public bool Equals(CellCoord other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is CellCoord other && Equals(other);
        public override int GetHashCode() => (X * 397) ^ Y;
        public override string ToString() => $"({X},{Y})";

        public static bool operator ==(CellCoord a, CellCoord b) => a.Equals(b);
        public static bool operator !=(CellCoord a, CellCoord b) => !a.Equals(b);
    }
}
