using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;

namespace Tactics.Runtime.Domain.Conditions
{
    /// <summary>
    /// Runs condition-hosted shared effects. Uses EffectResolver when a host list runner exists;
    /// otherwise invokes Phase 1 IEffect contracts directly so play can continue.
    /// </summary>
    public static class ConditionEffectDispatch
    {
        public static void Apply(
            IReadOnlyList<IEffect> effects,
            EffectContext context,
            EffectResolver resolver)
        {
            if (effects == null || effects.Count == 0)
            {
                return;
            }

            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (resolver != null)
            {
                resolver.ApplyEffects(effects, context);
                return;
            }

            for (int i = 0; i < effects.Count; i++)
            {
                IEffect effect = effects[i];
                if (effect != null)
                {
                    effect.Apply(context);
                }
            }
        }

        public static EffectContext CreateContext(Character source, Character target, Condition host, EffectTrigger trigger)
        {
            Character resolvedSource = source ?? target;
            if (resolvedSource == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            return new EffectContext(resolvedSource, target, host, trigger, 1f);
        }
    }
}
