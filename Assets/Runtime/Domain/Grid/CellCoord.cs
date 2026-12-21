using System;

namespace Tactics.Runtime.Domain.Grid
{
    [System.Serializable]
    public struct CellCoord : IEquatable<CellCoord>
    {
        public int x;
        public int z;

        public CellCoord(int x, int z)
        {
            this.x = x;
            this.z = z;
        }

        public static CellCoord None => new CellCoord(-1, -1);

        public static CellCoord operator +(CellCoord a, CellCoord b)
        {
            return new CellCoord(a.x + b.x, a.z + b.z);
        }

        public static bool operator ==(CellCoord a, CellCoord b)
        {
            return a.x == b.x && a.z == b.z;
        }

        public static bool operator !=(CellCoord a, CellCoord b)
        {
            return !(a == b);
        }

        public bool Equals(CellCoord other)
        {
            return this == other;
        }

        public override bool Equals(object obj)
        {
            return obj is CellCoord other && this.Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (this.x * 397) ^ this.z;
            }
        }

        public override string ToString()
        {
            return this.x + "," + this.z;
        }
    }
}
