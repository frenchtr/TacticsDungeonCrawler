namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// When a shared effect is allowed to run. Hosts bind magnitude and trigger; the verb stays shared.
    /// </summary>
    public enum EffectTrigger
    {
        OnAbilityHit,
        OnItemUse,
        OnConditionTick,
        OnConditionApply,
        OnTurnStart,
        OnEquip,
        OnDamageReceived,
        OnAttackPerformed,
        OnEnemyDefeated,
        OnEncounterEnd,
        OnAfterHeal
    }
}
