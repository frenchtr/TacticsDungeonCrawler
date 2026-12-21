namespace Tactics.Runtime.Domain.Conditions
{
    /// <summary>
    /// When a granted Condition applies its persistent effect.
    /// </summary>
    public enum ConditionGrantTrigger
    {
        None,
        Always,
        CombatStart,
        AttackPerformed,
        DamageReceived,
        EnemyDefeated,
        TurnStart,
        EncounterEnd
    }
}
