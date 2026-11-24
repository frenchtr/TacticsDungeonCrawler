using System;
using System.Collections.Generic;
using System.Linq;

namespace TacticsDungeonCrawler.Domain.Run
{
    /// <summary>
    /// Fixed MVP spine: Combat1 → branch Combat2a|2b → Rest → Shop → Boss.
    /// </summary>
    public sealed class Path
    {
        readonly Dictionary<string, Room> _rooms = new Dictionary<string, Room>();
        readonly Dictionary<string, string[]> _exits = new Dictionary<string, string[]>();

        public string CurrentRoomId { get; private set; }
        public IReadOnlyDictionary<string, Room> Rooms => _rooms;

        public Path()
        {
            Add(new Room("combat1", RoomKind.Combat, "Combat 1"));
            Add(new Room("combat2a", RoomKind.Combat, "Combat 2a"));
            Add(new Room("combat2b", RoomKind.Combat, "Combat 2b (Hard)", isHardBranch: true));
            Add(new Room("rest", RoomKind.Rest, "Rest"));
            Add(new Room("shop", RoomKind.Shop, "Shop"));
            Add(new Room("boss", RoomKind.Boss, "Boss"));

            _exits["start"] = new[] { "combat1" };
            _exits["combat1"] = new[] { "combat2a", "combat2b" };
            _exits["combat2a"] = new[] { "rest" };
            _exits["combat2b"] = new[] { "rest" };
            _exits["rest"] = new[] { "shop" };
            _exits["shop"] = new[] { "boss" };
            _exits["boss"] = Array.Empty<string>();

            CurrentRoomId = "start";
        }

        void Add(Room room) => _rooms[room.Id] = room;

        public Room GetRoom(string roomId) =>
            _rooms.TryGetValue(roomId, out var room)
                ? room
                : throw new InvalidOperationException($"Unknown Room {roomId}.");

        public IReadOnlyList<Room> GetOfferedRooms()
        {
            if (!_exits.TryGetValue(CurrentRoomId, out var exits))
                return Array.Empty<Room>();
            return exits.Select(id => _rooms[id]).ToList();
        }

        public void Select(string roomId)
        {
            var offered = GetOfferedRooms();
            if (offered.All(r => r.Id != roomId))
                throw new InvalidOperationException($"Room {roomId} is not an offered exit.");
            CurrentRoomId = roomId;
        }

        public bool HasExits => GetOfferedRooms().Count > 0;
    }
}
