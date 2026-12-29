namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// Spy playback seam for contract tests. Records voices without an audio device.
    /// </summary>
    public sealed class SpyAudioOutput : FakeAudioOutput
    {
    }
}
