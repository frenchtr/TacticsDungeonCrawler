using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Characters;
using DomainTown = Tactics.Runtime.Domain.Town.Town;
using DomainStash = Tactics.Runtime.Domain.Town.Stash;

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
    }
}
