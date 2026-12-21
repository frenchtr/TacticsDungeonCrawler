using System.Collections.Generic;
using Tactics.Runtime.Domain.Characters;

namespace Tactics.Runtime.Domain.Town
{
    /// <summary>
    /// Town owns Reserve Characters and the Stash.
    /// </summary>
    public sealed class Town
    {
        private readonly List<ICharacterTemplate> reserve = new List<ICharacterTemplate>();

        public Town()
        {
            this.Stash = new Stash();
        }

        public IReadOnlyList<ICharacterTemplate> Reserve => this.reserve;
        public Stash Stash { get; }
    }
}
