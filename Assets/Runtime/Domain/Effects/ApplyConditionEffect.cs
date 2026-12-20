using System;

namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Shared apply-condition verb. Encounter condition flags still gate whether the condition lands.
    /// </summary>
    public sealed class ApplyConditionEffect : IEffect
    {
        private readonly IEffectTemplate definition;
        private readonly IEffectRuntime runtime;

        public ApplyConditionEffect(IEffectTemplate definition, IEffectRuntime runtime)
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

            this.runtime.ApplyCondition(this.definition, context);
        }
    }
}
