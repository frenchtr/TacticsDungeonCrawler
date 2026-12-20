using System;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Unity-free authored effect used by the C# catalog and tests.
    /// </summary>
    public sealed class CatalogEffectTemplate : IEffectTemplate
    {
        public string Id { get; }
        public EffectKind Kind { get; }
        public int Min { get; }
        public int Max { get; }
        public int Duration { get; }
        public int Amount { get; }
        public StatKind Stat { get; }
        public string StatusId { get; }

        public CatalogEffectTemplate(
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

        public static CatalogEffectTemplate Damage(string id, int min, int max, StatKind stat)
        {
            return new CatalogEffectTemplate(id, EffectKind.Damage, min, max, 0, 0, stat, string.Empty);
        }

        public static CatalogEffectTemplate Heal(string id, int min, int max, StatKind stat)
        {
            return new CatalogEffectTemplate(id, EffectKind.Heal, min, max, 0, 0, stat, string.Empty);
        }

        public static CatalogEffectTemplate Status(string id, string statusId, int duration, int amount = 0)
        {
            return new CatalogEffectTemplate(id, EffectKind.Status, 0, 0, duration, amount, StatKind.None, statusId);
        }

        public static CatalogEffectTemplate Teleport(string id)
        {
            return new CatalogEffectTemplate(id, EffectKind.Teleport, 0, 0, 0, 0, StatKind.None, string.Empty);
        }

        public static CatalogEffectTemplate GainAp(string id, int amount)
        {
            return new CatalogEffectTemplate(id, EffectKind.GainAP, 0, 0, 0, amount, StatKind.None, string.Empty);
        }

        public CatalogEffectTemplate WithStat(StatKind stat)
        {
            return new CatalogEffectTemplate(
                this.Id,
                this.Kind,
                this.Min,
                this.Max,
                this.Duration,
                this.Amount,
                stat,
                this.StatusId);
        }
    }
}
