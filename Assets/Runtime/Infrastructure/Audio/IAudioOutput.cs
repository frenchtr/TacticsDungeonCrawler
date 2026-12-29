using UnityEngine;

namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// Playback seam so EditMode tests can observe cues without an audio device.
    /// </summary>
    public interface IAudioOutput
    {
        IAudioVoice Play(AudioClip clip, float volume, float pitch, bool loop);

        void Tick(float unscaledDeltaTime);
    }
}
