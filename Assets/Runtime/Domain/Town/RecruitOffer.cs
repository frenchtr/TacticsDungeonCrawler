using Tactics.Runtime.Domain.Characters;

namespace Tactics.Runtime.Domain.Town
{
    /// <summary>
    /// A generated Character waiting in Town, with the Adventures they remain available.
    /// </summary>
    public sealed class RecruitOffer
    {
        public RecruitOffer(ICharacterTemplate character, int adventuresRemaining)
        {
            this.Character = character;
            this.AdventuresRemaining = adventuresRemaining;
        }

        public ICharacterTemplate Character { get; }

        public int AdventuresRemaining { get; private set; }

        public void AgeOneAdventure()
        {
            if (this.AdventuresRemaining > 0)
            {
                this.AdventuresRemaining--;
            }
        }
    }
}
