using System;
using Tactics.Runtime.Domain.Catalog;

namespace Tactics.Runtime.Domain.Passives
{
    /// <summary>
    /// Immutable passive blueprint covering innate fields plus Passive Orb trigger and effect kind.
    /// </summary>
    public sealed class PassiveDefinition : IPassiveTemplate
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public PassiveTrigger Trigger { get; }
        public PassiveEffectKind Effect { get; }
        public int Amount { get; }
        public float Multiplier { get; }
        public float HealthThreshold { get; }
        public int OnKillActionPoints { get; }
        public int TurnStartHeal { get; }
        public int FirstSpellDiscount { get; }
        public string[] BonusVsStatusIds { get; }
        public float BonusMultiplier { get; }

        public PassiveDefinition Definition => this;

        public PassiveDefinition(
            string id,
            string name,
            string description,
            PassiveTrigger trigger,
            PassiveEffectKind effect,
            int amount,
            float multiplier,
            float healthThreshold,
            int onKillActionPoints,
            int turnStartHeal,
            int firstSpellDiscount,
            string[] bonusVsStatusIds,
            float bonusMultiplier)
        {
            this.Id = id ?? string.Empty;
            this.Name = name ?? string.Empty;
            this.Description = description ?? string.Empty;
            this.Trigger = trigger;
            this.Effect = effect;
            this.Amount = amount;
            this.Multiplier = multiplier;
            this.HealthThreshold = healthThreshold;
            this.OnKillActionPoints = onKillActionPoints;
            this.TurnStartHeal = turnStartHeal;
            this.FirstSpellDiscount = firstSpellDiscount;
            this.BonusVsStatusIds = TemplateLists.Copy(bonusVsStatusIds);
            this.BonusMultiplier = bonusMultiplier;
        }

        public static PassiveDefinition FromDef(string id, PassiveDef source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            string resolvedId = string.IsNullOrEmpty(source.id) ? id : source.id;
            return new PassiveDefinition(
                resolvedId,
                source.name,
                source.desc,
                source.trigger,
                source.effect,
                source.amount,
                source.multiplier,
                source.healthThreshold,
                source.onKillAP,
                source.turnStartHeal,
                source.firstSpellDiscount,
                source.bonusVs,
                source.bonusMult);
        }
    }
}
