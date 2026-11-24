using System;
using TacticsDungeon.Domain.Party;

namespace TacticsDungeon.Domain.Commerce
{
    /// <summary>
    /// Domain-only Rest. UI is owned by the run-flow sibling.
    /// </summary>
    public sealed class Rest
    {
        readonly Party.Party _party;
        readonly int _healAmountPerHero;

        public bool IsTaken { get; private set; }
        public int HealAmountPerHero => _healAmountPerHero;

        public Rest(Party.Party party, int healAmountPerHero = 8)
        {
            _party = party ?? throw new ArgumentNullException(nameof(party));
            if (healAmountPerHero < 0)
                throw new ArgumentOutOfRangeException(nameof(healAmountPerHero));
            _healAmountPerHero = healAmountPerHero;
        }

        public int Take()
        {
            if (IsTaken)
                throw new InvalidOperationException("Rest already taken.");
            IsTaken = true;
            return _party.RestHealAll(_healAmountPerHero);
        }
    }
}
