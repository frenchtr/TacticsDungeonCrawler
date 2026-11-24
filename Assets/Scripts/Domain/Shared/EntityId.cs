using System;

namespace TacticsDungeon.Domain.Shared
{
    /// <summary>
    /// Strongly-typed opaque identity used across aggregates.
    /// </summary>
    public readonly struct EntityId : IEquatable<EntityId>
    {
        public string Value { get; }

        public EntityId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("EntityId cannot be empty.", nameof(value));
            Value = value;
        }

        public static EntityId New(string prefix = "id")
            => new EntityId($"{prefix}_{Guid.NewGuid():N}");

        public bool Equals(EntityId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is EntityId other && Equals(other);
        public override int GetHashCode() => Value != null ? Value.GetHashCode() : 0;
        public override string ToString() => Value;

        public static bool operator ==(EntityId left, EntityId right) => left.Equals(right);
        public static bool operator !=(EntityId left, EntityId right) => !left.Equals(right);
    }
}
