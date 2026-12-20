namespace Tactics.Runtime.Domain.Passives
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
