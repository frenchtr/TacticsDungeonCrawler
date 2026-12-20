using System;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Entities;

namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Runtime inputs for applying one effect. Source is required; target and host are optional.
    /// Play still supplies UnitState adapters until Actor spawn replaces them.
    /// </summary>
    public sealed class EffectContext
    {
        public Actor Source { get; }
        public Actor Target { get; }
        public object Host { get; }
        public EffectTrigger Trigger { get; }
        public float Multiplier { get; }
        public UnitState SourceUnit { get; }
        public UnitState TargetUnit { get; }
        public AbilityResult Result { get; }
        public HexCoord Destination { get; }
        public bool HasDestination { get; }
        public GridBoard Board { get; }
        public int DurationBonus { get; }
        public string HostName { get; }
        public Action<UnitState, UnitState, AbilityResult> OnKilled { get; }

        public EffectContext(Actor source, Actor target, object host, EffectTrigger trigger, float multiplier)
            : this(source, target, host, trigger, multiplier, null, null, null, HexCoord.None, false, null, 0, null, null)
        {
        }

        public EffectContext(
            Actor source,
            Actor target,
            object host,
            EffectTrigger trigger,
            float multiplier,
            UnitState sourceUnit,
            UnitState targetUnit,
            AbilityResult result,
            HexCoord destination,
            bool hasDestination,
            GridBoard board,
            int durationBonus,
            string hostName,
            Action<UnitState, UnitState, AbilityResult> onKilled)
        {
            if (source == null && sourceUnit == null)
            {
                throw new ArgumentNullException(nameof(source), "Effect resolution requires a source actor or unit.");
            }

            this.Source = source;
            this.Target = target;
            this.Host = host;
            this.Trigger = trigger;
            this.Multiplier = multiplier;
            this.SourceUnit = sourceUnit;
            this.TargetUnit = targetUnit;
            this.Result = result;
            this.Destination = destination;
            this.HasDestination = hasDestination;
            this.Board = board;
            this.DurationBonus = durationBonus;
            this.HostName = hostName ?? string.Empty;
            this.OnKilled = onKilled;
        }

        public static EffectContext ForUnits(
            UnitState source,
            UnitState target,
            object host,
            EffectTrigger trigger,
            float multiplier,
            AbilityResult result,
            HexCoord destination,
            bool hasDestination,
            GridBoard board,
            int durationBonus,
            string hostName,
            Action<UnitState, UnitState, AbilityResult> onKilled)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            return new EffectContext(
                null,
                null,
                host,
                trigger,
                multiplier,
                source,
                target,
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
