using System;
using System.Collections.Generic;

namespace TacticsDungeonCrawler.Domain.Run
{
    /// <summary>Fixed MVP Path graph: Combat1 → (Combat2a|Combat2b) → Rest → Shop → Boss.</summary>
    public sealed class Path
    {
        readonly Dictionary<string, Room> _rooms;

        public RoomId StartRoomId { get; }
        public IReadOnlyCollection<Room> Rooms => _rooms.Values;

        public Path(RoomId startRoomId, IEnumerable<Room> rooms)
        {
            StartRoomId = startRoomId;
            _rooms = new Dictionary<string, Room>(StringComparer.Ordinal);
            foreach (var room in rooms)
                _rooms[room.Id.Value] = room;

            if (!_rooms.ContainsKey(startRoomId.Value))
                throw new InvalidOperationException("Path start room is missing from the room set.");
        }

        public Room Get(RoomId id)
        {
            if (!_rooms.TryGetValue(id.Value, out var room))
                throw new KeyNotFoundException($"Unknown room '{id}'.");
            return room;
        }

        public bool TryGet(RoomId id, out Room room) => _rooms.TryGetValue(id.Value, out room);

        public IReadOnlyList<Room> GetSelectableNext(Room current)
        {
            if (current == null) throw new ArgumentNullException(nameof(current));
            var list = new List<Room>(current.NextRoomIds.Count);
            foreach (var nextId in current.NextRoomIds)
                list.Add(Get(nextId));
            return list;
        }

        /// <summary>Builds the locked MVP spine with a single branch after Combat1.</summary>
        public static Path CreateMvpSpine()
        {
            var combat1 = new RoomId("combat1");
            var combat2a = new RoomId("combat2a");
            var combat2b = new RoomId("combat2b");
            var rest = new RoomId("rest");
            var shop = new RoomId("shop");
            var boss = new RoomId("boss");

            var rooms = new[]
            {
                new Room(combat1, "Combat 1", RoomKind.Combat, new[] { combat2a, combat2b }),
                new Room(combat2a, "Combat 2a (easier)", RoomKind.Combat, new[] { rest }),
                new Room(combat2b, "Combat 2b (harder)", RoomKind.Combat, new[] { rest }),
                new Room(rest, "Rest", RoomKind.Rest, new[] { shop }),
                new Room(shop, "Shop", RoomKind.Shop, new[] { boss }),
                new Room(boss, "Boss", RoomKind.Boss, Array.Empty<RoomId>())
            };

            return new Path(combat1, rooms);
        }
    }
}
