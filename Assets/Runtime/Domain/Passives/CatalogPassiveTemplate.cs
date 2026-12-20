using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Conditions;

namespace Tactics.Runtime.Domain.Passives
{
    /// <summary>
    /// Unity-free passive blueprint used by the C# catalog and tests.
    /// </summary>
    public sealed class CatalogPassiveTemplate : IPassiveTemplate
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
        public int FirstAbilityDiscount { get; }
        public IConditionTemplate[] BonusVsConditions { get; }
        public float BonusMultiplier { get; }

        public CatalogPassiveTemplate(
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
            int firstAbilityDiscount,
            IConditionTemplate[] bonusVsConditions,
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
            this.FirstAbilityDiscount = firstAbilityDiscount;
            this.BonusVsConditions = TemplateLists.Copy(bonusVsConditions);
            this.BonusMultiplier = bonusMultiplier;
        }
    }
}
