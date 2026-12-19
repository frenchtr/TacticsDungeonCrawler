using System;

namespace Tactics.Runtime.Domain.Data
{
    [Serializable]
    public class StatusDef
    {
        public string name;
        public int dot;
        public int armor;
        public bool stacks;
        public float mult = 1f;
        public ColorRgba color;
    }
}
