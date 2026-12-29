using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Grid;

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
            return CreateContext(source, target, host, trigger, null);
        }

        public static EffectContext CreateContext(
            Character source,
            Character target,
            Condition host,
            EffectTrigger trigger,
            Tactics.Runtime.Domain.Grid.Grid grid)
        {
            Character resolvedSource = source ?? target;
            if (resolvedSource == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            return EffectContext.ForCharacter(
                resolvedSource,
                target,
                host,
                trigger,
                1f,
                null,
                CellCoord.None,
                false,
                grid,
                0,
                null,
                null);
        }
    }
}
