using Tactics.Runtime.Application.Audio;
using UnityEngine;

namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// Authored cue: clips, channel, overlap, rank, and lifetime. Empty clip lists stay silent.
    /// </summary>
    [CreateAssetMenu(menuName = "Tactics/Audio/Cue Definition")]
    public sealed class AudioCueDefinition : ScriptableObject
    {
        [SerializeField] private string cueId;
        [SerializeField] private AudioClip[] clips;
        [SerializeField] private AudioChannel channel = AudioChannel.Sfx;
        [SerializeField] private float baseVolume = 1f;
        [SerializeField] private bool randomClipPick = true;
        [SerializeField] private bool avoidRepeatPreviousClip = true;
        [SerializeField] private float pitchMin = 1f;
        [SerializeField] private float pitchMax = 1f;
        [SerializeField] private int maxConcurrentCopies = 1;
        [SerializeField] private AudioOverflowPolicy overflowPolicy = AudioOverflowPolicy.Drop;
        [SerializeField] private int priorityRank = 5;
        [SerializeField] private float retriggerWindowSeconds = 0.05f;
        [SerializeField] private bool loop;
        [SerializeField] private AudioCueLifetime lifetime = AudioCueLifetime.Persistent;
        [SerializeField] private bool limitOneVoicePerOwner;
        [SerializeField] private bool intentionallySilent;

        public string CueId => this.cueId;

        public AudioClip[] Clips => this.clips;

        public AudioChannel Channel => this.channel;

        public float BaseVolume => this.baseVolume;

        public bool RandomClipPick => this.randomClipPick;

        public bool AvoidRepeatPreviousClip => this.avoidRepeatPreviousClip;

        public float PitchMin => this.pitchMin;

        public float PitchMax => this.pitchMax;

        public int MaxConcurrentCopies => this.maxConcurrentCopies;

        public AudioOverflowPolicy OverflowPolicy => this.overflowPolicy;

        public int PriorityRank => this.priorityRank;

        public float RetriggerWindowSeconds => this.retriggerWindowSeconds;

        public bool Loop => this.loop;

        public AudioCueLifetime Lifetime => this.lifetime;

        public bool LimitOneVoicePerOwner => this.limitOneVoicePerOwner;

        public bool IntentionallySilent => this.intentionallySilent;

        /// <summary>
        /// Isolated test setup. Production assets are authored in the Inspector.
        /// </summary>
        public void ConfigureForTests(
            string id,
            AudioClip[] clipList,
            AudioChannel cueChannel,
            float volume,
            bool randomPick,
            bool avoidRepeat,
            float minPitch,
            float maxPitch,
            int maxCopies,
            AudioOverflowPolicy overflow,
            int rank,
            float retriggerSeconds,
            bool looping,
            AudioCueLifetime cueLifetime,
            bool oneVoicePerOwner,
            bool silent = false)
        {
            this.cueId = id;
            this.clips = clipList;
            this.channel = cueChannel;
            this.baseVolume = volume;
            this.randomClipPick = randomPick;
            this.avoidRepeatPreviousClip = avoidRepeat;
            this.pitchMin = minPitch;
            this.pitchMax = maxPitch;
            this.maxConcurrentCopies = maxCopies;
            this.overflowPolicy = overflow;
            this.priorityRank = rank;
            this.retriggerWindowSeconds = retriggerSeconds;
            this.loop = looping;
            this.lifetime = cueLifetime;
            this.limitOneVoicePerOwner = oneVoicePerOwner;
            this.intentionallySilent = silent;
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(this.cueId))
            {
                Debug.LogWarning("AudioCueDefinition '" + this.name + "' needs a cue id.", this);
            }

            if (this.baseVolume < 0f || this.baseVolume > 1f)
            {
                Debug.LogWarning("AudioCueDefinition '" + this.cueId + "' base volume must be between 0 and 1.", this);
            }

            if (this.pitchMin <= 0f || this.pitchMax < this.pitchMin)
            {
                Debug.LogWarning("AudioCueDefinition '" + this.cueId + "' pitch range is invalid.", this);
            }

            if (this.maxConcurrentCopies < 1)
            {
                Debug.LogWarning("AudioCueDefinition '" + this.cueId + "' max concurrent copies must be at least 1.", this);
            }

            if (this.priorityRank < 1 || this.priorityRank > 7)
            {
                Debug.LogWarning("AudioCueDefinition '" + this.cueId + "' priority rank must be between 1 and 7.", this);
            }

            if (this.retriggerWindowSeconds < 0f)
            {
                Debug.LogWarning("AudioCueDefinition '" + this.cueId + "' retrigger window cannot be negative.", this);
            }
        }
    }
}
