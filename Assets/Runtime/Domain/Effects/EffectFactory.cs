using System;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Builds Domain effect strategies from authored definitions. Presentation templates do not run combat.
    /// </summary>
    public static class EffectFactory
    {
        public static IEffect Create(EffectDefinition definition, IEffectRuntime runtime)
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
                case EffectKind.Status:
                    return new ApplyStatusEffect(definition, runtime);
                case EffectKind.Teleport:
                    return new TeleportEffect(definition, runtime);
                case EffectKind.GainAP:
                    return new GainApEffect(definition, runtime);
                default:
                    throw new ArgumentOutOfRangeException(nameof(definition), definition.Kind, "Unknown effect kind.");
            }
        }

        public static IEffect Create(EffectDef definition, string id, IEffectRuntime runtime)
        {
            return Create(EffectDefinition.FromDef(id, definition), runtime);
        }

        public static bool IsSourceEffect(EffectKind kind)
        {
            return kind == EffectKind.Teleport || kind == EffectKind.GainAP;
        }
    }
}
