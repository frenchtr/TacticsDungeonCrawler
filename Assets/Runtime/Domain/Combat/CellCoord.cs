using System;

namespace Tactics.Runtime.Domain.Combat
{
    [System.Serializable]
    public struct CellCoord : IEquatable<CellCoord>
    {
        public int q;
        public int r;
        public int layer;

        public CellCoord(int q, int r)
            : this(q, r, 0)
        {
        }

        public CellCoord(int q, int r, int layer)
        {
            this.q = q;
            this.r = r;
            this.layer = layer;
        }

        public static CellCoord None => new CellCoord(-1, -1);

        public static CellCoord operator +(CellCoord a, CellCoord b)
        {
            return new CellCoord(a.q + b.q, a.r + b.r, a.layer + b.layer);
        }

        public static bool operator ==(CellCoord a, CellCoord b)
        {
            return a.q == b.q && a.r == b.r && a.layer == b.layer;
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
                int hash = (this.q * 397) ^ this.r;
                return (hash * 397) ^ this.layer;
            }
        }

        public override string ToString()
        {
            return this.q + "," + this.r + "," + this.layer;
        }
    }
}
