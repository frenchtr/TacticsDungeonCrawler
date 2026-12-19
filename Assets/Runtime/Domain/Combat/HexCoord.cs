using System;

namespace Tactics.Runtime.Domain.Combat
{
    [System.Serializable]
    public struct HexCoord : IEquatable<HexCoord>
    {
        public int q;
        public int r;

        public HexCoord(int q, int r)
        {
            this.q = q;
            this.r = r;
        }

        public static HexCoord None => new HexCoord(-1, -1);

        public static HexCoord operator +(HexCoord a, HexCoord b)
        {
            return new HexCoord(a.q + b.q, a.r + b.r);
        }

        public static bool operator ==(HexCoord a, HexCoord b)
        {
            return a.q == b.q && a.r == b.r;
        }

        public static bool operator !=(HexCoord a, HexCoord b)
        {
            return !(a == b);
        }

        public bool Equals(HexCoord other)
        {
            return this == other;
        }

        public override bool Equals(object obj)
        {
            return obj is HexCoord other && this.Equals(other);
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
