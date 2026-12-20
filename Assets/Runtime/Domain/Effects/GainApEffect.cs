using System;
using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Shared GainAP verb. Restores action points on the source.
    /// </summary>
    public sealed class GainApEffect : IEffect
    {
        private readonly EffectDefinition definition;
        private readonly IEffectRuntime runtime;

        public GainApEffect(EffectDefinition definition, IEffectRuntime runtime)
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

            this.runtime.ApplyGainAP(this.definition, context);
        }
    }
}
