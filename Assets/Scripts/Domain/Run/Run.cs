using System;
using System.Collections.Generic;
using TacticsDungeon.Domain.Catalog;
using TacticsDungeon.Domain.Commerce;
using TacticsDungeon.Domain.Encounter;
using TacticsDungeon.Domain.Party;
using TacticsDungeon.Domain.Shared;
using TacticsDungeon.Domain.Shared.Events;
using EncounterAggregate = TacticsDungeon.Domain.Encounter.Encounter;

namespace TacticsDungeon.Domain.Run
{
    public enum RunStatus
    {
        NotStarted = 0,
        InProgress = 1,
        Completed = 2,
        Failed = 3
    }

    /// <summary>
    /// Run aggregate root. Encounter is a separate aggregate referenced while a combat Room is active.
    /// </summary>
    public sealed class Run
    {
        readonly DomainEventCollector _events;

        public EntityId Id { get; }
        public Party.Party Party { get; }
        public Path Path { get; }
        public RunStatus Status { get; private set; }
        public EncounterAggregate ActiveEncounter { get; private set; }
        public Shop ActiveShop { get; private set; }
        public Rest ActiveRest { get; private set; }
        public LevelOffering PendingLevelOffering { get; private set; }
        public DomainEventCollector Events => _events;

        public Run(Party.Party party, Path path, DomainEventCollector events = null)
        {
            Id = EntityId.New("run");
            Party = party ?? throw new ArgumentNullException(nameof(party));
            Path = path ?? throw new ArgumentNullException(nameof(path));
            _events = events ?? new DomainEventCollector();
            Status = RunStatus.NotStarted;
        }

        public static Run CreateNew(Party.Party party = null, Path path = null)
            => new Run(
                party ?? global::TacticsDungeon.Domain.Party.Party.CreateMvpStarter(),
                path ?? Path.CreateMvpDefault());

        public void Start()
        {
            if (Status != RunStatus.NotStarted)
                throw new InvalidOperationException("Run already started.");
            Status = RunStatus.InProgress;
            _events.Raise(new RunStarted(Id));
            EnterNextRoom();
        }

        public Room EnterNextRoom()
        {
            EnsureInProgress();
            ClearTransientRoomState();

            var room = Path.Advance();
            _events.Raise(new RoomEntered(Id, room.Id, room.Kind.ToString()));

            switch (room.Kind)
            {
                case RoomKind.Encounter:
                case RoomKind.Boss:
                    BeginEncounter(room);
                    break;
                case RoomKind.Shop:
                    ActiveShop = Shop.CreateMvpDefault(Party);
                    _events.Raise(new ShopOpened(Id, room.Id));
                    break;
                case RoomKind.Rest:
                    ActiveRest = new Rest(Party, healAmountPerHero: 8);
                    break;
                case RoomKind.Loot:
                    ApplyLoot(LootRoomBundle(), room);
                    room.MarkCleared();
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported RoomKind {room.Kind}.");
            }

            return room;
        }

        public void TakeRest()
        {
            EnsureInProgress();
            if (ActiveRest == null)
                throw new InvalidOperationException("No Rest available in the current Room.");

            var healed = ActiveRest.Take();
            var room = Path.Current;
            _events.Raise(new RestTaken(Id, room.Id, healed));
            room.MarkCleared();
            ActiveRest = null;
        }

        public void PurchaseFromShop(string offerItemId)
        {
            EnsureInProgress();
            if (ActiveShop == null)
                throw new InvalidOperationException("No Shop in the current Room.");

            var item = ActiveShop.Purchase(offerItemId);
            Party.Stash.Add(item);
            _events.Raise(new ItemLooted(Id, item.CatalogId, item.DisplayName));
        }

        public void LeaveShop()
        {
            EnsureInProgress();
            if (ActiveShop == null)
                throw new InvalidOperationException("No Shop in the current Room.");
            Path.Current.MarkCleared();
            ActiveShop = null;
        }

