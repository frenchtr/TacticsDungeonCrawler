using System;
using TacticsDungeonCrawler.Domain.Commerce;
using PartyAggregate = TacticsDungeonCrawler.Domain.Party.Party;

namespace TacticsDungeonCrawler.Domain.Run
{
    /// <summary>
    /// Application service coordinating Run + Party + Commerce for the MVP spine.
    /// Presentation binds to this; Encounter context plugs in via <see cref="IEncounterLauncher"/>.
    /// </summary>
    public sealed class RunSession : IEncounterResultHandler
    {
        readonly CollectingEventSink _events;
        readonly IEncounterLauncher _encounterLauncher;

        public RunAggregate Run { get; private set; }
        public PartyAggregate Party { get; private set; }
        public Shop Shop { get; private set; }
        public RestSite Rest { get; private set; }
        public LootReadModel LastLoot { get; private set; }
        public string StatusMessage { get; private set; }
        public IDomainEventSink EventSink => _events;
        public System.Collections.Generic.IReadOnlyList<DomainEvent> RecentEvents => _events.Events;

        public bool IsAwaitingEncounter => _encounterLauncher.IsEncounterActive;
        public StubEncounterLauncher StubLauncher => _encounterLauncher as StubEncounterLauncher;

        public RunSession(IEncounterLauncher encounterLauncher = null)
        {
            _events = new CollectingEventSink();
            _encounterLauncher = encounterLauncher ?? new StubEncounterLauncher();
            StatusMessage = "Welcome home.";
            ResetToHome();
        }

        public void ResetToHome()
        {
            _encounterLauncher.Cancel();
            Run = null;
            Party = null;
            Shop = null;
            Rest = null;
            LastLoot = null;
            StatusMessage = "Home — Start a Run.";
        }

        /// <summary>Command: StartRun</summary>
        public void StartRun()
        {
            _events.Clear();
            Party = PartyAggregate.CreateMvpStarter(_events);
            Shop = Shop.CreateMvpStock(_events);
            Rest = new RestSite(_events);
            Run = new RunAggregate("run_" + DateTime.UtcNow.Ticks, Path.CreateMvpSpine(), _events);
            LastLoot = null;
            StatusMessage = "Run started.";
            Run.StartRun();
            OnRoomEntered();
        }

        /// <summary>Command: SelectRoom (after resolve, including branch choice).</summary>
        public void SelectRoom(RoomId roomId)
        {
            EnsureRun();
            LastLoot = null;
            Run.SelectRoom(roomId);
            OnRoomEntered();
        }

        /// <summary>Auto-advance when there is exactly one next room.</summary>
        public bool TryAutoAdvance()
        {
            EnsureRun();
            var next = Run.GetSelectableNextRooms();
            if (next.Count != 1)
                return false;
            SelectRoom(next[0].Id);
            return true;
        }

        public void CompleteRest()
        {
            EnsureRun();
            if (Run.CurrentRoom == null || Run.CurrentRoom.Kind != RoomKind.Rest)
                throw new InvalidOperationException("Not in a Rest room.");
            Run.ResolveCurrentRoom(true);
            StatusMessage = "Rested. Choose the road ahead.";
            TryAutoAdvance();
        }

        public void LeaveShop()
        {
            EnsureRun();
            if (Run.CurrentRoom == null || Run.CurrentRoom.Kind != RoomKind.Shop)
                throw new InvalidOperationException("Not in a Shop.");
            Run.ResolveCurrentRoom(true);
            StatusMessage = "Left the Shop.";
            TryAutoAdvance();
        }

        public PurchaseResult Purchase(string offerId)
        {
            EnsureRun();
            var result = Shop.TryPurchase(offerId, Party.Stash);
            StatusMessage = result.Message;
            return result;
        }

        public void RestHeal()
        {
            EnsureRun();
            Rest.HealParty(Party);
            StatusMessage = "Party healed.";
        }

        public void RestRevive()
        {
            EnsureRun();
            var n = Rest.ReviveDowned(Party);
            StatusMessage = n > 0 ? $"Revived {n} hero(es)." : "No Downed heroes (or already used).";
        }

        public void SocketOrb(string heroId, string abilityId, string orbId)
        {
            EnsureRun();
            Party.SocketOrb(heroId, abilityId, orbId);
            StatusMessage = $"Socketed orb on {abilityId}.";
        }

        public void UnsocketOrb(string heroId, string abilityId)
        {
            EnsureRun();
            Party.UnsocketOrb(heroId, abilityId);
            StatusMessage = $"Unsocketed orb from {abilityId}.";
        }

        public void EquipItem(string heroId, string itemId)
        {
            EnsureRun();
            Party.EquipItem(heroId, itemId);
            StatusMessage = "Item equipped.";
        }

        /// <summary>Stub combat: Win encounter button.</summary>
        public void StubWinEncounter()
        {
            if (StubLauncher == null)
                throw new InvalidOperationException("Real Encounter launcher is active; use Encounter UI.");
            StubLauncher.Resolve(true);
        }

        /// <summary>Stub combat: Lose / Wipe.</summary>
        public void StubLoseEncounter()
        {
            if (StubLauncher == null)
                throw new InvalidOperationException("Real Encounter launcher is active; use Encounter UI.");
            StubLauncher.Resolve(false);
        }

        public void ReturnHome()
        {
            if (Run != null)
                Run.ReturnHome();
            var final = Run?.State ?? RunState.Failed;
            ResetToHome();
            StatusMessage = final == RunState.Won ? "Victory — returned Home." : "Returned Home.";
        }

        public void DismissLoot()
        {
            LastLoot = null;
        }

        public void OnEncounterResolved(EncounterResult result)
        {
            EnsureRun();
            if (Run.CurrentRoom == null || Run.CurrentRoom.Id != result.RoomId)
            {
                StatusMessage = "Encounter result ignored (room mismatch).";
                return;
            }

            if (!result.Won)
            {
                Run.ResolveCurrentRoom(false);
                StatusMessage = "Wipe — Run Failed.";
                return;
            }

            var room = Run.CurrentRoom;
            var bundle = LootTable.RollForRoom(room.Id, room.Kind);
            LastLoot = LootTable.ApplyToStash(bundle, Party.Stash, _events);

            Run.ResolveCurrentRoom(true);

            if (Run.State == RunState.Won)
            {
                StatusMessage = "Boss defeated — Run Won!";
                return;
            }

            StatusMessage = "Encounter won. Loot granted.";
            // Branch rooms need SelectRoom; linear rooms auto-advance after loot dismiss or immediately if no branch.
            var next = Run.GetSelectableNextRooms();
            if (next.Count == 1)
            {
                // Stay on loot popup; Path UI will auto-advance when loot dismissed if desired.
            }
        }

        void OnRoomEntered()
        {
            var room = Run.CurrentRoom;
            if (room == null) return;

            StatusMessage = "Entered " + room.DisplayName;

            if (room.Kind == RoomKind.Combat || room.Kind == RoomKind.Boss)
            {
                var request = new EncounterLaunchRequest(
                    Run.RunId,
                    room.Id,
                    room.Kind,
                    "enc_" + room.Id.Value,
                    room.Kind == RoomKind.Boss,
                    this);
                _encounterLauncher.Launch(request);
            }
            else if (room.Kind == RoomKind.Rest)
            {
                Rest.ResetForVisit();
            }
        }

        void EnsureRun()
        {
            if (Run == null || Party == null)
                throw new InvalidOperationException("No active Run.");
        }
    }
}
