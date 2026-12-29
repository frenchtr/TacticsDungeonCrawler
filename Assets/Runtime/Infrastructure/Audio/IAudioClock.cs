namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// Unscaled time for fades, retrigger windows, and tests.
    /// </summary>
    public interface IAudioClock
    {
        float UnscaledTime { get; }
    }
}
