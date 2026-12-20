using System;
using Tactics.Runtime.Domain.Entities;

namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Runtime inputs for applying one effect. Source is required; target and host are optional.
    /// </summary>
    public sealed class EffectContext
    {
        public Actor Source { get; }
        public Actor Target { get; }
        public object Host { get; }
        public EffectTrigger Trigger { get; }
        public float Multiplier { get; }

        public EffectContext(Actor source, Actor target, object host, EffectTrigger trigger, float multiplier)
        {
            this.Source = source ?? throw new ArgumentNullException(nameof(source));
            this.Target = target;
            this.Host = host;
            this.Trigger = trigger;
            this.Multiplier = multiplier;
        }
    }
}
