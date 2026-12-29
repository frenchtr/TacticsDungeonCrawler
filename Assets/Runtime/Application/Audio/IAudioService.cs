namespace Tactics.Runtime.Application.Audio
{
    /// <summary>
    /// Plays named cues. Gameplay and presentation request ids; they never hold clips.
    /// </summary>
    public interface IAudioService
    {
        float MasterVolume { get; set; }

        float GetChannelVolume(AudioChannel channel);

        void SetChannelVolume(AudioChannel channel, float volume);

        void Play(string cueId);

        void Play(string cueId, int ownerCharacterId);

        void PlayMusic(string cueId);

        void PlayAmbience(string cueId);

        void StopMusic();

        void StopAmbience();

        /// <summary>
        /// Starts a Combat Encounter audio generation and returns its id.
        /// </summary>
        int BeginCombat();

        void PauseCombat();

        void ResumeCombat();

        void EndCombat(int generation);

        /// <summary>
        /// Queues a cue that must wait until the Encounter is not busy.
        /// Outcome and Reward cues also wait until Combat has ended and the destination screen is showing.
        /// </summary>
        void PlayAfterSettle(string cueId, int combatGeneration, string deduplicationKey);

        void PlayAfterSettle(string cueId, int combatGeneration, string deduplicationKey, string followUpCueId);

        void SetCombatBusy(bool isBusy);

        void NotifyPresentationSettled();

        void NotifyCombatEnded(int combatGeneration);

        void NotifyDestinationScreenEntered(int combatGeneration);

        void ClearDestinationScreen();

        void Tick(float unscaledDeltaTime);

        void FlushVolumes();
    }
}
