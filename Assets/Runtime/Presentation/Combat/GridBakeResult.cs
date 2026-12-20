using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Standable Cells and Difficult Terrain Cells produced by a ground Grid bake.
    /// </summary>
    public sealed class GridBakeResult
    {
        public GridBakeResult(CellCoord[] cells, CellCoord[] difficultTerrainCells)
        {
            this.Cells = cells ?? System.Array.Empty<CellCoord>();
            this.DifficultTerrainCells = difficultTerrainCells ?? System.Array.Empty<CellCoord>();
        }

        public CellCoord[] Cells { get; }

        public CellCoord[] DifficultTerrainCells { get; }
    }
}
