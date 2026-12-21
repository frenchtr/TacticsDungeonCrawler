using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Grid
{
    public static class Square
    {
        public const float CellSize = 2f;

        public static readonly CellCoord[] Neighbors =
        {
            new CellCoord(1, 0),
            new CellCoord(1, 1),
            new CellCoord(0, 1),
            new CellCoord(-1, 1),
            new CellCoord(-1, 0),
            new CellCoord(-1, -1),
            new CellCoord(0, -1),
            new CellCoord(1, -1),
        };

        public static int Distance(CellCoord a, CellCoord b)
        {
            int dx = CombatMath.Abs(a.x - b.x);
            int dz = CombatMath.Abs(a.z - b.z);
            return CombatMath.Max(dx, dz);
        }

        public static bool InBounds(CellCoord cell, int width, int height)
        {
            return cell.x >= 0 && cell.z >= 0 && cell.x < width && cell.z < height;
        }

        public static IEnumerable<CellCoord> MapCells(int width, int height)
        {
            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    yield return new CellCoord(x, z);
                }
            }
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

            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                int x = RoundToInt(a.x + (b.x - a.x) * t);
                int z = RoundToInt(a.z + (b.z - a.z) * t);
                line.Add(new CellCoord(x, z));
            }

            return line;
        }

        public static void Area(CellCoord center, int radius, HashSet<CellCoord> into)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dz = -radius; dz <= radius; dz++)
                {
                    into.Add(new CellCoord(center.x + dx, center.z + dz));
                }
            }
        }

        private static int RoundToInt(float value)
        {
            return (int)Math.Round(value, MidpointRounding.ToEven);
        }
    }
}
