using System;

namespace Tactics.Runtime.Domain.Combat
{
    [System.Serializable]
    public struct CellCoord : IEquatable<CellCoord>
    {
        public int q;
        public int r;

        public CellCoord(int q, int r)
        {
            this.q = q;
            this.r = r;
        }

        public static CellCoord None => new CellCoord(-1, -1);

        public static CellCoord operator +(CellCoord a, CellCoord b)
        {
            return new CellCoord(a.q + b.q, a.r + b.r);
        }

        public static bool operator ==(CellCoord a, CellCoord b)
        {
            return a.q == b.q && a.r == b.r;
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
                return (this.q * 397) ^ this.r;
            }
        }

        public override string ToString()
        {
            return this.q + "," + this.r;
        }
    }
}
