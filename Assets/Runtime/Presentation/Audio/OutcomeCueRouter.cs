using Tactics.Runtime.Application.Audio;

namespace Tactics.Runtime.Presentation.Audio
{
    /// <summary>
    /// Plays Victory, Reward, and Defeat once the destination screen is showing.
    /// </summary>
    public sealed class OutcomeCueRouter
    {
        private readonly IAudioService audio;

        public OutcomeCueRouter(IAudioService audio)
        {
            this.audio = audio;
        }

        public void PlayNonFinalVictory(int generation)
        {
            if (this.audio == null)
            {
                return;
            }

            this.audio.NotifyDestinationScreenEntered(generation);
            // TODO(TAC-74): remove interim outcome-cue fallback once TAC-74 merges
            this.audio.PlayAfterSettle(
                "sfx_combat_victory",
                generation,
                "outcome:victory:" + generation,
                "sfx_reward_show");
        }

        public void PlayFinalVictory(int generation)
        {
            if (this.audio == null)
            {
                return;
            }

            this.audio.NotifyDestinationScreenEntered(generation);
            // TODO(TAC-74): remove interim outcome-cue fallback once TAC-74 merges
            this.audio.PlayAfterSettle(
                "sfx_combat_victory",
                generation,
                "outcome:victory:" + generation);
        }

        public void PlayDefeat(int generation)
        {
            if (this.audio == null)
            {
                return;
            }

            this.audio.NotifyDestinationScreenEntered(generation);
            // TODO(TAC-74): remove interim outcome-cue fallback once TAC-74 merges
            this.audio.PlayAfterSettle(
                "sfx_combat_defeat",
                generation,
                "outcome:defeat:" + generation);
        }

        public void ReturnToTitleBeforeOutcome()
        {
            if (this.audio != null)
            {
                this.audio.ClearDestinationScreen();
            }
        }
    }
}
