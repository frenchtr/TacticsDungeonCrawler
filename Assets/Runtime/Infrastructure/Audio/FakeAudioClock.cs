namespace Tactics.Runtime.Infrastructure.Audio
{
    public sealed class FakeAudioClock : IAudioClock
    {
        public float UnscaledTime { get; set; }

        public void Advance(float deltaTime)
        {
            this.UnscaledTime += deltaTime;
        }
    }
}
