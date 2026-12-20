using System;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Presentation.Content;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Authored ground-layer Cells produced by an editor Grid bake.
    /// </summary>
    [CreateAssetMenu(menuName = "Tactics/Baked Grid")]
    public sealed class BakedGrid : ScriptableObject
    {
        [SerializeField] private Vector3 origin;
        [SerializeField] private float yaw;
        [SerializeField] private CellCoordData[] cells;

        public Vector3 Origin => this.origin;
        public float Yaw => this.yaw;
        public bool HasCells => this.cells != null && this.cells.Length > 0;

        public CellCoord[] CopyCells()
        {
            if (this.cells == null || this.cells.Length == 0)
            {
                return Array.Empty<CellCoord>();
            }

            var copy = new CellCoord[this.cells.Length];
            for (int i = 0; i < this.cells.Length; i++)
            {
                copy[i] = this.cells[i] == null ? CellCoord.None : this.cells[i].ToCellCoord();
            }

            return copy;
        }

        public void SetBake(Vector3 gridOrigin, float gridYaw, CellCoord[] bakedCells)
        {
            this.origin = gridOrigin;
            this.yaw = gridYaw;
            if (bakedCells == null || bakedCells.Length == 0)
            {
                this.cells = Array.Empty<CellCoordData>();
                return;
            }

            this.cells = new CellCoordData[bakedCells.Length];
            for (int i = 0; i < bakedCells.Length; i++)
            {
                this.cells[i] = new CellCoordData(bakedCells[i].q, bakedCells[i].r);
            }
        }
    }
}
