using System;
using TacticsDungeon.Domain.Shared;

namespace TacticsDungeon.Domain.Run
{
    public enum RoomKind
    {
        Encounter = 0,
        Rest = 1,
        Shop = 2,
        Boss = 3,
        Loot = 4
    }

    public sealed class Room
    {
        public EntityId Id { get; }
        public RoomKind Kind { get; }
        public string Label { get; }
        public bool IsCleared { get; private set; }

        public Room(RoomKind kind, string label = null)
        {
            Id = EntityId.New("room");
            Kind = kind;
            Label = label ?? kind.ToString();
        }

        public void MarkCleared()
        {
            IsCleared = true;
        }
    }
}
