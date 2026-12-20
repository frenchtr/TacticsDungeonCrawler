using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Standable Cells, Obstacle occupancy, and Difficult Terrain Cells produced by a Grid bake.
    /// </summary>
    public sealed class GridBakeResult
    {
        public GridBakeResult(CellCoord[] cells, CellCoord[] obstacles, CellCoord[] difficultTerrainCells)
        {
            this.Cells = cells ?? System.Array.Empty<CellCoord>();
            this.Obstacles = obstacles ?? System.Array.Empty<CellCoord>();
            this.DifficultTerrainCells = difficultTerrainCells ?? System.Array.Empty<CellCoord>();
        }

        public CellCoord[] Cells { get; }

        public CellCoord[] Obstacles { get; }

        public CellCoord[] DifficultTerrainCells { get; }
    }
}
