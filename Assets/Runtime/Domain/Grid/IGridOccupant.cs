namespace Tactics.Runtime.Domain.Grid
{
    /// <summary>
    /// Occupancy facts Grid needs from a present Character.
    /// </summary>
    public interface IGridOccupant
    {
        int Uid { get; }
        CellCoord Cell { get; }
        string Side { get; }
        bool IsAlive { get; }
        bool IsRootedNow { get; }
        int Ap { get; }
        int MoveRange { get; }
        int MovedThisTurn { get; }

        void SetCell(CellCoord cell);
    }
}
