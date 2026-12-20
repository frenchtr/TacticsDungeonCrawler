using System;
using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Shared apply-status verb. Encounter status flags still gate whether the status lands.
    /// </summary>
    public sealed class ApplyStatusEffect : IEffect
    {
        private readonly EffectDefinition definition;
        private readonly IEffectRuntime runtime;

        public ApplyStatusEffect(EffectDefinition definition, IEffectRuntime runtime)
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

            this.runtime.ApplyStatus(this.definition, context);
        }
    }
}
