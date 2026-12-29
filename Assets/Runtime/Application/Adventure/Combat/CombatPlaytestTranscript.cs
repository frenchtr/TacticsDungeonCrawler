using System.Collections.Generic;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Playtest record of the seed, opening Encounter snapshot, and each submitted command.
    /// </summary>
    public sealed class CombatPlaytestTranscript
    {
        private readonly List<CombatPlaytestTranscriptEntry> entries = new List<CombatPlaytestTranscriptEntry>();

        public int Seed { get; }

        public CombatEncounterSnapshot OpeningSnapshot { get; }

        public IReadOnlyList<CombatPlaytestTranscriptEntry> Entries => this.entries;

        public CombatPlaytestTranscript(int seed, CombatEncounterSnapshot openingSnapshot)
        {
            this.Seed = seed;
            this.OpeningSnapshot = openingSnapshot;
        }

        internal void Add(CombatPlaytestTranscriptEntry entry)
        {
            this.entries.Add(entry);
        }
    }
}
