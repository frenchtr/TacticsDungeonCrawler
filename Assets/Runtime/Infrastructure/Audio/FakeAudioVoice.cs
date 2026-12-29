using UnityEngine;

namespace Tactics.Runtime.Infrastructure.Audio
{
    public sealed class FakeAudioVoice : IAudioVoice
    {
        private readonly bool loop;
        private float time;
        private bool stopped;

        public FakeAudioVoice(AudioClip clip, float volume, float pitch, bool loop)
        {
            this.Clip = clip;
            this.Volume = volume;
            this.Pitch = pitch;
            this.loop = loop;
        }

        public bool IsPlaying => !this.stopped && !this.IsPaused && (this.loop || this.Clip == null || this.time < this.Clip.length);

        public bool IsPaused { get; private set; }

        public float Time => this.time;

        public float Volume { get; set; }

        public float Pitch { get; set; }

        public AudioClip Clip { get; }

        public void Pause()
        {
            this.IsPaused = true;
        }

        public void UnPause()
        {
            this.IsPaused = false;
        }

        public void Stop()
        {
            this.stopped = true;
            this.IsPaused = false;
        }

        public void Advance(float deltaTime)
        {
            if (this.stopped || this.IsPaused)
            {
                return;
            }

            this.time += deltaTime * this.Pitch;
            if (!this.loop && this.Clip != null && this.time >= this.Clip.length)
            {
                this.stopped = true;
            }
        }
    }
}
