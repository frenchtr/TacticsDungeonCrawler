using System;
using Tactics.Runtime.Domain.Conditions;

namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Loadouts Domain effect strategies from authored definitions. Presentation templates do not run combat.
    /// </summary>
    public static class EffectFactory
    {
        public static IEffect Create(IEffectTemplate definition, IEffectRuntime runtime)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (runtime == null)
            {
                throw new ArgumentNullException(nameof(runtime));
            }

            switch (definition.Kind)
            {
                case EffectKind.Damage:
                    return new DamageEffect(definition, runtime);
                case EffectKind.Heal:
                    return new HealEffect(definition, runtime);
                case EffectKind.RestoreMana:
                    return new RestoreManaEffect(definition, runtime);
                case EffectKind.Condition:
                    return new ApplyConditionEffect(definition, runtime);
                case EffectKind.Teleport:
                    return new TeleportEffect(definition, runtime);
                case EffectKind.GainAP:
                    return new GainApEffect(definition, runtime);
                default:
                    throw new ArgumentOutOfRangeException(nameof(definition), definition.Kind, "Unknown effect kind.");
            }
        }

        public static bool IsSourceEffect(EffectKind kind)
        {
            return kind == EffectKind.Teleport || kind == EffectKind.GainAP;
        }
    }
}
