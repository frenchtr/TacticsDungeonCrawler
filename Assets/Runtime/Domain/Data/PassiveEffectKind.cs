namespace Tactics.Runtime.Domain.Data
{
    public enum PassiveEffectKind
    {
        None,
        MaxHealth,
        CritChance,
        Retaliate,
        BonusVsLowHealth,
        Momentum,
        DamageReductionAboveThreshold,
        BonusVsControlled,
        RestoreHealth
    }
}
