using Tactics.Runtime.Domain.Combat;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    public static class GridWorld
    {
        public const float LayerHeight = 2f;
        public const float CellBoundSize = 2f;

        private static Vector3 origin;
        private static float yawDegrees;

        public static Vector3 Origin => origin;
        public static float YawDegrees => yawDegrees;

        public static void Configure(Vector3 gridOrigin, float gridYawDegrees)
        {
            origin = gridOrigin;
            yawDegrees = gridYawDegrees;
        }

        public static void Reset()
        {
            Configure(Vector3.zero, 0f);
        }

        public static Vector3 ToLocal(CellCoord c, float y = 0f)
        {
            float x = Hex.Size * Hex.Sqrt3 * (c.q + c.r * 0.5f);
            float z = Hex.Size * 1.5f * c.r;
            return new Vector3(x, c.layer * LayerHeight + y, z);
        }

        public static Vector3 ToWorld(CellCoord c, float y = 0f)
        {
            Vector3 local = ToLocal(c, y);
            Quaternion yaw = Quaternion.Euler(0f, yawDegrees, 0f);
            return origin + yaw * local;
        }

        public static CellCoord FromWorld(Vector3 p)
        {
            Quaternion inverseYaw = Quaternion.Euler(0f, -yawDegrees, 0f);
            Vector3 local = inverseYaw * (p - origin);
            float q = (Hex.Sqrt3 / 3f * local.x - 1f / 3f * local.z) / Hex.Size;
            float r = (2f / 3f * local.z) / Hex.Size;
            return Hex.Round(q, r);
        }

        public static Quaternion YawRotation => Quaternion.Euler(0f, yawDegrees, 0f);
    }
}
