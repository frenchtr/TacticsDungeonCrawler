using System;
using Tactics.Runtime.Domain.Combat;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    /// <summary>
    /// Serializable hex coordinate stored on an encounter template.
    /// </summary>
    [Serializable]
    public sealed class HexCoordData
    {
        [SerializeField] private int q;
        [SerializeField] private int r;

        public int Q => this.q;
        public int R => this.r;

        public HexCoordData()
        {
        }

        public HexCoordData(int q, int r)
        {
            this.q = q;
            this.r = r;
        }

        public HexCoord ToHexCoord()
        {
            return new HexCoord(this.q, this.r);
        }
    }
}
