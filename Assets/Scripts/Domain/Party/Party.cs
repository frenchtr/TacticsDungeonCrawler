using System;
using System.Collections.Generic;
using System.Linq;
using TacticsDungeon.Domain.Shared;

namespace TacticsDungeon.Domain.Party
{
    public sealed class Party
    {
        readonly List<Hero> _heroes = new List<Hero>();

        public IReadOnlyList<Hero> Heroes => _heroes;
        public Stash Stash { get; } = new Stash();
        public Gold Gold { get; private set; }

        public Party(IEnumerable<Hero> heroes, Gold startingGold = default)
        {
            if (heroes == null) throw new ArgumentNullException(nameof(heroes));
            _heroes.AddRange(heroes);
            if (_heroes.Count == 0)
                throw new ArgumentException("Party requires at least one Hero.", nameof(heroes));
            Gold = startingGold.Amount > 0 ? startingGold : Gold.Zero;
        }

        public static Party CreateMvpStarter(Gold startingGold = default)
        {
            var heroes = new[]
            {
                Hero.FromId(Catalog.CatalogIds.Heroes.Vanguard),
                Hero.FromId(Catalog.CatalogIds.Heroes.Channeler),
                Hero.FromId(Catalog.CatalogIds.Heroes.Warden)
            };
            return new Party(heroes, startingGold.Amount > 0 ? startingGold : new Gold(0));
        }

        public bool IsWiped => _heroes.All(h => h.IsDowned);

        public Hero GetHero(EntityId id)
            => _heroes.FirstOrDefault(h => h.Id == id)
               ?? throw new InvalidOperationException($"Hero {id} is not in the Party.");

        public void GainGold(Gold amount)
        {
            Gold = Gold.Add(amount);
        }

        public void SpendGold(Gold amount)
        {
            Gold = Gold.Subtract(amount);
        }

        public int RestHealAll(int amountPerHero)
        {
            var total = 0;
            foreach (var hero in _heroes)
                total += hero.Restore(amountPerHero);
            return total;
        }
    }
}
