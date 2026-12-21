using System.Collections.Generic;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Domain.Encounters
{
    /// <summary>
    /// Immutable encounter blueprint: grid, spawns, and Reward tables.
    /// </summary>
    public interface IEncounterTemplate
    {
        string Id { get; }
        string Name { get; }
        string Type { get; }
        int Width { get; }
        int Height { get; }
        CellCoord[] Rocks { get; }
        IEncounterSpawn[] PartyMembers { get; }
        IEncounterSpawn[] Enemies { get; }
        IReadOnlyList<string> VictoryEquipmentIds { get; }
        IReadOnlyList<string> VictoryPassiveIds { get; }
        IReadOnlyList<string> DefeatEquipmentIds { get; }
        IReadOnlyList<string> DefeatPassiveIds { get; }
    }
}
