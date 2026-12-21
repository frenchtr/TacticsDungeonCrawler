using System;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Grid = Tactics.Runtime.Domain.Grid.Grid;

namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Runtime inputs for applying one effect. Source is required; target and host are optional.
    /// </summary>
    public sealed class EffectContext
    {
        public Character Source { get; }
        public Character Target { get; }
        public object Host { get; }
        public EffectTrigger Trigger { get; }
        public float Multiplier { get; }
        public AbilityResult Result { get; }
        public CellCoord Destination { get; }
        public bool HasDestination { get; }
        public Tactics.Runtime.Domain.Grid.Grid Grid { get; }
        public int DurationBonus { get; }
        public string HostName { get; }
        public Action<Character, Character, AbilityResult> OnKilled { get; }

        public EffectContext(Character source, Character target, object host, EffectTrigger trigger, float multiplier)
            : this(source, target, host, trigger, multiplier, null, CellCoord.None, false, null, 0, null, null)
        {
        }

        public EffectContext(
            Character source,
            Character target,
            object host,
            EffectTrigger trigger,
            float multiplier,
            AbilityResult result,
            CellCoord destination,
            bool hasDestination,
            Tactics.Runtime.Domain.Grid.Grid grid,
            int durationBonus,
            string hostName,
            Action<Character, Character, AbilityResult> onKilled)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source), "Effect resolution requires a source character.");
            }

            this.Source = source;
            this.Target = target;
            this.Host = host;
            this.Trigger = trigger;
            this.Multiplier = multiplier;
            this.Result = result;
            this.Destination = destination;
            this.HasDestination = hasDestination;
            this.Grid = grid;
            this.DurationBonus = durationBonus;
            this.HostName = hostName ?? string.Empty;
            this.OnKilled = onKilled;
        }

        public static EffectContext ForCharacter(
            Character source,
            Character target,
            object host,
            EffectTrigger trigger,
            float multiplier,
            AbilityResult result,
            CellCoord destination,
            bool hasDestination,
            Tactics.Runtime.Domain.Grid.Grid grid,
            int durationBonus,
            string hostName,
            Action<Character, Character, AbilityResult> onKilled)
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
                grid,
                durationBonus,
                hostName,
                onKilled);
        }
    }
}
