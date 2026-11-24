using System;
using System.Collections.Generic;

namespace TacticsDungeonCrawler.Domain.Run
{
    /// <summary>A node on the Path. Branches expose multiple Selectable next rooms.</summary>
    public sealed class Room
    {
        public RoomId Id { get; }
        public string DisplayName { get; }
        public RoomKind Kind { get; }
        public IReadOnlyList<RoomId> NextRoomIds { get; }
        public bool IsResolved { get; private set; }

        public Room(RoomId id, string displayName, RoomKind kind, IReadOnlyList<RoomId> nextRoomIds)
        {
            Id = id;
            DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
            Kind = kind;
            NextRoomIds = nextRoomIds ?? Array.Empty<RoomId>();
            IsResolved = false;
        }

        public void MarkResolved() => IsResolved = true;
    }
}
