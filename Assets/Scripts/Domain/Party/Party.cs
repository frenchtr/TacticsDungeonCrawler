using System;
using System.Collections.Generic;
using TacticsDungeonCrawler.Domain.Run;

namespace TacticsDungeonCrawler.Domain.Party
{
    /// <summary>Thin Party aggregate: Heroes + shared Stash.</summary>
    public sealed class Party
    {
        readonly List<Hero> _heroes;
        readonly IDomainEventSink _events;

        public Stash Stash { get; }
        public IReadOnlyList<Hero> Heroes => _heroes;

        public Party(IEnumerable<Hero> heroes, Stash stash, IDomainEventSink events)
        {
            _heroes = new List<Hero>(heroes ?? throw new ArgumentNullException(nameof(heroes)));
            if (_heroes.Count == 0)
                throw new ArgumentException("Party needs at least one Hero.", nameof(heroes));
            Stash = stash ?? throw new ArgumentNullException(nameof(stash));
            _events = events ?? throw new ArgumentNullException(nameof(events));
        }

        public Hero GetHero(string heroId)
        {
            foreach (var hero in _heroes)
            {
                if (hero.Id == heroId)
                    return hero;
            }

            throw new KeyNotFoundException($"Unknown hero '{heroId}'.");
        }

        public bool AllDowned
        {
            get
            {
                foreach (var hero in _heroes)
                {
                    if (!hero.IsDowned)
                        return false;
                }

                return true;
            }
        }

        public void HealAllLiving(int amount)
        {
            foreach (var hero in _heroes)
                hero.Heal(amount);
        }

        public void HealAllToFull()
        {
            foreach (var hero in _heroes)
                hero.HealToFull();
        }

        public int ReviveAllDowned(int hpPercent = 50)
        {
            var count = 0;
            foreach (var hero in _heroes)
            {
                if (!hero.IsDowned) continue;
                hero.Revive(hpPercent);
                count++;
                _events.Publish(new HeroRevived(hero.Id, hero.Hp));
            }

            return count;
        }

        public void EquipItem(string heroId, string itemId)
        {
            if (!Stash.TryRemoveItem(itemId, out var item))
                throw new InvalidOperationException($"Item '{itemId}' not in Stash.");

            if (item.Kind != ItemKind.Weapon && item.Kind != ItemKind.Armor)
            {
                Stash.AddItem(item);
                throw new InvalidOperationException($"Cannot equip {item.Kind}.");
            }

            var hero = GetHero(heroId);
            Item previous = null;
            if (item.Kind == ItemKind.Weapon)
            {
                previous = hero.EquippedWeapon;
                hero.Equip(item);
            }
            else
            {
                previous = hero.EquippedArmor;
                hero.Equip(item);
            }

            if (previous != null)
                Stash.AddItem(previous);

            _events.Publish(new ItemEquipped(heroId, item.Id, item.Kind));
        }

        public void SocketOrb(string heroId, string abilityId, string orbId)
        {
            if (!Stash.TryRemoveOrb(orbId, out var orb))
                throw new InvalidOperationException($"Orb '{orbId}' not in Stash.");

            var hero = GetHero(heroId);
            var previous = hero.SocketOrb(abilityId, orb);
            if (previous != null)
                Stash.AddOrb(previous);

            _events.Publish(new OrbSocketed(heroId, abilityId, orb.Id, orb.Kind));
        }

        public void UnsocketOrb(string heroId, string abilityId)
        {
            var hero = GetHero(heroId);
            var orb = hero.UnsocketOrb(abilityId);
            if (orb == null)
                throw new InvalidOperationException($"No Orb socketed on '{abilityId}'.");

            Stash.AddOrb(orb);
            _events.Publish(new OrbUnsocketed(heroId, abilityId, orb.Id));
        }

        public static Party CreateMvpStarter(IDomainEventSink events)
        {
            var heroes = new[]
            {
                new Hero("vanguard", "Vanguard", 40, new[] { "strike", "guard" }),
                new Hero("channeler", "Channeler", 28, new[] { "bolt", "nova" }),
                new Hero("warden", "Warden", 36, new[] { "mend", "snare" })
            };

            var stash = new Stash(startingGold: 50);
            stash.AddOrb(new Orb("orb_widen_start", OrbKind.Widen));
            stash.AddItem(new Item("potion_start", "Minor Potion", ItemKind.Potion, Rarity.Common, 10, 15));

            return new Party(heroes, stash, events);
        }
    }

    public sealed class ItemEquipped : DomainEvent
    {
        public string HeroId { get; }
        public string ItemId { get; }
        public ItemKind Kind { get; }

        public ItemEquipped(string heroId, string itemId, ItemKind kind)
        {
            HeroId = heroId;
            ItemId = itemId;
            Kind = kind;
        }
    }

    public sealed class OrbSocketed : DomainEvent
    {
        public string HeroId { get; }
        public string AbilityId { get; }
        public string OrbId { get; }
        public OrbKind Kind { get; }

        public OrbSocketed(string heroId, string abilityId, string orbId, OrbKind kind)
        {
            HeroId = heroId;
            AbilityId = abilityId;
            OrbId = orbId;
            Kind = kind;
        }
    }

    public sealed class OrbUnsocketed : DomainEvent
    {
        public string HeroId { get; }
        public string AbilityId { get; }
        public string OrbId { get; }

        public OrbUnsocketed(string heroId, string abilityId, string orbId)
        {
            HeroId = heroId;
            AbilityId = abilityId;
            OrbId = orbId;
        }
    }

    public sealed class HeroRevived : DomainEvent
    {
        public string HeroId { get; }
        public int Hp { get; }

        public HeroRevived(string heroId, int hp)
        {
            HeroId = heroId;
            Hp = hp;
        }
    }
}
