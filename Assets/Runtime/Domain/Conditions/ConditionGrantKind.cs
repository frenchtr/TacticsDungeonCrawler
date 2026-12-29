namespace Tactics.Runtime.Domain.Conditions
{
    /// <summary>
    /// Persistent grant applied while a Condition from a Passive Orb or innate Character Condition is active.
    /// </summary>
    public enum ConditionGrantKind
    {
        None,
        MaxHealth,
        CritChance,
        Retaliate,
        BonusVsLowHealth,
        Momentum,
        DamageReductionAboveThreshold,
        BonusVsControlled,
        RestoreHealth,
        MaxMana
    }
}
