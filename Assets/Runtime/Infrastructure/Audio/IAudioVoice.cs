using UnityEngine;

namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// One playing source. The service owns volume, pause, and stop.
    /// </summary>
    public interface IAudioVoice
    {
        bool IsPlaying { get; }

        bool IsPaused { get; }

        float Time { get; }

        float Volume { get; set; }

        float Pitch { get; set; }

        AudioClip Clip { get; }

        void Pause();

        void UnPause();

        void Stop();
    }
}
