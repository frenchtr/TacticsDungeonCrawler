using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Entities;

namespace Tactics.Runtime.Domain.Statuses
{
    /// <summary>
    /// Runs status-hosted shared effects. Uses EffectResolver when a host list runner exists;
    /// otherwise invokes Phase 1 IEffect contracts directly so play can continue.
    /// </summary>
    public static class StatusEffectDispatch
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

        public static EffectContext CreateContext(Actor source, Actor target, Status host, EffectTrigger trigger)
        {
            Actor resolvedSource = source ?? target;
            if (resolvedSource == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            return new EffectContext(resolvedSource, target, host, trigger, 1f);
        }

        public static EffectContext CreateUnitContext(UnitState source, UnitState target, Status host, EffectTrigger trigger)
        {
            UnitState resolvedSource = source ?? target;
            if (resolvedSource == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            string hostName = host == null ? string.Empty : host.Name;
            return EffectContext.ForUnits(
                resolvedSource,
                target,
                host,
                trigger,
                1f,
                null,
                HexCoord.None,
                false,
                null,
                0,
                hostName,
                null);
        }
    }
}
