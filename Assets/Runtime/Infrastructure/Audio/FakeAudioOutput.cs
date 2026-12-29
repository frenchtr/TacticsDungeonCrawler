using System.Collections.Generic;
using UnityEngine;

namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// EditMode playback seam. Records voices without an audio device.
    /// </summary>
    public sealed class FakeAudioOutput : IAudioOutput
    {
        private readonly List<FakeAudioVoice> voices = new List<FakeAudioVoice>();

        public IReadOnlyList<FakeAudioVoice> Voices => this.voices;

        public IAudioVoice Play(AudioClip clip, float volume, float pitch, bool loop)
        {
            FakeAudioVoice voice = new FakeAudioVoice(clip, volume, pitch, loop);
            this.voices.Add(voice);
            return voice;
        }

        public void Tick(float unscaledDeltaTime)
        {
            for (int i = 0; i < this.voices.Count; i++)
            {
                this.voices[i].Advance(unscaledDeltaTime);
            }
        }

        public int CountPlaying(AudioClip clip)
        {
            int count = 0;
            for (int i = 0; i < this.voices.Count; i++)
            {
                FakeAudioVoice voice = this.voices[i];
                if (voice.Clip == clip && (voice.IsPlaying || voice.IsPaused))
                {
                    count++;
                }
            }

            return count;
        }

        public FakeAudioVoice FindPlaying(AudioClip clip)
        {
            for (int i = this.voices.Count - 1; i >= 0; i--)
            {
                FakeAudioVoice voice = this.voices[i];
                if (voice.Clip == clip && (voice.IsPlaying || voice.IsPaused))
                {
                    return voice;
                }
            }

            return null;
        }
    }
}
