using System;
using System.Linq;
using TacticsDungeon.Domain.Catalog;
using TacticsDungeon.Domain.Encounter;
using TacticsDungeon.Domain.Party;
using TacticsDungeon.Domain.Run;
using TacticsDungeon.Domain.Shared;
using TacticsDungeon.Domain.Shared.Events;
using EncounterAggregate = TacticsDungeon.Domain.Encounter.Encounter;
using RunAggregate = TacticsDungeon.Domain.Run.Run;

namespace TacticsDungeon.Domain.PureTests
{
    static class Program
    {
        static int _passed;
        static int _failed;

        static int Main()
        {
            Test("Board default is 8x8", Board_DefaultSize);
            Test("AP spend reduces current", SpendActionPoints_ReducesCurrentAp);
            Test("Ability resolution spends AP and damages", ResolveAbility_SpendsApAndDamages);
            Test("Downed skips turn and occupies cell", Downed_SkipsTurn_OccupiesCell);
            Test("Wipe when all heroes downed", Wipe_WhenAllHeroesDowned);
            Test("Orb socket single slot rules", Orb_SocketRules);
            Test("MVP catalog bounds", MvpCatalog_Bounds);
            Test("Loot auto into stash", Loot_AutoIntoStash);
            Test("Wipe fails run", Wipe_FailsRun);

            Console.WriteLine();
            Console.WriteLine($"Passed: {_passed}  Failed: {_failed}");
            return _failed == 0 ? 0 : 1;
        }

        static void Test(string name, Action body)
        {
            try
            {
                body();
                _passed++;
                Console.WriteLine($"PASS  {name}");
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine($"FAIL  {name}");
                Console.WriteLine($"      {ex.GetType().Name}: {ex.Message}");
            }
        }

        static void AssertTrue(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        static void Board_DefaultSize()
        {
            var board = new Board();
            AssertTrue(board.Width == 8 && board.Height == 8, "Expected 8x8 board");
        }

        static void SpendActionPoints_ReducesCurrentAp()
        {
            var encounter = CreateEncounter(out var hero, out _);
            encounter.Start();
            ForceHeroTurn(encounter, hero);
            var before = encounter.CurrentTurn.ActionPoints.Current;
            encounter.SpendActionPoints(1);
            AssertTrue(encounter.CurrentTurn.ActionPoints.Current == before - 1, "AP not spent");
        }

        static void ResolveAbility_SpendsApAndDamages()
        {
            var encounter = CreateEncounter(out var hero, out var enemy);
            encounter.Start();
            ForceHeroTurn(encounter, hero);
            var result = encounter.ResolveAbility(CatalogIds.Abilities.ShieldBash, enemy.Id);
            AssertTrue(result.ActionPointsSpent == 1, "Expected 1 AP spent");
            AssertTrue(result.DamageDealt > 0, "Expected damage");
            AssertTrue(encounter.Events.Events.OfType<AbilityResolved>().Any(), "Missing AbilityResolved");
        }

        static void Downed_SkipsTurn_OccupiesCell()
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
            AssertTrue(encounter.Board.TryFindUnit(enemy.Id, out _, out var occupant), "Enemy left board");
            AssertTrue(occupant.IsDowned, "Enemy should be Downed");
            AssertTrue(
                encounter.Events.Events.OfType<TurnStarted>().Any(e => e.UnitId == enemy.Id && e.ActionPoints == 0),
                "Expected skipped Downed turn");
        }

        static void Wipe_WhenAllHeroesDowned()
        {
            var encounter = CreateEncounter(out var hero, out _);
            encounter.Start();
            encounter.ApplyDamage(hero.Id, hero.MaxHitPoints);
            AssertTrue(encounter.Status == EncounterStatus.Wiped, "Expected Wipe status");
            AssertTrue(encounter.Events.Events.OfType<Wipe>().Any(), "Missing Wipe event");
            AssertTrue(encounter.Board.TryFindUnit(hero.Id, out _, out _), "Downed hero should occupy cell");
        }

        static void Orb_SocketRules()
        {
            var hero = Hero.FromId(CatalogIds.Heroes.Channeler);
            hero.SocketOrb(CatalogIds.Abilities.ArcBolt, Orb.FromId(CatalogIds.Orbs.Widen));
            var ability = hero.FindAbility(CatalogIds.Abilities.ArcBolt);
            AssertTrue(ability.Socket.IsOccupied, "Socket should be occupied");

            var threw = false;
            try { hero.SocketOrb(CatalogIds.Abilities.ArcBolt, Orb.FromId(CatalogIds.Orbs.Chain)); }
            catch (InvalidOperationException) { threw = true; }
            AssertTrue(threw, "Second socket should fail");

            threw = false;
            try { hero.SocketOrb(CatalogIds.Abilities.BasicAttack, Orb.FromId(CatalogIds.Orbs.Bloodprice)); }
            catch (InvalidOperationException) { threw = true; }
            AssertTrue(threw, "BasicAttack socket should fail");

            ability.Socket.Unsocket();
            ability.Socket.SocketOrb(Orb.FromId(CatalogIds.Orbs.Bloodprice));
            AssertTrue(ability.ResolvePower() == ability.Power + 2, "Bloodprice power");
        }

        static void MvpCatalog_Bounds()
        {
            AssertTrue(MvpCatalogData.Heroes.Count == 3, "Expected 3 heroes");
            AssertTrue(MvpCatalogData.Orbs.Count == 3, "Expected 3 orbs");
            AssertTrue(MvpCatalogData.UniqueHeroAbilityCount <= 9, "Ability cap exceeded");
        }

        static void Loot_AutoIntoStash()
        {
            var path = new Path(new[] { new Room(RoomKind.Loot, "Cache") });
            var run = new RunAggregate(Party.Party.CreateMvpStarter(), path);
            run.Start();
            AssertTrue(run.Party.Stash.Count > 0, "Stash empty");
            AssertTrue(run.Party.Gold.Amount > 0, "Gold not gained");
            AssertTrue(run.Events.Events.OfType<GoldGained>().Any(), "Missing GoldGained");
            AssertTrue(run.Events.Events.OfType<ItemLooted>().Any(), "Missing ItemLooted");
        }

        static void Wipe_FailsRun()
        {
            var path = new Path(new[] { new Room(RoomKind.Encounter, "Ambush") });
            var run = new RunAggregate(Party.Party.CreateMvpStarter(), path);
            run.Start();
            foreach (var hero in run.Party.Heroes)
                run.ActiveEncounter.ApplyDamage(hero.Id, hero.MaxHitPoints);
            run.NotifyEncounterResolved();
            AssertTrue(run.Status == RunStatus.Failed, "Run should fail");
            AssertTrue(run.Events.Events.OfType<RunFailed>().Any(), "Missing RunFailed");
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
            for (var i = 0; i < 16; i++)
            {
                if (encounter.CurrentTurn != null &&
                    encounter.CurrentTurn.IsActive &&
                    encounter.CurrentTurn.Actor.Id == hero.Id)
                    return;
                encounter.EndCurrentTurn();
            }

            throw new Exception("Could not reach hero Turn");
        }
    }
}
