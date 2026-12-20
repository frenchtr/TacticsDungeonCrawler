using System;

namespace Tactics.Runtime.Domain.Data
{
    [Serializable]
    public class StatusDef
    {
        public string id;
        public string name;
        public int dot;
        public int armor;
        public bool stacks;
        public float mult = 1f;
        public ColorRgba color;
        public bool preventsActions;
        public bool preventsMovement;
        public bool forcesTarget;
        public bool absorbsDamage;
        public bool grantsStealth;
        public bool modifiesOutgoingDamage;
        public bool appliesDefensiveArmorBonus;
    }
}
