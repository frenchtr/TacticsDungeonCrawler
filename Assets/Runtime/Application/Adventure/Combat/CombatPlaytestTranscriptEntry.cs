using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// One playtest command, its Encounter result, and the snapshot after settle.
    /// </summary>
    public sealed class CombatPlaytestTranscriptEntry
    {
        public CombatCommandKind Kind { get; }

        public int Uid { get; }

        public int Index { get; }

        public CellCoord Cell { get; }

        public string ItemId { get; }

        public bool IsOk { get; }

        public string Reason { get; }

        public bool DidSettle { get; private set; }

        public CombatEncounterSnapshot Snapshot { get; private set; }

        public CombatPlaytestTranscriptEntry(
            CombatCommandKind kind,
            int uid,
            int index,
            CellCoord cell,
            string itemId,
            bool isOk,
            string reason,
            bool didSettle,
            CombatEncounterSnapshot snapshot)
        {
            this.Kind = kind;
            this.Uid = uid;
            this.Index = index;
            this.Cell = cell;
            this.ItemId = itemId ?? string.Empty;
            this.IsOk = isOk;
            this.Reason = reason ?? string.Empty;
            this.DidSettle = didSettle;
            this.Snapshot = snapshot;
        }

        internal void RecordSettledSnapshot(CombatEncounterSnapshot snapshot, bool didSettle)
        {
            this.Snapshot = snapshot;
            this.DidSettle = didSettle;
        }
    }
}
