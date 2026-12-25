using System;

namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Shared Mana restore verb. Magnitude comes from the authored definition.
    /// </summary>
    public sealed class RestoreManaEffect : IEffect
    {
        private readonly IEffectTemplate definition;
        private readonly IEffectRuntime runtime;

        public RestoreManaEffect(IEffectTemplate definition, IEffectRuntime runtime)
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

            this.runtime.ApplyRestoreMana(this.definition, context);
        }
    }
}
