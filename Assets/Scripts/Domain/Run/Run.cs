using System;
using System.Collections.Generic;
using System.Linq;
using TacticsDungeonCrawler.Domain.Catalog;
using TacticsDungeonCrawler.Domain.Commerce;
using TacticsDungeonCrawler.Domain.Shared;
using CombatEncounter = TacticsDungeonCrawler.Domain.Encounter.Encounter;
using EncounterStatus = TacticsDungeonCrawler.Domain.Encounter.EncounterStatus;
using PartyAggregate = TacticsDungeonCrawler.Domain.Party.Party;

namespace TacticsDungeonCrawler.Domain.Run
{
    /// <summary>Expedition aggregate root — owns Path, Party/Stash refs, current Room flow.</summary>
    public sealed class Run
    {
        readonly EventBus _bus;
        readonly List<string> _log = new List<string>();

        public RunStatus Status { get; private set; } = RunStatus.NotStarted;
        public PartyAggregate Party { get; private set; }
        public Path Path { get; private set; }
        public Room ActiveRoom { get; private set; }
        public CombatEncounter ActiveEncounter { get; private set; }
        public Shop ActiveShop { get; private set; }
        public RestSite ActiveRest { get; private set; }
        public bool LevelOfferingDone { get; private set; }
        public IReadOnlyList<string> Log => _log;

        public Run(EventBus bus = null)
        {
            _bus = bus ?? new EventBus();
        }

        public EventBus Bus => _bus;

        public IReadOnlyList<DomainEvent> StartRun()
        {
            if (Status == RunStatus.InProgress)
                throw new InvalidOperationException("Run already in progress.");

            Party = PartyAggregate.CreateFixedMvpParty();
            Path = new Path();
            ActiveRoom = null;
            ActiveEncounter = null;
            ActiveShop = null;
            ActiveRest = null;
            LevelOfferingDone = false;
            Status = RunStatus.InProgress;

            var events = new List<DomainEvent>
            {
                new RunStarted(),
                new PartyAssembled(),
                new PathRevealed()
            };
            events.AddRange(OfferChoices());
            Publish(events);
            return events;
        }

        public IReadOnlyList<DomainEvent> SelectRoom(string roomId)
        {
            EnsureInProgress();
            if (ActiveRoom != null && ActiveRoom.State == RoomState.Entered)
                throw new InvalidOperationException("Resolve the current Room first.");

            Path.Select(roomId);
            var room = Path.GetRoom(roomId);
            room.Enter();
            ActiveRoom = room;

            var events = new List<DomainEvent>
            {
                new RoomSelected(roomId),
                new RoomEntered(roomId, room.Kind)
            };

            switch (room.Kind)
            {
                case RoomKind.Combat:
                    ActiveEncounter = room.IsHardBranch
                        ? CombatEncounter.CreateBranchHard(Party)
                        : CombatEncounter.CreateSandbox(Party);
                    events.AddRange(ActiveEncounter.Start());
                    break;
                case RoomKind.Boss:
                    ActiveEncounter = CombatEncounter.CreateSandbox(Party, boss: true);
                    events.AddRange(ActiveEncounter.Start());
                    break;
                case RoomKind.Rest:
                    ActiveRest = new RestSite();
                    events.AddRange(ActiveRest.Open());
                    // Mid-run Level Offering once after first combat branch, presented at Rest
                    if (!LevelOfferingDone)
                    {
                        events.Add(new LevelOfferingPresented(new[] { "hp_bump_vanguard", "hp_bump_channeler", "hp_bump_warden" }));
                    }
                    break;
                case RoomKind.Shop:
                    ActiveShop = Shop.CreateMvpDefault();
                    events.AddRange(ActiveShop.Open());
                    break;
            }

            Publish(events);
            return events;
        }

        public IReadOnlyList<DomainEvent> AcceptLevelChoice(string choiceId)
        {
            EnsureInProgress();
            if (LevelOfferingDone) throw new InvalidOperationException("Level Offering already taken.");
            var heroId = choiceId.Replace("hp_bump_", "");
            var hero = Party.GetHero(heroId);
            hero.ApplyLevelOfferingHpBump(5);
            LevelOfferingDone = true;
            var events = new DomainEvent[] { new LevelChoiceAccepted(choiceId, heroId) };
            Publish(events);
            return events;
        }

