using Tactics.Runtime.Domain.Conditions;

namespace Tactics.Runtime.Domain.Passives
{
    /// <summary>
    /// Immutable passive blueprint. Passives stay authored data; they are not runtime entities.
    /// </summary>
    public interface IPassiveTemplate
    {
        string Id { get; }
        string Name { get; }
        string Description { get; }
        PassiveTrigger Trigger { get; }
        PassiveEffectKind Effect { get; }
        int Amount { get; }
        float Multiplier { get; }
        float HealthThreshold { get; }
        int OnKillActionPoints { get; }
        int TurnStartHeal { get; }
        int FirstAbilityDiscount { get; }
        IConditionTemplate[] BonusVsConditions { get; }
        float BonusMultiplier { get; }
    }
}
