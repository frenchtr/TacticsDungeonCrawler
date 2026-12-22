using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Presentation.Combat;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Cameras
{
    /// <summary>
    /// Frames Combat on a rectangular Grid and sizes zoom and pan from Encounter width and height.
    /// </summary>
    public static class ArenaFraming
    {
        public const float DefaultYaw = 45f;
        public const float DefaultPitch = 35f;
        public const float MinZoom = 4.5f;
        public const float CellHalfExtent = 0.96f;
        public const float CellBottomY = -0.25f;
        public const float CellTopY = 0f;
        public const float ViewportEdgeMargin = 0.01f;
        public static readonly Vector3 CameraLocalPosition = new Vector3(0f, 11.47f, -16.38f);

        public static Vector3 LookCenter(int width, int height)
        {
            return GridWorld.ToWorld(new CellCoord((width - 1) / 2, (height - 1) / 2));
        }

        public static float StartOrthographicSize(int width, int height, float aspect)
        {
            float safeAspect = aspect > 0f ? aspect : 4f / 3f;
            Vector3 center = LookCenter(width, height);
            Quaternion rigRotation = Quaternion.Euler(0f, DefaultYaw, 0f);
            Vector3 cameraPosition = center + rigRotation * CameraLocalPosition;
            Quaternion cameraRotation = rigRotation * Quaternion.Euler(DefaultPitch, 0f, 0f);
            Vector3 right = cameraRotation * Vector3.right;
            Vector3 up = cameraRotation * Vector3.up;
            float required = MinZoom;

            foreach (Vector3 corner in GridSlabCorners(width, height))
            {
                Vector3 delta = corner - cameraPosition;
                float horizontal = Mathf.Abs(Vector3.Dot(delta, right));
                float vertical = Mathf.Abs(Vector3.Dot(delta, up));
                required = Mathf.Max(required, vertical, horizontal / safeAspect);
            }

            return required * (1f + ViewportEdgeMargin);
        }

        public static float MaxZoom(float startOrthographicSize)
        {
            return startOrthographicSize;
        }

        public static float PanLimit(int width, int height)
        {
            Vector3 center = LookCenter(width, height);
            float minX = -CellHalfExtent;
            float maxX = (width - 1) * GridWorld.CellSize + CellHalfExtent;
            float minZ = -CellHalfExtent;
            float maxZ = (height - 1) * GridWorld.CellSize + CellHalfExtent;
            float panX = Mathf.Max(center.x - minX, maxX - center.x);
            float panZ = Mathf.Max(center.z - minZ, maxZ - center.z);
            return Mathf.Max(panX, panZ);
        }

        public static Vector3[] GridSlabCorners(int width, int height)
        {
            float minX = -CellHalfExtent;
            float maxX = (width - 1) * GridWorld.CellSize + CellHalfExtent;
            float minZ = -CellHalfExtent;
            float maxZ = (height - 1) * GridWorld.CellSize + CellHalfExtent;
            return new[]
            {
                new Vector3(minX, CellBottomY, minZ),
                new Vector3(minX, CellBottomY, maxZ),
                new Vector3(maxX, CellBottomY, minZ),
                new Vector3(maxX, CellBottomY, maxZ),
                new Vector3(minX, CellTopY, minZ),
                new Vector3(minX, CellTopY, maxZ),
                new Vector3(maxX, CellTopY, minZ),
                new Vector3(maxX, CellTopY, maxZ)
            };
        }

        public static Vector3[] CellSlabCorners(CellCoord cell)
        {
            Vector3 origin = GridWorld.ToWorld(cell);
            float minX = origin.x - CellHalfExtent;
            float maxX = origin.x + CellHalfExtent;
            float minZ = origin.z - CellHalfExtent;
            float maxZ = origin.z + CellHalfExtent;
            return new[]
            {
                new Vector3(minX, CellBottomY, minZ),
                new Vector3(minX, CellBottomY, maxZ),
                new Vector3(maxX, CellBottomY, minZ),
                new Vector3(maxX, CellBottomY, maxZ),
                new Vector3(minX, CellTopY, minZ),
                new Vector3(minX, CellTopY, maxZ),
                new Vector3(maxX, CellTopY, minZ),
                new Vector3(maxX, CellTopY, maxZ)
            };
        }

        public static bool IsInsideCameraView(Camera camera, Vector3 worldPoint)
        {
            if (camera == null)
            {
                return false;
            }

            Vector3 viewport = camera.WorldToViewportPoint(worldPoint);
            return viewport.z > 0f
                && viewport.x >= 0f
                && viewport.x <= 1f
                && viewport.y >= 0f
                && viewport.y <= 1f;
        }

        public static bool IsCellInsideCameraView(Camera camera, CellCoord cell)
        {
            Vector3[] corners = CellSlabCorners(cell);
            for (int i = 0; i < corners.Length; i++)
            {
                if (!IsInsideCameraView(camera, corners[i]))
                {
                    return false;
                }
            }

            return IsInsideCameraView(camera, GridWorld.ToWorld(cell));
        }
    }
}
