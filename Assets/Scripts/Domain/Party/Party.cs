using System;
using System.Collections.Generic;
using System.Linq;
using TacticsDungeonCrawler.Domain.Catalog;
using TacticsDungeonCrawler.Domain.Shared;

namespace TacticsDungeonCrawler.Domain.Party
{
    public sealed class Party
    {
        readonly List<Hero> _heroes;

        public IReadOnlyList<Hero> Heroes => _heroes;
        public Stash Stash { get; } = new Stash();

        public Party(IEnumerable<HeroDefinition> heroDefs)
        {
            _heroes = heroDefs.Select(d => new Hero(d)).ToList();
            if (_heroes.Count != 3)
                throw new InvalidOperationException("MVP Party must contain exactly 3 Heroes.");
        }

        public static Party CreateFixedMvpParty() => new Party(MvpCatalog.FixedParty);

        public Hero GetHero(string heroId) =>
            _heroes.FirstOrDefault(h => h.Id == heroId)
            ?? throw new InvalidOperationException($"Unknown Hero {heroId}.");

        public bool IsWiped => _heroes.All(h => h.IsDowned);

        public IReadOnlyList<DomainEvent> HealAll()
        {
            foreach (var hero in _heroes)
            {
                if (!hero.IsDowned)
                    hero.FullHeal();
            }
            return new DomainEvent[] { new PartyHealed() };
        }

        public IReadOnlyList<DomainEvent> ReviveAllDowned()
        {
            var events = new List<DomainEvent>();
            foreach (var hero in _heroes.Where(h => h.IsDowned))
                events.AddRange(hero.Revive());
            return events;
        }
    }
}
