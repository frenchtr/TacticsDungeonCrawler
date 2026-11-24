using System;
using UnityEngine;
using TacticsDungeonCrawler.Domain.Commerce;
using TacticsDungeonCrawler.Domain.Run;

namespace TacticsDungeonCrawler.Tests
{
    /// <summary>
    /// Pure domain smoke for the MVP spine (no Scene dependency).
    /// Runs automatically once in Play Mode and logs PASS/FAIL.
    /// </summary>
    public static class RunFlowSmokeTest
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoRun()
        {
            try
            {
                RunAll();
                Debug.Log("[RunFlowSmokeTest] PASS — MVP spine + shop reject + rest revive OK");
            }
            catch (Exception ex)
            {
                Debug.LogError("[RunFlowSmokeTest] FAIL: " + ex);
            }
        }

        public static void RunAll()
        {
            HappyPathWithBranch2a();
            ShopRejectsWhenBroke();
            WipeFailsRun();
            RestRevivesDowned();
        }

        static void HappyPathWithBranch2a()
        {
            var session = new RunSession(new StubEncounterLauncher());
            session.StartRun();
            Assert(session.Run.CurrentRoom.Id.Value == "combat1", "start at combat1");

            session.StubWinEncounter();
            Assert(session.LastLoot != null, "loot after combat1");
            session.DismissLoot();

            // Branch: pick 2a
            Assert(session.Run.GetSelectableNextRooms().Count == 2, "branch has 2 choices");
            session.SelectRoom(new RoomId("combat2a"));
            session.StubWinEncounter();
            session.DismissLoot();
            // auto-advance may not have fired from dismiss in domain; SelectRoom path after resolve
            if (session.Run.CurrentRoom.Id.Value == "combat2a" && session.Run.CurrentRoom.IsResolved)
                session.TryAutoAdvance();

            Assert(session.Run.CurrentRoom.Kind == RoomKind.Rest, "at Rest");
            session.RestHeal();
            session.CompleteRest();
            Assert(session.Run.CurrentRoom.Kind == RoomKind.Shop, "at Shop");

            var buy = session.Purchase("offer_potion");
            Assert(buy.Success, "buy potion");
            session.LeaveShop();
            Assert(session.Run.CurrentRoom.Kind == RoomKind.Boss, "at Boss");

            session.StubWinEncounter();
            Assert(session.Run.State == RunState.Won, "Run Won");
            Assert(HasEvent<RunWon>(session), "RunWon event");
            session.ReturnHome();
            Assert(session.Run == null, "back at Home");
        }

        static void ShopRejectsWhenBroke()
        {
            var session = new RunSession();
            session.StartRun();

            // Jump to Shop via Combat1 → 2a → Rest
            session.StubWinEncounter();
            session.DismissLoot();
            session.SelectRoom(new RoomId("combat2a"));
            session.StubWinEncounter();
            session.DismissLoot();
            if (session.Run.CurrentRoom.IsResolved)
                session.TryAutoAdvance();
            session.CompleteRest();

            // Drain gold after combat loot so a Magic blade purchase fails
            while (session.Party.Stash.Gold > 0)
                session.Party.Stash.TrySpendGold(1);

            var result = session.Purchase("offer_magic_blade");
            Assert(!result.Success, "purchase should fail");
            Assert(HasEvent<PurchaseRejected>(session), "PurchaseRejected event");
        }

        static void WipeFailsRun()
        {
            var session = new RunSession();
            session.StartRun();
            session.StubLoseEncounter();
            Assert(session.Run.State == RunState.Failed, "Run Failed on wipe");
            Assert(HasEvent<RunFailed>(session), "RunFailed event");
        }

        static void RestRevivesDowned()
        {
            var session = new RunSession();
            session.StartRun();
            // Force path to Rest
            session.StubWinEncounter();
            session.DismissLoot();
            session.SelectRoom(new RoomId("combat2a"));
            session.StubWinEncounter();
            session.DismissLoot();
            if (session.Run.CurrentRoom.IsResolved)
                session.TryAutoAdvance();

            session.Party.GetHero("channeler").MarkDownedForStub();
            Assert(session.Party.GetHero("channeler").IsDowned, "channeler downed");
            session.RestRevive();
            Assert(!session.Party.GetHero("channeler").IsDowned, "channeler revived");
        }

        static bool HasEvent<T>(RunSession session) where T : DomainEvent
        {
            foreach (var e in session.RecentEvents)
            {
                if (e is T) return true;
            }

            return false;
        }

        static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException("Assertion failed: " + message);
        }
    }
}
