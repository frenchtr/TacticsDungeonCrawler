using System;

namespace TacticsDungeonCrawler.Domain.Run
{
    public readonly struct RoomId : IEquatable<RoomId>
    {
        public string Value { get; }

        public RoomId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("RoomId requires a non-empty value.", nameof(value));
            Value = value;
        }

        public bool Equals(RoomId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is RoomId other && Equals(other);
        public override int GetHashCode() => Value != null ? StringComparer.Ordinal.GetHashCode(Value) : 0;
        public override string ToString() => Value;

        public static bool operator ==(RoomId left, RoomId right) => left.Equals(right);
        public static bool operator !=(RoomId left, RoomId right) => !left.Equals(right);
    }
}
