using System;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Presentation.Content;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Authored stacked Cells, Obstacle occupancy, and Difficult Terrain produced by an editor Grid bake.
    /// </summary>
    [CreateAssetMenu(menuName = "Tactics/Baked Grid")]
    public sealed class BakedGrid : ScriptableObject
    {
        [SerializeField] private Vector3 origin;
        [SerializeField] private float yaw;
        [SerializeField] private CellCoordData[] cells;
        [SerializeField] private CellCoordData[] obstacles;
        [SerializeField] private CellCoordData[] difficultTerrainCells;

        public Vector3 Origin => this.origin;
        public float Yaw => this.yaw;
        public bool HasCells => this.cells != null && this.cells.Length > 0;

        public CellCoord[] CopyCells()
        {
            return CopyCoords(this.cells);
        }

        public CellCoord[] CopyObstacles()
        {
            return CopyCoords(this.obstacles);
        }

        public CellCoord[] CopyDifficultTerrainCells()
        {
            return CopyCoords(this.difficultTerrainCells);
        }

        public void SetBake(Vector3 gridOrigin, float gridYaw, CellCoord[] bakedCells)
        {
            this.SetBake(gridOrigin, gridYaw, bakedCells, System.Array.Empty<CellCoord>(), System.Array.Empty<CellCoord>());
        }

        public void SetBake(Vector3 gridOrigin, float gridYaw, CellCoord[] bakedCells, CellCoord[] bakedObstacles, CellCoord[] bakedDifficultTerrainCells)
        {
            this.origin = gridOrigin;
            this.yaw = gridYaw;
            this.cells = ToCoordData(bakedCells);
            this.obstacles = ToCoordData(bakedObstacles);
            this.difficultTerrainCells = ToCoordData(bakedDifficultTerrainCells);
        }

        private static CellCoord[] CopyCoords(CellCoordData[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<CellCoord>();
            }

            var copy = new CellCoord[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                copy[i] = source[i] == null ? CellCoord.None : source[i].ToCellCoord();
            }

            return copy;
        }

        private static CellCoordData[] ToCoordData(CellCoord[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<CellCoordData>();
            }

            var copy = new CellCoordData[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                copy[i] = new CellCoordData(source[i].q, source[i].r, source[i].layer);
            }

            return copy;
        }
    }
}
