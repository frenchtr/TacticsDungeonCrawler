using System;
using Tactics.Runtime.Domain.Combat;
using UnityEngine;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Presentation.Content
{
    /// <summary>
    /// Serializable Cell coordinate stored on an encounter template.
    /// </summary>
    [Serializable]
    public sealed class CellCoordData
    {
        [SerializeField] private int q;
        [SerializeField] private int r;

        public int Q => this.q;
        public int R => this.r;

        public CellCoordData()
        {
        }

        public CellCoordData(int q, int r)
        {
            this.q = q;
            this.r = r;
        }

        public CellCoord ToCellCoord()
        {
            return new CellCoord(this.q, this.r);
        }
    }
}
