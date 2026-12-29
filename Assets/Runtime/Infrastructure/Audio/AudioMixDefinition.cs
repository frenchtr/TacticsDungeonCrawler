using UnityEngine;

namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// Authored mix: channel gains, crossfades, rank-1 duck, pause duck, and voice limit.
    /// Pause duck and rank-1 duck combine by taking the larger attenuation.
    /// </summary>
    [CreateAssetMenu(menuName = "Tactics/Audio/Mix Definition")]
    public sealed class AudioMixDefinition : ScriptableObject
    {
        [SerializeField] private float musicGain = 1f;
        [SerializeField] private float ambienceGain = 1f;
        [SerializeField] private float sfxGain = 1f;
        [SerializeField] private float uiGain = 1f;
        [SerializeField] private float musicCrossfadeSeconds = 1f;
        [SerializeField] private float ambienceCrossfadeSeconds = 1f;
        [SerializeField] private bool duckingEnabled = true;
        [SerializeField] private float duckDepthDb = 4f;
        [SerializeField] private float duckAttackSeconds = 0.05f;
        [SerializeField] private float duckReleaseSeconds = 0.4f;
        [SerializeField] private float pauseAttenuationDb = 6f;
        [SerializeField] private float pauseFadeSeconds = 0.2f;
        [SerializeField] private int globalVoiceLimit = 32;

        public float MusicGain => this.musicGain;

        public float AmbienceGain => this.ambienceGain;

        public float SfxGain => this.sfxGain;

        public float UiGain => this.uiGain;

        public float MusicCrossfadeSeconds => this.musicCrossfadeSeconds;

        public float AmbienceCrossfadeSeconds => this.ambienceCrossfadeSeconds;

        public bool DuckingEnabled => this.duckingEnabled;

        public float DuckDepthDb => this.duckDepthDb;

        public float DuckAttackSeconds => this.duckAttackSeconds;

        public float DuckReleaseSeconds => this.duckReleaseSeconds;

        public float PauseAttenuationDb => this.pauseAttenuationDb;

        public float PauseFadeSeconds => this.pauseFadeSeconds;

        public int GlobalVoiceLimit => this.globalVoiceLimit;

        internal void ConfigureForTests(
            float music,
            float ambience,
            float sfx,
            float ui,
            float musicCrossfade,
            float ambienceCrossfade,
            bool ducking,
            float duckDb,
            float duckAttack,
            float duckRelease,
            float pauseDb,
            float pauseFade,
            int voiceLimit)
        {
            this.musicGain = music;
            this.ambienceGain = ambience;
            this.sfxGain = sfx;
            this.uiGain = ui;
            this.musicCrossfadeSeconds = musicCrossfade;
            this.ambienceCrossfadeSeconds = ambienceCrossfade;
            this.duckingEnabled = ducking;
            this.duckDepthDb = duckDb;
            this.duckAttackSeconds = duckAttack;
            this.duckReleaseSeconds = duckRelease;
            this.pauseAttenuationDb = pauseDb;
            this.pauseFadeSeconds = pauseFade;
            this.globalVoiceLimit = voiceLimit;
        }

        private void OnValidate()
        {
            this.musicGain = Mathf.Clamp01(this.musicGain);
            this.ambienceGain = Mathf.Clamp01(this.ambienceGain);
            this.sfxGain = Mathf.Clamp01(this.sfxGain);
            this.uiGain = Mathf.Clamp01(this.uiGain);
            this.musicCrossfadeSeconds = Mathf.Max(0f, this.musicCrossfadeSeconds);
            this.ambienceCrossfadeSeconds = Mathf.Max(0f, this.ambienceCrossfadeSeconds);
            this.duckDepthDb = Mathf.Max(0f, this.duckDepthDb);
            this.duckAttackSeconds = Mathf.Max(0f, this.duckAttackSeconds);
            this.duckReleaseSeconds = Mathf.Max(0f, this.duckReleaseSeconds);
            this.pauseAttenuationDb = Mathf.Max(0f, this.pauseAttenuationDb);
            this.pauseFadeSeconds = Mathf.Max(0f, this.pauseFadeSeconds);
            this.globalVoiceLimit = Mathf.Max(1, this.globalVoiceLimit);
        }
    }
}
