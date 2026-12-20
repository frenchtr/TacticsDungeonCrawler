namespace Tactics.Runtime.Domain.Templates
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
