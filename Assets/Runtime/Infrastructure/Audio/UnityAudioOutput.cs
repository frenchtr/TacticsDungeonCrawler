using System.Collections.Generic;
using UnityEngine;

namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// Owns pooled 2D AudioSource objects on the audio service prefab.
    /// </summary>
    public sealed class UnityAudioOutput : MonoBehaviour, IAudioOutput
    {
        private readonly List<UnityAudioVoice> pool = new List<UnityAudioVoice>();

        public IAudioVoice Play(AudioClip clip, float volume, float pitch, bool loop)
        {
            UnityAudioVoice voice = this.Rent();
            voice.Play(clip, volume, pitch, loop);
            return voice;
        }

        public void Tick(float unscaledDeltaTime)
        {
        }

        public IReadOnlyList<UnityAudioVoice> Voices => this.pool;

        private UnityAudioVoice Rent()
        {
            for (int i = 0; i < this.pool.Count; i++)
            {
                UnityAudioVoice candidate = this.pool[i];
                if (!candidate.IsPlaying && !candidate.IsPaused)
                {
                    return candidate;
                }
            }

            GameObject child = new GameObject("AudioVoice");
            child.transform.SetParent(this.transform, false);
            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 1f;
            UnityAudioVoice created = new UnityAudioVoice(source);
            this.pool.Add(created);
            return created;
        }
    }
}
