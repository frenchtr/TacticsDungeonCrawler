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

        public bool HasFinish { get; private set; }

        public CombatPlaytestStopReason StopReason { get; private set; }

        public string StopDetail { get; private set; }

        public CombatOutcome Outcome { get; private set; }

        public CombatPlaytestTranscript(int seed, CombatEncounterSnapshot openingSnapshot)
        {
            this.Seed = seed;
            this.OpeningSnapshot = openingSnapshot;
            this.StopDetail = string.Empty;
        }

        internal void Add(CombatPlaytestTranscriptEntry entry)
        {
            this.entries.Add(entry);
        }

        internal void RecordFinish(CombatPlaytestFinishResult result)
        {
            if (result == null)
            {
                return;
            }

            this.HasFinish = true;
            this.StopReason = result.StopReason;
            this.StopDetail = result.StopDetail ?? string.Empty;
            this.Outcome = result.Outcome;
        }
    }
}
