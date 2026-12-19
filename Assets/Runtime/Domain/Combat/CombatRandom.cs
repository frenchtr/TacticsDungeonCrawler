using System;

namespace Tactics.Runtime.Domain.Combat
{
    public sealed class CombatRandom
    {
        private readonly Func<int, int, int> range;

        public CombatRandom(Func<int, int, int> range)
        {
            this.range = range ?? throw new ArgumentNullException(nameof(range));
        }

        public int Range(int minInclusive, int maxExclusive)
        {
            return this.range(minInclusive, maxExclusive);
        }
    }
}
