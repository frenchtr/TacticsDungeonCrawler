namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Controllable clock and frame counter for recording budgets and the stale-frame rule.
    /// </summary>
    public interface ICombatPlaytestRecordingClock
    {
        float Now { get; }

        int FrameCount { get; }
    }
}
