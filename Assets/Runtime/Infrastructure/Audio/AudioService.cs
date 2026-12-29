using System;
using System.Collections.Generic;
using Tactics.Runtime.Application.Audio;
using UnityEngine;

namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// Built-in Unity audio service. Owns runtime playback state; ScriptableObjects hold authored data.
    /// </summary>
    public sealed class AudioService : IAudioService
    {
        public const string MasterKey = "Master";
        public const string MusicKey = "Music";
        public const string AmbienceKey = "Ambience";
        public const string SfxKey = "Sfx";
        public const string UiKey = "Ui";
        public const string HitCueId = "sfx_combat_hit";
        public const string KilledCueId = "sfx_combat_killed";
        public const string RejectedCueId = "sfx_combat_rejected";
        public const string MissCueId = "sfx_combat_miss";

        private readonly AudioCatalog catalog;
        private readonly AudioMixDefinition mix;
        private readonly IAudioOutput output;
        private readonly IAudioVolumeStore volumeStore;
        private readonly IAudioClock clock;
        private readonly System.Random random;
        private readonly HashSet<string> warnedCues = new HashSet<string>();
        private readonly List<VoiceRecord> voices = new List<VoiceRecord>();
        private readonly List<PendingCombatPlay> pendingCombatPlays = new List<PendingCombatPlay>();
        private readonly List<SettleCue> settleCues = new List<SettleCue>();
        private readonly HashSet<string> playedSettleKeys = new HashSet<string>();
        private readonly Dictionary<string, float> lastPlayTime = new Dictionary<string, float>();
        private readonly Dictionary<string, int> lastClipIndex = new Dictionary<string, int>();
        private readonly HashSet<int> killedOwnersThisAction = new HashSet<int>();

        private float masterVolume = 1f;
        private float musicVolume = 1f;
        private float ambienceVolume = 1f;
        private float sfxVolume = 1f;
        private float uiVolume = 1f;
        private bool volumesDirty;
        private bool missingCatalogWarned;
        private bool combatPaused;
        private bool combatBusy;
        private bool destinationScreenReady;
        private int combatGeneration;
        private int endedCombatGeneration;
        private int nextVoiceId = 1;
        private float combinedDuckDb;
        private float duckFadeStartDb;
        private float duckFadeTargetDb;
        private float duckFadeElapsed;
        private float duckFadeDuration;
        private bool pauseDuckEngaged;
        private bool rankDuckEngaged;
        private BedState musicBed = new BedState();
        private BedState ambienceBed = new BedState();
        private string pendingFollowUpCueId;
        private int pendingFollowUpGeneration;
        private string pendingFollowUpKey;
        private int followUpWaitVoiceId;

        public AudioService(
            AudioCatalog catalog,
            AudioMixDefinition mix,
            IAudioOutput output,
            IAudioVolumeStore volumeStore,
            IAudioClock clock,
            System.Random random)
        {
            this.catalog = catalog;
            this.mix = mix;
            this.output = output ?? throw new ArgumentNullException(nameof(output));
            this.volumeStore = volumeStore ?? throw new ArgumentNullException(nameof(volumeStore));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            this.random = random ?? new System.Random();
            this.LoadVolumes();
        }

        public float MasterVolume
        {
            get { return this.masterVolume; }
            set { this.SetMasterVolume(value); }
        }

        public float GetChannelVolume(AudioChannel channel)
        {
            switch (channel)
            {
                case AudioChannel.Music:
                    return this.musicVolume;
                case AudioChannel.Ambience:
                    return this.ambienceVolume;
                case AudioChannel.Sfx:
                    return this.sfxVolume;
                case AudioChannel.Ui:
                    return this.uiVolume;
                default:
                    return 1f;
            }
        }

        public void SetChannelVolume(AudioChannel channel, float volume)
        {
            float clamped = AudioMath.ClampVolume(volume);
            switch (channel)
            {
                case AudioChannel.Music:
                    this.musicVolume = clamped;
                    this.volumeStore.Save(MusicKey, clamped);
                    break;
                case AudioChannel.Ambience:
                    this.ambienceVolume = clamped;
                    this.volumeStore.Save(AmbienceKey, clamped);
                    break;
                case AudioChannel.Sfx:
                    this.sfxVolume = clamped;
                    this.volumeStore.Save(SfxKey, clamped);
                    break;
                case AudioChannel.Ui:
                    this.uiVolume = clamped;
                    this.volumeStore.Save(UiKey, clamped);
                    break;
            }

            this.volumesDirty = true;
            this.ApplyAllVolumes();
        }

        public void Play(string cueId)
        {
            this.Play(cueId, 0);
        }

        public void Play(string cueId, int ownerCharacterId)
        {
            this.PlayInternal(cueId, ownerCharacterId, false);
        }

        public void PlayMusic(string cueId)
        {
            this.RequestBed(this.musicBed, cueId, true);
        }

        public void PlayAmbience(string cueId)
        {
            this.RequestBed(this.ambienceBed, cueId, false);
        }

        public void StopMusic()
        {
            this.StopBed(this.musicBed);
        }

        public void StopAmbience()
        {
            this.StopBed(this.ambienceBed);
        }

        public int BeginCombat()
        {
            this.combatGeneration++;
            this.combatPaused = false;
            this.combatBusy = false;
            this.destinationScreenReady = false;
            this.killedOwnersThisAction.Clear();
            this.ResetDuckEnvelope();
            return this.combatGeneration;
        }

        public void PauseCombat()
        {
            if (this.combatPaused)
            {
                return;
            }

            this.combatPaused = true;
            for (int i = 0; i < this.voices.Count; i++)
            {
                VoiceRecord record = this.voices[i];
                if (record.Lifetime == AudioCueLifetime.Combat && record.Voice != null && record.Voice.IsPlaying)
                {
                    record.Voice.Pause();
                    record.IsPaused = true;
                }
            }
        }

        public void ResumeCombat()
        {
            if (!this.combatPaused)
            {
                return;
            }

            this.combatPaused = false;
            for (int i = 0; i < this.voices.Count; i++)
            {
                VoiceRecord record = this.voices[i];
                if (record.IsPaused && record.Voice != null)
                {
                    record.Voice.UnPause();
                    record.IsPaused = false;
                }
            }

            this.FlushPendingCombatPlays();
            this.TryReleaseSettleCues();
        }

        public void EndCombat(int generation)
        {
            if (generation != this.combatGeneration)
            {
                return;
            }

            this.endedCombatGeneration = generation;
            this.combatPaused = false;
            this.combatBusy = false;
            this.ResetDuckEnvelope();
            this.pendingCombatPlays.Clear();
            this.killedOwnersThisAction.Clear();
            this.DiscardTurnSettleCues(generation);

            for (int i = this.voices.Count - 1; i >= 0; i--)
            {
                VoiceRecord record = this.voices[i];
                if (record.Lifetime == AudioCueLifetime.Combat && record.Generation == generation)
                {
                    this.StopVoiceAt(i);
                }
            }

            if (this.musicBed.Lifetime == AudioCueLifetime.Combat)
            {
                this.StopBed(this.musicBed);
            }

            if (this.ambienceBed.Lifetime == AudioCueLifetime.Combat)
            {
                this.StopBed(this.ambienceBed);
            }

            this.ApplyAllVolumes();
        }

        public void PlayAfterSettle(string cueId, int combatGeneration, string deduplicationKey)
        {
            this.PlayAfterSettle(cueId, combatGeneration, deduplicationKey, null);
        }

        public void PlayAfterSettle(string cueId, int combatGeneration, string deduplicationKey, string followUpCueId)
        {
            if (string.IsNullOrEmpty(deduplicationKey) || this.playedSettleKeys.Contains(deduplicationKey))
            {
                return;
            }

            for (int i = 0; i < this.settleCues.Count; i++)
            {
                if (this.settleCues[i].DeduplicationKey == deduplicationKey)
                {
                    return;
                }
            }

            SettleCue queued = new SettleCue();
            queued.CueId = cueId;
            queued.Generation = combatGeneration;
            queued.DeduplicationKey = deduplicationKey;
            queued.FollowUpCueId = followUpCueId;
            queued.IsTurnCue = deduplicationKey.StartsWith("turn:", StringComparison.Ordinal);
            this.settleCues.Add(queued);
            this.TryReleaseSettleCues();
        }

        public void SetCombatBusy(bool isBusy)
        {
            this.combatBusy = isBusy;
            if (!isBusy)
            {
                this.killedOwnersThisAction.Clear();
                this.TryReleaseSettleCues();
            }
        }

        public void NotifyPresentationSettled()
        {
            this.SetCombatBusy(false);
        }

        public void NotifyCombatEnded(int generation)
        {
            this.endedCombatGeneration = generation;
            this.TryReleaseSettleCues();
        }

        public void NotifyDestinationScreenEntered(int generation)
        {
            this.destinationScreenReady = true;
            this.endedCombatGeneration = generation;
            this.TryReleaseSettleCues();
        }

        public void ClearDestinationScreen()
        {
            this.destinationScreenReady = false;
        }

        public void Tick(float unscaledDeltaTime)
        {
            if (unscaledDeltaTime < 0f)
            {
                unscaledDeltaTime = 0f;
            }

            this.output.Tick(unscaledDeltaTime);
            this.TickBeds(unscaledDeltaTime);
            this.TickDucks(unscaledDeltaTime);
            this.ReleaseFinishedVoices();
            this.TryPlayFollowUp();
            this.ApplyAllVolumes();
            if (this.volumesDirty)
            {
                this.volumeStore.Flush();
                this.volumesDirty = false;
            }
        }

        public void FlushVolumes()
        {
            this.volumeStore.Flush();
            this.volumesDirty = false;
        }

        public float DebugBedVolume(AudioChannel channel)
        {
            BedState bed = channel == AudioChannel.Ambience ? this.ambienceBed : this.musicBed;
            float loudest = 0f;
            for (int i = 0; i < bed.Voices.Count; i++)
            {
                if (bed.Voices[i].Voice != null && bed.Voices[i].Voice.Volume > loudest)
                {
                    loudest = bed.Voices[i].Voice.Volume;
                }
            }

            return loudest;
        }

        public string DebugCurrentBedCue(AudioChannel channel)
        {
            BedState bed = channel == AudioChannel.Ambience ? this.ambienceBed : this.musicBed;
            string cueId = null;
            float best = -1f;
            for (int i = 0; i < bed.Voices.Count; i++)
            {
                if (bed.Voices[i].TargetFade > best)
                {
                    best = bed.Voices[i].TargetFade;
                    cueId = bed.Voices[i].CueId;
                }
            }

            return cueId;
        }

        public int DebugBedVoiceCount(AudioChannel channel)
        {
            BedState bed = channel == AudioChannel.Ambience ? this.ambienceBed : this.musicBed;
            return bed.Voices.Count;
        }

        internal int DebugPlayingVoiceCount(string cueId)
        {
            int count = 0;
            for (int i = 0; i < this.voices.Count; i++)
            {
                VoiceRecord record = this.voices[i];
                if (record.CueId == cueId && record.Voice != null && (record.Voice.IsPlaying || record.Voice.IsPaused))
                {
                    count++;
                }
            }

            return count;
        }

        private void PlayInternal(string cueId, int ownerCharacterId, bool fromQueue)
        {
            if (!this.EnsureCatalog())
            {
                return;
            }

            AudioCueDefinition definition = this.catalog.Find(cueId);
            if (definition == null)
            {
                this.WarnOnce(cueId, "Unknown audio cue '" + cueId + "'. Playing nothing.");
                return;
            }

            if (definition.Lifetime == AudioCueLifetime.Combat)
            {
                if (this.endedCombatGeneration == this.combatGeneration && this.combatGeneration != 0)
                {
                    return;
                }

                if (this.combatPaused && !fromQueue)
                {
                    PendingCombatPlay pending = new PendingCombatPlay();
                    pending.CueId = cueId;
                    pending.OwnerCharacterId = ownerCharacterId;
                    pending.Generation = this.combatGeneration;
                    this.pendingCombatPlays.Add(pending);
                    return;
                }
            }

            if (ownerCharacterId != 0 && cueId == HitCueId && this.killedOwnersThisAction.Contains(ownerCharacterId))
            {
                return;
            }

            if (this.IsInsideRetriggerWindow(definition, ownerCharacterId))
            {
                return;
            }

            if (definition.LimitOneVoicePerOwner && ownerCharacterId != 0 && this.HasOwnerVoice(definition.CueId, ownerCharacterId))
            {
                return;
            }

            if (!this.TryMakeRoom(definition, ownerCharacterId))
            {
                return;
            }

            AudioClip clip = this.PickClip(definition);
            if (clip == null)
            {
                if (!definition.IntentionallySilent)
                {
                    this.WarnOnce(cueId, "Audio cue '" + cueId + "' has no clip. Playing nothing.");
                }

                return;
            }

            if (cueId == KilledCueId && ownerCharacterId != 0)
            {
                this.StopOwnerCue(HitCueId, ownerCharacterId);
                this.killedOwnersThisAction.Add(ownerCharacterId);
            }

            float pitch = this.PickPitch(definition);
            float volume = this.ComputeVoiceVolume(definition, 1f);
            IAudioVoice voice = this.output.Play(clip, volume, pitch, definition.Loop);
            VoiceRecord record = new VoiceRecord();
            record.Id = this.nextVoiceId++;
            record.CueId = definition.CueId;
            record.OwnerCharacterId = ownerCharacterId;
            record.Rank = definition.PriorityRank;
            record.Channel = definition.Channel;
            record.Lifetime = definition.Lifetime;
            record.Generation = this.combatGeneration;
            record.BaseVolume = definition.BaseVolume;
            record.Voice = voice;
            record.StartedAt = this.clock.UnscaledTime;
            this.voices.Add(record);
            this.lastPlayTime[this.RetriggerKey(definition.CueId, ownerCharacterId)] = this.clock.UnscaledTime;
        }

        private bool TryMakeRoom(AudioCueDefinition definition, int ownerCharacterId)
        {
            int concurrent = this.CountCueVoices(definition.CueId);
            if (concurrent >= definition.MaxConcurrentCopies)
            {
                if (definition.OverflowPolicy == AudioOverflowPolicy.RestartOldest)
                {
                    this.RestartOldestCue(definition.CueId);
                    return true;
                }

                return false;
            }

            int limit = this.mix != null ? this.mix.GlobalVoiceLimit : 32;
            if (this.CountLimitedVoices() < limit)
            {
                return true;
            }

            int victim = this.FindYieldingVoice(definition.PriorityRank);
            if (victim < 0)
            {
                return definition.PriorityRank == 1;
            }

            this.StopVoiceAt(victim);
            return true;
        }

        private int FindYieldingVoice(int incomingRank)
        {
            int bestIndex = -1;
            int bestRank = -1;
            float oldest = float.MaxValue;
            for (int i = 0; i < this.voices.Count; i++)
            {
                VoiceRecord record = this.voices[i];
                if (record.Channel == AudioChannel.Music || record.Channel == AudioChannel.Ambience)
                {
                    continue;
                }

                if (record.Rank == 1)
                {
                    continue;
                }

                if (record.Rank < incomingRank)
                {
                    continue;
                }

                if (record.Rank > bestRank || (record.Rank == bestRank && record.StartedAt < oldest))
                {
                    bestRank = record.Rank;
                    oldest = record.StartedAt;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        private void RequestBed(BedState bed, string cueId, bool music)
        {
            if (string.IsNullOrEmpty(cueId))
            {
                return;
            }

            BedVoice existing = this.FindBedVoice(bed, cueId);
            if (existing != null && existing.TargetFade >= 1f && bed.Voices.Count == 1)
            {
                return;
            }

            if (existing != null && existing.TargetFade >= 1f && this.BedIsFadingTo(bed, cueId))
            {
                return;
            }

            if (!this.EnsureCatalog())
            {
                return;
            }

            AudioCueDefinition definition = this.catalog.Find(cueId);
            if (definition == null)
            {
                this.WarnOnce(cueId, "Unknown audio cue '" + cueId + "'. Playing nothing.");
                return;
            }

            float duration = 1f;
            if (this.mix != null)
            {
                duration = music ? this.mix.MusicCrossfadeSeconds : this.mix.AmbienceCrossfadeSeconds;
            }

            if (existing != null)
            {
                this.RetargetBed(bed, existing, duration);
                return;
            }

            AudioClip clip = this.PickClip(definition);
            if (clip == null)
            {
                if (!definition.IntentionallySilent)
                {
                    this.WarnOnce(cueId, "Audio cue '" + cueId + "' has no clip. Playing nothing.");
                }

                return;
            }

            if (bed.Voices.Count == 0)
            {
                IAudioVoice first = this.output.Play(clip, 0f, 1f, true);
                BedVoice started = new BedVoice();
                started.CueId = cueId;
                started.Voice = first;
                started.Definition = definition;
                started.Fade = 1f;
                started.StartFade = 1f;
                started.TargetFade = 1f;
                bed.Voices.Add(started);
                bed.Lifetime = definition.Lifetime;
                bed.FadeDuration = duration;
                bed.FadeElapsed = duration;
                this.ApplyBedVolumes(bed);
                return;
            }

            IAudioVoice voice = this.output.Play(clip, 0f, 1f, true);
            BedVoice incoming = new BedVoice();
            incoming.CueId = cueId;
            incoming.Voice = voice;
            incoming.Definition = definition;
            incoming.Fade = 0f;
            incoming.StartFade = 0f;
            incoming.TargetFade = 1f;
            for (int i = 0; i < bed.Voices.Count; i++)
            {
                bed.Voices[i].StartFade = bed.Voices[i].Fade;
                bed.Voices[i].TargetFade = 0f;
            }

            bed.Voices.Add(incoming);
            bed.Lifetime = definition.Lifetime;
            bed.FadeDuration = duration;
            bed.FadeElapsed = 0f;
            if (duration <= 0f)
            {
                this.FinishBedFade(bed);
            }
            else
            {
                this.ApplyBedVolumes(bed);
            }
        }

        private void RetargetBed(BedState bed, BedVoice target, float duration)
        {
            for (int i = 0; i < bed.Voices.Count; i++)
            {
                BedVoice voice = bed.Voices[i];
                voice.StartFade = voice.Fade;
                voice.TargetFade = voice == target ? 1f : 0f;
            }

            bed.FadeDuration = duration;
            bed.FadeElapsed = 0f;
            if (duration <= 0f)
            {
                this.FinishBedFade(bed);
            }
            else
            {
                this.ApplyBedVolumes(bed);
            }
        }

        private void TickBeds(float deltaTime)
        {
            this.TickBed(this.musicBed, deltaTime);
            this.TickBed(this.ambienceBed, deltaTime);
        }

        private void TickBed(BedState bed, float deltaTime)
        {
            if (bed.Voices.Count == 0)
            {
                return;
            }

            bool fading = false;
            for (int i = 0; i < bed.Voices.Count; i++)
            {
                if (!Mathf.Approximately(bed.Voices[i].Fade, bed.Voices[i].TargetFade))
                {
                    fading = true;
                    break;
                }
            }

            if (!fading)
            {
                this.ApplyBedVolumes(bed);
                return;
            }

            bed.FadeElapsed += deltaTime;
            float duration = bed.FadeDuration <= 0f ? 0.0001f : bed.FadeDuration;
            float t = Mathf.Clamp01(bed.FadeElapsed / duration);
            for (int i = 0; i < bed.Voices.Count; i++)
            {
                BedVoice voice = bed.Voices[i];
                voice.Fade = Mathf.Lerp(voice.StartFade, voice.TargetFade, t);
            }

            this.ApplyBedVolumes(bed);
            if (t >= 1f)
            {
                this.FinishBedFade(bed);
            }
        }

        private void FinishBedFade(BedState bed)
        {
            for (int i = bed.Voices.Count - 1; i >= 0; i--)
            {
                BedVoice voice = bed.Voices[i];
                voice.Fade = voice.TargetFade;
                if (voice.TargetFade <= 0f)
                {
                    this.StopVoice(voice.Voice);
                    bed.Voices.RemoveAt(i);
                }
            }

            this.ApplyBedVolumes(bed);
        }

        private void StopBed(BedState bed)
        {
            for (int i = 0; i < bed.Voices.Count; i++)
            {
                this.StopVoice(bed.Voices[i].Voice);
            }

            bed.Voices.Clear();
        }

        private BedVoice FindBedVoice(BedState bed, string cueId)
        {
            for (int i = 0; i < bed.Voices.Count; i++)
            {
                if (bed.Voices[i].CueId == cueId)
                {
                    return bed.Voices[i];
                }
            }

            return null;
        }

        private bool BedIsFadingTo(BedState bed, string cueId)
        {
            BedVoice voice = this.FindBedVoice(bed, cueId);
            return voice != null && voice.TargetFade >= 1f;
        }

        private void TickDucks(float deltaTime)
        {
            bool pauseActive = this.combatPaused;
            bool rankActive = this.HasRankOneVoice() && (this.mix == null || this.mix.DuckingEnabled);
            float pauseFade = this.mix != null ? this.mix.PauseFadeSeconds : 0.2f;
            float rankAttack = this.mix != null ? this.mix.DuckAttackSeconds : 0.05f;
            float rankRelease = this.mix != null ? this.mix.DuckReleaseSeconds : 0.4f;

            if (pauseActive != this.pauseDuckEngaged)
            {
                this.pauseDuckEngaged = pauseActive;
                this.BeginDuckFade(this.TargetDuckDb(pauseActive, rankActive), pauseFade);
            }

            if (rankActive != this.rankDuckEngaged)
            {
                bool rankStarting = rankActive;
                this.rankDuckEngaged = rankActive;
                this.BeginDuckFade(this.TargetDuckDb(pauseActive, rankActive), rankStarting ? rankAttack : rankRelease);
            }

            this.AdvanceDuckFade(deltaTime);
        }

        private float TargetDuckDb(bool pauseActive, bool rankActive)
        {
            float pauseDb = 0f;
            float rankDb = 0f;
            if (pauseActive)
            {
                pauseDb = this.mix != null ? this.mix.PauseAttenuationDb : 6f;
            }

            if (rankActive)
            {
                rankDb = this.mix != null ? this.mix.DuckDepthDb : 4f;
            }

            return AudioMath.CombinedDuckDb(pauseDb, rankDb);
        }

        private void BeginDuckFade(float targetDb, float duration)
        {
            this.duckFadeStartDb = this.combinedDuckDb;
            this.duckFadeTargetDb = targetDb;
            this.duckFadeElapsed = 0f;
            this.duckFadeDuration = duration;
            if (duration <= 0f)
            {
                this.combinedDuckDb = targetDb;
            }
        }

        private void AdvanceDuckFade(float deltaTime)
        {
            if (this.duckFadeDuration <= 0f)
            {
                this.combinedDuckDb = this.duckFadeTargetDb;
                return;
            }

            this.duckFadeElapsed += deltaTime;
            float t = Mathf.Clamp01(this.duckFadeElapsed / this.duckFadeDuration);
            this.combinedDuckDb = Mathf.Lerp(this.duckFadeStartDb, this.duckFadeTargetDb, t);
        }

        private void ResetDuckEnvelope()
        {
            this.combinedDuckDb = 0f;
            this.duckFadeStartDb = 0f;
            this.duckFadeTargetDb = 0f;
            this.duckFadeElapsed = 0f;
            this.duckFadeDuration = 0f;
            this.pauseDuckEngaged = false;
            this.rankDuckEngaged = false;
        }

        private bool HasRankOneVoice()
        {
            for (int i = 0; i < this.voices.Count; i++)
            {
                VoiceRecord record = this.voices[i];
                if (record.Rank == 1 && record.Voice != null && (record.Voice.IsPlaying || record.Voice.IsPaused))
                {
                    return true;
                }
            }

            return false;
        }

        private float CurrentDuckGain()
        {
            return AudioMath.DbToLinear(this.combinedDuckDb);
        }

        private void ApplyAllVolumes()
        {
            for (int i = 0; i < this.voices.Count; i++)
            {
                VoiceRecord record = this.voices[i];
                if (record.Voice == null)
                {
                    continue;
                }

                record.Voice.Volume = this.ComputeChannelVolume(record.Channel, record.BaseVolume, 1f);
            }

            this.ApplyBedVolumes(this.musicBed);
            this.ApplyBedVolumes(this.ambienceBed);
        }

        private void ApplyBedVolumes(BedState bed)
        {
            for (int i = 0; i < bed.Voices.Count; i++)
            {
                BedVoice voice = bed.Voices[i];
                if (voice.Voice != null && voice.Definition != null)
                {
                    voice.Voice.Volume = this.ComputeChannelVolume(voice.Definition.Channel, voice.Definition.BaseVolume, voice.Fade);
                }
            }
        }

        private float ComputeVoiceVolume(AudioCueDefinition definition, float fade)
        {
            return this.ComputeChannelVolume(definition.Channel, definition.BaseVolume, fade);
        }

        private float ComputeChannelVolume(AudioChannel channel, float cueBase, float fade)
        {
            float mixGain = 1f;
            if (this.mix != null)
            {
                switch (channel)
                {
                    case AudioChannel.Music:
                        mixGain = this.mix.MusicGain;
                        break;
                    case AudioChannel.Ambience:
                        mixGain = this.mix.AmbienceGain;
                        break;
                    case AudioChannel.Sfx:
                        mixGain = this.mix.SfxGain;
                        break;
                    case AudioChannel.Ui:
                        mixGain = this.mix.UiGain;
                        break;
                }
            }

            float duck = 1f;
            if (channel == AudioChannel.Music || channel == AudioChannel.Ambience)
            {
                duck = this.CurrentDuckGain();
            }

            return AudioMath.ClampVolume(this.masterVolume * this.GetChannelVolume(channel) * mixGain * cueBase * fade * duck);
        }

        private AudioClip PickClip(AudioCueDefinition definition)
        {
            AudioClip[] clips = definition.Clips;
            if (clips == null || clips.Length == 0)
            {
                return null;
            }

            List<int> valid = new List<int>();
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null)
                {
                    valid.Add(i);
                }
            }

            if (valid.Count == 0)
            {
                return null;
            }

            int chosen = valid[0];
            if (definition.RandomClipPick && valid.Count > 1)
            {
                int previous = -1;
                this.lastClipIndex.TryGetValue(definition.CueId, out previous);
                List<int> candidates = new List<int>();
                for (int i = 0; i < valid.Count; i++)
                {
                    if (!definition.AvoidRepeatPreviousClip || valid[i] != previous || valid.Count == 1)
                    {
                        candidates.Add(valid[i]);
                    }
                }

                if (candidates.Count == 0)
                {
                    candidates = valid;
                }

                chosen = candidates[this.random.Next(candidates.Count)];
            }

            this.lastClipIndex[definition.CueId] = chosen;
            return clips[chosen];
        }

        private float PickPitch(AudioCueDefinition definition)
        {
            if (definition.PitchMax <= definition.PitchMin)
            {
                return definition.PitchMin;
            }

            return definition.PitchMin + ((float)this.random.NextDouble() * (definition.PitchMax - definition.PitchMin));
        }

        private bool IsInsideRetriggerWindow(AudioCueDefinition definition, int ownerCharacterId)
        {
            float last;
            if (!this.lastPlayTime.TryGetValue(this.RetriggerKey(definition.CueId, ownerCharacterId), out last))
            {
                return false;
            }

            return this.clock.UnscaledTime - last < definition.RetriggerWindowSeconds;
        }

        private string RetriggerKey(string cueId, int ownerCharacterId)
        {
            if (ownerCharacterId == 0)
            {
                return cueId;
            }

            return cueId + "#" + ownerCharacterId;
        }

        private bool EnsureCatalog()
        {
            if (this.catalog != null)
            {
                return true;
            }

            if (!this.missingCatalogWarned)
            {
                Debug.LogWarning("Audio catalog is missing. Audio requests stay silent.");
                this.missingCatalogWarned = true;
            }

            return false;
        }

        private void WarnOnce(string cueId, string message)
        {
            string key = cueId ?? string.Empty;
            if (this.warnedCues.Contains(key))
            {
                return;
            }

            this.warnedCues.Add(key);
            Debug.LogWarning(message);
        }

        private void LoadVolumes()
        {
            this.masterVolume = AudioMath.ClampVolume(this.volumeStore.Load(MasterKey, 1f));
            this.musicVolume = AudioMath.ClampVolume(this.volumeStore.Load(MusicKey, 1f));
            this.ambienceVolume = AudioMath.ClampVolume(this.volumeStore.Load(AmbienceKey, 1f));
            this.sfxVolume = AudioMath.ClampVolume(this.volumeStore.Load(SfxKey, 1f));
            this.uiVolume = AudioMath.ClampVolume(this.volumeStore.Load(UiKey, 1f));
        }

        private void SetMasterVolume(float value)
        {
            this.masterVolume = AudioMath.ClampVolume(value);
            this.volumeStore.Save(MasterKey, this.masterVolume);
            this.volumesDirty = true;
            this.ApplyAllVolumes();
        }

        private void FlushPendingCombatPlays()
        {
            List<PendingCombatPlay> pending = new List<PendingCombatPlay>(this.pendingCombatPlays);
            this.pendingCombatPlays.Clear();
            for (int i = 0; i < pending.Count; i++)
            {
                if (pending[i].Generation != this.combatGeneration)
                {
                    continue;
                }

                this.PlayInternal(pending[i].CueId, pending[i].OwnerCharacterId, true);
            }
        }

        private void TryReleaseSettleCues()
        {
            for (int i = 0; i < this.settleCues.Count; i++)
            {
                SettleCue queued = this.settleCues[i];
                if (this.playedSettleKeys.Contains(queued.DeduplicationKey))
                {
                    continue;
                }

                if (!this.CanReleaseSettleCue(queued))
                {
                    continue;
                }

                this.playedSettleKeys.Add(queued.DeduplicationKey);
                this.PlayInternal(queued.CueId, 0, false);
                if (!string.IsNullOrEmpty(queued.FollowUpCueId))
                {
                    this.pendingFollowUpCueId = queued.FollowUpCueId;
                    this.pendingFollowUpGeneration = queued.Generation;
                    this.pendingFollowUpKey = queued.DeduplicationKey + ":follow";
                    this.followUpWaitVoiceId = this.FindLatestVoiceId(queued.CueId);
                    this.TryPlayFollowUp();
                }
            }

            this.settleCues.RemoveAll(cue => this.playedSettleKeys.Contains(cue.DeduplicationKey));
        }

        private bool CanReleaseSettleCue(SettleCue queued)
        {
            if (queued.IsTurnCue)
            {
                if (queued.Generation != this.combatGeneration || this.endedCombatGeneration == queued.Generation)
                {
                    return false;
                }

                return !this.combatBusy && !this.combatPaused;
            }

            bool combatEnded = this.endedCombatGeneration == queued.Generation;
            if (!combatEnded || !this.destinationScreenReady)
            {
                return false;
            }

            // TODO(TAC-74): remove interim outcome-cue fallback once TAC-74 merges
            // Until TAC-74 lands, Combat can tear down before presentation settles.
            // EndCombat clears busy because no Combat presentation remains, so the cue plays
            // on the destination screen.
            return !this.combatBusy;
        }

        private void TryPlayFollowUp()
        {
            if (string.IsNullOrEmpty(this.pendingFollowUpCueId))
            {
                return;
            }

            if (this.followUpWaitVoiceId != 0 && this.IsVoiceAlive(this.followUpWaitVoiceId))
            {
                return;
            }

            string cueId = this.pendingFollowUpCueId;
            string key = this.pendingFollowUpKey;
            this.pendingFollowUpCueId = null;
            this.pendingFollowUpKey = null;
            this.followUpWaitVoiceId = 0;
            if (!string.IsNullOrEmpty(key) && this.playedSettleKeys.Contains(key))
            {
                return;
            }

            if (!string.IsNullOrEmpty(key))
            {
                this.playedSettleKeys.Add(key);
            }

            this.PlayInternal(cueId, 0, false);
        }

        private void DiscardTurnSettleCues(int generation)
        {
            this.settleCues.RemoveAll(cue => cue.IsTurnCue && cue.Generation == generation);
        }

        private void ReleaseFinishedVoices()
        {
            for (int i = this.voices.Count - 1; i >= 0; i--)
            {
                VoiceRecord record = this.voices[i];
                if (record.Voice == null || (!record.Voice.IsPlaying && !record.Voice.IsPaused))
                {
                    this.voices.RemoveAt(i);
                }
            }
        }

        private int CountCueVoices(string cueId)
        {
            int count = 0;
            for (int i = 0; i < this.voices.Count; i++)
            {
                if (this.voices[i].CueId == cueId && this.voices[i].Voice != null)
                {
                    count++;
                }
            }

            return count;
        }

        private int CountLimitedVoices()
        {
            int count = 0;
            for (int i = 0; i < this.voices.Count; i++)
            {
                AudioChannel channel = this.voices[i].Channel;
                if (channel == AudioChannel.Sfx || channel == AudioChannel.Ui)
                {
                    count++;
                }
            }

            return count;
        }

        private bool HasOwnerVoice(string cueId, int ownerCharacterId)
        {
            for (int i = 0; i < this.voices.Count; i++)
            {
                VoiceRecord record = this.voices[i];
                if (record.CueId == cueId && record.OwnerCharacterId == ownerCharacterId && record.Voice != null)
                {
                    return true;
                }
            }

            return false;
        }

        private void StopOwnerCue(string cueId, int ownerCharacterId)
        {
            for (int i = this.voices.Count - 1; i >= 0; i--)
            {
                VoiceRecord record = this.voices[i];
                if (record.CueId == cueId && record.OwnerCharacterId == ownerCharacterId)
                {
                    this.StopVoiceAt(i);
                }
            }
        }

        private void RestartOldestCue(string cueId)
        {
            int oldestIndex = -1;
            float oldest = float.MaxValue;
            for (int i = 0; i < this.voices.Count; i++)
            {
                VoiceRecord record = this.voices[i];
                if (record.CueId == cueId && record.StartedAt < oldest)
                {
                    oldest = record.StartedAt;
                    oldestIndex = i;
                }
            }

            if (oldestIndex >= 0)
            {
                this.StopVoiceAt(oldestIndex);
            }
        }

        private int FindLatestVoiceId(string cueId)
        {
            int id = 0;
            for (int i = 0; i < this.voices.Count; i++)
            {
                if (this.voices[i].CueId == cueId)
                {
                    id = this.voices[i].Id;
                }
            }

            return id;
        }

        private bool IsVoiceAlive(int voiceId)
        {
            for (int i = 0; i < this.voices.Count; i++)
            {
                VoiceRecord record = this.voices[i];
                if (record.Id == voiceId && record.Voice != null && (record.Voice.IsPlaying || record.Voice.IsPaused))
                {
                    return true;
                }
            }

            return false;
        }

        private void StopVoiceAt(int index)
        {
            VoiceRecord record = this.voices[index];
            this.StopVoice(record.Voice);
            this.voices.RemoveAt(index);
        }

        private void StopVoice(IAudioVoice voice)
        {
            if (voice != null)
            {
                voice.Stop();
            }
        }

        private sealed class VoiceRecord
        {
            public int Id;
            public string CueId;
            public int OwnerCharacterId;
            public int Rank;
            public AudioChannel Channel;
            public AudioCueLifetime Lifetime;
            public int Generation;
            public float BaseVolume;
            public float StartedAt;
            public bool IsPaused;
            public IAudioVoice Voice;
        }

        private sealed class BedVoice
        {
            public string CueId;
            public IAudioVoice Voice;
            public AudioCueDefinition Definition;
            public float Fade;
            public float StartFade;
            public float TargetFade;
        }

        private sealed class BedState
        {
            public readonly System.Collections.Generic.List<BedVoice> Voices = new System.Collections.Generic.List<BedVoice>();
            public float FadeElapsed;
            public float FadeDuration;
            public AudioCueLifetime Lifetime;
        }

        private sealed class PendingCombatPlay
        {
            public string CueId;
            public int OwnerCharacterId;
            public int Generation;
        }

        private sealed class SettleCue
        {
            public string CueId;
            public int Generation;
            public string DeduplicationKey;
            public string FollowUpCueId;
            public bool IsTurnCue;
        }
    }
}
