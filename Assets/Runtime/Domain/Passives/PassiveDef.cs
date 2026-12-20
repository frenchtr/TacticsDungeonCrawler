using System;

namespace Tactics.Runtime.Domain.Passives
{
    /// <summary>
    /// Authored Passive Orb. Statistical bonuses are applied during build evaluation.
    /// Triggered effects are resolved by the shared combat passive resolver.
    /// </summary>
    [Serializable]
    public class PassiveDef
    {
        public string id;
        public string name;
        public string desc;
        public PassiveTrigger trigger;
        public PassiveEffectKind effect;
        public int amount;
        public float multiplier = 1f;
        public float healthThreshold;
        public int onKillAP;
        public int turnStartHeal;
        public int firstSpellDiscount;
        public string[] bonusVs;
        public float bonusMult = 1f;
    }
}