        public void NotifyEncounterResolved()
        {
            EnsureInProgress();
            if (ActiveEncounter == null)
                throw new InvalidOperationException("No active Encounter.");

            // Pull encounter events into the run stream.
            foreach (var domainEvent in ActiveEncounter.Events.Drain())
                _events.Raise(domainEvent);

            if (ActiveEncounter.Status == EncounterStatus.Wiped)
            {
                Fail("Wipe");
                return;
            }

            if (ActiveEncounter.Status != EncounterStatus.Won)
                throw new InvalidOperationException("Encounter is not resolved.");

            ApplyLoot(ActiveEncounter.BuildLoot(), Path.Current);
            Path.Current.MarkCleared();

            if (Path.Current.Kind == RoomKind.Boss)
            {
                Status = RunStatus.Completed;
                _events.Raise(new RunCompleted(Id));
            }

            PresentLevelOfferingIfNeeded();
            ActiveEncounter = null;
        }

        public void ChooseLevelOffering(string abilityId)
        {
            if (PendingLevelOffering == null)
                throw new InvalidOperationException("No LevelOffering pending.");
            PendingLevelOffering.Choose(abilityId);
            PendingLevelOffering = null;
        }

        public void Fail(string reason)
        {
            Status = RunStatus.Failed;
            _events.Raise(new RunFailed(Id, reason ?? "Unknown"));
            ActiveEncounter = null;
        }

        void BeginEncounter(Room room)
        {
            var enemies = room.Kind == RoomKind.Boss
                ? new List<(Enemy, GridPosition)>
                {
                    (Boss.CreateGateWarden(), new GridPosition(6, 3))
                }
                : new List<(Enemy, GridPosition)>
                {
                    (Enemy.FromId(CatalogIds.Enemies.Scrapling), new GridPosition(5, 2)),
                    (Enemy.FromId(CatalogIds.Enemies.Brute), new GridPosition(6, 4))
                };

            ActiveEncounter = new EncounterAggregate(
                room.Id,
                Party.Heroes,
                enemies,
                runId: Id,
                events: new DomainEventCollector());

            ActiveEncounter.Start();
            foreach (var domainEvent in ActiveEncounter.Events.Drain())
                _events.Raise(domainEvent);
        }

        void ApplyLoot(Loot loot, Room room)
        {
            if (loot == null || loot.IsEmpty)
            {
                _events.Raise(new LootCollected(Id, room.Id));
                return;
            }

            if (loot.Gold.Amount > 0)
            {
                Party.GainGold(loot.Gold);
                _events.Raise(new GoldGained(Id, loot.Gold.Amount, Party.Gold.Amount));
            }

            foreach (var item in loot.Items)
            {
                Party.Stash.Add(item);
                _events.Raise(new ItemLooted(Id, item.CatalogId, item.DisplayName));
            }

            _events.Raise(new LootCollected(Id, room.Id));
        }

        static Loot LootRoomBundle()
        {
            return new Loot(
                new Gold(10),
                new[] { Item.FromId(CatalogIds.Items.CopperCoinPouch) });
        }

        void PresentLevelOfferingIfNeeded()
        {
            var hero = Party.Heroes[0];
            PendingLevelOffering = new LevelOffering(
                hero.Id,
                new[]
                {
                    CatalogIds.Abilities.ShieldBash,
                    CatalogIds.Abilities.ArcBolt
                });
            _events.Raise(new LevelOfferingPresented(Id, hero.Id, PendingLevelOffering.AbilityChoices.Count));
        }

        void ClearTransientRoomState()
        {
            ActiveShop = null;
            ActiveRest = null;
            ActiveEncounter = null;
        }

        void EnsureInProgress()
        {
            if (Status != RunStatus.InProgress)
                throw new InvalidOperationException($"Run status is {Status}.");
        }
    }
}
