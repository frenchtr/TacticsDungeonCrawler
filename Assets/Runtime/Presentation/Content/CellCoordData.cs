using System;
using Tactics.Runtime.Domain.Combat;
using UnityEngine;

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
        [SerializeField] private int layer;

        public int Q => this.q;
        public int R => this.r;
        public int Layer => this.layer;

        public CellCoordData()
        {
        }

        public CellCoordData(int q, int r)
            : this(q, r, 0)
        {
        }

        public CellCoordData(int q, int r, int layer)
        {
            this.q = q;
            this.r = r;
            this.layer = layer;
        }

        public CellCoord ToCellCoord()
        {
            return new CellCoord(this.q, this.r, this.layer);
        }
    }
}
