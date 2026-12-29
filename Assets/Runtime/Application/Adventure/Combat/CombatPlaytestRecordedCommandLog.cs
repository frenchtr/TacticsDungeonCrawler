using System.Collections.Generic;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Seed and ordered commands read from a recording bundle.
    /// </summary>
    public sealed class CombatPlaytestRecordedCommandLog
    {
        public int Seed { get; }

        public IReadOnlyList<CombatPlaytestRecordedCommand> Commands { get; }

        public CombatPlaytestRecordedCommandLog(int seed, IReadOnlyList<CombatPlaytestRecordedCommand> commands)
        {
            this.Seed = seed;
            this.Commands = commands ?? new CombatPlaytestRecordedCommand[0];
        }
    }
}
