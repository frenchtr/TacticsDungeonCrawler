using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Town;
using DomainTown = Tactics.Runtime.Domain.Town.Town;
using DomainStash = Tactics.Runtime.Domain.Town.Stash;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Runtime.Application.Town
{
    /// <summary>
    /// Town flow: enter Town, list Reserve Characters, and hold the Stash.
    /// </summary>
    public sealed class Town
    {
        private readonly DomainTown town;

        public Town(DomainTown town)
        {
            this.town = town ?? throw new ArgumentNullException(nameof(town));
        }

        public DomainStash Stash => this.town.Stash;

        public event Action Entered;

        public void Enter()
        {
            this.Entered?.Invoke();
        }

        public IReadOnlyList<ICharacterTemplate> ListReserve()
        {
            return this.town.Reserve;
        }

        public void BeginRecruiting(PartyModel party)
        {
            this.town.Recruits.BeginNewGame(party);
        }

        public IReadOnlyList<RecruitOffer> ListRecruits()
        {
            return this.town.Recruits.Offers;
        }

        public CompatibilityResult TryRecruit(PartyModel party, ICharacterTemplate recruit)
        {
            return this.town.Recruits.TryRecruit(party, recruit);
        }

        public void RememberGone(ICharacterTemplate character)
        {
            this.town.Recruits.RememberGone(character);
        }

        public void AdvanceRecruitsAfterAdventure(PartyModel party)
        {
            this.town.Recruits.AdvanceAfterAdventure(party);
        }
    }
}
