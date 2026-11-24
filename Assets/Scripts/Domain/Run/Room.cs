using System;

namespace TacticsDungeonCrawler.Domain.Run
{
    public sealed class Room
    {
        public string Id { get; }
        public RoomKind Kind { get; }
        public string Label { get; }
        public bool IsHardBranch { get; }
        public RoomState State { get; private set; } = RoomState.Pending;

        public Room(string id, RoomKind kind, string label, bool isHardBranch = false)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Kind = kind;
            Label = label ?? id;
            IsHardBranch = isHardBranch;
        }

        public void Enter()
        {
            if (State != RoomState.Pending)
                throw new InvalidOperationException($"Room {Id} cannot Enter from {State}.");
            State = RoomState.Entered;
        }

        public void Resolve()
        {
            if (State != RoomState.Entered)
                throw new InvalidOperationException($"Room {Id} cannot Resolve from {State}.");
            State = RoomState.Resolved;
        }
    }
}
