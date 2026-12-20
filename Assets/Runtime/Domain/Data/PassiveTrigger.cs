namespace Tactics.Runtime.Domain.Data
{
    public enum PassiveTrigger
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
