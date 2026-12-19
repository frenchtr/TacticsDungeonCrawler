using System.Collections.Generic;
using UnityEngine;

namespace Tactics.Combat
{
    public static class Hex
    {
        public const float Size = 1f;
        public static readonly float Sqrt3 = Mathf.Sqrt(3f);

        public static readonly Vector2Int[] Neighbors =
        {
            new Vector2Int(1, 0),
            new Vector2Int(1, -1),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0),
            new Vector2Int(-1, 1),
            new Vector2Int(0, 1),
        };

        public static int Distance(Vector2Int a, Vector2Int b)
        {
            int dq = a.x - b.x;
            int dr = a.y - b.y;
            int ds = -dq - dr;
            return Mathf.Max(Mathf.Abs(dq), Mathf.Max(Mathf.Abs(dr), Mathf.Abs(ds)));
        }

        public static bool InRadius(Vector2Int c, int radius)
        {
            int s = -c.x - c.y;
            return Mathf.Abs(c.x) <= radius && Mathf.Abs(c.y) <= radius && Mathf.Abs(s) <= radius;
        }

        public static IEnumerable<Vector2Int> MapCells(int radius)
        {
            for (int q = -radius; q <= radius; q++)
            {
                int rMin = Mathf.Max(-radius, -q - radius);
                int rMax = Mathf.Min(radius, -q + radius);
                for (int r = rMin; r <= rMax; r++)
                    yield return new Vector2Int(q, r);
            }
        }

        public static Vector3 ToWorld(Vector2Int c, float y = 0f)
        {
            float x = Size * Sqrt3 * (c.x + c.y * 0.5f);
            float z = Size * 1.5f * c.y;
            return new Vector3(x, y, z);
        }

        public static Vector2Int FromWorld(Vector3 p)
        {
            float q = (Sqrt3 / 3f * p.x - 1f / 3f * p.z) / Size;
            float r = (2f / 3f * p.z) / Size;
            return Round(q, r);
        }

        public static Vector2Int Round(float q, float r)
        {
            float s = -q - r;
            int rq = Mathf.RoundToInt(q);
            int rr = Mathf.RoundToInt(r);
            int rs = Mathf.RoundToInt(s);
            float dq = Mathf.Abs(rq - q);
            float dr = Mathf.Abs(rr - r);
            float ds = Mathf.Abs(rs - s);
            if (dq > dr && dq > ds) rq = -rr - rs;
            else if (dr > ds) rr = -rq - rs;
            return new Vector2Int(rq, rr);
        }

        public static List<Vector2Int> Line(Vector2Int a, Vector2Int b)
        {
            int n = Distance(a, b);
            var line = new List<Vector2Int>(n + 1);
            if (n == 0)
            {
                line.Add(a);
                return line;
            }

            float aq = a.x + 1e-6f, ar = a.y + 1e-6f, as_ = -a.x - a.y - 2e-6f;
            float bq = b.x + 1e-6f, br = b.y + 1e-6f, bs = -b.x - b.y - 2e-6f;
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                line.Add(Round(Mathf.Lerp(aq, bq, t), Mathf.Lerp(ar, br, t), Mathf.Lerp(as_, bs, t)));
            }
            return line;
        }

        public static void Disk(Vector2Int center, int radius, HashSet<Vector2Int> into)
        {
            for (int dq = -radius; dq <= radius; dq++)
            {
                int rMin = Mathf.Max(-radius, -dq - radius);
                int rMax = Mathf.Min(radius, -dq + radius);
                for (int dr = rMin; dr <= rMax; dr++)
                    into.Add(new Vector2Int(center.x + dq, center.y + dr));
            }
        }

        static Vector2Int Round(float q, float r, float s)
        {
            int rq = Mathf.RoundToInt(q);
            int rr = Mathf.RoundToInt(r);
            int rs = Mathf.RoundToInt(s);
            float dq = Mathf.Abs(rq - q);
            float dr = Mathf.Abs(rr - r);
            float ds = Mathf.Abs(rs - s);
            if (dq > dr && dq > ds) rq = -rr - rs;
            else if (dr > ds) rr = -rq - rs;
            return new Vector2Int(rq, rr);
        }
    }
}