        public IReadOnlyList<DomainEvent> ForwardEncounterEvents(IReadOnlyList<DomainEvent> encounterEvents)
        {
            EnsureInProgress();
            var events = new List<DomainEvent>(encounterEvents);

            if (ActiveEncounter != null && ActiveEncounter.Status == EncounterStatus.Won)
            {
                var grantOrb = ShouldGrantOrb();
                var loot = ActiveEncounter.BuildVictoryLoot(ActiveRoom.IsHardBranch, grantOrb);
                events.AddRange(Party.Stash.ApplyLoot(loot.Gold, loot.ItemDefIds, loot.Orbs));

                if (ActiveRoom.Kind == RoomKind.Boss)
                {
                    events.Add(new BossDefeated());
                    events.AddRange(CompleteRoom());
                    events.Add(new RunWon());
                    events.Add(new ReturnedHome());
                    Status = RunStatus.Won;
                    ActiveEncounter = null;
                }
                else
                {
                    events.AddRange(CompleteRoom());
                    ActiveEncounter = null;
                }
            }
            else if (ActiveEncounter != null && ActiveEncounter.Status == EncounterStatus.Lost)
            {
                events.Add(new RunFailed());
                events.Add(new ReturnedHome());
                Status = RunStatus.Failed;
                ActiveEncounter = null;
            }

            Publish(events);
            return events;
        }

        bool ShouldGrantOrb()
        {
            var owned = new HashSet<OrbKind>(Party.Stash.Orbs);
            foreach (var hero in Party.Heroes)
            foreach (var ability in hero.Abilities)
            {
                if (ability.SocketedOrb.HasValue)
                    owned.Add(ability.SocketedOrb.Value);
            }
            return owned.Count < 3 && (ActiveRoom.IsHardBranch || ActiveRoom.Kind == RoomKind.Boss);
        }

        public IReadOnlyList<DomainEvent> SocketOrbAtRest(string heroId, string abilityId, OrbKind orb)
        {
            EnsureInProgress();
            if (ActiveRest == null) throw new InvalidOperationException("No Rest active.");
            var events = ActiveRest.SocketOrb(Party, heroId, abilityId, orb);
            Publish(events);
            return events;
        }

        public IReadOnlyList<DomainEvent> BuyFromShop(string stockId)
        {
            EnsureInProgress();
            if (ActiveShop == null) throw new InvalidOperationException("No Shop active.");
            var events = ActiveShop.Buy(stockId, Party.Stash);
            Publish(events);
            return events;
        }

        public IReadOnlyList<DomainEvent> LeaveRest()
        {
            EnsureInProgress();
            if (ActiveRest == null) throw new InvalidOperationException("No Rest active.");
            // Auto heal + revive if player leaves without doing so (quality of life for stub UI)
            var events = new List<DomainEvent>();
            events.AddRange(ActiveRest.ReviveDowned(Party));
            events.AddRange(ActiveRest.HealParty(Party));
            events.AddRange(ActiveRest.Complete());
            ActiveRest = null;
            events.AddRange(CompleteRoom());
            Publish(events);
            return events;
        }

        public IReadOnlyList<DomainEvent> LeaveShop()
        {
            EnsureInProgress();
            if (ActiveShop == null) throw new InvalidOperationException("No Shop active.");
            var events = new List<DomainEvent>();
            events.AddRange(ActiveShop.Close());
            ActiveShop = null;
            events.AddRange(CompleteRoom());
            Publish(events);
            return events;
        }

        IReadOnlyList<DomainEvent> CompleteRoom()
        {
            if (ActiveRoom == null) return Array.Empty<DomainEvent>();
            ActiveRoom.Resolve();
            var roomId = ActiveRoom.Id;
            ActiveRoom = null;
            var events = new List<DomainEvent> { new RoomResolved(roomId) };
            if (Status == RunStatus.InProgress && Path.HasExits)
                events.AddRange(OfferChoices());
            return events;
        }

        IReadOnlyList<DomainEvent> OfferChoices()
        {
            var ids = Path.GetOfferedRooms().Select(r => r.Id).ToArray();
            return new DomainEvent[] { new RoomChoicesOffered(ids) };
        }

        void Publish(IEnumerable<DomainEvent> events)
        {
            foreach (var e in events)
            {
                _bus.Publish(e);
                _log.Add(e.GetType().Name);
            }
        }

        void EnsureInProgress()
        {
            if (Status != RunStatus.InProgress)
                throw new InvalidOperationException($"Run status is {Status}.");
        }
    }
}
