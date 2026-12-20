using System;
using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Shared damage verb. Magnitude comes from the authored definition and host multiplier.
    /// </summary>
    public sealed class DamageEffect : IEffect
    {
        private readonly EffectDefinition definition;
        private readonly IEffectRuntime runtime;

        public DamageEffect(EffectDefinition definition, IEffectRuntime runtime)
        {
            this.definition = definition ?? throw new ArgumentNullException(nameof(definition));
            this.runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
        }

        public void Apply(EffectContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            this.runtime.ApplyDamage(this.definition, context);
        }
    }
}
