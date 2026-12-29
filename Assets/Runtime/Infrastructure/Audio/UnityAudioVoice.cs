using UnityEngine;

namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// Pooled 2D AudioSource wrapper.
    /// </summary>
    public sealed class UnityAudioVoice : IAudioVoice
    {
        private readonly AudioSource source;

        public UnityAudioVoice(AudioSource source)
        {
            this.source = source;
        }

        public bool IsPlaying => this.source != null && this.source.isPlaying;

        public bool IsPaused { get; private set; }

        public float Time => this.source != null ? this.source.time : 0f;

        public float Volume
        {
            get { return this.source != null ? this.source.volume : 0f; }
            set
            {
                if (this.source != null)
                {
                    this.source.volume = value;
                }
            }
        }

        public float Pitch
        {
            get { return this.source != null ? this.source.pitch : 1f; }
            set
            {
                if (this.source != null)
                {
                    this.source.pitch = value;
                }
            }
        }

        public AudioClip Clip => this.source != null ? this.source.clip : null;

        public AudioSource Source => this.source;

        public void Pause()
        {
            if (this.source == null)
            {
                return;
            }

            this.source.Pause();
            this.IsPaused = true;
        }

        public void UnPause()
        {
            if (this.source == null)
            {
                return;
            }

            this.source.UnPause();
            this.IsPaused = false;
        }

        public void Stop()
        {
            if (this.source == null)
            {
                return;
            }

            this.source.Stop();
            this.source.clip = null;
            this.IsPaused = false;
        }

        public void Play(AudioClip clip, float volume, float pitch, bool loop)
        {
            this.source.clip = clip;
            this.source.volume = volume;
            this.source.pitch = pitch;
            this.source.loop = loop;
            this.source.spatialBlend = 0f;
            this.source.playOnAwake = false;
            this.source.Play();
            this.IsPaused = false;
        }
    }
}
