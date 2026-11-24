using System;

namespace TacticsDungeon.Domain.Shared
{
    /// <summary>
    /// Action Points (AP) spent during a Unit's Turn.
    /// </summary>
    public readonly struct ActionPoints : IEquatable<ActionPoints>
    {
        public int Current { get; }
        public int Maximum { get; }

        public ActionPoints(int current, int maximum)
        {
            if (maximum < 0)
                throw new ArgumentOutOfRangeException(nameof(maximum));
            if (current < 0 || current > maximum)
                throw new ArgumentOutOfRangeException(nameof(current));
            Current = current;
            Maximum = maximum;
        }

        public static ActionPoints Full(int maximum) => new ActionPoints(maximum, maximum);

        public bool CanSpend(int cost) => cost >= 0 && Current >= cost;

        public ActionPoints Spend(int cost)
        {
            if (cost < 0)
                throw new ArgumentOutOfRangeException(nameof(cost));
            if (!CanSpend(cost))
                throw new InvalidOperationException($"Cannot spend {cost} AP; only {Current} remaining.");
            return new ActionPoints(Current - cost, Maximum);
        }

        public ActionPoints Refill() => new ActionPoints(Maximum, Maximum);

        public bool Equals(ActionPoints other) => Current == other.Current && Maximum == other.Maximum;
        public override bool Equals(object obj) => obj is ActionPoints other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Current, Maximum);
        public override string ToString() => $"{Current}/{Maximum} AP";
    }
}
