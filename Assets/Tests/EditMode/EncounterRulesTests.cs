using System.Linq;
using NUnit.Framework;
using TacticsDungeon.Domain.Catalog;
using TacticsDungeon.Domain.Encounter;
using TacticsDungeon.Domain.Party;
using TacticsDungeon.Domain.Shared;
using TacticsDungeon.Domain.Shared.Events;
using EncounterAggregate = TacticsDungeon.Domain.Encounter.Encounter;

namespace TacticsDungeon.Domain.Tests
{
    public sealed class EncounterRulesTests
    {
        [Test]
        public void Board_DefaultSize_Is8x8()
        {
            var board = new Board();
            Assert.That(board.Width, Is.EqualTo(8));
            Assert.That(board.Height, Is.EqualTo(8));
        }

        [Test]
        public void SpendActionPoints_ReducesCurrentAp()
        {
            var encounter = CreateEncounter(out var hero, out _);
            encounter.Start();
            ForceHeroTurn(encounter, hero);

            var before = encounter.CurrentTurn.ActionPoints.Current;
            encounter.SpendActionPoints(1);

            Assert.That(encounter.CurrentTurn.ActionPoints.Current, Is.EqualTo(before - 1));
        }

        [Test]
        public void ResolveAbility_SpendsApAndDamagesEnemy()
        {
            var encounter = CreateEncounter(out var hero, out var enemy);
            encounter.Start();
            ForceHeroTurn(encounter, hero);

            var result = encounter.ResolveAbility(CatalogIds.Abilities.ShieldBash, enemy.Id);

            Assert.That(result.ActionPointsSpent, Is.EqualTo(1));
            Assert.That(result.DamageDealt, Is.GreaterThan(0));
            Assert.That(enemy.HitPoints, Is.LessThan(enemy.MaxHitPoints));
            Assert.That(encounter.Events.Events.OfType<AbilityResolved>().Any(), Is.True);
        }

        [Test]
        public void InsufficientAp_Throws()
        {
            var encounter = CreateEncounter(out var hero, out _);
            encounter.Start();
            ForceHeroTurn(encounter, hero);

            encounter.SpendActionPoints(hero.MaxActionPoints);

            Assert.Throws<System.InvalidOperationException>(() => encounter.SpendActionPoints(1));
        }

        [Test]
        public void DownedUnit_SkipsTurn_AndStillOccupiesCell()
        {
            var hero = Hero.FromId(CatalogIds.Heroes.Vanguard);
            var enemy = Enemy.FromId(CatalogIds.Enemies.Scrapling);
            enemy.ApplyDamage(enemy.MaxHitPoints);

            var encounter = new EncounterAggregate(
                EntityId.New("room"),
                new[] { hero },
                new[] { (enemy, new GridPosition(5, 3)) },
                new[] { new GridPosition(1, 3) });

            encounter.Start();

            Assert.That(encounter.Board.TryFindUnit(enemy.Id, out _, out var occupant), Is.True);
            Assert.That(occupant.IsDowned, Is.True);
            Assert.That(
                encounter.Events.Events.OfType<TurnStarted>().Any(e => e.UnitId == enemy.Id && e.ActionPoints == 0),
                Is.True);
        }

        [Test]
        public void Wipe_WhenAllHeroesDowned()
        {
            var encounter = CreateEncounter(out var hero, out _);
            encounter.Start();

            encounter.ApplyDamage(hero.Id, hero.MaxHitPoints);

            Assert.That(hero.IsDowned, Is.True);
            Assert.That(encounter.Status, Is.EqualTo(EncounterStatus.Wiped));
            Assert.That(encounter.Events.Events.OfType<Wipe>().Any(), Is.True);
            Assert.That(encounter.Board.TryFindUnit(hero.Id, out _, out _), Is.True);
        }

        [Test]
        public void EncounterWon_WhenAllEnemiesDowned()
        {
            var encounter = CreateEncounter(out var hero, out var enemy);
            encounter.Start();
            ForceHeroTurn(encounter, hero);

            encounter.ApplyDamage(enemy.Id, enemy.MaxHitPoints);

            Assert.That(encounter.Status, Is.EqualTo(EncounterStatus.Won));
            Assert.That(encounter.Events.Events.OfType<EncounterWon>().Any(), Is.True);
        }

        static EncounterAggregate CreateEncounter(out Hero hero, out Enemy enemy)
        {
            hero = Hero.FromId(CatalogIds.Heroes.Vanguard);
            enemy = Enemy.FromId(CatalogIds.Enemies.Scrapling);
            return new EncounterAggregate(
                EntityId.New("room"),
                new[] { hero },
                new[] { (enemy, new GridPosition(2, 3)) },
                new[] { new GridPosition(1, 3) },
                runId: EntityId.New("run"));
        }

        static void ForceHeroTurn(EncounterAggregate encounter, Hero hero)
        {
            var guard = 16;
            while (guard-- > 0)
            {
                if (encounter.CurrentTurn != null &&
                    encounter.CurrentTurn.IsActive &&
                    encounter.CurrentTurn.Actor.Id == hero.Id)
                    return;
                encounter.EndCurrentTurn();
            }

            Assert.Fail("Could not reach hero Turn.");
        }
    }
}
