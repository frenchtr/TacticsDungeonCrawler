using System;
using System.Linq;
using NUnit.Framework;
using TacticsDungeon.Domain.Catalog;
using TacticsDungeon.Domain.Party;
using TacticsDungeon.Domain.Shared.Events;

namespace TacticsDungeon.Domain.Tests
{
    public sealed class OrbSocketRulesTests
    {
        [Test]
        public void Ability_HasSingleSocket()
        {
            var ability = Ability.FromId(CatalogIds.Abilities.ArcBolt);
            Assert.That(ability.Socket, Is.Not.Null);
            Assert.That(ability.Socket.IsEmpty, Is.True);
        }

        [Test]
        public void SocketOrb_Succeeds_WhenEmpty()
        {
            var hero = Hero.FromId(CatalogIds.Heroes.Channeler);
            var events = new DomainEventCollector();
            var orb = Orb.FromId(CatalogIds.Orbs.Widen);

            hero.SocketOrb(CatalogIds.Abilities.ArcBolt, orb, events);

            var ability = hero.FindAbility(CatalogIds.Abilities.ArcBolt);
            Assert.That(ability.Socket.IsOccupied, Is.True);
            Assert.That(ability.Socket.Occupant.CatalogId, Is.EqualTo(CatalogIds.Orbs.Widen));
            Assert.That(events.Events.OfType<OrbSocketed>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void SocketOrb_Fails_WhenAlreadyOccupied()
        {
            var hero = Hero.FromId(CatalogIds.Heroes.Channeler);
            hero.SocketOrb(CatalogIds.Abilities.ArcBolt, Orb.FromId(CatalogIds.Orbs.Widen));

            Assert.Throws<InvalidOperationException>(() =>
                hero.SocketOrb(CatalogIds.Abilities.ArcBolt, Orb.FromId(CatalogIds.Orbs.Chain)));
        }

        [Test]
        public void CannotSocket_IntoBasicAttack()
        {
            var hero = Hero.FromId(CatalogIds.Heroes.Warden);

            Assert.Throws<InvalidOperationException>(() =>
                hero.SocketOrb(CatalogIds.Abilities.BasicAttack, Orb.FromId(CatalogIds.Orbs.Bloodprice)));
        }

        [Test]
        public void Unsocket_FreesSlot()
        {
            var hero = Hero.FromId(CatalogIds.Heroes.Channeler);
            hero.SocketOrb(CatalogIds.Abilities.ArcBolt, Orb.FromId(CatalogIds.Orbs.Chain));

            var removed = hero.UnsocketOrb(CatalogIds.Abilities.ArcBolt);

            Assert.That(removed.CatalogId, Is.EqualTo(CatalogIds.Orbs.Chain));
            Assert.That(hero.FindAbility(CatalogIds.Abilities.ArcBolt).Socket.IsEmpty, Is.True);
        }

        [Test]
        public void Bloodprice_IncreasesResolvePower()
        {
            var ability = Ability.FromId(CatalogIds.Abilities.Overcharge);
            var basePower = ability.ResolvePower();
            ability.Socket.SocketOrb(Orb.FromId(CatalogIds.Orbs.Bloodprice));

            Assert.That(ability.ResolvePower(), Is.EqualTo(basePower + 2));
        }

        [Test]
        public void Widen_IncreasesResolveRange()
        {
            var ability = Ability.FromId(CatalogIds.Abilities.ArcBolt);
            var baseRange = ability.ResolveRange();
            ability.Socket.SocketOrb(Orb.FromId(CatalogIds.Orbs.Widen));

            Assert.That(ability.ResolveRange(), Is.EqualTo(baseRange + 1));
        }

        [Test]
        public void MvpCatalog_HasThreeOrbs_AndAtMostNineHeroAbilities()
        {
            Assert.That(MvpCatalogData.Orbs.Count, Is.EqualTo(3));
            Assert.That(MvpCatalogData.Heroes.Count, Is.EqualTo(3));
            Assert.That(MvpCatalogData.UniqueHeroAbilityCount, Is.LessThanOrEqualTo(9));
        }
    }
}
