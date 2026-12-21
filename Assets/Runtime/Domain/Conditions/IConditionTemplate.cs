using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Conditions
{
    /// <summary>
    /// Immutable condition blueprint. Create returns a fresh runtime condition.
    /// </summary>
    public interface IConditionTemplate
    {
        string Id { get; }
        string Name { get; }
        string Description { get; }
        int TickDamage { get; }
        int ArmorBonus { get; }
        bool CanStack { get; }
        float DamageMultiplier { get; }
        ColorRgba Color { get; }
        bool PreventsActions { get; }
        bool PreventsMovement { get; }
        bool ForcesTarget { get; }
        bool AbsorbsDamage { get; }
        bool GrantsHide { get; }
        bool ModifiesOutgoingDamage { get; }
        bool AppliesDefensiveArmorBonus { get; }
        ConditionGrantTrigger GrantTrigger { get; }
        ConditionGrantKind GrantKind { get; }
        int Amount { get; }
        float Multiplier { get; }
        float HealthThreshold { get; }
        int OnKillActionPoints { get; }
        int TurnStartHeal { get; }
        int FirstAbilityDiscount { get; }
        IConditionTemplate[] BonusVsConditions { get; }
        float BonusMultiplier { get; }

        Condition Create();
        Condition Create(int duration, int amount, int sourceUid);
    }
}
