using System;
using System.Collections.Generic;

namespace Tactics.Runtime.Domain.Combat
{
    public static class Hex
    {
        public const float Size = 1f;
        public static readonly float Sqrt3 = (float)Math.Sqrt(3f);

        public static readonly CellCoord[] Neighbors =
        {
            new CellCoord(1, 0),
            new CellCoord(1, -1),
            new CellCoord(0, -1),
            new CellCoord(-1, 0),
            new CellCoord(-1, 1),
            new CellCoord(0, 1),
        };

        public static int Distance(CellCoord a, CellCoord b)
        {
            int dq = a.q - b.q;
            int dr = a.r - b.r;
            int ds = -dq - dr;
            return CombatMath.Max(CombatMath.Abs(dq), CombatMath.Max(CombatMath.Abs(dr), CombatMath.Abs(ds)));
        }

        public static bool InRadius(CellCoord c, int radius)
        {
            int s = -c.q - c.r;
            return CombatMath.Abs(c.q) <= radius && CombatMath.Abs(c.r) <= radius && CombatMath.Abs(s) <= radius;
        }

        public static IEnumerable<CellCoord> MapCells(int radius)
        {
            for (int q = -radius; q <= radius; q++)
            {
                int rMin = CombatMath.Max(-radius, -q - radius);
                int rMax = CombatMath.Min(radius, -q + radius);
                for (int r = rMin; r <= rMax; r++)
                {
                    yield return new CellCoord(q, r);
                }
            }
        }

        public static CellCoord Round(float q, float r)
        {
            float s = -q - r;
            int rq = RoundToInt(q);
            int rr = RoundToInt(r);
            int rs = RoundToInt(s);
            float dq = CombatMath.Abs(rq - q);
            float dr = CombatMath.Abs(rr - r);
            float ds = CombatMath.Abs(rs - s);
            if (dq > dr && dq > ds)
            {
                rq = -rr - rs;
            }
            else if (dr > ds)
            {
                rr = -rq - rs;
            }

            return new CellCoord(rq, rr);
        }

        public static List<CellCoord> Line(CellCoord a, CellCoord b)
        {
            int n = Distance(a, b);
            var line = new List<CellCoord>(n + 1);
            if (n == 0)
            {
                line.Add(a);
                return line;
            }

            float aq = a.q + 1e-6f;
            float ar = a.r + 1e-6f;
            float as_ = -a.q - a.r - 2e-6f;
            float bq = b.q + 1e-6f;
            float br = b.r + 1e-6f;
            float bs = -b.q - b.r - 2e-6f;
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                CellCoord planar = Round(Lerp(aq, bq, t), Lerp(ar, br, t), Lerp(as_, bs, t));
                line.Add(new CellCoord(planar.q, planar.r, a.layer));
            }

            return line;
        }

        public static void Disk(CellCoord center, int radius, HashSet<CellCoord> into)
        {
            for (int dq = -radius; dq <= radius; dq++)
            {
                int rMin = CombatMath.Max(-radius, -dq - radius);
                int rMax = CombatMath.Min(radius, -dq + radius);
                for (int dr = rMin; dr <= rMax; dr++)
                {
                    into.Add(new CellCoord(center.q + dq, center.r + dr, center.layer));
                }
            }
        }

        private static CellCoord Round(float q, float r, float s)
        {
            int rq = RoundToInt(q);
            int rr = RoundToInt(r);
            int rs = RoundToInt(s);
            float dq = CombatMath.Abs(rq - q);
            float dr = CombatMath.Abs(rr - r);
            float ds = CombatMath.Abs(rs - s);
            if (dq > dr && dq > ds)
            {
                rq = -rr - rs;
            }
            else if (dr > ds)
            {
                rr = -rq - rs;
            }

            return new CellCoord(rq, rr);
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        private static int RoundToInt(float value)
        {
            return (int)Math.Round(value, MidpointRounding.ToEven);
        }
    }
}
