using System;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Statuses;

namespace Tactics.Runtime.Domain.Effects
{
    [Serializable]
    public class EffectDef
    {
        public EffectKind type;
        public int min;
        public int max;
        public int dur;
        public int amount;
        public StatKind stat;
        public string status;

        public EffectDef Clone()
        {
            return (EffectDef)this.MemberwiseClone();
        }

        public static EffectDef Dmg(int a, int b, StatKind s)
        {
            return new EffectDef { type = EffectKind.Damage, min = a, max = b, stat = s };
        }

        public static EffectDef Heal(int a, int b, StatKind s)
        {
            return new EffectDef { type = EffectKind.Heal, min = a, max = b, stat = s };
        }

        public static EffectDef Status(string id, int dur, int amount = 0)
        {
            return new EffectDef { type = EffectKind.Status, status = id, dur = dur, amount = amount };
        }

        public static EffectDef Teleport()
        {
            return new EffectDef { type = EffectKind.Teleport };
        }

        public static EffectDef GainAP(int amount)
        {
            return new EffectDef { type = EffectKind.GainAP, amount = amount };
        }
    }
}
