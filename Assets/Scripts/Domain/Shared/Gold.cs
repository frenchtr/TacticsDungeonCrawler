using System;

namespace TacticsDungeon.Domain.Shared
{
    /// <summary>
    /// Currency value object. Non-negative integer amounts only.
    /// </summary>
    public readonly struct Gold : IEquatable<Gold>, IComparable<Gold>
    {
        public int Amount { get; }

        public Gold(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Gold cannot be negative.");
            Amount = amount;
        }

        public static Gold Zero => new Gold(0);

        public Gold Add(Gold other) => new Gold(Amount + other.Amount);

        public Gold Subtract(Gold other)
        {
            if (other.Amount > Amount)
                throw new InvalidOperationException("Insufficient Gold.");
            return new Gold(Amount - other.Amount);
        }

        public bool CanAfford(Gold cost) => Amount >= cost.Amount;

        public bool Equals(Gold other) => Amount == other.Amount;
        public override bool Equals(object obj) => obj is Gold other && Equals(other);
        public override int GetHashCode() => Amount;
        public int CompareTo(Gold other) => Amount.CompareTo(other.Amount);
        public override string ToString() => $"{Amount}g";

        public static bool operator ==(Gold left, Gold right) => left.Equals(right);
        public static bool operator !=(Gold left, Gold right) => !left.Equals(right);
        public static implicit operator int(Gold gold) => gold.Amount;
        public static explicit operator Gold(int amount) => new Gold(amount);
    }
}
