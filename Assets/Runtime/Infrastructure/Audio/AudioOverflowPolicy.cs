namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// What to do when a cue is already at its concurrent copy limit.
    /// </summary>
    public enum AudioOverflowPolicy
    {
        Drop = 0,
        RestartOldest = 1
    }
}
