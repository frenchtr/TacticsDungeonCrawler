namespace Tactics.Runtime.Domain.Encounters
{
    /// <summary>
    /// Immutable encounter blueprint: board, spawns, and feature flags.
    /// </summary>
    public interface IEncounterTemplate
    {
        string Id { get; }
        EncounterDefinition Definition { get; }
    }
}
