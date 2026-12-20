using System;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Combat;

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
        public AbilityResult Result { get; }
        public HexCoord Destination { get; }
        public bool HasDestination { get; }
        public GridBoard Board { get; }
        public int DurationBonus { get; }
        public string HostName { get; }
        public Action<Actor, Actor, AbilityResult> OnKilled { get; }

        public EffectContext(Actor source, Actor target, object host, EffectTrigger trigger, float multiplier)
            : this(source, target, host, trigger, multiplier, null, HexCoord.None, false, null, 0, null, null)
        {
        }

        public EffectContext(
            Actor source,
            Actor target,
            object host,
            EffectTrigger trigger,
            float multiplier,
            AbilityResult result,
            HexCoord destination,
            bool hasDestination,
            GridBoard board,
            int durationBonus,
            string hostName,
            Action<Actor, Actor, AbilityResult> onKilled)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source), "Effect resolution requires a source actor.");
            }

            this.Source = source;
            this.Target = target;
            this.Host = host;
            this.Trigger = trigger;
            this.Multiplier = multiplier;
            this.Result = result;
            this.Destination = destination;
            this.HasDestination = hasDestination;
            this.Board = board;
            this.DurationBonus = durationBonus;
            this.HostName = hostName ?? string.Empty;
            this.OnKilled = onKilled;
        }

        public static EffectContext ForActor(
            Actor source,
            Actor target,
            object host,
            EffectTrigger trigger,
            float multiplier,
            AbilityResult result,
            HexCoord destination,
            bool hasDestination,
            GridBoard board,
            int durationBonus,
            string hostName,
            Action<Actor, Actor, AbilityResult> onKilled)
        {
            return new EffectContext(
                source,
                target,
                host,
                trigger,
                multiplier,
                result,
                destination,
                hasDestination,
                board,
                durationBonus,
                hostName,
                onKilled);
        }
    }
}
