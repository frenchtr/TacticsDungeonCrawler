using System;
using Tactics.Runtime.Domain.Grid;
using UnityEngine;
using UnityEngine.Serialization;

namespace Tactics.Runtime.Presentation.Content
{
    /// <summary>
    /// Serializable Cell coordinate stored on an encounter template.
    /// </summary>
    [Serializable]
    public sealed class CellCoordData
    {
        [FormerlySerializedAs("q")]
        [SerializeField] private int x;
        [FormerlySerializedAs("r")]
        [SerializeField] private int z;

        public int X => this.x;
        public int Z => this.z;

        public CellCoordData()
        {
        }

        public CellCoordData(int x, int z)
        {
            this.x = x;
            this.z = z;
        }

        public CellCoord ToCellCoord()
        {
            return new CellCoord(this.x, this.z);
        }
    }
}
