using System.Collections.Generic;
using TacticsDungeonCrawler.Domain.Catalog;
using TacticsDungeonCrawler.Domain.Shared;
using PartyAggregate = TacticsDungeonCrawler.Domain.Party.Party;

namespace TacticsDungeonCrawler.Domain.Commerce
{
    public sealed class RestSite
    {
        public bool IsOpen { get; private set; }

        public IReadOnlyList<DomainEvent> Open()
        {
            IsOpen = true;
            return new DomainEvent[] { new RestOpened() };
        }

        public IReadOnlyList<DomainEvent> HealParty(PartyAggregate party)
        {
            EnsureOpen();
            return party.HealAll();
        }

        public IReadOnlyList<DomainEvent> ReviveDowned(PartyAggregate party)
        {
            EnsureOpen();
            return party.ReviveAllDowned();
        }

        public IReadOnlyList<DomainEvent> SocketOrb(PartyAggregate party, string heroId, string abilityId, OrbKind orb)
        {
            EnsureOpen();
            return party.GetHero(heroId).SocketOrb(abilityId, orb, party.Stash);
        }

        public IReadOnlyList<DomainEvent> UnsocketOrb(PartyAggregate party, string heroId, string abilityId)
        {
            EnsureOpen();
            return party.GetHero(heroId).UnsocketOrb(abilityId, party.Stash);
        }

        public IReadOnlyList<DomainEvent> Complete()
        {
            IsOpen = false;
            return new DomainEvent[] { new RestCompleted() };
        }

        void EnsureOpen()
        {
            if (!IsOpen)
                throw new System.InvalidOperationException("Rest is not open.");
        }
    }
}
