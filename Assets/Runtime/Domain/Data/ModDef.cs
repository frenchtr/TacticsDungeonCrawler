using System;

namespace Tactics.Runtime.Domain.Data
{
    [Serializable]
    public class ModDef
    {
        public string name;
        public string desc;
        public string[] requires;
        public int ap;
        public int range;
        public int aoe;
        public int projectiles;
        public int duration;
        public float damageMult = 1f;
        public EffectDef addEffect;
    }
}
