using System;
using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Shared teleport verb. Moves the source to the context destination.
    /// </summary>
    public sealed class TeleportEffect : IEffect
    {
        private readonly EffectDefinition definition;
        private readonly IEffectRuntime runtime;

        public TeleportEffect(EffectDefinition definition, IEffectRuntime runtime)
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

            this.runtime.ApplyTeleport(this.definition, context);
        }
    }
}
