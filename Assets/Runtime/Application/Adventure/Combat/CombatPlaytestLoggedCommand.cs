using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// One recorded playtest command payload used to replay a Transcript.
    /// </summary>
    public sealed class CombatPlaytestLoggedCommand
    {
        public CombatCommandKind Kind { get; }

        public int Uid { get; }

        public int Index { get; }

        public CellCoord Cell { get; }

        public string ItemId { get; }

        public CombatPlaytestLoggedCommand(
            CombatCommandKind kind,
            int uid,
            int index,
            CellCoord cell,
            string itemId)
        {
            this.Kind = kind;
            this.Uid = uid;
            this.Index = index;
            this.Cell = cell;
            this.ItemId = itemId ?? string.Empty;
        }
    }
}
