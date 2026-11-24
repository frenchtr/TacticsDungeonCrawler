using System;
using System.Collections.Generic;

namespace TacticsDungeonCrawler.Domain.Run
{
    /// <summary>
    /// Run aggregate: owns Path progress and terminal Won/Failed state.
    /// Encounter combat is outside this aggregate (see <see cref="IEncounterLauncher"/>).
    /// </summary>
    public sealed class RunAggregate
    {
        readonly IDomainEventSink _events;

        public string RunId { get; }
        public Path Path { get; }
        public RunState State { get; private set; }
        public RoomId? CurrentRoomId { get; private set; }
        public Room CurrentRoom => CurrentRoomId.HasValue ? Path.Get(CurrentRoomId.Value) : null;
        public bool IsAtHome { get; private set; }

        public RunAggregate(string runId, Path path, IDomainEventSink events)
        {
            RunId = runId ?? throw new ArgumentNullException(nameof(runId));
            Path = path ?? throw new ArgumentNullException(nameof(path));
            _events = events ?? throw new ArgumentNullException(nameof(events));
            State = RunState.InProgress;
            IsAtHome = true;
        }

        /// <summary>Command: StartRun — leave Home and enter the Path start room.</summary>
        public void StartRun()
        {
            EnsureInProgress();
            if (!IsAtHome && CurrentRoomId.HasValue)
                throw new InvalidOperationException("Run already started.");

            IsAtHome = false;
            _events.Publish(new RunStarted(RunId, Path.StartRoomId));
            EnterRoom(Path.StartRoomId);
        }

        /// <summary>Command: SelectRoom — pick a next room after the current one is resolved (or at a branch).</summary>
        public void SelectRoom(RoomId roomId)
        {
            EnsureInProgress();
            if (IsAtHome)
                throw new InvalidOperationException("Cannot select a room from Home; StartRun first.");

            var current = CurrentRoom;
            if (current == null)
                throw new InvalidOperationException("No current room.");

            if (!current.IsResolved)
                throw new InvalidOperationException("Resolve the current room before selecting the next.");

            var selectable = Path.GetSelectableNext(current);
            Room chosen = null;
            foreach (var room in selectable)
            {
                if (room.Id == roomId)
                {
                    chosen = room;
                    break;
                }
            }

            if (chosen == null)
                throw new InvalidOperationException($"Room '{roomId}' is not a valid next choice from '{current.Id}'.");

            EnterRoom(roomId);
        }

        /// <summary>Mark the current room resolved (combat win, rest done, shop leave, boss win).</summary>
        public void ResolveCurrentRoom(bool success)
        {
            EnsureInProgress();
            var room = CurrentRoom;
            if (room == null)
                throw new InvalidOperationException("No current room to resolve.");
            if (room.IsResolved)
                throw new InvalidOperationException("Room already resolved.");

            room.MarkResolved();
            _events.Publish(new RoomResolved(RunId, room.Id, room.Kind, success));

            if (!success)
            {
                Fail("Wipe");
                return;
            }

            if (room.Kind == RoomKind.Boss)
            {
                State = RunState.Won;
                _events.Publish(new RunWon(RunId));
            }
        }

        public void Fail(string reason)
        {
            if (State != RunState.InProgress)
                return;

            State = RunState.Failed;
            _events.Publish(new RunFailed(RunId, reason ?? "Unknown"));
        }

        /// <summary>Command: return to Home after Won/Failed (or abandon).</summary>
        public void ReturnHome()
        {
            var final = State;
            CurrentRoomId = null;
            IsAtHome = true;
            _events.Publish(new ReturnedHome(RunId, final));
        }

        public IReadOnlyList<Room> GetSelectableNextRooms()
        {
            var current = CurrentRoom;
            if (current == null || !current.IsResolved || State != RunState.InProgress)
                return Array.Empty<Room>();
            return Path.GetSelectableNext(current);
        }

        void EnterRoom(RoomId roomId)
        {
            var room = Path.Get(roomId);
            CurrentRoomId = roomId;
            _events.Publish(new RoomEntered(RunId, room.Id, room.Kind, room.DisplayName));
        }

        void EnsureInProgress()
        {
            if (State != RunState.InProgress)
                throw new InvalidOperationException($"Run is {State}; cannot continue.");
        }
    }
}
