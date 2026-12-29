using Tactics.Runtime.Application.Audio;
using Tactics.Runtime.Infrastructure.Audio;

namespace Tactics.Runtime.Presentation.Audio
{
    /// <summary>
    /// Requests the catalog beds for each screen. Refreshing a screen requests the same track, which does not restart.
    /// </summary>
    public sealed class ScreenBedRouter
    {
        private readonly IAudioService audio;
        private readonly AudioCatalog catalog;

        public ScreenBedRouter(IAudioService audio, AudioCatalog catalog)
        {
            this.audio = audio;
            this.catalog = catalog;
        }

        public void PlayTitle()
        {
        }

        public void PlayTown()
        {
            this.Play(
                this.catalog != null ? this.catalog.TownMusicCueId : null,
                this.catalog != null ? this.catalog.TownAmbienceCueId : null);
        }

        public void PlayPrepare()
        {
            this.PlayTown();
        }

        public void PlayAdventure()
        {
            this.Play(
                this.catalog != null ? this.catalog.AdventureMusicCueId : null,
                this.catalog != null ? this.catalog.AdventureAmbienceCueId : null);
        }

        public void PlayCampsite()
        {
            this.Play(
                this.catalog != null ? this.catalog.CampsiteMusicCueId : null,
                this.catalog != null ? this.catalog.CampsiteAmbienceCueId : null);
        }

        public void PlayCombat()
        {
            this.Play(
                this.catalog != null ? this.catalog.CombatMusicCueId : null,
                this.catalog != null ? this.catalog.CombatAmbienceCueId : null);
        }

        public void PlaySummary()
        {
        }

        private void Play(string musicCueId, string ambienceCueId)
        {
            if (this.audio == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(musicCueId))
            {
                this.audio.PlayMusic(musicCueId);
            }

            if (!string.IsNullOrEmpty(ambienceCueId))
            {
                this.audio.PlayAmbience(ambienceCueId);
            }
        }
    }
}
