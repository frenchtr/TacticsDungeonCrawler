// STUB: Domain/Encounter — prefer Domain branch types on merge; keep ubiquitous language identical.
namespace TacticsDungeonCrawler.Domain.Encounter
{
    public sealed class Cell
    {
        public CellCoord Coord { get; }
        public bool Walkable { get; }
        public Unit Occupant { get; private set; }

        public Cell(CellCoord coord, bool walkable = true)
        {
            Coord = coord;
            Walkable = walkable;
        }

        public bool IsOccupied => Occupant != null && !Occupant.IsDowned;

        public void SetOccupant(Unit unit) => Occupant = unit;

        public void ClearOccupant() => Occupant = null;
    }
}
