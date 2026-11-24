using System;
using TacticsDungeonCrawler.Domain.Run;
using PartyAggregate = TacticsDungeonCrawler.Domain.Party.Party;

namespace TacticsDungeonCrawler.Domain.Commerce
{
    /// <summary>Rest room: heal living Heroes, revive Downed, socket Orbs.</summary>
    public sealed class RestSite
    {
        readonly IDomainEventSink _events;

        public bool HealUsed { get; private set; }
        public bool ReviveUsed { get; private set; }

        public RestSite(IDomainEventSink events)
        {
            _events = events ?? throw new ArgumentNullException(nameof(events));
        }

        public void HealParty(PartyAggregate party)
        {
            if (party == null) throw new ArgumentNullException(nameof(party));
            if (HealUsed) return;

            party.HealAllToFull();
            HealUsed = true;
            _events.Publish(new RestHealApplied());
        }

        public int ReviveDowned(PartyAggregate party, int hpPercent = 50)
        {
            if (party == null) throw new ArgumentNullException(nameof(party));
            if (ReviveUsed) return 0;

            var count = party.ReviveAllDowned(hpPercent);
            ReviveUsed = true;
            _events.Publish(new RestReviveApplied(count));
            return count;
        }

        public void ResetForVisit()
        {
            HealUsed = false;
            ReviveUsed = false;
        }
    }

    public sealed class RestHealApplied : DomainEvent
    {
    }

    public sealed class RestReviveApplied : DomainEvent
    {
        public int HeroesRevived { get; }

        public RestReviveApplied(int heroesRevived) => HeroesRevived = heroesRevived;
    }
}
