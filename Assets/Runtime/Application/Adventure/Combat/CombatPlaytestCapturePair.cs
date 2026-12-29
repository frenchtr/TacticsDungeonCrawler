using System;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Pairs one named Combat beat still with the Encounter snapshot from that same beat.
    /// </summary>
    public sealed class CombatPlaytestCapturePair
    {
        public string BeatName { get; }
        public string StillFileName { get; }
        public string SnapshotFileName { get; }
        public CombatEncounterSnapshot Snapshot { get; }

        private CombatPlaytestCapturePair(
            string beatName,
            string stillFileName,
            string snapshotFileName,
            CombatEncounterSnapshot snapshot)
        {
            this.BeatName = beatName;
            this.StillFileName = stillFileName;
            this.SnapshotFileName = snapshotFileName;
            this.Snapshot = snapshot;
        }

        public static CombatPlaytestCapturePair Record(string beatName, CombatEncounterSnapshot snapshot)
        {
            if (string.IsNullOrEmpty(beatName))
            {
                throw new ArgumentException("A named Combat beat is required.", nameof(beatName));
            }

            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            return new CombatPlaytestCapturePair(
                beatName,
                beatName + ".png",
                beatName + ".snapshot.json",
                snapshot);
        }
    }
}
