using System.Collections.Generic;
using Tactics.Runtime.Domain.Combat;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Samples standable stacked Cells and Obstacle occupancy inside a posed GridVolume.
    /// </summary>
    public static class GridBakeSampler
    {
        public const float SurfaceTolerance = 0.5f;
        public const float Headroom = 2f;
        private const float SampleEpsilon = 0.01f;

        public const string DifficultTerrainTag = "DifficultTerrain";

        public static GridBakeResult Bake(GridVolume volume)
        {
            if (volume == null)
            {
                throw new System.ArgumentNullException(nameof(volume));
            }

            if (volume.GroundLayers.value == 0)
            {
                throw new System.InvalidOperationException("GridVolume requires at least one Ground layer before baking.");
            }

            if (volume.ObstacleLayers.value == 0)
            {
                throw new System.InvalidOperationException("GridVolume requires at least one Obstacle layer before baking.");
            }

            Vector3 previousOrigin = GridWorld.Origin;
            float previousYaw = GridWorld.YawDegrees;
            GridWorld.Configure(volume.Origin, volume.Yaw);
            try
            {
                var standable = new List<CellCoord>();
                var obstacles = new List<CellCoord>();
                var difficultTerrain = new List<CellCoord>();
                DifficultTerrainVolume[] volumes = Object.FindObjectsByType<DifficultTerrainVolume>(FindObjectsInactive.Exclude);
                int range = CandidateRange(volume);
                int layerCount = LayerCount(volume);
                for (int q = -range; q <= range; q++)
                {
                    for (int r = -range; r <= range; r++)
                    {
                        for (int layer = 0; layer < layerCount; layer++)
                        {
                            var cell = new CellCoord(q, r, layer);
                            Vector3 local = GridWorld.ToLocal(cell);
                            bool occupied = HasBlockingObstacle(volume, cell);
                            if (occupied && volume.IntersectsCellBounds(local))
                            {
                                obstacles.Add(cell);
                            }

                            if (!volume.ContainsCellBounds(local))
                            {
                                continue;
                            }

                            if (occupied || !IsStandable(volume, cell))
                            {
                                continue;
                            }

                            standable.Add(cell);
                            if (IsDifficultTerrain(cell, volumes))
                            {
                                difficultTerrain.Add(cell);
                            }
                        }
                    }
                }

                return new GridBakeResult(standable.ToArray(), obstacles.ToArray(), difficultTerrain.ToArray());
            }
            finally
            {
                GridWorld.Configure(previousOrigin, previousYaw);
            }
        }

        public static bool IsDifficultTerrain(CellCoord cell, DifficultTerrainVolume[] volumes)
        {
            Vector3 world = GridWorld.ToWorld(cell, 0.25f);
            Collider[] hits = Physics.OverlapSphere(world, 0.75f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider hit = hits[i];
                if (hit != null && hit.CompareTag(DifficultTerrainTag))
                {
                    return true;
                }
            }

            if (volumes == null)
            {
                return false;
            }

            Vector3 sample = GridWorld.ToWorld(cell);
            for (int i = 0; i < volumes.Length; i++)
            {
                DifficultTerrainVolume volume = volumes[i];
                if (volume != null && volume.ContainsWorldPoint(sample))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsStandable(GridVolume volume, CellCoord cell)
        {
            Vector3 world = GridWorld.ToWorld(cell);
            float layerY = volume.Origin.y + cell.layer * GridWorld.LayerHeight;
            Vector3 rayOrigin = new Vector3(world.x, layerY + SurfaceTolerance + SampleEpsilon, world.z);
            float rayLength = SurfaceTolerance * 2f + SampleEpsilon * 2f;
            if (!Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, rayLength, volume.GroundLayers, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            if (Mathf.Abs(hit.point.y - layerY) > SurfaceTolerance)
            {
                return false;
            }

            Vector3 headStart = hit.point + Vector3.up * SampleEpsilon;
            float headDistance = Headroom - SampleEpsilon;
            if (!Physics.Raycast(headStart, Vector3.up, out RaycastHit ceiling, headDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return true;
            }

            float nextLayerY = layerY + GridWorld.LayerHeight;
            return Mathf.Abs(ceiling.point.y - nextLayerY) <= SurfaceTolerance;
        }

        public static bool HasBlockingObstacle(GridVolume volume, CellCoord cell)
        {
            Vector3 world = GridWorld.ToWorld(cell);
            float layerBase = volume.Origin.y + cell.layer * GridWorld.LayerHeight;
            Vector3 center = new Vector3(world.x, layerBase + GridWorld.LayerHeight * 0.5f, world.z);
            Vector3 halfExtents = Vector3.one * (GridWorld.CellBoundSize * 0.5f);
            return Physics.CheckBox(
                center,
                halfExtents,
                GridWorld.YawRotation,
                volume.ObstacleLayers,
                QueryTriggerInteraction.Ignore);
        }

        public static int LayerCount(GridVolume volume)
        {
            if (volume == null)
            {
                throw new System.ArgumentNullException(nameof(volume));
            }

            return Mathf.Max(0, Mathf.FloorToInt((volume.Height + SampleEpsilon) / GridWorld.LayerHeight));
        }

        private static int CandidateRange(GridVolume volume)
        {
            float halfDiagonal = 0.5f * Mathf.Sqrt(volume.Length * volume.Length + volume.Width * volume.Width);
            float reach = halfDiagonal + GridWorld.CellBoundSize;
            return Mathf.CeilToInt(reach / Hex.Size) + 2;
        }
    }
}
