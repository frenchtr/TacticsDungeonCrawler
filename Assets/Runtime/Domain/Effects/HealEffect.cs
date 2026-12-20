using System;

namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Shared heal verb. Magnitude comes from the authored definition and host multiplier.
    /// </summary>
    public sealed class HealEffect : IEffect
    {
        private readonly IEffectTemplate definition;
        private readonly IEffectRuntime runtime;

        public HealEffect(IEffectTemplate definition, IEffectRuntime runtime)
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

            this.runtime.ApplyHeal(this.definition, context);
        }
    }
}
