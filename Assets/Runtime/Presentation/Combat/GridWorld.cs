using Tactics.Runtime.Domain.Combat;
using UnityEngine;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Presentation.Combat
{
    public static class GridWorld
    {
        public static Vector3 ToWorld(CellCoord c, float y = 0f)
        {
            float x = Hex.Size * Hex.Sqrt3 * (c.q + c.r * 0.5f);
            float z = Hex.Size * 1.5f * c.r;
            return new Vector3(x, y, z);
        }

        public static CellCoord FromWorld(Vector3 p)
        {
            float q = (Hex.Sqrt3 / 3f * p.x - 1f / 3f * p.z) / Hex.Size;
            float r = (2f / 3f * p.z) / Hex.Size;
            return Hex.Round(q, r);
        }
    }
}
