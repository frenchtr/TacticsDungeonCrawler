using System;
using Tactics.Runtime.Domain.Grid;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    public static class GridWorld
    {
        public const float CellSize = Square.CellSize;

        public static Vector3 ToWorld(CellCoord c, float y = 0f)
        {
            return new Vector3(c.x * CellSize, y, c.z * CellSize);
        }

        public static CellCoord FromWorld(Vector3 p)
        {
            int x = (int)Math.Round(p.x / CellSize, MidpointRounding.ToEven);
            int z = (int)Math.Round(p.z / CellSize, MidpointRounding.ToEven);
            return new CellCoord(x, z);
        }
    }
}
