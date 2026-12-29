namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Playtest finish reason. Victory and Defeat come from the Encounter. Timeout and Stuck do not.
    /// </summary>
    public enum CombatPlaytestStopReason
    {
        Victory = 0,
        Defeat = 1,
        Timeout = 2,
        Stuck = 3
    }
}
