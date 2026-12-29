using Tactics.Runtime.Application.Audio;
using UnityEngine;

namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// Ticks the audio service with unscaled time and flushes volumes on quit.
    /// </summary>
    public sealed class AudioServiceHost : MonoBehaviour
    {
        private AudioService service;

        public AudioService Service => this.service;

        public IAudioService Audio => this.service;

        public void Bind(AudioService audioService)
        {
            this.service = audioService;
        }

        private void Update()
        {
            if (this.service != null)
            {
                this.service.Tick(Time.unscaledDeltaTime);
            }
        }

        private void OnApplicationQuit()
        {
            if (this.service != null)
            {
                this.service.FlushVolumes();
            }
        }

        private void OnDestroy()
        {
            if (this.service != null)
            {
                this.service.FlushVolumes();
            }
        }
    }
}
