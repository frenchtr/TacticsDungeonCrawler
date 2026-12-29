using UnityEngine;

namespace Tactics.Runtime.Infrastructure.Audio
{
    public sealed class UnityAudioClock : IAudioClock
    {
        public float UnscaledTime => Time.unscaledTime;
    }
}
