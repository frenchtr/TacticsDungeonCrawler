using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Domain.Encounters
{
    /// <summary>
    /// Immutable encounter blueprint: grid, spawns, and feature flags.
    /// </summary>
    public interface IEncounterTemplate
    {
        string Id { get; }
        string Name { get; }
        string Type { get; }
        int Radius { get; }
        bool Conditions { get; }
        bool Supports { get; }
        bool Passives { get; }
        bool Equipment { get; }
        bool Telegraphs { get; }
        bool Orbs { get; }
        bool Loadouts { get; }
        CellCoord[] Rocks { get; }
        IEncounterSpawn[] PartyMembers { get; }
        IEncounterSpawn[] Enemies { get; }
    }
}
