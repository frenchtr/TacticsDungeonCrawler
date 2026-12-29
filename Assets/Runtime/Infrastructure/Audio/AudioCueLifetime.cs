namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// How long a cue may remain active relative to a Combat Encounter.
    /// </summary>
    public enum AudioCueLifetime
    {
        Combat = 0,
        Outcome = 1,
        Persistent = 2
    }
}
