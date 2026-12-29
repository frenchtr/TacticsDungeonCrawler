using System.Collections.Generic;
using Tactics.Runtime.Application.Audio;

namespace Tactics.Tests.EditMode.Audio
{
    /// <summary>
    /// Records cue requests for Combat timing tests without playing clips.
    /// </summary>
    public sealed class FakeAudioService : IAudioService
    {
        private readonly List<string> played = new List<string>();
        private readonly List<QueuedCue> queued = new List<QueuedCue>();
        private readonly HashSet<string> playedKeys = new HashSet<string>();
        private readonly Dictionary<AudioChannel, float> channelVolumes = new Dictionary<AudioChannel, float>();
        private float masterVolume = 1f;
        private int generation;
        private int endedGeneration;
        private bool combatBusy;
        private bool destinationReady;
        private bool combatPaused;

        public FakeAudioService()
        {
            this.channelVolumes[AudioChannel.Music] = 1f;
            this.channelVolumes[AudioChannel.Ambience] = 1f;
            this.channelVolumes[AudioChannel.Sfx] = 1f;
            this.channelVolumes[AudioChannel.Ui] = 1f;
        }

        public IReadOnlyList<string> Played => this.played;

        public int LastOwner { get; private set; }

        public float MasterVolume
        {
            get { return this.masterVolume; }
            set { this.masterVolume = Clamp(value); }
        }

        public int PlayCount(string cueId)
        {
            int count = 0;
            for (int i = 0; i < this.played.Count; i++)
            {
                if (this.played[i] == cueId)
                {
                    count++;
                }
            }

            return count;
        }

        public float GetChannelVolume(AudioChannel channel)
        {
            float volume;
            return this.channelVolumes.TryGetValue(channel, out volume) ? volume : 1f;
        }

        public void SetChannelVolume(AudioChannel channel, float volume)
        {
            this.channelVolumes[channel] = Clamp(volume);
        }

        public void Play(string cueId)
        {
            this.Play(cueId, 0);
        }

        public void Play(string cueId, int ownerCharacterId)
        {
            this.LastOwner = ownerCharacterId;
            this.played.Add(cueId);
        }

        public void PlayMusic(string cueId)
        {
            this.played.Add(cueId);
        }

        public void PlayAmbience(string cueId)
        {
            this.played.Add(cueId);
        }

        public void StopMusic()
        {
        }

        public void StopAmbience()
        {
        }

        public int BeginCombat()
        {
            this.generation++;
            this.combatPaused = false;
            this.destinationReady = false;
            this.combatBusy = false;
            return this.generation;
        }

        public void PauseCombat()
        {
            this.combatPaused = true;
        }

        public void ResumeCombat()
        {
            this.combatPaused = false;
        }

        public void EndCombat(int generation)
        {
            if (generation != this.generation)
            {
                return;
            }

            this.endedGeneration = generation;
            this.combatBusy = false;
            this.queued.RemoveAll(cue => cue.IsTurn && cue.Generation == generation);
        }

        public void PlayAfterSettle(string cueId, int combatGeneration, string deduplicationKey)
        {
            this.PlayAfterSettle(cueId, combatGeneration, deduplicationKey, null);
        }

        public void PlayAfterSettle(string cueId, int combatGeneration, string deduplicationKey, string followUpCueId)
        {
            if (this.playedKeys.Contains(deduplicationKey))
            {
                return;
            }

            for (int i = 0; i < this.queued.Count; i++)
            {
                if (this.queued[i].Key == deduplicationKey)
                {
                    return;
                }
            }

            QueuedCue cue = new QueuedCue();
            cue.CueId = cueId;
            cue.Generation = combatGeneration;
            cue.Key = deduplicationKey;
            cue.FollowUpCueId = followUpCueId;
            cue.IsTurn = deduplicationKey != null && deduplicationKey.StartsWith("turn:");
            this.queued.Add(cue);
            this.Release();
        }

        public void SetCombatBusy(bool isBusy)
        {
            this.combatBusy = isBusy;
            if (!isBusy)
            {
                this.Release();
            }
        }

        public void NotifyPresentationSettled()
        {
            this.SetCombatBusy(false);
        }

        public void NotifyCombatEnded(int combatGeneration)
        {
            this.endedGeneration = combatGeneration;
            this.Release();
        }

        public void NotifyDestinationScreenEntered(int combatGeneration)
        {
            this.destinationReady = true;
            this.endedGeneration = combatGeneration;
            this.Release();
        }

        public void ClearDestinationScreen()
        {
            this.destinationReady = false;
        }

        public void Tick(float unscaledDeltaTime)
        {
        }

        public void FlushVolumes()
        {
        }

        public bool IsPaused => this.combatPaused;

        private void Release()
        {
            for (int i = 0; i < this.queued.Count; i++)
            {
                QueuedCue cue = this.queued[i];
                if (this.playedKeys.Contains(cue.Key) || !this.CanRelease(cue))
                {
                    continue;
                }

                this.playedKeys.Add(cue.Key);
                this.played.Add(cue.CueId);
                if (!string.IsNullOrEmpty(cue.FollowUpCueId))
                {
                    this.played.Add(cue.FollowUpCueId);
                }
            }

            this.queued.RemoveAll(cue => this.playedKeys.Contains(cue.Key));
        }

        private bool CanRelease(QueuedCue cue)
        {
            if (cue.IsTurn)
            {
                return !this.combatBusy && cue.Generation == this.generation && this.endedGeneration != cue.Generation;
            }

            if (this.endedGeneration != cue.Generation || !this.destinationReady)
            {
                return false;
            }

            // TODO(TAC-201): Party-turn endings wait for settle. An enemy-telegraph ending can finish Combat before settle.
            return !this.combatBusy;
        }

        private static float Clamp(float volume)
        {
            if (volume < 0f)
            {
                return 0f;
            }

            if (volume > 1f)
            {
                return 1f;
            }

            return volume;
        }

        private sealed class QueuedCue
        {
            public string CueId;
            public int Generation;
            public string Key;
            public string FollowUpCueId;
            public bool IsTurn;
        }
    }
}
