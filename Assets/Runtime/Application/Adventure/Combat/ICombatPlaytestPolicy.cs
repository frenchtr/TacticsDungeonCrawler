namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Deterministic script that reads the Encounter snapshot and submits Playtest session commands.
    /// </summary>
    public interface ICombatPlaytestPolicy
    {
        /// <summary>
        /// Submits the next playtest action for the current Party Turn.
        /// </summary>
        void SubmitNextAction(CombatPlaytestSession session);
    }
}
