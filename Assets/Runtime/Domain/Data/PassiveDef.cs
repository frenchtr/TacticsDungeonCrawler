using System;

namespace Tactics.Runtime.Domain.Data
{
    [Serializable]
    public class PassiveDef
    {
        public string name;
        public string desc;
        public int onKillAP;
        public int turnStartHeal;
        public int firstSpellDiscount;
        public string[] bonusVs;
        public float bonusMult = 1f;
    }
}
