using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Encounters
{
    /// <summary>
    /// Immutable encounter blueprint: board, spawns, and feature flags.
    /// </summary>
    public interface IEncounterTemplate
    {
        string Id { get; }
        string Name { get; }
        string Type { get; }
        int Radius { get; }
        bool Blocks { get; }
        bool Statuses { get; }
        bool Supports { get; }
        bool Passives { get; }
        bool Equipment { get; }
        bool Telegraphs { get; }
        bool Orbs { get; }
        bool Builds { get; }
        HexCoord[] Rocks { get; }
        IEncounterSpawn[] Heroes { get; }
        IEncounterSpawn[] Enemies { get; }
    }
}
