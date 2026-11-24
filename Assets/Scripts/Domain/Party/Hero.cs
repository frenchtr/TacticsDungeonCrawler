using System;
using System.Collections.Generic;
using TacticsDungeon.Domain.Catalog;
using TacticsDungeon.Domain.Shared;
using TacticsDungeon.Domain.Shared.Events;

namespace TacticsDungeon.Domain.Party
{
    public sealed class Hero : Unit
    {
        readonly List<Ability> _abilities = new List<Ability>();

        public Ability BasicAttackAbility { get; }
        public IReadOnlyList<Ability> Abilities => _abilities;

        public Hero(
            EntityId id,
            string catalogId,
            string displayName,
            int maxHitPoints,
            int maxActionPoints,
            int initiative,
            IEnumerable<Ability> abilities)
            : base(id, catalogId, displayName, maxHitPoints, maxActionPoints, initiative)
        {
            BasicAttackAbility = BasicAttack.Create();
            if (abilities != null)
                _abilities.AddRange(abilities);
        }

        public static Hero FromCatalog(MvpCatalogData.HeroData data)
        {
            var abilities = new List<Ability>();
            foreach (var abilityId in data.AbilityIds)
                abilities.Add(Ability.FromId(abilityId));

            return new Hero(
                EntityId.New("hero"),
                data.Id,
                data.DisplayName,
                data.MaxHitPoints,
                data.MaxActionPoints,
                data.Initiative,
                abilities);
        }

        public static Hero FromId(string catalogId)
            => FromCatalog(MvpCatalogData.GetHero(catalogId));

        public Ability FindAbility(string catalogId)
        {
            if (BasicAttackAbility.CatalogId == catalogId)
                return BasicAttackAbility;

            foreach (var ability in _abilities)
                if (ability.CatalogId == catalogId)
                    return ability;
            return null;
        }

        public void SocketOrb(string abilityId, Orb orb, DomainEventCollector events = null)
        {
            var ability = FindAbility(abilityId)
                ?? throw new InvalidOperationException($"Hero {DisplayName} has no Ability '{abilityId}'.");

            if (ability.IsBasicAttack)
                throw new InvalidOperationException("Cannot socket an Orb into BasicAttack.");

            ability.Socket.SocketOrb(orb);
            events?.Raise(new OrbSocketed(Id, abilityId, orb.CatalogId));
        }

        public Orb UnsocketOrb(string abilityId, DomainEventCollector events = null)
        {
            var ability = FindAbility(abilityId)
                ?? throw new InvalidOperationException($"Hero {DisplayName} has no Ability '{abilityId}'.");

            var orb = ability.Socket.Unsocket();
            events?.Raise(new OrbUnsocketed(Id, abilityId, orb.CatalogId));
            return orb;
        }
    }
}
