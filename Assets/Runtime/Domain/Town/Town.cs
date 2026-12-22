using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Town
{
    /// <summary>
    /// Town owns Reserve Characters, the Stash, and the Recruit pool.
    /// </summary>
    public sealed class Town
    {
        private readonly List<ICharacterTemplate> reserve = new List<ICharacterTemplate>();

        public Town(GameCatalog catalog, CombatRandom random)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            this.Stash = new Stash();
            this.Recruits = new RecruitPool(catalog, random);
        }

        public IReadOnlyList<ICharacterTemplate> Reserve => this.reserve;
        public Stash Stash { get; }
        public RecruitPool Recruits { get; }
    }
}
