using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// One command saved in a recording bundle Command log.
    /// </summary>
    public sealed class CombatPlaytestRecordedCommand
    {
        public CombatCommandKind Kind { get; }

        public int Uid { get; }

        public int Index { get; }

        public CellCoord Cell { get; }

        public string ItemId { get; }

        public bool IsOk { get; }

        public CombatPlaytestRecordedCommand(
            CombatCommandKind kind,
            int uid,
            int index,
            CellCoord cell,
            string itemId,
            bool isOk)
        {
            this.Kind = kind;
            this.Uid = uid;
            this.Index = index;
            this.Cell = cell;
            this.ItemId = itemId ?? string.Empty;
            this.IsOk = isOk;
        }
    }
}
