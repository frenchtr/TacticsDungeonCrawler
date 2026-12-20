using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Presentation.Content;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Playable Encounter space. Owns the Grid volume, bake, and overrides.
    /// Combat loads the Grid from this space. One Grid is active at a time.
    /// </summary>
    public sealed class EncounterSpace : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private GridVolume volume;
        [SerializeField] private BakedGrid bakedGrid;

        [Header("Overrides")]
        [Tooltip("Baked Cells removed from the Grid when Combat loads this space.")]
        [SerializeField] private CellCoordData[] unstandableOverrides;
        [Tooltip("Extra standable Cells added to the Grid when Combat loads this space.")]
        [SerializeField] private CellCoordData[] standableOverrides;

        public GridVolume Volume => this.volume;
        public BakedGrid BakedGrid => this.ResolveBake();
        public bool HasBake
        {
            get
            {
                BakedGrid bake = this.ResolveBake();
                return bake != null && bake.HasCells;
            }
        }

        public void SetVolume(GridVolume gridVolume)
        {
            this.volume = gridVolume;
        }

        public void SetBakedGrid(BakedGrid grid)
        {
            this.bakedGrid = grid;
        }

        public void ConfigureWorld()
        {
            BakedGrid bake = this.RequireBake();
            GridWorld.Configure(bake.Origin, bake.Yaw);
        }

        public CellCoord[] LoadCells()
        {
            BakedGrid bake = this.RequireBake();
            var cells = new HashSet<CellCoord>();
            foreach (CellCoord cell in bake.CopyCells())
            {
                cells.Add(cell);
            }

            this.ApplyOverrides(cells);
            if (cells.Count == 0)
            {
                throw new InvalidOperationException("EncounterSpace Grid has no Cells after bake and overrides.");
            }

            var copy = new CellCoord[cells.Count];
            cells.CopyTo(copy);
            return copy;
        }

        public CellCoord[] LoadObstacles()
        {
            return this.RequireBake().CopyObstacles();
        }

        public CellCoord[] LoadDifficultTerrainCells()
        {
            return this.RequireBake().CopyDifficultTerrainCells();
        }

        private BakedGrid ResolveBake()
        {
            if (this.bakedGrid != null)
            {
                return this.bakedGrid;
            }

            return this.volume != null ? this.volume.BakedGrid : null;
        }

        private BakedGrid RequireBake()
        {
            BakedGrid bake = this.ResolveBake();
            if (bake == null || !bake.HasCells)
            {
                throw new InvalidOperationException("EncounterSpace requires a baked Grid.");
            }

            return bake;
        }

        private void ApplyOverrides(HashSet<CellCoord> cells)
        {
            this.RemoveUnstandable(cells);
            this.AddStandable(cells);
        }

        private void RemoveUnstandable(HashSet<CellCoord> cells)
        {
            if (this.unstandableOverrides == null)
            {
                return;
            }

            for (int i = 0; i < this.unstandableOverrides.Length; i++)
            {
                CellCoordData data = this.unstandableOverrides[i];
                if (data == null)
                {
                    continue;
                }

                cells.Remove(data.ToCellCoord());
            }
        }

        private void AddStandable(HashSet<CellCoord> cells)
        {
            if (this.standableOverrides == null)
            {
                return;
            }

            for (int i = 0; i < this.standableOverrides.Length; i++)
            {
                CellCoordData data = this.standableOverrides[i];
                if (data == null)
                {
                    continue;
                }

                cells.Add(data.ToCellCoord());
            }
        }
    }
}
