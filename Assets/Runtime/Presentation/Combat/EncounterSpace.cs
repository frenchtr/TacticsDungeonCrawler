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
    /// Overrides apply after bake.
    /// </summary>
    public sealed class EncounterSpace : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private GridVolume volume;
        [SerializeField] private BakedGrid bakedGrid;

        [Header("Overrides")]
        [Tooltip("Baked Cells removed from the Grid when Combat loads this space.")]
        [SerializeField] private CellCoordData[] unstandableOverrides;
        [Tooltip("Extra standable Cells added to the Grid when Combat loads this space. A Cell is added only if it sits fully inside the volume.")]
        [SerializeField] private CellCoordData[] standableOverrides;
        [Tooltip("Standable Cells marked as Difficult Terrain after bake.")]
        [SerializeField] private CellCoordData[] difficultTerrainOverrides;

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

        public bool HasOverrides => this.HasAny(this.unstandableOverrides)
            || this.HasAny(this.standableOverrides)
            || this.HasAny(this.difficultTerrainOverrides);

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
            var standable = new HashSet<CellCoord>(this.LoadCells());
            var obstacles = new List<CellCoord>();
            foreach (CellCoord obstacle in this.RequireBake().CopyObstacles())
            {
                if (!standable.Contains(obstacle))
                {
                    obstacles.Add(obstacle);
                }
            }

            return obstacles.ToArray();
        }

        public CellCoord[] LoadDifficultTerrainCells()
        {
            BakedGrid bake = this.RequireBake();
            var standable = new HashSet<CellCoord>(this.LoadCells());
            var difficultTerrain = new HashSet<CellCoord>();
            foreach (CellCoord cell in bake.CopyDifficultTerrainCells())
            {
                if (standable.Contains(cell))
                {
                    difficultTerrain.Add(cell);
                }
            }

            this.AddDifficultTerrainOverrides(difficultTerrain, standable);
            var copy = new CellCoord[difficultTerrain.Count];
            difficultTerrain.CopyTo(copy);
            return copy;
        }

        public bool IsStandable(CellCoord cell)
        {
            if (!this.HasBake)
            {
                return false;
            }

            foreach (CellCoord loaded in this.LoadCells())
            {
                if (loaded == cell)
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsDifficultTerrain(CellCoord cell)
        {
            if (!this.HasBake)
            {
                return false;
            }

            foreach (CellCoord loaded in this.LoadDifficultTerrainCells())
            {
                if (loaded == cell)
                {
                    return true;
                }
            }

            return false;
        }

        public bool CellSitsFullyInsideVolume(CellCoord cell)
        {
            if (this.volume == null)
            {
                throw new InvalidOperationException("EncounterSpace requires a GridVolume to test Cell bounds.");
            }

            this.ConfigureWorldForVolumeCheck();
            Vector3 world = GridWorld.ToWorld(cell);
            Vector3 local = this.volume.transform.InverseTransformPoint(world);
            return this.volume.ContainsCellBounds(local);
        }

        public void PaintUnstandable(CellCoord cell)
        {
            this.RequireBake();
            this.RemoveOverride(ref this.standableOverrides, cell);
            this.RemoveOverride(ref this.difficultTerrainOverrides, cell);
            this.AddOverride(ref this.unstandableOverrides, cell);
        }

        public bool PaintStandable(CellCoord cell)
        {
            this.RequireBake();
            if (!this.CellSitsFullyInsideVolume(cell))
            {
                return false;
            }

            this.RemoveOverride(ref this.unstandableOverrides, cell);
            if (!this.IsBakedCell(cell))
            {
                this.AddOverride(ref this.standableOverrides, cell);
            }

            return true;
        }

        public bool PaintDifficultTerrain(CellCoord cell)
        {
            this.RequireBake();
            if (!this.IsStandable(cell))
            {
                return false;
            }

            this.AddOverride(ref this.difficultTerrainOverrides, cell);
            return true;
        }

        public void ClearOverride(CellCoord cell)
        {
            this.RemoveOverride(ref this.unstandableOverrides, cell);
            this.RemoveOverride(ref this.standableOverrides, cell);
            this.RemoveOverride(ref this.difficultTerrainOverrides, cell);
        }

        public void ClearOverrides()
        {
            this.unstandableOverrides = Array.Empty<CellCoordData>();
            this.standableOverrides = Array.Empty<CellCoordData>();
            this.difficultTerrainOverrides = Array.Empty<CellCoordData>();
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

                CellCoord cell = data.ToCellCoord();
                if (!this.CellSitsFullyInsideVolume(cell))
                {
                    continue;
                }

                cells.Add(cell);
            }
        }

        private void AddDifficultTerrainOverrides(HashSet<CellCoord> difficultTerrain, HashSet<CellCoord> standable)
        {
            if (this.difficultTerrainOverrides == null)
            {
                return;
            }

            for (int i = 0; i < this.difficultTerrainOverrides.Length; i++)
            {
                CellCoordData data = this.difficultTerrainOverrides[i];
                if (data == null)
                {
                    continue;
                }

                CellCoord cell = data.ToCellCoord();
                if (standable.Contains(cell))
                {
                    difficultTerrain.Add(cell);
                }
            }
        }

        private bool IsBakedCell(CellCoord cell)
        {
            foreach (CellCoord baked in this.RequireBake().CopyCells())
            {
                if (baked == cell)
                {
                    return true;
                }
            }

            return false;
        }

        private void ConfigureWorldForVolumeCheck()
        {
            if (this.HasBake)
            {
                this.ConfigureWorld();
                return;
            }

            if (this.volume == null)
            {
                throw new InvalidOperationException("EncounterSpace requires a GridVolume to test Cell bounds.");
            }

            GridWorld.Configure(this.volume.Origin, this.volume.Yaw);
        }

        private bool HasAny(CellCoordData[] overrides)
        {
            if (overrides == null)
            {
                return false;
            }

            for (int i = 0; i < overrides.Length; i++)
            {
                if (overrides[i] != null)
                {
                    return true;
                }
            }

            return false;
        }

        private void AddOverride(ref CellCoordData[] overrides, CellCoord cell)
        {
            if (this.ContainsOverride(overrides, cell))
            {
                return;
            }

            int length = overrides == null ? 0 : overrides.Length;
            var next = new CellCoordData[length + 1];
            for (int i = 0; i < length; i++)
            {
                next[i] = overrides[i];
            }

            next[length] = new CellCoordData(cell.q, cell.r, cell.layer);
            overrides = next;
        }

        private void RemoveOverride(ref CellCoordData[] overrides, CellCoord cell)
        {
            if (overrides == null || overrides.Length == 0)
            {
                return;
            }

            var kept = new List<CellCoordData>();
            for (int i = 0; i < overrides.Length; i++)
            {
                CellCoordData data = overrides[i];
                if (data == null || data.ToCellCoord() == cell)
                {
                    continue;
                }

                kept.Add(data);
            }

            overrides = kept.ToArray();
        }

        private bool ContainsOverride(CellCoordData[] overrides, CellCoord cell)
        {
            if (overrides == null)
            {
                return false;
            }

            for (int i = 0; i < overrides.Length; i++)
            {
                CellCoordData data = overrides[i];
                if (data != null && data.ToCellCoord() == cell)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
