using System;
using System.Collections.Generic;

namespace TacticsDungeon.Domain.Run
{
    /// <summary>
    /// Linear MVP Path of Rooms. Endless / branching Events / Elite are out of scope.
    /// </summary>
    public sealed class Path
    {
        readonly List<Room> _rooms = new List<Room>();

        public IReadOnlyList<Room> Rooms => _rooms;
        public int CurrentIndex { get; private set; } = -1;
        public Room Current => CurrentIndex >= 0 && CurrentIndex < _rooms.Count ? _rooms[CurrentIndex] : null;
        public bool IsComplete => CurrentIndex >= _rooms.Count - 1 && Current != null && Current.IsCleared;

        public Path(IEnumerable<Room> rooms)
        {
            if (rooms == null) throw new ArgumentNullException(nameof(rooms));
            _rooms.AddRange(rooms);
            if (_rooms.Count == 0)
                throw new ArgumentException("Path requires at least one Room.", nameof(rooms));
        }

        public static Path CreateMvpDefault()
        {
            return new Path(new[]
            {
                new Room(RoomKind.Encounter, "Gate Approach"),
                new Room(RoomKind.Loot, "Cache"),
                new Room(RoomKind.Rest, "Camp"),
                new Room(RoomKind.Shop, "Peddler"),
                new Room(RoomKind.Encounter, "Inner Hall"),
                new Room(RoomKind.Boss, "Gate Warden")
            });
        }

        public Room Advance()
        {
            if (CurrentIndex + 1 >= _rooms.Count)
                throw new InvalidOperationException("Path has no further Rooms.");
            CurrentIndex++;
            return Current;
        }
    }
}
