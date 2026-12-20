using System;
using Tactics.Runtime.Domain.Data;

namespace Tactics.Runtime.Domain.Templates
{
    /// <summary>
    /// Immutable authored effect data. Runtime strategies consume this; they do not mutate it.
    /// </summary>
    public sealed class EffectDefinition : IEffectTemplate
    {
        public string Id { get; }
        public EffectKind Kind { get; }
        public int Min { get; }
        public int Max { get; }
        public int Duration { get; }
        public int Amount { get; }
        public StatKind Stat { get; }
        public string StatusId { get; }

        public EffectDefinition Definition => this;

        public EffectDefinition(
            string id,
            EffectKind kind,
            int min,
            int max,
            int duration,
            int amount,
            StatKind stat,
            string statusId)
        {
            this.Id = id ?? string.Empty;
            this.Kind = kind;
            this.Min = min;
            this.Max = max;
            this.Duration = duration;
            this.Amount = amount;
            this.Stat = stat;
            this.StatusId = statusId ?? string.Empty;
        }

        public static EffectDefinition FromDef(string id, EffectDef source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            return new EffectDefinition(
                id,
                source.type,
                source.min,
                source.max,
                source.dur,
                source.amount,
                source.stat,
                source.status);
        }

        public EffectDef ToDef()
        {
            return new EffectDef
            {
                type = this.Kind,
                min = this.Min,
                max = this.Max,
                dur = this.Duration,
                amount = this.Amount,
                stat = this.Stat,
                status = this.StatusId
            };
        }
    }
}
