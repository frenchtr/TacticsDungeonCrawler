using System.Linq;
using NUnit.Framework;
using TacticsDungeon.Domain.Catalog;
using TacticsDungeon.Domain.Encounter;
using TacticsDungeon.Domain.Party;
using TacticsDungeon.Domain.Run;
using TacticsDungeon.Domain.Shared;
using TacticsDungeon.Domain.Shared.Events;
using RunAggregate = TacticsDungeon.Domain.Run.Run;

namespace TacticsDungeon.Domain.Tests
{
    public sealed class RunLootAndWipeTests
    {
        [Test]
        public void RunStarted_EntersFirstRoom()
        {
            var run = RunAggregate.CreateNew();
            run.Start();

            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.Events.Events.OfType<RunStarted>().Any(), Is.True);
            Assert.That(run.Events.Events.OfType<RoomEntered>().Any(), Is.True);
            Assert.That(run.Path.Current, Is.Not.Null);
        }

        [Test]
        public void LootRoom_AutoDepositsIntoStash_AndRaisesEvents()
        {
            var path = new Path(new[]
            {
                new Room(RoomKind.Loot, "Cache")
            });
            var run = new RunAggregate(Party.Party.CreateMvpStarter(), path);
            run.Start();

            Assert.That(run.Party.Stash.Count, Is.GreaterThan(0));
            Assert.That(run.Party.Gold.Amount, Is.GreaterThan(0));
            Assert.That(run.Events.Events.OfType<GoldGained>().Any(), Is.True);
            Assert.That(run.Events.Events.OfType<ItemLooted>().Any(), Is.True);
            Assert.That(run.Events.Events.OfType<LootCollected>().Any(), Is.True);
        }

        [Test]
        public void Wipe_FailsRun()
        {
            var path = new Path(new[] { new Room(RoomKind.Encounter, "Ambush") });
            var run = new RunAggregate(Party.Party.CreateMvpStarter(), path);
            run.Start();

            Assert.That(run.ActiveEncounter, Is.Not.Null);
            foreach (var hero in run.Party.Heroes)
                run.ActiveEncounter.ApplyDamage(hero.Id, hero.MaxHitPoints);

            run.NotifyEncounterResolved();

            Assert.That(run.Status, Is.EqualTo(RunStatus.Failed));
            Assert.That(run.Events.Events.OfType<RunFailed>().Any(), Is.True);
        }

        [Test]
        public void EncounterAggregate_IsSeparateFromRun()
        {
            var run = RunAggregate.CreateNew();
            run.Start();

            Assert.That(run.ActiveEncounter, Is.Not.Null);
            Assert.That(run.ActiveEncounter.Id, Is.Not.EqualTo(run.Id));
            Assert.That(run.ActiveEncounter.RunId, Is.EqualTo(run.Id));
        }

        [Test]
        public void Party_CreateMvpStarter_HasThreeNamedHeroes()
        {
            var party = Party.Party.CreateMvpStarter();
            var ids = party.Heroes.Select(h => h.CatalogId).ToArray();

            Assert.That(ids, Does.Contain(CatalogIds.Heroes.Vanguard));
            Assert.That(ids, Does.Contain(CatalogIds.Heroes.Channeler));
            Assert.That(ids, Does.Contain(CatalogIds.Heroes.Warden));
        }
    }
}
