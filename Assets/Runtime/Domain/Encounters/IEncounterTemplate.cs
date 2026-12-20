using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Encounters
{
    /// <summary>
    /// Immutable Encounter blueprint: Character spawns and feature flags.
    /// Catalog tests may still carry Radius and Rocks. Authored Encounters do not
    /// need those lists to define the play space.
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
